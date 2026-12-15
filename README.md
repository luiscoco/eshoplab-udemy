# Persist checkout and the outbox in one transaction

Quote authoritative catalog prices and replay a checkout by the signed-in shopper and request key.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/08-versioned-basket) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/10-rabbitmq-outbox)

## Run this checkpoint

```powershell
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Set a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

Open the `orders` endpoint from Aspire and visit `/health`. The Orders API accepts authenticated checkout requests and saves their event in PostgreSQL.

![Persist checkout and the outbox in one transaction running locally](docs/screenshots/keycloak-signin.png)

The browser checkout form arrives at checkpoint 14.
