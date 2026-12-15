# Deliver webhooks to multiple destinations

Let a shopper subscribe to more than one verified receiver and follow paid or shipped events independently.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/28-mobile-shopping) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/30-full-azure-model)

## Run this checkpoint

Start Docker and install the course's pinned [.NET, Aspire and Node.js toolchain](docs/toolchain.md). For browser checks, run `npm ci` and `npx playwright install chromium` first. See the [walkthrough details](docs/lessons/29-01-details.md) for the manual exercise.

```powershell
dotnet test eShopLab.slnx
npm run test:recovery
npm run test:browser:local
```

## What to look for

The same event reaches two configured destinations independently. Delivery history shows success, retry, or failure per subscription.

![Verified checkpoint output](docs/screenshots/reference-29-01.png)

Open the [full coding-agent prompt and verification guide](docs/lessons/29-01.md) to reproduce this implementation from the previous branch.
