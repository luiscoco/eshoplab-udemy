"""A lead shopping agent delegates one bounded comparison to a Catalog specialist."""

from dataclasses import dataclass
from typing import Annotated, Literal

from agents import Agent, ModelSettings, RunContextWrapper, RunResult, RunResultStreaming, function_tool
from pydantic import BaseModel, ConfigDict, Field

Side = Literal["left", "right", "tie"]


class Facts(BaseModel):
    model_config = ConfigDict(extra="forbid", frozen=True)
    priceMinor: Annotated[int, Field(ge=0)]
    availableQuantity: Annotated[int, Field(ge=0)]


class ComparisonRequest(BaseModel):
    model_config = ConfigDict(extra="forbid", frozen=True)
    left: Facts
    right: Facts


class Evidence(BaseModel):
    model_config = ConfigDict(extra="forbid")
    lowerPrice: Side
    higherStock: Side


@dataclass
class ComparisonContext:
    snapshot: ComparisonRequest
    reads: int = 0
    specialist_runs: int = 0
    specialist_turns: int = 0
    specialist_evidence: Evidence | None = None


@function_tool(failure_error_function=None)
async def read_comparison_snapshot(ctx: RunContextWrapper[ComparisonContext]) -> dict[str, dict[str, int]]:
    """Read the price and available units for the already selected left and right Catalog products."""
    ctx.context.reads += 1
    if ctx.context.reads != 1:
        raise ValueError("The pair snapshot can be read once per comparison.")
    return ctx.context.snapshot.model_dump()


async def extract_evidence(result: RunResult | RunResultStreaming) -> str:
    context: ComparisonContext = result.context_wrapper.context
    context.specialist_runs += 1
    if context.specialist_runs != 1 or context.reads != 1:
        raise ValueError("The specialist must read the snapshot once and complete one run.")

    context.specialist_turns = len(result.raw_responses)
    context.specialist_evidence = result.final_output
    return result.final_output.model_dump_json()


def build_comparison_agent(model: str) -> Agent[ComparisonContext]:
    specialist = Agent[ComparisonContext](
        name="eShopLab Catalog Comparison Specialist", model=model,
        instructions=(
            "Call read_comparison_snapshot exactly once. Compare the numeric fields for left and right. "
            "For lowerPrice choose the side with the smaller priceMinor. "
            "For higherStock choose the side with the larger availableQuantity. "
            "Return tie for equal values. Return only the structured result."
        ),
        tools=[read_comparison_snapshot], output_type=Evidence,
        model_settings=ModelSettings(parallel_tool_calls=False, max_tokens=1200, store=False),
    )
    return Agent[ComparisonContext](
        name="eShopLab Comparison Lead", model=model,
        instructions=(
            "Call compare_catalog_pair once to obtain both comparison fields. "
            "Use its exact structured evidence as your final output."
        ),
        tools=[specialist.as_tool(
            tool_name="compare_catalog_pair",
            tool_description="Ask the Catalog specialist to compare the selected products on price and stock.",
            custom_output_extractor=extract_evidence,
            is_enabled=lambda ctx, agent: ctx.context.specialist_runs == 0,
            max_turns=3,
            failure_error_function=None,
        )],
        output_type=Evidence,
        model_settings=ModelSettings(parallel_tool_calls=False, max_tokens=1200, store=False),
    )
