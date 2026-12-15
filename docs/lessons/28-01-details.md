# Run the native shopping checkpoint

Start the application by following the [Catalog checkpoint setup](26-01-details.md). Keep Aspire running and use a separate PowerShell terminal for the client.

```powershell
dotnet workload install maui-windows
dotnet build src/Shop.Mobile/Shop.Mobile.csproj -t:Run
```

Select **Sign in**, enter the shown device code in the browser, and approve access for the `student` demo account. Back in the client, open a product, add it to the basket, and adjust its quantity. Select **Review checkout**, enter a demo address, and place the order. The status view has a refresh button and links to your order history.

The app's Windows defaults target the local gateway and the local Keycloak realm. To run against a different environment, supply its URLs before starting the process.

```powershell
$env:EshopMobileGateway = "https://gateway.example.test"
$env:EshopMobileIdentity = "https://identity.example.test/realms/shop/"
```

Android builds are opt-in. With Android Studio and an emulator available, forward the Aspire ports and run the project.

```powershell
dotnet workload install maui-android
adb reverse tcp:5184 tcp:5184
adb reverse tcp:5186 tcp:5186
dotnet build src/Shop.Mobile/Shop.Mobile.csproj -p:ShopMobilePlatform=android -t:Run
```

The iOS build uses `-p:ShopMobilePlatform=ios` with the MAUI iOS workload and a supported Mac/Xcode toolchain. Configure reachable HTTPS origins for real devices. The browser test exercises the gateway's actual device login, basket write conflict, checkout replay, and order history.
