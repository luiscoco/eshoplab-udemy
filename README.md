# Publish committed order events to RabbitMQ

Relay each outbox row with broker confirmation and keep its order and event IDs stable.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/09-durable-orders) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/11-stock-and-payment)

## Run this checkpoint

```powershell
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Set a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

Aspire shows `event-broker` and `orders`. The orders process creates the durable `orders.fulfillment` queue and binds `orders.submitted.v1` to `shop.events`.

![Publish committed order events to RabbitMQ running locally](docs/screenshots/keycloak-signin.png)
