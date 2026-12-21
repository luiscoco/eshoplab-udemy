# Verify webhook retries stay isolated by destination

Udemy Section 38 · Lecture 195 · Checkpoint `46-03`

Compare two receiver outcomes for one paid-order event and verify the recorded receipts.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/46-02-explain-webhook-delivery) · [Lesson walkthrough](docs/lessons/46-03.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Use the development failure simulation in [Lesson 46-01](docs/lessons/46-01.md) and hosted settings from [Lesson 40-02](docs/lessons/40-02.md).

## Workshop prompt

Show related outcomes for the selected event from the same authorized shopper and event type. Read the selected delivery and sibling outcomes in one query. Compare the receiver that accepted the callback with the receiver that returned HTTP 503. Explain why the successful destination stays at one attempt when the delivery worker reprocesses the original message.

Register both configured receivers for **Order paid** and place a simulated order. The primary should record **Delivered**, one attempt, and **HTTP 201**. The secondary should record **Failed**, four attempts, and **HTTP 503**. Follow the links between the two delivery views. Use **Explain this delivery** on each detail page and compare their guidance with the recorded states.

```powershell
node tests/agent/webhook-delivery.cjs
```

For the browser check, provide the sample shopper and operator credentials in the local environment and start with fresh receiver databases. Set `ESHOP_PRIMARY_RECEIVER_URL` and `ESHOP_SECONDARY_RECEIVER_URL` to the two local demo addresses to verify the receipt counts.

## Architecture

![Architecture diagram for Verify webhook retries stay isolated by destination](docs/screenshots/agentic/46-03-architecture.png)

## Verified output

![Verified workshop output for Verify webhook retries stay isolated by destination](docs/screenshots/agentic/46-03-verified-output.png)
