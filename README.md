# Delegate a Catalog comparison to a specialist agent

Udemy Section 37 · Lecture 191 · Checkpoint `45-02`

Use the Agents SDK to call a nested specialist and return structured comparison evidence.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/45-01-build-catalog-comparison) · [Lesson walkthrough](docs/lessons/45-02.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Use the hosted worker setup in [Lesson 40-02](docs/lessons/40-02.md). Sign in as the sample shopper and compare Canyon Mug with Trail Flask. Ask the comparison specialist and read the trace.

## Workshop prompt

Have the lead agent call a Catalog specialist through the Agents SDK's `Agent.as_tool`. Give the specialist a request-bound tool that reads the two verified price and stock records once. Return structured evidence about lower price and higher stock. Accept the lead output only when it matches the completed specialist output, and show separate turn counts for both agents.

The Storefront retains Catalog identifiers and names. The snapshot sent to the worker labels the facts left and right. Configure a small turn budget on the lead and the specialist. Inspect how the nested agent returns evidence to the lead. [OpenAI Agents SDK documentation](https://openai.github.io/openai-agents-python/tools/#agents-as-tools)

## Architecture

![Architecture diagram for Delegate a Catalog comparison to a specialist agent](docs/screenshots/agentic/45-02-architecture.png)

## Verified output

![Verified workshop output for Delegate a Catalog comparison to a specialist agent](docs/screenshots/agentic/45-02-verified-output.png)
