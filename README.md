# Make the agent worker idempotent and recover failed jobs

Udemy Section 41 · Lecture 202 · Checkpoint `49-02`

Resume an unacknowledged case after the worker stops and save one result.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/49-01-queue-support-analysis) · [Lesson walkthrough](docs/lessons/49-02.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Enable the hosted worker with [Lesson 40-02](docs/lessons/40-02.md), set `$env:SupportAnalysis__Enabled = 'true'`, and start the AppHost. Aspire runs `orders-support-worker` separately from the Orders HTTP API.

## Workshop prompt

Consume the analysis queue in the worker process. Acquire a PostgreSQL session lock per case before claiming work. Increment the durable attempt count and call the existing read-only status tool with the captured order status. Save one structured result before acknowledging the broker message. Skip completed cases and reclaim an interrupted Running case after the original database session ends. Cap the application at three attempts.

An interrupted run can repeat a provider call. The case retains one committed result. In the next checkpoint, use the inbox and browser verification to observe a restart without creating a duplicate case.

## Architecture

![Architecture diagram for Make the agent worker idempotent and recover failed jobs](docs/screenshots/agentic/49-02-architecture.png)

## Verified output

![Verified workshop output for Make the agent worker idempotent and recover failed jobs](docs/screenshots/agentic/49-02-verified-output.png)
