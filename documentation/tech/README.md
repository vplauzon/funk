#   Technical documentation

* [Coding Standard](coding-standard.md)
* [Runtime](runtime/README.md)
* [Workbench](workbench/README.md)

## Storage API

`Funk.StorageApi` is an ASP.NET Core API with a placeholder `GET /` endpoint returning
`Hello world!`. `Program.Main` configures the app and registers `HelloWorldEndpoints`, which
contains the endpoint mapping and handler. Run the `http` launch profile at
`http://localhost:5169`; its development OpenAPI document is available at `/openapi/v1.json`.
The API does not yet implement script storage or authentication and is not included in the
Workbench deployment.