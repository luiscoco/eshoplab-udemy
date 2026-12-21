# Release the Shopping Assistant to a stable canary cohort

Udemy Section 42 · Lecture 204 · Checkpoint `50-01`

Control which shoppers can use recommendations and goal changes during rollout.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/49-03-show-support-analysis-in-inbox) · [Lesson walkthrough](docs/lessons/50-01.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Use the hosted setup in [Lesson 40-02](docs/lessons/40-02.md).

## Workshop prompt

Roll out shopper recommendations and goal changes together. Use the authenticated subject and assign it to one of 100 stable buckets. Apply the decision in the Storefront client before either shopper route calls the agent. The existing default is 100 percent. At 1 to 99 percent, anonymous sessions stay outside the canary. At zero percent every shopper is outside it.

Run the seeded shop with the hosted SDK enabled. Compare the same signed-in account after a reload and anonymously in a fresh browser context.

```powershell
$env:ShoppingRollout__Percent = '25'
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

A shopper keeps the same eligibility across sessions and enters the cohort when the percentage expands past their bucket. When the canary excludes a shopper, the storefront offers the catalog immediately. Orders, support analysis, webhook explanations, and manual product browsing use their existing paths.

## Architecture

![Architecture diagram for Release the Shopping Assistant to a stable canary cohort](docs/screenshots/agentic/50-01-architecture.png)

## Verified output

![Verified workshop output for Release the Shopping Assistant to a stable canary cohort](docs/screenshots/agentic/50-01-verified-output.png)
