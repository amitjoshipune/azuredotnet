# Project Plan

**Status**: Integrated
**Created**: 2026-12-21
**Mode**: NEW

---

## 1. Project Overview

**Goal**: Create a new Azure Functions .NET 8 isolated-worker appraisal submission API that accepts dummy employee and appraisal details and provides a simple HTTP-triggered submission flow for manager review.

**App Type**: API only

**API Login**: Yes

**Mode**: NEW

**Deployment Plan**: No deployment plan found

---

## 2. Backend - Azure Functions

| Component | Technology |
|-----------|------------|
| **Language** | C# (.NET) |
| **Runtime** | .NET |
| **Framework** | Azure Functions |
| **Package Manager** | dotnet (NuGet) |
| **Test Runner** | xUnit |
| **Mocking Library** | NSubstitute |
| **Test Command** | dotnet test |
| **Orchestration** | docker-compose |

The implementation uses the Azure Functions isolated worker model with static functions decorated with `[Function("Name")]`. It exposes an asynchronous HTTP trigger that validates dummy employee/appraisal details and returns meaningful success or error responses. The service remains separate from the existing `AppraisalForReview` Function App URL unless explicitly reconfigured by the caller.

Authentication is required for API access. Authentication provider configuration is not specified, so the scaffold should implement a testable authentication boundary and leave deployment-time identity-provider setup configurable.

---

## 3. Services Required

| Azure Service | Role in App | Environment Variable | Default Value (Local) | Classification |
|---------------|------------|---------------------|----------------------|----------------|
| Blob Storage | Azure Functions runtime storage and associated storage account (`AzureWebJobsStorage`) | `ConnectionStrings:Storage` | `UseDevelopmentStorage=true` | Essential |

No employee or appraisal database persistence is included in the confirmed requirements. Submitted details are accepted and validated but are not confirmed for durable storage.

---

## 4. Prerequisites

Identify the required tools, then inventory them by following the shared prerequisite rules.

### Run

| Tool | Service(s) | Installed | Version |
|------|-----------|-----------|---------|
| .NET SDK | appraisal-functions-api | ✅ | 8.0.428 |
| Azure Functions Core Tools | appraisal-functions-api | ❓ | Not confirmed by the current scan |
| Azure CLI | * | ✅ | 2.89.1 |

### Debug

| Tool | Service(s) | Installed | Version |
|------|-----------|-----------|---------|
| Docker | Blob Storage emulator dependencies for appraisal-functions-api | ❓ | Docker CLI 29.7.2; engine readiness not confirmed |
| Docker Compose | Blob Storage emulator dependencies for appraisal-functions-api | ✅ | v5.5.0 |
| `ms-azuretools.vscode-azurefunctions` | appraisal-functions-api | ❓ | Extension folder not found by the current scan |

Docker is selected for local emulator orchestration, and the Docker Compose command is `docker compose`. Confirm that the Docker engine is running before F5 or local emulator startup. Azure Functions Core Tools and the Azure Functions VS Code extension could not be confirmed by this scan, so verify their installation.

---

## 5. Project Structure

```
functionappdemo/
├── .azure/
│   └── project-plan.md
├── global.json
├── Directory.Packages.props
├── Directory.Build.props
├── appsettings.json
├── host.json
├── local.settings.json
├── README.md
├── services/
│   └── appraisal-functions-api/
│       ├── AppraisalFunctions.csproj
│       ├── Program.cs
│       ├── Functions/
│       │   └── SubmitAppraisalFunction.cs
│       ├── Models/
│       │   └── AppraisalSubmission.cs
│       ├── Validation/
│       │   └── AppraisalSubmissionValidator.cs
│       ├── Services/
│       │   └── IAppraisalSubmissionService.cs
│       └── Tests/
│           ├── SubmitAppraisalFunctionTests.cs
│           └── AppraisalSubmissionValidatorTests.cs
└── scripts/
    └── submit-appraisal.ps1
```

The app targets .NET 8 (`net8.0`) with an SDK 8.x toolchain, because the confirmed requirements explicitly request .NET 8. Keep package versions in `Directory.Packages.props`, use NSubstitute for mocks, and use xUnit with Shouldly for assertions.

---

## 6. Route Definitions

| # | Method | Path | Description | Request Body | Response Body | Status Codes |
|---|--------|------|-------------|-------------|--------------|-------------|
| 1 | POST | `/api/appraisals` | Validate and submit a dummy employee/appraisal record | `{ employeeId, employeeName, managerName, reviewPeriod, rating, comments }` | `{ submissionId, status, receivedAt }` | 200, 400, 422, 401, 500 |
| 2 | GET | `/api/health` | Health check | — | `{ status, services }` | 200, 503 |

All errors use this shape:

```json
{
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "Request body fails validation",
    "details": null
  }
}
```

---

## 7. Next Steps

1. Run **azure-project-scaffold** to execute this plan
2. Run **azure-project-integrate** to smoke-test the backend and wire the command-line caller
3. Run **azure-debug-plan** → **azure-debug-generate** for Docker emulators and VS Code debugging
4. Run the **azure-deploy** agent when ready; it uses **azure-app-onboard** for architecture, cost estimation, IaC generation, provisioning, and health verification
