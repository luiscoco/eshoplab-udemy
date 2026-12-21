# Trace an agentic shopping request

Udemy Section 32 · Lecture 174 · Checkpoint `40-01`

Follow a shopping question through model choice, tool dispatch, live Catalog reads and a grounded result.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/56c25d94c5e42243ac2f53abfa0811abbd549d13) · [Lesson walkthrough](docs/lessons/40-01.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Trace the existing .NET fixture before installing the hosted runtime. The fixture makes a predictable sequence of calls to the running Catalog and produces the same storefront response shape as the hosted checkpoint.

1. Follow `ShoppingAgent.Recommend` into `IShoppingSession.NextAsync`.
2. Compare the candidate IDs from `search_products` with the records verified by `get_product_details`.
3. Follow `ShoppingReply` to the Blazor component. The product list and total come from the verified records.

Use the normal local shop startup with the user-secret parameters described in the storefront guide. Turn on the optional agent and enable the Catalog seed.

```powershell
$env:Agent__Enabled = 'true'
$env:Agent__Provider = 'Fixture'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

Open `http://localhost:5180/assistant`, load the mug and notebook example, and submit it. The provider should read `Local fixture`. Expand the tool trace to see searches and detail calls. To inspect the service contract directly, make the same request in a second terminal.

```powershell
$body = @{question='Find a mug and a notebook under 30 euros';budgetMinor=3000} | ConvertTo-Json
Invoke-RestMethod http://localhost:5194/api/v1/recommendations -Method Post -ContentType application/json -Body $body
```

Inspect `provider`, `modelTurns`, `trace`, `products`, and `totalMinor`. Verify each product at `GET /api/v1/products/{id}` on the running Catalog and check the sum in cents. Try a zero budget to see HTTP 400 before the model session starts.

## Copyable coding-agent prompt

Trace the eShopLab fixture from the storefront through the recommendation API to the live Catalog. Locate the HTTP contract, model session, tool dispatch, and result validation. Verify the trace and product prices and identify which interface a hosted implementation needs to preserve.

## Architecture

![Architecture diagram for Trace an agentic shopping request](docs/screenshots/agentic/40-01-architecture.png)

## Verified output

![Verified workshop output for Trace an agentic shopping request](docs/screenshots/agentic/40-01-verified-output.png)
