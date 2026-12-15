# Publish the full shop deployment model

Describe the complete shop for Azure Container Apps and verify the generated deployment artifacts.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/29-webhook-destinations)

## Run this checkpoint

Start Docker and install the course's pinned [.NET, Aspire and Node.js toolchain](docs/toolchain.md). For browser checks, run `npm ci` and `npx playwright install chromium` first. See the [walkthrough details](docs/lessons/30-01-details.md) for the manual exercise.

```powershell
dotnet build infra/Shop.AzureFull/Shop.AzureFull.csproj
aspire publish --apphost infra/Shop.AzureFull/Shop.AzureFull.csproj
  --output-path artifacts/azure-full
```

## What to look for

The local publish output describes the storefront, identity, catalog, orders, payment, basket, gateway, and webhook processes with explicit public and internal endpoints.

![Verified checkpoint output](docs/screenshots/reference-30-01.png)

Open the [full coding-agent prompt and verification guide](docs/lessons/30-01.md) to reproduce this implementation from the previous branch.
