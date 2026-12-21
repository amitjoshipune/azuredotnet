# Appraisal Submission API

A .NET 8 Azure Functions v4 isolated-worker HTTP API for accepting and validating dummy appraisal submissions. Accepted submissions receive a receipt only: employee and appraisal details are not stored, and no database or appraisal blob output binding is used.

## Local setup

Requirements: .NET 8 SDK, Azure Functions Core Tools v4, and Docker Compose.

1. Copy `services/appraisal-functions-api/local.settings.example.json` to `services/appraisal-functions-api/local.settings.json`. This file is ignored by git; it contains local runtime settings only, not real credentials.
2. Start the Functions runtime storage emulator:

   ```powershell
   docker compose up -d azurite
   ```

3. From the repository directory, start the Functions host:

   ```powershell
   cd services\appraisal-functions-api
   func start
   ```

   The host uses Azurite via `AzureWebJobsStorage=UseDevelopmentStorage=true`. Functions host storage is a runtime dependency; the API does not expose a storage health probe or write appraisal data to it.
4. In another PowerShell terminal, call the API:

   ```powershell
   .\scripts\submit-appraisal.ps1
   ```

   The caller defaults to `http://localhost:7071/api/appraisals`, sends a dummy sample payload, and accepts `-Endpoint`, `-FunctionKey`, and `-PayloadPath` overrides. If supplied, the key is passed in the `x-functions-key` header. Azure Functions Core Tools does not enforce function keys in the local host; the deployed Functions host enforces the `AuthorizationLevel.Function` setting. Never commit hosted keys. The health endpoint is anonymous:

   ```powershell
   Invoke-RestMethod http://localhost:7071/api/health
   ```

Stop Azurite when finished with `docker compose down`. Local emulator data is kept under the ignored `azurite-data` directory.

## Authentication boundary

The approved plan says API Login is required but does not choose an identity provider or define user identity/authorization claims. The POST endpoint therefore uses `AuthorizationLevel.Function`: Functions host keys are a temporary platform access boundary, **not user authentication**. The project does not invent provider-specific configuration, an account system, or user-level authorization. Select and configure an identity provider before treating the endpoint as authenticated for production users. Missing or invalid keys are rejected by the Functions host before the handler, normally with 401 or 403.

## API behavior

OpenAPI contract: [`openapi/appraisal-api.yaml`](openapi/appraisal-api.yaml).

| Route | Authorization | Behavior |
|---|---|---|
| `POST /api/appraisals` | Function key | Returns `200` with `{ submissionId, status, receivedAt }` for a valid submission; malformed/empty JSON is `400`, valid JSON with invalid fields is `422`, and unexpected errors are `500`. |
| `GET /api/health` | Anonymous | Returns `{ status, services }` with `200` when the application submission handler is registered, otherwise `503`. This is an application-wiring check, not a connectivity probe. |
| `GET /api/openapi.yaml` | Anonymous | Serves the OpenAPI contract. |

Errors use `{ "error": { "code": "...", "message": "...", "details": null } }`; codes are serialized as `SCREAMING_SNAKE_CASE`. Employee details, comments, and request bodies are not logged. The receipt is generated in memory and is not durable.

## Build and tests

From the repository directory:

```powershell
dotnet restore services\appraisal-functions-api.Tests\AppraisalFunctions.Tests.csproj
dotnet build services\appraisal-functions-api.Tests\AppraisalFunctions.Tests.csproj --no-restore
dotnet test services\appraisal-functions-api.Tests\AppraisalFunctions.Tests.csproj --no-build
```

Tests cover validation boundaries, successful and failed handler responses, service invocation behavior, error serialization, and health responses.
