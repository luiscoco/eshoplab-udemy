# Give the agent typed Catalog tools

Udemy Section 32 · Lecture 176 · Checkpoint `40-03`

Separate finding products from verifying the current stock and price for each selected product.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/40-02-hosted-agents-sdk) · [Lesson walkthrough](docs/lessons/40-03.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Inspect the two `@function_tool` declarations in `src/Shop.Agent.Sdk/worker.py`. The SDK derives argument schemas and manages dispatch. The tool functions control the HTTP routes and which records can enter the final selection.

1. Follow `search_products(query)`. It accepts a short keyword, reads a bounded number of Catalog pages, and tracks the candidate IDs in the request-local `CatalogContext`.
2. Follow `get_product_details(id)`. A UUID must have appeared in this request's search results before the function reads the details route.
3. Check how a matching, sellable record enters the verified dictionary. A missing or unavailable product is removed.
4. Read the local trace entry created for each executed tool. Its fields describe the tool input, result count and elapsed time.

Use the virtual environment prepared in the previous lesson. The tool tests run with an in-memory Catalog HTTP transport and require no hosted key.

```powershell
.\.venv\Scripts\python.exe -m unittest discover -s tests/agent -p 'test_sdk_worker.py' -v
```

In the hosted storefront, submit the mug-and-notebook example. Check the calls to `search_products` and `get_product_details`. Use the product IDs to confirm the displayed records against the running Catalog. The recommendation may vary with model output and stock.

## Copyable coding-agent prompt

Verify the two official Agents SDK function tools against the Catalog contract. Check search argument bounds, reject unseen UUIDs before a details HTTP request, and invalidate a verified record if its stock disappears. Exercise the tool schemas and the final eligibility rules with local deterministic tests, then inspect the trace from a real hosted run.

## Architecture

![Architecture diagram for Give the agent typed Catalog tools](docs/screenshots/agentic/40-03-architecture.png)

## Verified output

![Verified workshop output for Give the agent typed Catalog tools](docs/screenshots/agentic/40-03-verified-output.png)
