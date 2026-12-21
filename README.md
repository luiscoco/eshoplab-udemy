# Give the agent typed Catalog tools

Original workshop checkpoint `40-03`. [Open the current Agents SDK checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/40-03-sdk-catalog-tools).

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/40-02-hosted-shopping-model) · [Lesson walkthrough](docs/lessons/40-03.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Separate a product search from the live details check. The model may only look up a product ID discovered through the Catalog earlier in the current request.

1. Register the strict schemas for `search_products` and `get_product_details`.
2. Validate query text, scope detail lookups to discovered IDs, and map the real Catalog response.
3. Use current detail results as the only input to the final display and total.

Keep the hosted configuration from 40-02 and send a request for a mug and notebook. Verify that both tools appear in the tool trace, that every recommended product has a successful details result, and that rejected or out-of-stock products cannot be displayed. Repeat using `Agent__Provider=Fixture` for a deterministic check.

## Copyable coding-agent prompt

Add a typed product details tool to the eShopLab shopping agent. Enforce the allowed tool names and argument bounds on the server. An ID is eligible for a detail lookup only when it was returned by a search in this same request. Require a live detail lookup for every recommended product, and verify that unknown or unavailable IDs cannot appear in the response.
