# Build an owner-scoped webhook delivery view

Udemy Section 38 · Lecture 193 · Checkpoint `46-01`

Open one recorded delivery from the signed-in shopper’s webhook history.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/45-03-refresh-comparison-evidence) · [Lesson walkthrough](docs/lessons/46-01.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Use the usual development AppHost settings and sample credentials. Enable the existing temporary secondary receiver's failure simulation for this workshop.

```powershell
$env:ReferenceDemo__FailSecondary = 'true'
try { aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj }
finally { Remove-Item Env:ReferenceDemo__FailSecondary -ErrorAction SilentlyContinue }
```

In the Storefront, sign in as the sample shopper, register both configured receivers for **Order paid**, and place a simulated order. Open **Webhooks** and follow **View delivery details** on the secondary receiver row. Compare its state, attempts, and receiver response to the history page.

## Workshop prompt

Add a delivery details route addressed by the subscription and event identifiers. Scope the Webhooks API query to the signed-in owner and an enabled subscription. Keep the receiver's address out of the detail view. Confirm another signed-in account receives HTTP 404 when opening the same detail URL.

## Architecture

![Architecture diagram for Build an owner-scoped webhook delivery view](docs/screenshots/agentic/46-01-architecture.png)

## Verified output

![Verified workshop output for Build an owner-scoped webhook delivery view](docs/screenshots/agentic/46-01-verified-output.png)
