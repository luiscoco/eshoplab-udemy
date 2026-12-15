# Make the shop work on a phone

Reflow product cards and checkout controls, and keep keyboard focus visible.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/15-signed-webhooks) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/17-mobile-gateway)

## Run this checkpoint

```powershell
$env:Parameters__callbackKey = [guid]::NewGuid().ToString('N')
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Set a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

Open <http://localhost:5180/products> at 390 CSS pixels in DevTools. The cards use one column. Tab through navigation and filters, then open a product to see the stacked detail layout.

![Make the shop work on a phone running locally](docs/screenshots/catalog-mobile.png)
