# Unify basket checkout and order screens

Carry the storefront style through the purchase and show shoppers what happened to their order.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/32-catalog-visuals)

[Opening lectures, videos, and slides](docs/course-opening/README.md)

## Run this checkpoint

Start Docker and install the course's pinned [.NET, Aspire and Node.js toolchain](docs/toolchain.md). For browser checks, run `npm ci` and `npx playwright install chromium` first. See the [walkthrough details](docs/lessons/33-01-details.md) for the manual exercise.

```powershell
npm ci
npx playwright install chromium
npm run test:browser:local
```

## What to look for

Basket, checkout, and order history use the same navigation and typography. The order total and timeline remain visible.

![Shipping and order review](docs/screenshots/visual-33-01.png)

![Order details and shipment timeline](docs/screenshots/visual-33-01-detail.png)

Open the [full coding-agent prompt and verification guide](docs/lessons/33-01.md) to reproduce this implementation from the previous branch.
