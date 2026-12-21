# Review an agent-generated basket draft

Udemy Section 34 · Lecture 181 · Checkpoint `42-01`

Turn a verified recommendation into a read-only review for the signed-in shopper.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/41-03-trace-shopping-agent-runs) · [Lesson walkthrough](docs/lessons/42-01.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Sign in as the sample shopper, ask for a mug and a notebook under €30, then select **Review basket draft**.

1. Follow the verified recommendation into the Storefront's shopper-bound draft.
2. Read the review route. It validates the antiforgery token and opens the short-lived draft for the current shopper.
3. Check current Catalog price and stock against the proposed addition and the current basket.
4. Open **View current basket**. The review performed reads and left the basket in its original state.

The review is part of the Storefront. The Agents SDK worker still has read-only Catalog tools. The signed-in basket uses the shopper's existing Keycloak session and Basket API.

## Copyable coding-agent prompt

Build a shopper-owned basket review from the verified recommendation. Use ASP.NET Core's time-limited data protection for the draft, validate the form, refresh Catalog prices and stock, and render the proposed addition. Verify the review leaves the basket intact.

## Architecture

![Architecture diagram for Review an agent-generated basket draft](docs/screenshots/agentic/42-01-architecture.png)

## Verified output

![Verified workshop output for Review an agent-generated basket draft](docs/screenshots/agentic/42-01-verified-output.png)
