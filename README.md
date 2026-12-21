# Explain a failed webhook with the OpenAI Agents SDK

Udemy Section 38 · Lecture 194 · Checkpoint `46-02`

Use a bounded hosted run to explain a recorded delivery after its retry limit.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/46-01-build-webhook-delivery-view) · [Lesson walkthrough](docs/lessons/46-02.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Apply the hosted worker settings from [Lesson 40-02](docs/lessons/40-02.md) and enable the local secondary receiver failure as shown in [Lesson 46-01](docs/lessons/46-01.md).

## Workshop prompt

Connect the delivery view to a bounded hosted run. After reading the record as its owner, project the state, attempt count, and response class. Use a request-bound `read_delivery_snapshot` tool and return a structured explanation code. Validate the code against the recorded state and reload the row before showing it. The model explanation should leave the delivery worker and the recorded attempt count unchanged.

Open the secondary receiver record for a simulated paid order. Wait for **Failed**, four attempts, and **HTTP 503**. Select **Explain this delivery**. The explanation should report that this receiver reached the retry limit. Compare the attempt count before and after the request and verify one snapshot tool call.

## Architecture

![Architecture diagram for Explain a failed webhook with the OpenAI Agents SDK](docs/screenshots/agentic/46-02-architecture.png)

## Verified output

![Verified workshop output for Explain a failed webhook with the OpenAI Agents SDK](docs/screenshots/agentic/46-02-verified-output.png)
