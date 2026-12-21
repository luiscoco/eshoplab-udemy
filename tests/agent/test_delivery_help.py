import sys
import unittest
from pathlib import Path

from agents.tool_context import ToolContext
from pydantic import ValidationError

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "src" / "Shop.Agent.Sdk"))

from delivery_help import DeliveryContext, DeliveryHelpRequest, read_delivery_snapshot


class DeliveryHelpTests(unittest.IsolatedAsyncioTestCase):
    async def test_tool_reads_only_the_selected_snapshot_once(self):
        snapshot = DeliveryHelpRequest(state="Failed", attempts=4, responseClass="server_error")
        context = DeliveryContext(snapshot)
        tool = read_delivery_snapshot
        call = ToolContext(context=context, tool_name=tool.name, tool_call_id="test", tool_arguments="{}")
        self.assertEqual(await tool.on_invoke_tool(call, "{}"), snapshot.model_dump())
        with self.assertRaisesRegex(ValueError, "once per explanation"):
            await tool.on_invoke_tool(call, "{}")

    def test_request_rejects_unscoped_fields_and_invalid_facts(self):
        snapshot = {"state": "Failed", "attempts": 4, "responseClass": "server_error"}
        for update in ({"destination": "excluded"}, {"eventId": "excluded"}, {"attempts": 0},
                       {"state": "Missing"}, {"responseClass": "unexpected"}):
            with self.subTest(update=update), self.assertRaises(ValidationError):
                DeliveryHelpRequest.model_validate({**snapshot, **update})
