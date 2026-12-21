# simple-functions

Minimal .NET 8 isolated Azure Functions. This is the small example. Ignore `functionappdemo` while you learn the host.

## Two Azure words

| Word | Meaning |
| --- | --- |
| **Function App** | The Azure *host* you created (`AppraisalForReview`). One site, one URL, scale, storage. |
| **Function** | One C# method with `[Function("Name")]` and a **trigger**. You can have many functions in one app. |

You write the functions. Azure (or `func start` locally) is the Function App.

## Files in this folder (that is the whole project)

| File | Why it exists |
| --- | --- |
| `Functions.cs` | **Your code.** Clock (HTTP GET), Double (HTTP POST), Heartbeat (timer). |
| `Program.cs` | Isolated worker startup. Required. Leave it as-is. |
| `SimpleFunctions.csproj` | .NET 8 + Functions v4 packages. |
| `host.json` | Host settings. Empty `{ "version": "2.0" }` is enough. |
| `local.settings.example.json` | Copy to `local.settings.json` (not committed). Tells the local host it is `dotnet-isolated`. |
| `.gitignore` | Keeps `local.settings.json` out of git. |

No OpenAPI, no Docker Compose, no FluentValidation, no test project.

## Why storage / Azurite (not your business code)

The **Functions host** always wants `AzureWebJobsStorage`. Your functions here do **not** read or write blobs. That is why last year’s HTTP samples still needed a storage setting.

`UseDevelopmentStorage=true` means “local emulator on ports 10000–10002”.

You already started Azurite for `functionappdemo`. Leave that container running — this project can reuse it. You do **not** need a second compose file.

If Azurite is not running: start the old one (`docker compose up -d azurite` in `functionappdemo`) **or** run `npx azurite` in any folder. No compose required in *this* project.

## Run locally

Stop any other `func start` first (port 7071), or use `--port 7072`.

External PowerShell (not VS Code terminal):

```powershell
cd E:\source\repos\azuredotnet
git pull

cd simple-functions
copy local.settings.example.json local.settings.json
dotnet build
func start
```

Call them (second window):

```powershell
Invoke-RestMethod http://localhost:7071/api/clock
Invoke-RestMethod "http://localhost:7071/api/clock?hours=-5"

Invoke-RestMethod http://localhost:7071/api/double -Method POST -Body "7" -ContentType "text/plain"
```

`Heartbeat` has no URL. Watch the `func start` log once a minute.

## What you did *not* need

- OpenAPI / YAML — docs, not the runtime
- Docker Compose in this folder — only a storage emulator somewhere
- Unit tests — call HTTP yourself
- Copilot `.github/agents` — not Functions
