# Pause new agent requests and keep the catalog available

Udemy Section 42 · Lecture 205 · Checkpoint `50-02`

Stop new model calls for this feature without restarting the storefront.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/50-01-canary-shopping-recommendations) · [Lesson walkthrough](docs/lessons/50-02.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Use the hosted setup in [Lesson 40-02](docs/lessons/40-02.md).

## Workshop prompt

Configure an operator-owned file using a full path. The Storefront reads the setting again before each shopper agent request, including requests from open tabs. Use `running` to allow the configured canary to run. Use `paused` to prevent new runs. An unreadable, missing, or invalid configured file also pauses new requests.

Before starting Aspire, set a disposable file and initialize it:

```powershell
$env:ShoppingRollout__Percent = '100'
$env:ShoppingRollout__ControlFile = Join-Path $env:TEMP 'eshop-shopping-rollout.txt'
Set-Content -LiteralPath $env:ShoppingRollout__ControlFile -Value 'running'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

Get one recommendation. In a separate PowerShell terminal set the same file to `paused`. Submit again from the open tab, follow **Browse the catalog**, and open a product. Change the file back to `running` and submit once more. Keep the Azure or container configuration outside the feature itself and give the operator a way to confirm that every Storefront replica received the same control state. A pause applies to new calls; calls already forwarded may finish.

## Architecture

![Architecture diagram for Pause new agent requests and keep the catalog available](docs/screenshots/agentic/50-02-architecture.png)

## Verified output

![Verified workshop output for Pause new agent requests and keep the catalog available](docs/screenshots/agentic/50-02-verified-output.png)
