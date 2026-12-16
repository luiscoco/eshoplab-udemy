# 00.02 · eShop application architecture

Follow a purchase from the browser to the final order state. The narrator first walks through every component on the full architecture map. A timed red rectangle marks the card being explained. Use the overview card links to revisit a component, then follow the colour-coded detail slides through the checkout workflow.

[Watch the lesson](index.html) · [Architecture infographic](eshop-architecture.png) · [Slide PNGs](eshop-architecture-slides.zip) · [English captions](../../videos/00-02-eshop-application-architecture.srt)

## What you’ll learn

- Run a Blazor storefront inside an Aspire composition and use the dashboard to find its resources and traces.
- Explain how Keycloak, HTTP APIs, and gRPC separate the storefront and optional native app from the services that own shopping data.
- Follow a versioned Redis basket through authoritative pricing, idempotent checkout, and the PostgreSQL outbox.
- Trace a RabbitMQ order workflow through stock reservation, simulated payment, cancellation or fulfillment, and signed webhook delivery.
- Locate the safeguards for retries, broker downtime, duplicate events, and failures at a webhook receiver.

## Read the architecture map

| Boundary | Responsibility |
|---|---|
| AppHost and ServiceDefaults | Compose local projects and dependencies, share health checks and telemetry, and expose the Aspire dashboard. |
| Blazor Storefront and YARP Mobile Gateway | Serve the browser and optional .NET MAUI client, and call the core services over HTTP and gRPC. |
| Keycloak | Own the `shop` realm, browser and device sign-in, and issued tokens. Backends enforce shopper and operator authorization. |
| Catalog and `catalogdb` | Own products, prices, stock, and optional fixture search. Keep an order’s snapshot independent of later catalog edits. |
| Basket and Redis | Store shopper-keyed carts. Compare versions atomically on writes and clear only the purchased version after payment. |
| Ordering and `ordersdb` | Validate checkout against Basket and Catalog, persist order state, and save events in a transactional outbox. |
| RabbitMQ and Payment | Route versioned messages to durable quorum queues. The Payment worker simulates a provider and returns a result. |
| Webhooks and `webhooksdb` | Store subscriptions and delivery attempts, sign paid and shipped notifications, and retry temporary failures. Demo receivers verify signatures and track duplicates. |

Solid cyan lines represent synchronous calls. Dashed violet lines represent messages. For local development, one PostgreSQL server hosts the three service databases. The optional Azure Container Apps lesson generates a model with public HTTPS entry points and internal service ingress.

## Practice as you watch

1. Trace checkout with your finger from the storefront to Ordering, then back to Basket and Catalog for the version and authoritative prices.
2. Pause at the outbox slide. Predict which rows can commit when RabbitMQ goes offline just before the publish.
3. Follow a successful order to the paid event. Name the two services that react to payment independently.
4. Predict what happens to a newer cart if the checkout used an older basket version. Explain the difference between checkout-time validation and cleanup after payment.

## Read-only prompt for your coding agent

> Inspect the final eShopLab checkpoint `step/33-checkout-ui` without modifying files. Start with `src/Shop.AppHost/Program.cs` and identify each project, data store, and ingress point. Use `src/Shop.Messaging/ShopEvent.cs` and the Ordering handlers to trace a purchase from storefront checkout through stock reservation, simulated payment, and shipment. For each hop, identify HTTP, gRPC, or RabbitMQ; the owning service; and the state change, if any. Cite file paths and method names. Explain what happens when checkout is retried and when a paid message is delivered again.

Continue with the [Windows toolchain](../../index.html#section-01) to prepare the environment for the first runnable Aspire checkpoint.

## Video chapters

- 0:00  eShop application architecture
- 0:14  eShopLab application architecture
- 4:41  Start with three projects
- 5:23  Follow a request through the storefront
- 6:04  Put identity at the service boundary
- 6:40  Give Catalog ownership of products and stock
- 7:21  Keep each basket versioned
- 7:58  Submit one authoritative order
- 8:38  Write the order and event together
- 9:19  Follow inventory and payment events
- 9:58  Read the order as a state machine
- 10:33  Design for retries and restarts
- 11:12  Deliver signed lifecycle webhooks
- 11:51  Add the native client through a gateway
- 12:31  Extend Catalog with optional search
- 13:07  Observe, test and package the system
- 13:50  Build the architecture in checkpoints

## Overview cards

- 0:14  .NET Aspire AppHost
- 0:35  Browser
- 0:51  Blazor Storefront
- 1:09  .NET MAUI
- 1:24  YARP Mobile Gateway
- 1:42  Keycloak
- 2:00  Catalog API
- 2:20  Basket service
- 2:37  Ordering service
- 2:55  RabbitMQ
- 3:16  Payment worker
- 3:31  Webhooks service
- 3:49  Demo webhook receivers
- 4:04  ServiceDefaults and Aspire dashboard
- 4:22  Read the arrows
