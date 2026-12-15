# Expose product listing, details, and photos

Return stable pages from PostgreSQL, and keep image responses tied to the catalog record.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/05-starter-catalog) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/07-shopper-identity)

## Run this checkpoint

```powershell
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

Open `/api/v1/products?category=Drinkware&page=1` on the Catalog endpoint from Aspire. Compare the total of two items and open one of the returned image paths.

![Expose product listing, details, and photos running locally](docs/screenshots/welcome.png)
