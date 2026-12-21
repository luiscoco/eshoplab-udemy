# Build a support case from verified order facts

Udemy Section 40 · Lecture 198 · Checkpoint `48-01`

Prepare a missing-shipment report from an order the shopper owns.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/47-03-verifiable-follow-up-results) · [Lesson walkthrough](docs/lessons/48-01.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Start with `step/48-01-draft-order-support-case` and enable the hosted worker using [Lesson 40-02](docs/lessons/40-02.md).

Place a simulated order as the sample shopper. In a separate operator session, mark the paid order as shipped. Return to the shopper timeline and open **Get order help**, then **Report a missing shipment** and **Draft support case**.

## Workshop prompt

Reuse the existing owner-scoped Orders lookup. Offer the missing-shipment workflow only for a shipped order. Ask the SDK order support tool to review the recorded status and accept its expected structured code. Render a case draft from the verified order and the shopper's chosen issue. Check that the draft does not contain a generated delivery date or any claim that a carrier was contacted.

## Architecture

![Architecture diagram for Build a support case from verified order facts](docs/screenshots/agentic/48-01-architecture.png)

## Verified output

![Verified workshop output for Build a support case from verified order facts](docs/screenshots/agentic/48-01-verified-output.png)
