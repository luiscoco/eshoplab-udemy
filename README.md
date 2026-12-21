# Require shopper approval before updating the basket

Udemy Section 34 · Lecture 182 · Checkpoint `42-02`

Make an authenticated approval apply the reviewed, versioned basket change.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/42-01-review-agent-basket-draft) · [Lesson walkthrough](docs/lessons/42-02.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Keep the shopper in control of mutations by separating recommendation, review, and approval.

1. Make a hosted recommendation and open the review. Identify the quantities and prices of the proposed additions.
2. Inspect the approval intent. It is purpose-bound to approval, short-lived, and bound to the signed-in shopper, reviewed basket version, product IDs, and reviewed prices.
3. Use **Approve and add to basket**. The authenticated POST validates the antiforgery token and re-reads Catalog before making one versioned replacement through the existing Basket API.
4. Verify the basket contains one additional unit of each proposed item. Checkout remains a separate shopper action.

## Copyable coding-agent prompt

Add shopper approval to the basket draft review. Seal the exact review state with a separate expiring protector. Validate current stock, price, budget, identity, and basket version before calling the existing conditional basket replacement. Render the real basket after success.

## Architecture

![Architecture diagram for Require shopper approval before updating the basket](docs/screenshots/agentic/42-02-architecture.png)

## Verified output

![Verified workshop output for Require shopper approval before updating the basket](docs/screenshots/agentic/42-02-verified-output.png)
