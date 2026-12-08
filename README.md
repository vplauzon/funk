# funk
Funk is a functional language, an experiment to play &amp; learn with parsing, compiling and transforming.

You can see the [language's specs here](documentation/README.md).

## Requirements

.NET 10 SDK (supported by Visual Studio 2026).

## Build the Workbench container

Publish the application first, then use the published directory as the Docker build context:

```powershell
dotnet publish code\Funk.Workbench\Funk.Workbench.csproj --configuration Release --output artifacts\workbench /p:UseAppHost=false
docker build --file deployment\Dockerfile --tag funk-workbench artifacts\workbench
```

The `publish-to-acr` workflow follows the same process after a successful build on `main`.
