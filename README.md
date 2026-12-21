# Let the shopper review and submit the agent’s case draft

Udemy Section 40 · Lecture 199 · Checkpoint `48-02`

Save one support case after explicit shopper submission and handle repeated requests.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/48-01-draft-order-support-case) · [Lesson walkthrough](docs/lessons/48-02.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Use the shipped sample order and hosted setup from [Lesson 48-01](docs/lessons/48-01.md). Review the missing-shipment draft, then select **Submit support case**. Verify that an open case appears with a reference and the shipment status captured at submission.

## Workshop prompt

Keep the draft request read-only and use a separate authenticated, antiforgery-protected submission. Let Orders check ownership and shipment status at the time of insertion. Store one missing-shipment case per order. When the same report is submitted again, return the existing case so the operator does not receive a duplicate.

## Architecture

![Architecture diagram for Let the shopper review and submit the agent’s case draft](docs/screenshots/agentic/48-02-architecture.png)

## Verified output

![Verified workshop output for Let the shopper review and submit the agent’s case draft](docs/screenshots/agentic/48-02-verified-output.png)
