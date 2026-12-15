# Add PostgreSQL, Redis, and RabbitMQ

Add the backing services and name four databases in the Aspire resource graph.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/02-04-run-with-aspire) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/04-catalog-schema)

## Run this checkpoint

```powershell
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

The dashboard lists `postgres`, `basket-cache`, and `event-broker`. Open `storefront` to see the welcome page.

![Add PostgreSQL, Redis, and RabbitMQ running locally](docs/screenshots/welcome.png)
