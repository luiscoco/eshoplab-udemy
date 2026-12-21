# Verify the recommendation before shipping

Udemy Section 36 · Lecture 189 · Checkpoint `44-03`

Refresh the paid queue and ship the verified order through the existing operator workflow.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/44-02-prioritize-paid-orders) · [Lesson walkthrough](docs/lessons/44-03.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Follow [Lecture 40-02](docs/lessons/40-02.md) for the hosted worker configuration. Use the normal development shop, the sample shopper and operator accounts, and simulated checkout data.

## Workshop prompt

After the hosted run, reload the paid queue before resolving a model position to an order. Compare the candidate IDs, positions, and unit counts. Discard guidance if the snapshot changed. Resolve accepted guidance to a link back to the existing shipping queue. Use the operator's ordinary ship form, which requires the role and an antiforgery token and depends on the order's current state.

Create a three-unit order followed by a one-unit order. Choose **Fewest units, then oldest**. Check both shopper timelines remain **Paid** after the recommendation. In the operator browser, open the selected order in the shipping queue and press **Ship order**. The second timeline should say **Shipped**, and the first should still say **Paid**. Run the same assertions with the browser check after setting the local sample passwords and Storefront URL for your development shop.

```powershell
node tests/agent/fulfillment-triage.cjs
```

## Architecture

![Architecture diagram for Verify the recommendation before shipping](docs/screenshots/agentic/44-03-architecture.png)

## Verified output

![Verified workshop output for Verify the recommendation before shipping](docs/screenshots/agentic/44-03-verified-output.png)
