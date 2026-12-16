# Welcome and Overview

Start here to see the finished eShopLab before setting up the development tools. The overview shows all 14 catalog products and follows a real test order from the storefront through payment and shipment. Use the video chapters to revisit the shopper, operator, mobile, and service scenarios.

[Watch the lesson](index.html) · [MP4](../../videos/00-01-welcome-and-overview.mp4) · [SRT captions](../../videos/00-01-welcome-and-overview.srt)

## What you’ll build

| Area | What you’ll see and build |
|---|---|
| Storefront and catalog | A responsive Blazor shop with original photography, brand and category filters, product details and alternate photos, prices, and stock indicators. Catalog exposes a versioned API, OpenAPI documentation, facet counts, and batch product lookup. |
| Shopper identity and basket | Keycloak sign-in with OpenID Connect. Each shopper has a Redis basket served over gRPC. Version checks protect changes to quantities and removals. |
| Checkout and order history | A server-quoted review, shipping validation, idempotent submission, PostgreSQL order snapshots, and a timeline from submission to validation, payment, and shipment. The demo supports successful and declined simulated payments, plus shopper cancellation before validation. |
| Operator workflow | A separate operator account can create, edit, and retire product listings, and mark paid orders as shipped. |
| Events and signed webhooks | RabbitMQ carries order, stock, and payment events. An outbox records events alongside committed data. Webhook subscriptions deliver paid and shipped events to configured receivers with independent retries and delivery histories. |
| Optional mobile and search | A .NET MAUI catalog and native shopping exercise use an authenticated gateway for the basket, checkout, and order history. A deterministic fixture search exercise demonstrates how catalog matches are ranked. |
| Tooling, verification, and Azure | Aspire and Docker run the local services. Unit, recovery, and Playwright tests verify behavior, and Aspire displays distributed traces. The Azure exercises generate and inspect the Container Apps model locally. |

## Products in the overview

- **Drinkware** — Camp Tumbler, Canyon Mug, Espresso Cup, Glass Carafe, Summit Bottle, and Trail Flask.
- **Carry** — Canvas Pack, Field Pouch, Market Tote, and Ridge Sling.
- **Stationery** — Brass Bookmark, Grid Notebook, Paper Desk Kit, and Pencil Roll.

## Preview the finished application

Use the final checkpoint to browse the completed shop. Start the Docker-backed Aspire AppHost using the branch instructions, open the storefront at `http://localhost:5180`, and sign in with the local demo shopper you configured. Add Canyon Mug, review a fictional shipping address at checkout, and follow the result in Orders. Open Webhooks to see delivery history, and use the separate operator account to see paid orders waiting to ship. [Final checkpoint and run instructions](https://github.com/luiscoco/eshoplab-udemy/tree/step/33-checkout-ui)

## Optional guided-tour prompt

Copy this prompt into your coding agent after the final checkpoint is running.

```text
Walk me through the completed eShopLab application in this checkout.
Use read-only repository inspection and existing demo screens for this tour.
Show me the catalog, product gallery, shopper sign-in, basket, checkout,
order timeline, operator pages, webhook delivery history, and Aspire dashboard.
For each screen, point out one user action and the project that handles it.
Then explain how the optional mobile gateway, fixture search, and Azure publish
exercises build on the same shop. Use the README files to find the checkpoints.
```

Continue with the [application architecture lecture](../00-eshop-application-architecture/index.html), then prepare the development tools and start the application from an empty folder. [Course opening and toolchain](../../index.html#section-01)
