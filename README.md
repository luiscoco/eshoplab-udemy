# Prioritize paid orders with the OpenAI Agents SDK

Udemy Section 36 · Lecture 188 · Checkpoint `44-02`

Run a live agent with a single read-only view of the fulfillment candidates.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/44-01-build-fulfillment-review) · [Lesson walkthrough](docs/lessons/44-02.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Follow the hosted worker setup in [Lecture 43-02](docs/lessons/43-02.md) so the worker starts with a local OpenAI credential. Begin with two simulated paid orders whose unit counts differ. Open **Fulfillment review** in the operator browser.

## Workshop prompt

Add a form that lets the operator choose **Oldest paid order** or **Fewest units, then oldest**. Pass the selected rule to a hosted agent. Give its one read-only tool access to queue positions and unit counts from the bounded review. Accept the returned position only when it matches the rule and the recorded tool run. Keep the ordinary queue usable if guidance is unavailable.

The session token and order IDs stay in the Storefront. Queue positions identify rows within one review. The Agents SDK receives the chosen rule and can read the projected rows by calling its tool. Review the rendered provider, model, number of turns, and one tool call. Both orders should still appear as **Paid** afterwards.

## Architecture

![Architecture diagram for Prioritize paid orders with the OpenAI Agents SDK](docs/screenshots/agentic/44-02-architecture.png)

## Verified output

![Verified workshop output for Prioritize paid orders with the OpenAI Agents SDK](docs/screenshots/agentic/44-02-verified-output.png)
