# Evaluate the shopping agent with a golden dataset

Udemy Section 33 · Lecture 178 · Checkpoint `41-01`

Turn the seeded shop into a repeatable evaluation with real Catalog checks.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/40-04-sdk-budget-assistant) · [Lesson walkthrough](docs/lessons/41-01.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Use the fixture to check the recommendation contract, then run the same cases against the hosted shopping assistant and the seeded live Catalog.

1. Read the three cases in `tests/agent/recommendation-cases.json`.
2. Verify each returned item against Catalog by ID. Check name, price, currency, stock, and the details tool call.
3. Check semantic product types, the total, the strict budget, and the separate HTTP response for invalid input.

Start the shop with the fixture or hosted settings from Section 32. The fixture suite needs no model key.

```powershell
node tests/agent/evaluate-agent.cjs
$env:ESHOP_EXPECTED_AGENT_PROVIDER = 'OpenAI Agents SDK'
node tests/agent/evaluate-agent.cjs
```

Set the expected provider to match the running app. Each hosted valid case can invoke the model. The suite returns a nonzero exit code for a failed case.

## Copyable coding-agent prompt

Create a small versioned evaluation dataset for the shopping assistant. Run a verified match, an unaffordable goal, and invalid input against the real HTTP contract. Score the actual Catalog records and the budget instead of requiring a particular model response string.

## Architecture

![Architecture diagram for Evaluate the shopping agent with a golden dataset](docs/screenshots/agentic/41-01-architecture.png)

## Verified output

![Verified workshop output for Evaluate the shopping agent with a golden dataset](docs/screenshots/agentic/41-01-verified-output.png)
