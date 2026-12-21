# Recheck the Catalog after changing the goal

Udemy Section 39 · Lecture 198 · Checkpoint `47-03`

Run a fresh hosted search and verify all current product constraints against Catalog.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/47-02-review-hosted-follow-up) · [Lesson walkthrough](docs/lessons/47-03.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Enable the hosted worker using [Lesson 40-02](docs/lessons/40-02.md). Save a mug-and-notebook goal at 30 EUR and select **Search current goal**. The seeded Catalog shows Canyon Mug and Grid Notebook with a total of 25.80 EUR.

Review and apply a follow-up that lowers the budget to 16 EUR. Search again. The page should show **No verified match for this goal**, because one item cannot satisfy a two-product request. Review and apply a return to 30 EUR. Search again and open the two verified product links.

## Workshop prompt

Turn the active structured goal into a new recommendation request. Read every proposed product again from Catalog. Require distinct, available products and exactly one match for each requested type. Recalculate the total in integer cents and require it to stay below the active budget. Clear the old search result when the shopper changes the goal.

```powershell
node tests/agent/shopping-follow-up.cjs
```

## Architecture

![Architecture diagram for Recheck the Catalog after changing the goal](docs/screenshots/agentic/47-03-architecture.png)

## Verified output

![Verified workshop output for Recheck the Catalog after changing the goal](docs/screenshots/agentic/47-03-verified-output.png)
