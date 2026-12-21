# Recommend products within a budget

Original workshop checkpoint `40-04`. [Open the current Agents SDK checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/40-04-sdk-budget-assistant).

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/40-03-typed-catalog-tools) · [Lesson walkthrough](docs/lessons/40-04.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Add the Shopping Assistant route to Blazor. The Storefront server calls the internal agent service, and the secret stays with that service. The UI displays only verified Catalog records and the total calculated by the agent service.

1. Pass the Agent resource endpoint from Aspire to Storefront when the optional feature is enabled.
2. Use a typed server-side Storefront client. Display product links, verified prices, and a visible tool trace.
3. Enter **Find a mug and a notebook under 30 euros** and verify the recommendation against the real catalog.

Use the OpenAI startup settings in [the hosted-model checkpoint](docs/lessons/40-02.md). Open the running storefront at `http://localhost:5180/assistant`. The live request is billed by the chosen provider. Use the `Fixture` provider for repeatable local development.

```powershell
npm ci
npx playwright install
node tests/agent/shop-agent-smoke.cjs
```

The smoke check opens Chrome, verifies the provider, checks the tool trace, and compares links, availability, and total against the live Catalog. A request with an invalid budget is rejected before the model runs.

## Copyable coding-agent prompt

Add the Shopping Assistant view and optional server-to-server client to eShopLab's Storefront. Show prices from verified product details and compute the total from Catalog values. Require the total to stay strictly below the shopper's budget. Display the real provider and executed Catalog tools without exposing a model credential. Record the running flow and compare the linked products with the live Catalog API.
