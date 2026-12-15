# Create the EF Core catalog schema

Model the catalog with a unique SKU, minor-unit prices, and a committed PostgreSQL migration.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/03-local-data-services) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/05-starter-catalog)

## Run this checkpoint

```powershell
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

Open the Catalog endpoint from Aspire and visit `/db-ready`. The service reports `catalogdb` after applying `InitialCatalog` in Development.

![Create the EF Core catalog schema running locally](docs/screenshots/welcome.png)
