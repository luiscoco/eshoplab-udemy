# Keep order support useful when the agent is unavailable

Udemy Section 35 · Lecture 186 · Checkpoint `43-03`

Verify account isolation, refreshed facts, and a useful response during an SDK outage.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/43-02-ground-order-support-agent) · [Lesson walkthrough](docs/lessons/43-03.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Work with a simulated order in the isolated local shop.

1. As the shopper who placed the order, request hosted help and confirm the guidance uses the verified order status.
2. Reload the same support URL in a different signed-in shopper session. Orders returns 404 for that account.
3. Stop only the local SDK worker. Request guidance as the owner. The Storefront displays the verified status and order timeline with a clear fallback message.
4. Read the post-run refresh. If the order has changed, display the new facts and discard guidance for the earlier status.

The browser check uses a fresh development basket and places a simulated order through the normal checkout. The recording also checks the other account and the worker outage against that same order.

## Copyable coding-agent prompt

Keep the Orders API authoritative when the hosted help worker is slow or unavailable. Refresh the owned order before displaying guidance and discard guidance for an outdated status. Verify an owner, a different signed-in shopper, and an unavailable SDK worker through the running shop.

## Architecture

![Architecture diagram for Keep order support useful when the agent is unavailable](docs/screenshots/agentic/43-03-architecture.png)

## Verified output

![Verified workshop output for Keep order support useful when the agent is unavailable](docs/screenshots/agentic/43-03-verified-output.png)
