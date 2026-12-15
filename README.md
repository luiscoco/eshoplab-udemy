# Test the checkout rules and browser journey

Run focused unit tests, then verify the signed-in happy path through the same browser routes students use.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/17-mobile-gateway) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/19-trace-checkout)

## Run this checkpoint

```powershell
dotnet test tests/Shop.Tests/Shop.Tests.csproj
npm ci
npx playwright install chromium
$env:ESHOP_SHOPPER_PASSWORD = Read-Host 'Enter the password of the student account on the running shop'
npm run test:browser
```

## What to look for

Keep the AppHost from [the previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/17-mobile-gateway) running with starter seeding enabled. The browser test checks the four-item catalog, signs in, and follows paid and declined demo orders.

![Test the checkout rules and browser journey running locally](docs/screenshots/order-paid.png)
