# Ground an order support agent in verified status

Udemy Section 35 · Lecture 185 · Checkpoint `43-02`

Use a bounded OpenAI Agents SDK run to select verified order guidance.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/43-01-owned-order-support) · [Lesson walkthrough](docs/lessons/43-02.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Open a paid order as the shopper who placed it and select **Show the next step**.

1. Follow the signed-in Storefront POST. It checks antiforgery and reloads the shopper-owned order.
2. Inspect the two-field SDK request. Only the verified status and selected topic are sent across the agent boundary.
3. Use the request-bound `get_verified_order_status` tool. It takes no order ID and returns the status the Storefront has already verified.
4. Validate the returned guidance code before rendering Storefront-owned copy. Inspect the provider, tool call, and model turns on the help page.

## Copyable coding-agent prompt

Connect the owned order support view to a bounded, read-only Agents SDK workflow. Send only the verified status and selected topic. Register a request-bound status tool without an order ID argument. Accept an allowed structured guidance code only after the status tool runs, and render the corresponding application-owned text.

## Architecture

![Architecture diagram for Ground an order support agent in verified status](docs/screenshots/agentic/43-02-architecture.png)

## Verified output

![Verified workshop output for Ground an order support agent in verified status](docs/screenshots/agentic/43-02-verified-output.png)
