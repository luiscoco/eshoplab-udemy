# Seed and validate the starter catalog

Validate the four original product photos and insert missing items in a development transaction.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/04-catalog-schema) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/06-catalog-api)

## Run this checkpoint

```powershell
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

The Catalog log reports four inserts on a clean database. A second run reports four skipped rows. The storefront welcome page is available while you work on the API.

![Seed and validate the starter catalog running locally](docs/screenshots/welcome.png)
