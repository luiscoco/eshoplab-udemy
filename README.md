# Build a shopper-owned order support view

Udemy Section 35 · Lecture 184 · Checkpoint `43-01`

Open verified support information for the signed-in shopper’s simulated order.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/42-03-reject-stale-basket-approvals) · [Lesson walkthrough](docs/lessons/43-01.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Use the development shop to approve a basket, place a simulated order, and open **Get order help** on the order page.

1. Follow the signed-in Storefront request to the existing Orders API.
2. Verify that Orders looks up the order by both shopper subject and order ID.
3. Project the returned record to the minimum facts the support view needs. Keep order details and actions on the existing order page.
4. Compare the support status with the current order timeline.

## Copyable coding-agent prompt

Create a signed-in, read-only order support view. Reuse the shopper-scoped Orders client and the current order lookup. Display only the verified order ID and status. Treat an order outside the current account as unavailable.

## Architecture

![Architecture diagram for Build a shopper-owned order support view](docs/screenshots/agentic/43-01-architecture.png)

## Verified output

![Verified workshop output for Build a shopper-owned order support view](docs/screenshots/agentic/43-01-verified-output.png)
