# Convert a follow-up into a reviewable change

Udemy Section 39 · Lecture 197 · Checkpoint `47-02`

Use the Agents SDK to propose one typed edit and let the shopper review it.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/47-01-keep-typed-shopping-goal) · [Lesson walkthrough](docs/lessons/47-02.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Start with `step/47-02-review-hosted-follow-up` and enable the hosted worker using [Lesson 40-02](docs/lessons/40-02.md). Save a goal with mug and notebook and a budget of 30 EUR. Enter **Lower my budget to sixteen euros** and select **Review follow-up**. The proposal should show 16 EUR while the active goal still shows 30 EUR.

Select **Apply goal change** to keep both products and use the proposed budget. Try **Discard change** with a subsequent request to keep the current goal.

## Workshop prompt

Pass only the typed goal and the latest short message to an OpenAI Agents SDK run. Return one structured budget edit, product addition, product removal, or clarification. Check the patch against the current goal and preview the result. Apply it only on an explicit shopper action. Render an editable manual form when hosted interpretation is unavailable.

## Architecture

![Architecture diagram for Convert a follow-up into a reviewable change](docs/screenshots/agentic/47-02-architecture.png)

## Verified output

![Verified workshop output for Convert a follow-up into a reviewable change](docs/screenshots/agentic/47-02-verified-output.png)
