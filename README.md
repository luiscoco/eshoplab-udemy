# Recommend products within a budget

Udemy Section 32 · Lecture 177 · Checkpoint `40-04`

Run the Shopping Assistant in Blazor and verify a hosted recommendation for a mug and notebook under 30 euros.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/40-03-sdk-catalog-tools) · [Lesson walkthrough](docs/lessons/40-04.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Follow the form in `src/Shop.Storefront/Components/Pages/Assistant.razor`, the worker's `build_reply` function, and the browser test in `tests/agent/shop-agent-smoke.cjs`.

1. Submit the mug-and-notebook example with a budget of €30. Inspect the provider, configured model, and model turn count.
2. Open each recommended product and compare its amount and availability against Catalog. Recalculate the total in cents. The addition must be strictly below 3000.
3. Submit the same example with a budget of €1. On the seeded shop, expect **No verified match** and zero recommended product cards.
4. Send a request with `budgetMinor` set to zero. Expect HTTP 400 before the request reaches the SDK worker.
5. In the local test, compare a €14.90 item with limits of €14.90 and €14.91. Only the latter satisfies a strict under-budget request.

Run the app with the official SDK provider enabled as described in the hosted-model lesson. With the course's Playwright dependency installed from the repository root, run the browser check in another terminal.

```powershell
node tests/agent/shop-agent-smoke.cjs
```

The test verifies the actual model/tool trace, the live Catalog links and prices, the low budget result, and the invalid budget response.

## Copyable coding-agent prompt

Verify the Blazor Shopping Assistant from the browser through the OpenAI Agents SDK worker and Catalog. Check the real tool calls and recompute the displayed total from the live Catalog prices. Exercise an affordable request, a valid request with no affordable match, and malformed budget input. Add a deterministic assertion that equality fails the strict budget rule.

## Architecture

![Architecture diagram for Recommend products within a budget](docs/screenshots/agentic/40-04-architecture.png)

## Verified output

![Verified workshop output for Recommend products within a budget](docs/screenshots/agentic/40-04-verified-output.png)
