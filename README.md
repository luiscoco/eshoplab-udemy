# Expand the Catalog API

Expose brand and product-type facets, quote a whole basket in one Catalog request, and let an authorized operator maintain listings.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/25-webhook-subscriptions) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/27-order-operations)

## Run this checkpoint

Start Docker and install the course's pinned [.NET, Aspire and Node.js toolchain](docs/toolchain.md). For browser checks, run `npm ci` and `npx playwright install chromium` first. See the [walkthrough details](docs/lessons/26-01-details.md) for the manual exercise.

```powershell
dotnet test eShopLab.slnx
npm run test:recovery
npm run test:browser:local
```

## What to look for

Trail shows two starter products. A batch reports missing IDs explicitly. The operator can create, edit, and retire a listing.

![Verified checkpoint output](docs/screenshots/reference-26-01.png)

Open the [full coding-agent prompt and verification guide](docs/lessons/26-01.md) to reproduce this implementation from the previous branch.
