"""Verify the SDK tool boundary and budget calculation without a hosted key."""

import json
import sys
import unittest
from pathlib import Path
from uuid import UUID

import httpx2
from agents.tool_context import ToolContext

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "src" / "Shop.Agent.Sdk"))

from worker import (CatalogContext, MAX_CALLS, Product, RunLimits, ShoppingRequest, build_reply,
                    get_product_details, search_products)


MUG = UUID("996060f6-822c-4c48-b843-b72fca7fdb67")
UNSEEN = UUID("db506c77-3df0-470c-a2e4-e0f09f9d5054")


class ShoppingSdkTests(unittest.IsolatedAsyncioTestCase):
    async def asyncSetUp(self):
        self.product = Product(id=MUG, name="Canyon Mug", category="Drinkware",
                               priceMinor=1490, currency="EUR", availableQuantity=2)
        self.requests = []
        transport = httpx2.MockTransport(self.catalog_response)
        self.client = await self.enterAsyncContext(httpx2.AsyncClient(base_url="http://catalog", transport=transport))
        self.context = CatalogContext(self.client)

    def catalog_response(self, request):
        self.requests.append(request)
        product = self.product.model_dump(mode="json")
        if request.url.path == "/api/v1/products":
            return httpx2.Response(200, json={"items": [product], "total": 1})
        if request.url.path == f"/api/v1/products/{MUG}":
            return httpx2.Response(200, json=product)
        return httpx2.Response(404)

    async def invoke(self, function, **arguments):
        body = json.dumps(arguments)
        context = ToolContext(context=self.context, tool_name=function.name, tool_call_id="test", tool_arguments=body)
        return await function.on_invoke_tool(context, body)

    async def test_unseen_id_does_not_read_catalog(self):
        matches = json.loads(await self.invoke(get_product_details, id=str(UNSEEN)))
        self.assertEqual(matches, [])
        self.assertEqual(self.requests, [])
        self.assertEqual(self.context.trace[0].matches, 0)

    async def test_search_does_not_verify_and_out_of_stock_removes_verification(self):
        matches = json.loads(await self.invoke(search_products, query="mug"))
        self.assertEqual([item["id"] for item in matches], [str(MUG)])
        self.assertIn(MUG, self.context.seen)
        self.assertNotIn(MUG, self.context.verified)
        await self.invoke(get_product_details, id=str(MUG))
        self.assertIn(MUG, self.context.verified)
        self.product.availableQuantity = 0
        self.assertEqual(json.loads(await self.invoke(get_product_details, id=str(MUG))), [])
        self.assertNotIn(MUG, self.context.verified)

    async def test_catalog_call_limit(self):
        for _ in range(MAX_CALLS):
            await self.invoke(search_products, query="mug")
        self.assertEqual(await self.invoke(search_products, query="mug"), "Catalog call limit reached.")
        self.assertTrue(self.context.tool_limit)
        self.assertEqual(len(self.requests), MAX_CALLS)

    async def test_tightened_catalog_limit_blocks_detail_and_discards_selection(self):
        self.context.max_calls = RunLimits(turns=2, catalog_calls=1).catalog_calls
        await self.invoke(search_products, query="mug")
        exhausted = await self.invoke(get_product_details, id=str(MUG))
        self.assertEqual(exhausted, "Catalog call limit reached.")
        self.assertEqual(len(self.requests), 1)
        request = ShoppingRequest(question="Find a mug", budgetMinor=3000)
        reply = build_reply(request, self.context, [MUG], "test-model", 2)
        self.assertEqual(reply.status, "tool_limit")
        self.assertEqual(reply.products, [])
        self.assertEqual(reply.totalMinor, 0)

    def test_run_limits_reject_configuration_outside_the_workshop_ceiling(self):
        for turns, calls in ((0, 1), (9, 1), (1, 0), (1, 10)):
            with self.subTest(turns=turns, catalog_calls=calls):
                with self.assertRaises(ValueError):
                    RunLimits(turns, calls)

    async def test_budget_is_strict_and_selection_must_be_verified_and_unique(self):
        self.context.verified[MUG] = self.product
        for budget, ids, expected in ((1491, [MUG], "matched"), (1490, [MUG], "no_match"),
                                      (3000, [UNSEEN], "no_match"), (3000, [MUG, MUG], "no_match")):
            with self.subTest(budget=budget, ids=ids):
                request = ShoppingRequest(question="Find a mug", budgetMinor=budget)
                reply = build_reply(request, self.context, ids, "test-model", 3)
                self.assertEqual(reply.status, expected)
                self.assertEqual(reply.totalMinor, 1490 if expected == "matched" else 0)


if __name__ == "__main__":
    unittest.main()
