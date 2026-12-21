# Integration hand-off

- **Backend:** `services/appraisal-functions-api/`
- **Run:** `func start` (from the backend directory); local URL `http://localhost:7071`
- **Health:** `GET /api/health` (anonymous; 200 healthy / 503 unhealthy)
- **Routes:** `POST /api/appraisals` (Function authorization level; 200 accepted, 400 malformed JSON, 422 invalid fields; deployed Functions host requires a key, Core Tools local host does not enforce it); `GET /api/health` (anonymous); `GET /api/openapi.yaml` (anonymous OpenAPI document)
- **Caller:** `scripts/submit-appraisal.ps1 -FunctionKey <local-function-key>`; optional `-Endpoint` and `-PayloadPath`
- **Runtime storage:** Azurite via `docker-compose.yml`; `AzureWebJobsStorage=UseDevelopmentStorage=true`; used only by the Functions host, not for appraisal data.
- **Database/migrations:** None. No persistence was approved; no schema or migration tool/directory/connection string. **Do not create seed data.**
- **Shared types:** C# request/receipt/error contracts live in `services/appraisal-functions-api/Models` and `Errors`; no cross-service shared package/import alias.
- **Authentication:** Plan says API Login Yes, but no identity provider is specified. The POST uses Azure Functions host function keys as a temporary access boundary only; this is not user authentication. Do not invent identity, token-signing, or provider configuration; resolve provider before production user access. No registration/login/current-user routes are defined.
- **Services:** Essential — Functions runtime `AzureWebJobsStorage` (Azurite local). The in-memory appraisal submission service only returns a receipt; it does not persist data. No Enhancement services.
- **Verification:** `dotnet build services/appraisal-functions-api.Tests/AppraisalFunctions.Tests.csproj`; `dotnet test services/appraisal-functions-api.Tests/AppraisalFunctions.Tests.csproj`; HTTP smoke checks require Azure Functions Core Tools v4 and Azurite/Docker.

## Local integration verification — 2026-12-21

- **Build:** PASS — `dotnet build services/appraisal-functions-api.Tests/AppraisalFunctions.Tests.csproj --no-restore` succeeded with 0 warnings and 0 errors under .NET SDK 8.0.428. `dotnet publish services/appraisal-functions-api/AppraisalFunctions.csproj --no-restore -c Release` also succeeded.
- **Tests:** PASS — `dotnet test services/appraisal-functions-api.Tests/AppraisalFunctions.Tests.csproj --no-restore` passed 23/23 tests.
- **HTTP smoke tests:** PASS — Azure Functions Core Tools v4.0.7030 and Azurite 3.35.0 were run from a temporary directory (no repo dependency added). `GET /api/health` returned 200/healthy; `GET /api/openapi.yaml` returned 200; `scripts/submit-appraisal.ps1` submitted a valid sample and returned a receipt; an invalid rating returned 422. The local Core Tools host does not enforce function keys, so a missing-key 401/403 check cannot be verified locally; deployed Functions hosting enforces the declared Function authorization level.
- **Database/migrations:** N/A — no database or migration setup is part of this project; no seed data was created.
- **Frontend:** N/A — API-only project.
- **Authentication boundary:** Preserved as a Functions host function-key boundary for `POST /api/appraisals`; this is not user authentication. The API Login identity-provider choice remains unresolved and must be completed before production user access. No provider, token signing, or login configuration was invented.
