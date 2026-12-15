# Run the Catalog checkpoint

Start Docker Desktop and install the pinned toolchain from the [course setup guide](../toolchain.md). Run these commands in the repository root.

```powershell
$env:Parameters__storefrontSecret = [Guid]::NewGuid().ToString()
$env:Parameters__shopperPassword = Read-Host "Set the local student password"
$env:Parameters__operatorPassword = Read-Host "Set the local operator password"
$env:Parameters__callbackKey = [Guid]::NewGuid().ToString()
$env:CatalogSeed__Enabled = "true"
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

Open the [catalog](http://localhost:5180/products?brand=Trail). Trail has two products, and the product-type list shows their counts. Open the [Catalog OpenAPI JSON](http://localhost:5181/openapi/v1.json) to inspect the facet and batch contracts.

Open the [catalog management page](http://localhost:5180/operator/catalog) and sign in as `operator` with the password you entered. Create a listing, edit its name, then retire it. The public listing disappears and its historical order data remains available.
