# Explore deterministic product search

Use a local feature vocabulary to rank seed products while preserving normal catalog browsing.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/19-trace-checkout) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/21-azure-publish)

## Run this checkpoint

```powershell
$env:Search__Enabled = 'true'
$env:Parameters__callbackKey = [guid]::NewGuid().ToString('N')
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Set a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

Open `/api/v1/products/search?q=coffee%20mug` on the Catalog endpoint. Canyon Mug should rank first. The regular `/api/v1/products` route still lists four products.

![Explore deterministic product search running locally](docs/screenshots/catalog.png)

This checkpoint provides the deterministic fixture stage of the search lesson.
