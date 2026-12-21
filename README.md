# Trace an agentic shopping request

Original workshop checkpoint `40-01`. [Open the current Agents SDK checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/40-01-agent-sdk-trace).

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/56c25d94c5e42243ac2f53abfa0811abbd549d13) · [Lesson walkthrough](docs/lessons/40-01.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Add the internal Shopping Agent project and trace its model, tool, and result boundaries. This checkpoint uses a deterministic teaching provider and a live Catalog. The next checkpoint enables the hosted model.

1. Follow `ShoppingAgent.Recommend` into `IShoppingSession.NextAsync`.
2. Observe the `search_products` calls and the actual Catalog prices they retrieve.
3. Check that the server always computes the total from the returned products.

From the eShopLab repository root, use the normal local shop startup with the user-secret parameters described in the storefront guide. Turn on the optional agent and enable the catalog seed.

```powershell
$env:Agent__Enabled="true"
$env:CatalogSeed__Enabled="true"
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

In a second terminal, call the loopback agent endpoint.

```powershell
$goal = @{question="Find a mug and a notebook under 30 euros";budgetMinor=3000} | ConvertTo-Json
Invoke-RestMethod http://localhost:5194/api/v1/recommendations -Method Post -ContentType application/json -Body $goal
```

The provider should report `Local fixture`. The trace should include separate catalog searches and the verified total should stay below 3000 euro cents. Product prices and stock will depend on the running Catalog.

## Copyable coding-agent prompt

Implement an optional eShopLab Shopping Agent service. Separate the model session, tool dispatch, and result validation. Use a deterministic local model session and a read-only Catalog tool. Reject unknown tool requests and compute the final total from actual returned product records. Run the existing Aspire shop with the service enabled, submit a synthetic shopping request, and report the provider, tool trace, and grounded result.
