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

## Build the Storage API container

```powershell
dotnet publish code\Funk.StorageApi\Funk.StorageApi.csproj `
  --configuration Release --output artifacts\storage-api /p:UseAppHost=false
docker build --file deployment\StorageApi.Dockerfile --tag funk-storage-api artifacts\storage-api
```

The `publish-workbench` and `publish-storage-api` workflows publish images independently after
changes to their respective projects and build inputs on `main`. They can also be run manually.
Workbench publishing runs the runtime unit tests; API publishing builds the API independently.
The solution-wide build and tests continue to run separately. The manually triggered
`Deploy Funk to Azure` workflow deploys the latest images by digest to separate Container Apps
in the existing environment; both published images are required. The API app defaults to the
name `funk-storage-api`; set the `STORAGE_API_CONTAINER_APP_NAME` variable in the `prod` GitHub
environment to override it. The API uses the existing registry pull identity and exposes an
HTTPS endpoint. It currently has no authentication and is publicly accessible.

After publishing, each workflow runs a separate cleanup job. Publishing jobs can run in parallel;
cleanup jobs are serialized with deployments to avoid deleting an image during deployment. Cleanup
retains the three newest tagged images, `latest`, and images used by configured or active Container
App revisions in `RESOURCE_GROUP`. Older CI-tagged images are deleted; custom-tagged and untagged
manifests are left alone. Consequently more than three images can remain, and older inactive
revisions may no longer be usable for rollback.
The deployment identity needs read access to the resource group's Container Apps and revisions;
the registry publishing identity needs permission to delete manifests (for example `AcrDelete`
for an RBAC-mode registry). Cleanup fails if these checks or deletions fail. If another resource
group or external consumer uses these repositories, protect its images separately before pruning.
