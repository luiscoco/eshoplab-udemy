"""A read-only explanation of one verified webhook delivery snapshot."""

from dataclasses import dataclass
from typing import Annotated, Literal

from agents import Agent, ModelSettings, RunContextWrapper, function_tool
from pydantic import BaseModel, ConfigDict, Field


class DeliveryHelpRequest(BaseModel):
    model_config = ConfigDict(extra="forbid", frozen=True)
    state: Literal["Sending", "Retrying", "Delivered", "Failed"]
    attempts: Annotated[int, Field(gt=0)]
    responseClass: Literal["no_response", "success", "rate_limited", "server_error", "other"]


class Guidance(BaseModel):
    model_config = ConfigDict(extra="forbid")
    code: Literal["await_result", "wait_for_retry", "delivery_confirmed", "retry_limit_reached", "review_receiver"]


@dataclass
class DeliveryContext:
    snapshot: DeliveryHelpRequest
    reads: int = 0


@function_tool(failure_error_function=None)
async def read_delivery_snapshot(ctx: RunContextWrapper[DeliveryContext]) -> dict[str, str | int]:
    """Read the recorded state, attempt count, and response class for the selected delivery."""
    ctx.context.reads += 1
    if ctx.context.reads != 1:
        raise ValueError("The delivery snapshot can be read once per explanation.")
    return ctx.context.snapshot.model_dump()


def build_delivery_agent(model: str) -> Agent[DeliveryContext]:
    return Agent[DeliveryContext](
        name="eShopLab Delivery Help", model=model, tools=[read_delivery_snapshot],
        instructions=(
            "Call read_delivery_snapshot exactly once. For Sending choose await_result, for Retrying choose "
            "wait_for_retry, and for Delivered choose delivery_confirmed. For Failed with attempts at least "
            "four and responseClass no_response, rate_limited, or server_error choose retry_limit_reached. "
            "For any other Failed record choose review_receiver. Return the structured code."
        ),
        output_type=Guidance,
        model_settings=ModelSettings(parallel_tool_calls=False, max_tokens=1200, store=False),
    )
