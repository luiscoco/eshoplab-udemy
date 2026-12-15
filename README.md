# Browse the Blazor catalog

Build the student storefront with original fixture photos, shareable filters, and product detail pages.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/11-stock-and-payment) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/13-account-and-bag)

## Run this checkpoint

```powershell
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Set a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

Open <http://localhost:5180/products>. The catalog has four products, and the Drinkware filter narrows the list to two.

![Browse the Blazor catalog running locally](docs/screenshots/catalog.png)
