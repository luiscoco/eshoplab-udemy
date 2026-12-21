import sys
import unittest
from pathlib import Path
from types import SimpleNamespace

from agents.tool_context import ToolContext
from pydantic import ValidationError

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "src" / "Shop.Agent.Sdk"))

from product_comparison import (
    ComparisonContext, ComparisonRequest, Evidence, extract_evidence, read_comparison_snapshot,
)


class ComparisonTests(unittest.IsolatedAsyncioTestCase):
    pair = {
        "left": {"priceMinor": 1490, "availableQuantity": 48},
        "right": {"priceMinor": 1200, "availableQuantity": 30},
    }

    async def test_only_the_request_snapshot_can_be_read_once(self):
        context = ComparisonContext(ComparisonRequest.model_validate(self.pair))
        tool = read_comparison_snapshot
        call = ToolContext(context=context, tool_name=tool.name, tool_call_id="test", tool_arguments="{}")
        self.assertEqual(await tool.on_invoke_tool(call, "{}"), self.pair)
        with self.assertRaisesRegex(ValueError, "once per comparison"):
            await tool.on_invoke_tool(call, "{}")

    async def test_specialist_evidence_requires_a_read_and_cannot_repeat(self):
        context = ComparisonContext(ComparisonRequest.model_validate(self.pair))
        output = Evidence(lowerPrice="right", higherStock="left")
        result = SimpleNamespace(context_wrapper=SimpleNamespace(context=context), raw_responses=[None, None],
                                 final_output=output)
        with self.assertRaisesRegex(ValueError, "must read the snapshot"):
            await extract_evidence(result)

        context.specialist_runs = 0
        context.reads = 1
        self.assertEqual(Evidence.model_validate_json(await extract_evidence(result)), output)
        self.assertEqual(context.specialist_turns, 2)
        with self.assertRaisesRegex(ValueError, "complete one run"):
            await extract_evidence(result)

    def test_request_rejects_non_snapshot_fields_and_negative_values(self):
        for field in ({"productId": "excluded"}, {"priceMinor": -1}, {"availableQuantity": -1}):
            with self.subTest(field=field), self.assertRaises(ValidationError):
                ComparisonRequest.model_validate({**self.pair, "left": {**self.pair["left"], **field}})
