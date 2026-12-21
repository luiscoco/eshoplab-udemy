# Trace a shopping-agent run from storefront to logs

Udemy Section 33 · Lecture 180 · Checkpoint `41-03`

Correlate a live result with the Shopping Agent completion event.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/41-02-agent-execution-budgets) · [Lesson walkthrough](docs/lessons/41-03.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Follow one real recommendation through the storefront, the .NET endpoint, and the Agents SDK worker. Find the server-generated run ID in the response and use it to identify the matching structured completion event.

1. Read `ShoppingEndpoint.Recommend`. The ID is generated after input validation and the service measures elapsed wall-clock time.
2. Expand **Run details** in the storefront. Copy the run ID and match it in the Shopping Agent console in Aspire.
3. Compare the outcome, elapsed milliseconds, model turns and Catalog tool calls. Failed runs carry the same ID in the Problem Details response.
4. Inspect the event template to see which operational fields are emitted. Shopper questions, tool arguments, model payloads, and credentials stay outside the completion event.

```powershell
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

Use the evaluation cases from lecture 178 and the constrained run from lecture 179 to compare `matched`, `no_match`, and `tool_limit`. A global rate limiter can reject traffic before a recommendation starts.

## Copyable coding-agent prompt

Correlate the storefront response and the Shopping Agent completion event with a server-generated run ID. Return it alongside duration on successful responses and in Problem Details when an accepted run fails. Emit outcome and execution counts while keeping request and model content out of the completion event.

## Architecture

![Architecture diagram for Trace a shopping-agent run from storefront to logs](docs/screenshots/agentic/41-03-architecture.png)

## Verified output

![Verified workshop output for Trace a shopping-agent run from storefront to logs](docs/screenshots/agentic/41-03-verified-output.png)
