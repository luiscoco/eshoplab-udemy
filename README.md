# Build a role-gated fulfillment review

Udemy Section 36 · Lecture 187 · Checkpoint `44-01`

Create a staff view of the oldest paid orders in the live shipping queue.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/43-03-resilient-order-support) · [Lesson walkthrough](docs/lessons/44-01.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Start the normal development AppHost from the repository root.

```powershell
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

In the Storefront, sign in with the sample shopper account, add a product, and submit a simulated checkout with a fictional delivery address. Wait for the order timeline to show **Paid**. Make another simulated order with a different quantity. Use a separate browser profile to sign in as the sample operator. Open **Account**, **Orders ready to ship**, and **Open fulfillment review**.

## Workshop prompt

Add a staff review page under the existing operator route group. Read the paid queue with the existing Orders client. Preserve the Orders API's oldest-first ordering and render at most eight rows with queue position and total units. Confirm that an ordinary signed-in shopper is denied access, and that opening the review leaves both orders paid.

The Storefront routes inherit an operator policy, and the Orders API independently requires the operator claim. Orders owns eligibility and sorts paid rows by creation timestamp and then ID. The Storefront projects that response for the review. Compare the review with the normal shipping queue and the two shopper timelines.

## Architecture

![Architecture diagram for Build a role-gated fulfillment review](docs/screenshots/agentic/44-01-architecture.png)

## Verified output

![Verified workshop output for Build a role-gated fulfillment review](docs/screenshots/agentic/44-01-verified-output.png)
