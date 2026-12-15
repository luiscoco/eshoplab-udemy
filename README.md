# Read catalog data from a Windows MAUI app

Expose just the catalog GET routes through YARP and run the optional native client separately.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/16-responsive-shop) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/18-test-the-shop)

## Run this checkpoint

```powershell
$env:Parameters__callbackKey = [guid]::NewGuid().ToString('N')
$env:Parameters__storefrontSecret = [guid]::NewGuid().ToString('N')
$env:Parameters__shopperPassword = Read-Host 'Set a password for the local student account'
$env:CatalogSeed__Enabled = 'true'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj

# In a second PowerShell window on Windows
dotnet workload restore src/Shop.Mobile/Shop.Mobile.csproj
dotnet publish src/Shop.Mobile/Shop.Mobile.csproj -c Release -f net11.0-windows10.0.19041.0 -p:RuntimeIdentifierOverride=win-x64 -p:WindowsPackageType=None -o artifacts/mobile-windows
& .\artifacts\mobile-windows\Shop.Mobile.exe
```

## What to look for

The native catalog shows four products. Select Canyon Mug to open its image and description. The screenshot is from the course Windows MAUI lab.

![Read catalog data from a Windows MAUI app running locally](docs/screenshots/maui-catalog.png)
