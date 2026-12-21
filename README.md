# Resolve the case in an operator inbox and show the outcome to the shopper

Udemy Section 40 · Lecture 200 · Checkpoint `48-03`

Resolve the submitted case through the operator role and verify the owner’s readback.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/48-02-submit-reviewed-support-case) · [Lesson walkthrough](docs/lessons/48-03.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Follow [Lesson 48-01](docs/lessons/48-01.md) to create a shipped demo order and [Lesson 48-02](docs/lessons/48-02.md) to submit the missing-shipment case.

Open **Account → Support inbox** in a separate operator session. Find the case, enter a short customer-facing resolution, and select **Resolve support case**. Refresh the shopper's case page and verify that the same case reference now shows **Resolved** and displays the operator's message.

## Workshop prompt

Expose the open-case queue behind the existing operator role in Storefront and Orders. Require an authenticated operator to submit the resolution. Update the case only while it is open so a second operator cannot overwrite a recorded outcome. Display the result only to the same order owner in the shopper view. Verify that resolving the case leaves the order timeline intact.

```powershell
node tests/agent/shipment-support-case.cjs
```

## Architecture

![Architecture diagram for Resolve the case in an operator inbox and show the outcome to the shopper](docs/screenshots/agentic/48-03-architecture.png)

## Verified output

![Verified workshop output for Resolve the case in an operator inbox and show the outcome to the shopper](docs/screenshots/agentic/48-03-verified-output.png)
