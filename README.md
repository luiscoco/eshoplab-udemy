# Show progress and the completed analysis in the operator inbox

Udemy Section 41 · Lecture 203 · Checkpoint `49-03`

Show persisted analysis states and evidence while the human support case stays open.

[Course repository](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/49-02-recover-idempotent-support-worker) · [Lesson walkthrough](docs/lessons/49-03.md)

## Run this checkpoint

Start Docker and follow the [course toolchain setup](docs/toolchain.md). Run the lesson commands from the repository root.

Follow [Lesson 49-02](docs/lessons/49-02.md) for the hosted worker settings and [Lesson 48-03](docs/lessons/48-03.md) for the simulated shipment support workflow.

Open the operator inbox and use **Refresh inbox** to read the case's persisted analysis. The case stays open for human review. The analysis panel shows the attempt count and, after completion, the verified suggestion and provider.

## Workshop prompt

Join the open support cases to their analysis rows in Orders and expose those facts only through the operator projection. Show queued, running, completed, and failed states independently of the case status. Stop the worker during a run in the development shop and restart it. Verify the same case completes with one result and remains in the operator inbox.

The recording pauses the first real hosted response at the local recording proxy so the interrupted run is repeatable. A restarted run may call the provider again. The database stores one completed result for the case.

## Architecture

![Architecture diagram for Show progress and the completed analysis in the operator inbox](docs/screenshots/agentic/49-03-architecture.png)

## Verified output

![Verified workshop output for Show progress and the completed analysis in the operator inbox](docs/screenshots/agentic/49-03-verified-output.png)
