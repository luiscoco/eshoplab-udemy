# Queue support case analysis with RabbitMQ and the transactional outbox

Udemy Section 41 · Lecture 201 · Checkpoint `49-01`

Create the analysis job and its RabbitMQ event in the same transaction as the support case.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/48-03-resolve-case-in-operator-inbox) · [Lesson walkthrough](docs/lessons/49-01.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Follow [Lesson 48-01](docs/lessons/48-01.md) to create a shipped demo order. Enable queueing by setting `$env:SupportAnalysis__Enabled = 'true'` before starting the AppHost.

## Workshop prompt

Save the support case, one queued analysis row, and one outbox event in the same Orders transaction. Include only the case reference in the analysis payload. Publish through the existing relay and bind a dedicated quorum queue to the support analysis topic. Confirm that submitting the report again returns the existing case and emits no second analysis request.

## Architecture

![Architecture diagram for Queue support case analysis with RabbitMQ and the transactional outbox](docs/screenshots/agentic/49-01-architecture.png)

## Verified output

![Verified workshop output for Queue support case analysis with RabbitMQ and the transactional outbox](docs/screenshots/agentic/49-01-verified-output.png)
