# Review a local Azure Container Apps publish model

Generate a read-only catalog demo model with an internal Catalog service and a public gateway.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/20-fixture-search)

## Run this checkpoint

```powershell
aspire publish --apphost infra/Shop.AzurePreview/Shop.AzurePreview.csproj --output-path artifacts/azure-demo
Get-ChildItem artifacts/azure-demo -Recurse -File
```

## What to look for

The local artifacts describe the Container Apps environment, an external gateway, an internal Catalog service, and a secret parameter for the catalog connection. The reference below shows the local catalog that the gateway serves.

![Review a local Azure Container Apps publish model running locally](docs/screenshots/catalog.png)
