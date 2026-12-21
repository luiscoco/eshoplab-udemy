"""Use the hosted agent to prioritize a bounded, read-only fulfillment snapshot."""

from dataclasses import dataclass
from typing import Annotated, Literal

from agents import Agent, ModelSettings, RunContextWrapper, function_tool
from pydantic import BaseModel, ConfigDict, Field, model_validator

Position = Annotated[int, Field(ge=1, le=8)]


class Candidate(BaseModel):
    model_config = ConfigDict(extra="forbid", frozen=True)
    position: Position
    itemCount: Annotated[int, Field(gt=0)]


class FulfillmentRequest(BaseModel):
    model_config = ConfigDict(extra="forbid")
    goal: Literal["oldest", "fewest_units"]
    candidates: Annotated[tuple[Candidate, ...], Field(min_length=1, max_length=8)]

    @model_validator(mode="after")
    def check_positions(self):
        if any(candidate.position != position for position, candidate in enumerate(self.candidates, 1)):
            raise ValueError("Candidate positions must be consecutive and oldest first.")
        return self


class Selection(BaseModel):
    model_config = ConfigDict(extra="forbid")
    position: Position


@dataclass
class FulfillmentContext:
    candidates: tuple[Candidate, ...]
    reads: int = 0


@function_tool(failure_error_function=None)
async def get_fulfillment_candidates(ctx: RunContextWrapper[FulfillmentContext]) -> list[dict[str, int]]:
    """Read the paid queue positions in age order, with the unit count of each order."""
    ctx.context.reads += 1
    if ctx.context.reads != 1:
        raise ValueError("The fulfillment candidate tool can be used once per run.")
    return [candidate.model_dump() for candidate in ctx.context.candidates]


def build_fulfillment_agent(model: str) -> Agent[FulfillmentContext]:
    return Agent[FulfillmentContext](
        name="eShopLab Fulfillment Review", model=model, tools=[get_fulfillment_candidates],
        instructions=(
            "Call get_fulfillment_candidates exactly once before selecting an order. "
            "For oldest, choose the lowest position. For fewest_units, choose the least itemCount, "
            "breaking ties with the lowest position. Return the selected position in the structured output."
        ),
        output_type=Selection,
        model_settings=ModelSettings(parallel_tool_calls=False, max_tokens=1200, store=False),
    )
