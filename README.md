# Finish the order operations

Review an order before submitting it, persist its validation deadline, and restrict shipment to a signed-in operator.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/26-catalog-contracts) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/28-mobile-shopping)

## Run this checkpoint

Start Docker and install the course's pinned [.NET, Aspire and Node.js toolchain](docs/toolchain.md). For browser checks, run `npm ci` and `npx playwright install chromium` first. See the [walkthrough details](docs/lessons/27-01-details.md) for the manual exercise.

```powershell
dotnet test eShopLab.slnx
npm run test:recovery
npm run test:browser:local
```

## What to look for

Students review a draft before checkout. Due orders can resume after a pause. Operators ship paid orders and the shopper sees the transition.

![Verified checkpoint output](docs/screenshots/reference-27-01.png)

Open the [full coding-agent prompt and verification guide](docs/lessons/27-01.md) to reproduce this implementation from the previous branch.
