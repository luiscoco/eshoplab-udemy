# Build a side-by-side Catalog comparison

Udemy Section 37 · Lecture 190 · Checkpoint `45-01`

Compare two real products using verified prices and stock counts from Catalog.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/44-03-verify-before-shipping) · [Lesson walkthrough](docs/lessons/45-01.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Run the development AppHost with the sample Catalog data.

```powershell
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

Open the Canyon Mug in the Catalog and select **Compare with another product**. Choose Trail Flask. Read the price and available units on each card and open a product link to verify where those facts came from.

## Workshop prompt

Add a comparison route starting from an existing product. Let the shopper choose a second product from the Catalog. Read both records through the existing Catalog client and render their names, photos, prices, and available units. Use the same price formatter as the product page. Verify that opening the same product twice or selecting a missing product produces a handled response.

## Architecture

![Architecture diagram for Build a side-by-side Catalog comparison](docs/screenshots/agentic/45-01-architecture.png)

## Verified output

![Verified workshop output for Build a side-by-side Catalog comparison](docs/screenshots/agentic/45-01-verified-output.png)
