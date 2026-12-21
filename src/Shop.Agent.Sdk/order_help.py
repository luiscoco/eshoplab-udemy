"""A request-bound, read-only order support agent."""

from dataclasses import dataclass
from typing import Literal

from agents import Agent, ModelSettings, RunContextWrapper, function_tool
from pydantic import BaseModel, ConfigDict

OrderStatus = Literal["Submitted", "AwaitingValidation", "StockConfirmed", "Paid", "Shipped", "Cancelled"]


class OrderHelpRequest(BaseModel):
    model_config = ConfigDict(extra="forbid")
    status: OrderStatus
    topic: Literal["status", "next_step"]


class Guidance(BaseModel):
    model_config = ConfigDict(extra="forbid")
    code: Literal["review_timeline", "wait_for_dispatch", "review_shipment", "review_cancellation", "wait_for_update"]


@dataclass
class OrderContext:
    status: OrderStatus
    reads: int = 0


@function_tool(failure_error_function=None)
async def get_verified_order_status(ctx: RunContextWrapper[OrderContext]) -> OrderStatus:
    """Read the status of the one order already selected and verified by the storefront."""
    ctx.context.reads += 1
    if ctx.context.reads != 1:
        raise ValueError("The order status tool can be used once per run.")
    return ctx.context.status


def build_order_agent(model: str) -> Agent[OrderContext]:
    return Agent[OrderContext](
        name="eShopLab Order Support", model=model, tools=[get_verified_order_status],
        instructions=(
            "Call get_verified_order_status exactly once before answering. "
            "For a status topic, select review_timeline. For a next_step topic, select "
            "wait_for_dispatch for Paid, review_shipment for Shipped, review_cancellation for Cancelled, "
            "or wait_for_update for Submitted, AwaitingValidation, or StockConfirmed. "
            "Return only the structured code. You cannot change the order."
        ),
        output_type=Guidance,
        model_settings=ModelSettings(parallel_tool_calls=False, max_tokens=1200, store=False),
    )
