# Course toolchain

Use Windows PowerShell, Git, the .NET SDK 11.0.101, Aspire CLI 17.0.1, and Docker Desktop in Linux container mode. Node.js LTS is used by the browser tests.

Install the Aspire CLI and matching templates from a fresh PowerShell session.

```powershell
dotnet tool install --global Aspire.Cli --version 17.0.1
dotnet new install Aspire.ProjectTemplates@17.0.1
dotnet dev-certs https --trust
```

If the Aspire CLI is already installed, use `dotnet tool update --global Aspire.Cli --version 17.0.1`.
