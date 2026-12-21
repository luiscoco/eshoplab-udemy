# Decide whether to expand or roll back the agent rollout

Udemy Section 42 · Lecture 206 · Checkpoint `50-03`

Measure forwards, blocks, completed calls, and latency during a rollout exercise.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/50-02-pause-shopping-assistant) · [Lesson walkthrough](docs/lessons/50-03.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Set up the real provider using [Lesson 40-02](docs/lessons/40-02.md) and the control file using [Lesson 50-02](docs/lessons/50-02.md).

## Workshop prompt

Count every Storefront recommendation or goal-change decision with a fixed operation and decision label. Count the outcome and latency only for requests the Storefront actually forwards. A completed transport response may contain no match, so assess verified answers with the evaluation suite separately.

Use the `Shop.Storefront.ShoppingRollout` meter in Aspire. The Storefront also logs the decision and result fields. Keep prompts, shopper identifiers, prices, and run IDs out of metric labels. Compare the number of forwarded requests with the number of results that return after those calls finish.

Repeat the pause and resume drill and watch the logs. Expect an anonymous canary rejection, a hosted result, a pause with the catalog still available, and a hosted result after restoring service. The browser test requires a 25 percent canary with the seeded shopper inside the cohort. The media runner uses a disposable seeded realm to pin that shopper's bucket.

```powershell
$env:ESHOP_ROLLOUT_CONTROL = $env:ShoppingRollout__ControlFile
node tests/agent/shopping-rollout.cjs
```

In a real rollout, choose the minimum evaluation sample, the allowed failure rate, and the p95 latency limit before opening the canary. Expand only after the agreed observation window meets all three checks and the manual shopping flow works. Pause if the limits are breached, confirm new calls stopped, and keep the catalog available. The small recording run verifies the controls and provides no production baseline.

## Architecture

![Architecture diagram for Decide whether to expand or roll back the agent rollout](docs/screenshots/agentic/50-03-architecture.png)

## Verified output

![Verified workshop output for Decide whether to expand or roll back the agent rollout](docs/screenshots/agentic/50-03-verified-output.png)
