# Bound model turns and Catalog tool calls

Udemy Section 33 · Lecture 179 · Checkpoint `41-02`

Configure separate execution limits and verify a constrained hosted run.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/41-01-evaluate-shopping-agent) · [Lesson walkthrough](docs/lessons/41-02.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Keep the shopper's price budget in euro cents and set separate server-side execution limits for the hosted SDK run. One Catalog tool call can make several HTTP reads when search pages through the Catalog.

1. Follow `RunLimits` from AppHost configuration to the SDK worker.
2. Read the model turn cap in `Runner.run` and the Catalog tool cap in `CatalogContext.can_call`.
3. Configure one model turn and one Catalog tool call. Submit the mug-and-notebook goal and observe **Search limit reached** with an empty selection.

Use the hosted setup in the preceding section and add these Aspire settings before startup.

```powershell
$env:Agent__MaxModelTurns = '1'
$env:Agent__MaxCatalogCalls = '1'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

For a repeatable demonstration of the Catalog tool cap, run the Python unit check with the same virtual environment as the hosted lesson.

```powershell
.\.venv\Scripts\python.exe -m unittest discover -s tests/agent -p 'test_sdk_worker.py' -v
```

Remove the two environment overrides and restart to restore the normal limits for evaluation.

## Copyable coding-agent prompt

Expose the Agents SDK turn limit and the request-local Catalog tool limit as validated startup settings. Keep the existing deadline. Use a distinct status and empty result when the run reaches a limit. Prove that a blocked tool call never reaches Catalog.

## Architecture

![Architecture diagram for Bound model turns and Catalog tool calls](docs/screenshots/agentic/41-02-architecture.png)

## Verified output

![Verified workshop output for Bound model turns and Catalog tool calls](docs/screenshots/agentic/41-02-verified-output.png)
