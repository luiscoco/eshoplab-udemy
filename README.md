# Take checkout to the mobile client

Sign a native client in through Keycloak, then browse, add to the basket, review checkout, and read the same orders as the web storefront.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/27-order-operations) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/29-webhook-destinations)

## Run this checkpoint

Start Docker and install the course's pinned [.NET, Aspire and Node.js toolchain](docs/toolchain.md). For browser checks, run `npm ci` and `npx playwright install chromium` first. See the [walkthrough details](docs/lessons/28-01-details.md) for the manual exercise.

```powershell
npm run test:browser:local
dotnet workload restore src/Shop.Mobile/Shop.Mobile.csproj
dotnet build src/Shop.Mobile/Shop.Mobile.csproj -f net11.0-windows10.0.19041.0
```

## What to look for

The public client signs in through Keycloak, saves a versioned basket, submits through the mobile gateway, and reads its order history.

![Verified checkpoint output](docs/screenshots/reference-28-01.png)

Open the [full coding-agent prompt and verification guide](docs/lessons/28-01.md) to reproduce this implementation from the previous branch.
