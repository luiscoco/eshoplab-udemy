# Reject stale and duplicate basket approvals

Udemy Section 34 · Lecture 183 · Checkpoint `42-03`

Verify that two reviewed approvals based on one basket version can apply only one addition.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/42-02-approve-agent-basket-change) · [Lesson walkthrough](docs/lessons/42-03.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Start from the approval checkpoint, `step/42-02-approve-agent-basket-change`. Use an isolated development shopper with an empty basket.

1. Sign in once. Open two recommendation reviews in separate tabs while both refer to the same basket version.
2. Approve the first review. Verify one additional unit of each proposed product.
3. Approve the earlier review in the second tab. The Storefront returns HTTP 409 and asks for a fresh draft.
4. Open the current basket and verify the quantities and total are still those from the first update.

The Storefront makes an early version check for a clear response. The Basket API's conditional write remains the final authority when submissions overlap. Clearing a paid basket advances its version, so an empty basket after checkout cannot reuse the initial empty version.

### Browser check

Set `ESHOP_SHOPPER_PASSWORD` for the isolated development shopper before running this check. Set `ESHOP_EXPECTED_AGENT_PROVIDER` to `Local fixture` to run it without a model key.

```powershell
node tests/agent/approve-basket.cjs
```

## Copyable coding-agent prompt

Exercise two ordinary shopper approval forms based on the same basket version. Verify that only one addition is applied, that the earlier review receives a clear conflict, and that the basket quantities remain one each after the conflict.

## Architecture

![Architecture diagram for Reject stale and duplicate basket approvals](docs/screenshots/agentic/42-03-architecture.png)

## Verified output

![Verified workshop output for Reject stale and duplicate basket approvals](docs/screenshots/agentic/42-03-verified-output.png)
