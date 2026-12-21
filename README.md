# Keep a typed shopping goal between turns

Udemy Section 39 · Lecture 196 · Checkpoint `47-01`

Represent the active product choices and budget in the open follow-up view.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/46-03-compare-webhook-destinations) · [Lesson walkthrough](docs/lessons/47-01.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Open **Shopping Assistant**, then choose **Build and revise a shopping goal**. Select mug and notebook, enter a budget of 30 EUR, and save the goal. The visible active goal is stored in the Blazor component for this open page.

```powershell
aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj
```

## Workshop prompt

Build a separate follow-up screen for a bounded set of Catalog product types. Represent the product selection and budget as a typed goal. Store the budget in integer cents. Reject an empty product selection and unsupported types. Show the saved goal separately from the form fields so edits become active only when submitted.

## Architecture

![Architecture diagram for Keep a typed shopping goal between turns](docs/screenshots/agentic/47-01-architecture.png)

## Verified output

![Verified workshop output for Keep a typed shopping goal between turns](docs/screenshots/agentic/47-01-verified-output.png)
