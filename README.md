# Verify the development machine

Prepare the tools used to build, run, and test the course application.

[Course companion](https://github.com/luiscoco/eshoplab-udemy) · [Previous checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/00-start-here) · [Next checkpoint](https://github.com/luiscoco/eshoplab-udemy/tree/step/02-02-pin-the-sdk)

## Run this checkpoint

```powershell
dotnet --list-sdks
aspire --version
docker info --format '{{.OSType}}'
node --version
npm --version
```

## What to look for

You can see SDK `11.0.101`, Aspire `17.0.1`, and a Docker engine reporting `linux`. The browser tests use the Node.js and npm versions shown by your shell.

[Install the pinned tools](docs/toolchain.md).
