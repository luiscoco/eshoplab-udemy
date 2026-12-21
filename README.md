# Refresh Catalog facts before showing agent advice

Udemy Section 37 · Lecture 192 · Checkpoint `45-03`

Refresh the Catalog after delegation, check the evidence, and demonstrate a real price change.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/45-02-delegate-catalog-comparison) · [Lesson walkthrough](docs/lessons/45-03.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Follow [Lesson 40-02](docs/lessons/40-02.md) for the hosted worker and use the seeded development Catalog. Use separate shopper and operator sessions.

## Workshop prompt

After the hosted run, reload both Catalog records and check the prices, available quantities, and currency against the snapshot used by the specialist. If any fact changed during the run, show the current cards and ask for another comparison. Independently validate the specialist's lower-price and higher-stock results before showing them.

Compare Canyon Mug and Trail Flask. Ask the specialist and verify the mug is cheaper. In the operator session, edit the sample flask's price to 1,200 cents. Refresh the shopper's comparison, then run the specialist again. The flask now has the lower price. The mug still has more units available. Restore the original Catalog price (2,750 cents) when you finish if you plan to use the same local dataset afterward.

With a fresh seeded shop and the two sample credentials available locally, run the browser check from the repository root.

```powershell
node tests/agent/product-comparison.cjs
```

## Architecture

![Architecture diagram for Refresh Catalog facts before showing agent advice](docs/screenshots/agentic/45-03-architecture.png)

## Verified output

![Verified workshop output for Refresh Catalog facts before showing agent advice](docs/screenshots/agentic/45-03-verified-output.png)
