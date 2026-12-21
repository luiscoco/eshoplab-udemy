# Connect the hosted model with the OpenAI Agents SDK

Udemy Section 32 · Lecture 175 · Checkpoint `40-02`

Run the official OpenAI Agents SDK behind the .NET Shopping Agent and verify a hosted tool-calling run in the storefront.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/40-01-agent-sdk-trace) · [Lesson walkthrough](docs/lessons/40-02.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

The Storefront still calls the .NET Shopping Agent. In hosted mode, that service delegates to an Aspire-managed Python worker. The official SDK's `Runner.run` manages model turns, dispatches local function tools, and parses the structured final selection.

1. Inspect `src/Shop.AppHost/Program.cs` to see the private worker, its Catalog endpoint, and the secret parameter.
2. Compare `src/Shop.Agent/ShoppingSdkClient.cs` to the fixture implementation. Both return the same recommendation contract.
3. Inspect the worker's `Agent`, `RunConfig`, and `Runner.run`. The hosted client uses public TLS roots and makes one attempt per model call. Outbound SDK tracing is disabled for this workshop.

From the eShopLab repository root, use Python 3.11 or later to install the pinned dependencies and point Aspire to the virtual environment. Use the same AppHost prerequisites and user secrets as the fixture lesson.

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r src/Shop.Agent.Sdk/requirements.txt
$env:Agent__Python = (Resolve-Path .venv/Scripts/python.exe).Path
$env:Agent__Enabled = 'true'
$env:Agent__Provider = 'OpenAiSdk'
$env:Agent__Model = 'gpt-5.4-mini'
$env:CatalogSeed__Enabled = 'true'
$secret = Read-Host 'OpenAI API key' -AsSecureString
$env:Parameters__openaiApiKey = [pscredential]::new('api', $secret).GetNetworkCredential().Password
try { aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj }
finally { Remove-Item Env:Parameters__openaiApiKey -ErrorAction SilentlyContinue }
```

In the Aspire resource view, wait for `shopping-agent-sdk` and `shopping-agent` to become healthy. Open `http://localhost:5180/assistant` and submit the mug and notebook example. Check that the result reports `OpenAI Agents SDK`, displays the configured model, and records the model turns and Catalog calls. The SDK runs server-side and requires a project with access to the configured model.

To repeat the fixture mode, stop Aspire and set `Agent__Provider` to `Fixture` before restarting. Aspire will start the .NET agent without the Python worker.

## Copyable coding-agent prompt

Keep the existing .NET recommendation contract and fixture. Add a private Python worker managed by Aspire using the official OpenAI Agents SDK. Use a typed final selection, two read-only Catalog tools, explicit time and turn limits, and an Aspire secret for the hosted model. Verify the SDK provider and its live Catalog trace in the running storefront.

[OpenAI Agents SDK quickstart](https://developers.openai.com/api/docs/guides/agents/quickstart)

## Architecture

![Architecture diagram for Connect the hosted model with the OpenAI Agents SDK](docs/screenshots/agentic/40-02-architecture.png)

## Verified output

![Verified workshop output for Connect the hosted model with the OpenAI Agents SDK](docs/screenshots/agentic/40-02-verified-output.png)
