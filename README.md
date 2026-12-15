# Run the storefront through Aspire

Register the Blazor project in AppHost and expose its health endpoint.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/02-03-scaffold-storefront) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/03-local-data-services)

## Run this checkpoint

```powershell
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

Open the dashboard URL printed by Aspire and select the `storefront` endpoint. Open `/health` on that endpoint to check for HTTP 200.

![Run the storefront through Aspire running locally](docs/screenshots/welcome.png)
