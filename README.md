# Connect the hosted shopping model

Original workshop checkpoint `40-02`. [Open the current Agents SDK checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/40-02-hosted-agents-sdk).

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/40-01-trace-shopping-agent) · [Lesson walkthrough](docs/lessons/40-02.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

The hosted implementation uses the OpenAI Responses API and presents the same search tool contract to the model. The model chooses the search terms. The agent service executes the HTTP calls using the live Catalog and validates the returned product IDs.

1. Register the server-side OpenAI provider and configure the optional model.
2. Read each function call and send back a `function_call_output` with its call ID.
3. Use a strict structured selection and compute prices in the service.

```powershell
$env:Agent__Enabled="true"
$env:Agent__Provider="OpenAI"
$env:Agent__Model="gpt-5.4-mini"
$env:CatalogSeed__Enabled="true"
$secret = Read-Host "OpenAI API key" -AsSecureString
$env:Parameters__openaiApiKey = [pscredential]::new('api', $secret).GetNetworkCredential().Password
try { aspire run --apphost src/Shop.AppHost/Shop.AppHost.csproj }
finally { Remove-Item Env:Parameters__openaiApiKey -ErrorAction SilentlyContinue }
```

Send the example request from the previous checkpoint and check the returned provider is `OpenAI`. This is a real hosted call. Use a project with an available model and funds before running it. The app keeps the key on the server and returns a service error if the hosted model is unavailable.

## Copyable coding-agent prompt

Add an OpenAI Responses provider behind the model interface. Register only the workshop's allowed tool, preserve the call IDs when returning tool results, and cap paid calls. Use options for model selection and a secret Aspire parameter for the credential. Verify a real hosted response against the Catalog and report its observed model name and tool trace.
