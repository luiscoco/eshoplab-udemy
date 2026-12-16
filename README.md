# Build the storefront landing page

Give shoppers a clear entry point with original photography and responsive navigation.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/30-full-azure-model) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/32-catalog-visuals)

## Run this checkpoint

Start Docker and install the course's pinned [.NET, Aspire and Node.js toolchain](docs/toolchain.md). For browser checks, run `npm ci` and `npx playwright install chromium` first. See the [walkthrough details](docs/lessons/31-01-details.md) for the manual exercise.

```powershell
npm ci
npx playwright install chromium
npm run test:browser:local
```

## What to look for

The landing page loads the hero and sends each category link to matching products.

![Desktop storefront](docs/screenshots/visual-31-01.png)

![Storefront at 390 pixels](docs/screenshots/visual-31-01-detail.png)

Open the [full coding-agent prompt and verification guide](docs/lessons/31-01.md) to reproduce this implementation from the previous branch.
