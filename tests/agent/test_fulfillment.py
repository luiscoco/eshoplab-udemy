import sys
import unittest
from pathlib import Path

from agents.tool_context import ToolContext
from pydantic import ValidationError

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "src" / "Shop.Agent.Sdk"))

from fulfillment import FulfillmentContext, FulfillmentRequest, get_fulfillment_candidates


class FulfillmentTests(unittest.IsolatedAsyncioTestCase):
    async def test_tool_reads_only_positions_and_counts_once(self):
        candidates = [{"position": 1, "itemCount": 3}, {"position": 2, "itemCount": 1}]
        request = FulfillmentRequest.model_validate({"goal": "fewest_units", "candidates": candidates})
        context = FulfillmentContext(request.candidates)
        tool = get_fulfillment_candidates
        call = ToolContext(context=context, tool_name=tool.name, tool_call_id="test", tool_arguments="{}")
        self.assertEqual(await tool.on_invoke_tool(call, "{}"), candidates)
        with self.assertRaisesRegex(ValueError, "once per run"):
            await tool.on_invoke_tool(call, "{}")

    def test_request_rejects_ids_invalid_counts_and_unstable_positions(self):
        for candidates in (
            [{"position": 1, "itemCount": 3, "orderId": "excluded"}],
            [{"position": 1, "itemCount": 0}],
            [{"position": 2, "itemCount": 1}],
            [],
        ):
            with self.subTest(candidates=candidates), self.assertRaises(ValidationError):
                FulfillmentRequest.model_validate({"goal": "oldest", "candidates": candidates})
