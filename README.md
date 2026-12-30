# Intelligent Document Q&A

Document Q&A application using .NET 10, Angular 22, SQL Server, Ollama, and Qdrant.

## Backend services and layers

Each service has its own API or worker, Application, Domain, and Infrastructure projects.

- **Authentication**: registration, login, password hashing, and JWT issuance. Port 5084.
- **Documents**: document library and chat APIs; validates JWTs. Port 5081.
- **Ingestion**: background PDF processing and indexing. Health endpoint on port 5082.
- **Rag**: internal indexing and question-answering API. Port 5083.
- **BuildingBlocks**: shared HTTP contracts, common exceptions, global exception logging, and service secrets.

Authentication, Documents, Ingestion, and Rag own separate application and infrastructure code. Documents and Ingestion coordinate through SQL Server's ingestion queue; Documents and Ingestion call Rag over HTTP. The local setup uses one SQL Server database and a shared JWT signing key for Authentication and Documents.

### Folder layout

Every type has its own file, in a folder named after its role. Folders do not appear in namespaces, except in Documents.Domain, where Entities and Models are separate namespaces.

| Project | Folders |
| --- | --- |
| API | `Controllers`, `Models` (request bodies), `Security` |
| Application | `Interfaces`, `Services`, `Models`, `BackgroundServices` |
| Domain | `Entities`, `Models`, `Interfaces` (repositories and other contracts) |
| Infrastructure | `Repositories`, `Persistence` (database connections), `Clients` (HTTP), `Storage`, `Email`, `TextExtraction` |

A project only has the folders it needs; Ingestion, for example, has no controllers because it is a background worker. Each Application and Infrastructure project registers its own services in `Registration.cs`, which `Program.cs` calls.

## Database scripts

All database objects are maintained under Database. Run Database/Schema.sql, then every script under Database/StoredProcedures. The stored procedures include the AppLogs writer required by the global exception middleware. No SQL user-defined functions are currently needed. The scripts can be run again safely; from the repository root in PowerShell:

    Get-Item .\Database\Schema.sql, .\Database\StoredProcedures\*.sql | ForEach-Object { sqlcmd -S localhost\SQLEXPRESS -E -C -I -b -i $_.FullName }

After changing the embedding model, chunking, or text extraction, run Database/Maintenance/ReindexDocuments.sql to index every document again.

## Local requirements

- .NET 10 SDK and Node.js 24.15 or later.
- SQL Server Express with the Database scripts applied.
- Ollama with nomic-embed-text and qwen3:4b models.
- Qdrant on http://localhost:6333, so document text stays on this machine. Start it with `powershell -ExecutionPolicy Bypass -File .\scripts\start-qdrant.ps1`, and again after restarting Windows. With Docker, `docker compose up -d qdrant` does the same.

## Secrets

The services refuse to start without these. All four projects share one user secrets store, so set each value once, using a different random value of at least 32 bytes for each:

    dotnet user-secrets set "Auth:JwtSigningKey" "<random value>" --project .\Rag\API
    dotnet user-secrets set "InternalApi:Key" "<random value>" --project .\Rag\API

To use Qdrant Cloud instead of a local Qdrant, set `Qdrant:Url` and `Qdrant:ApiKey` the same way, then run Database/Maintenance/ReindexDocuments.sql. Document text then leaves this machine.

Outside Development, use environment variables such as `Auth__JwtSigningKey`. Authentication and Documents need the signing key; Documents, Ingestion, and Rag need the internal key.

## Run

Open IntelligentDocumentQA.slnx in Visual Studio and start the **All projects** profile. It starts Authentication, Documents, Ingestion, and Rag.

To start the backend services separately:

    dotnet run --project .\Authentication\API\Authentication.API.csproj
    dotnet run --project .\Documents\API\Documents.API.csproj
    dotnet run --project .\Ingestion\API\Ingestion.API.csproj
    dotnet run --project .\Rag\API\Rag.API.csproj

Start the Angular UI separately:

    Set-Location .\IntelligentDocumentQA.Web
    npm ci
    npm start

Open http://localhost:4200. Answers are streamed as lines of JSON from POST /api/chat/ask. Authentication serves /api/auth/login and /api/auth/register on port 5084. Documents serves the chat and document routes on port 5081.

Uploaded PDFs are stored under Documents/API/data/documents. Unhandled request exceptions are written to dbo.AppLogs with service name, exception type, message, stack trace, request path, and trace ID.

## Tests

    dotnet test .\Tests\Backend.Tests
    Set-Location .\IntelligentDocumentQA.Web; npm test

Tests/Rag.Eval measures answer quality with the real models; see its README.

## Deployment

The production Angular build calls `/api` on its own origin. Route `/api/auth/*` to Authentication and all other `/api/*` paths to Documents. Do not expose Rag or Ingestion publicly. Run one Ingestion instance: a job still processing after 15 minutes is treated as abandoned and can be claimed again.
