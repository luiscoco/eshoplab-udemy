import sys
import unittest
from pathlib import Path

from pydantic import ValidationError

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "src" / "Shop.Agent.Sdk"))

from shopping_goal import GoalChange, GoalChangeRequest


class ShoppingGoalTests(unittest.TestCase):
    def test_follow_up_keeps_typed_goal_and_only_latest_message(self):
        body = {"goal": {"productTypes": ["mug", "notebook"], "budgetMinor": 3000},
                "message": "Lower the budget to 16 euros."}
        self.assertEqual(GoalChangeRequest.model_validate(body).model_dump(), body)
        with self.assertRaises(ValidationError):
            GoalChangeRequest.model_validate({**body, "history": ["earlier conversation"]})
        with self.assertRaises(ValidationError):
            GoalChangeRequest.model_validate({**body, "goal": {"productTypes": ["mug", "mug"], "budgetMinor": 3000}})

    def test_change_schema_excludes_other_operations_and_product_types(self):
        with self.assertRaises(ValidationError):
            GoalChange(operation="checkout", productType=None, budgetMinor=None)
        with self.assertRaises(ValidationError):
            GoalChange(operation="add_product", productType="coat", budgetMinor=None)
