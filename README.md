# Improve product browsing and imagery

Make products easier to compare with consistent card photography, visible filters, and a detail gallery.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/31-storefront-home) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/33-checkout-ui)

## Run this checkpoint

Start Docker and install the course's pinned [.NET, Aspire and Node.js toolchain](docs/toolchain.md). For browser checks, run `npm ci` and `npx playwright install chromium` first. See the [walkthrough details](docs/lessons/32-01-details.md) for the manual exercise.

```powershell
npm ci
npx playwright install chromium
npm run test:browser:local
```

## What to look for

Brand and category filters still compose. The Canyon Mug offers a studio view and a lifestyle view.

![Canyon Mug lifestyle view](docs/screenshots/visual-32-01.png)

![Catalog filters and product cards](docs/screenshots/visual-32-01-detail.png)

Open the [full coding-agent prompt and verification guide](docs/lessons/32-01.md) to reproduce this implementation from the previous branch.
