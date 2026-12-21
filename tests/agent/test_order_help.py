import sys
import unittest
from pathlib import Path

from agents.tool_context import ToolContext
from pydantic import ValidationError

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "src" / "Shop.Agent.Sdk"))

from order_help import OrderContext, OrderHelpRequest, get_verified_order_status


class OrderHelpTests(unittest.IsolatedAsyncioTestCase):
    async def test_tool_reads_only_its_request_snapshot(self):
        context = OrderContext("Paid")
        tool = get_verified_order_status
        call = ToolContext(context=context, tool_name=tool.name, tool_call_id="test", tool_arguments="{}")
        self.assertEqual(await tool.on_invoke_tool(call, "{}"), "Paid")
        self.assertEqual(context.reads, 1)
        with self.assertRaisesRegex(ValueError, "once per run"):
            await tool.on_invoke_tool(call, "{}")

    def test_request_rejects_order_identifiers_and_unknown_status(self):
        with self.assertRaises(ValidationError):
            OrderHelpRequest.model_validate({"status": "Paid", "topic": "next_step", "orderId": "excluded"})
        with self.assertRaises(ValidationError):
            OrderHelpRequest.model_validate({"status": "Unknown", "topic": "next_step"})


if __name__ == "__main__":
    unittest.main()
