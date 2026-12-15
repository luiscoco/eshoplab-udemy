# Sign in with Keycloak and OpenID Connect

Use authorization code with PKCE and a local storefront session.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/06-catalog-api) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/08-versioned-basket)

## Run this checkpoint

```powershell
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Set a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## What to look for

Open <http://localhost:5180/account>. Keycloak asks you to sign in as `student` using the local password you chose. The browser returns to your eShopLab account.

![Sign in with Keycloak and OpenID Connect running locally](docs/screenshots/keycloak-signin.png)

The screenshot shows the course lab’s development realm sign-in page.
