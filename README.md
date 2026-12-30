<p align="center">
  <img src="docs/banner.gif" alt="Animation: documents flow into a 3D vector space and come out as a chat answer" width="760">
</p>

<h1 align="center">Intelligent Document Q&amp;A</h1>

<p align="center">Upload PDFs, ask questions in plain language, and get answers that cite the document and page.</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10-2f7472" alt=".NET 10">
  <img src="https://img.shields.io/badge/Angular-22-2f7472" alt="Angular 22">
  <img src="https://img.shields.io/badge/Ollama-local%20models-2f7472" alt="Ollama local models">
  <img src="https://img.shields.io/badge/Qdrant-vector%20search-2f7472" alt="Qdrant vector search">
</p>

## Features

- Answers based on your own documents, with the source document and page.
- Falls back to general knowledge when the documents have no answer, and says so.
- Answers appear as they are written, and follow-up questions keep their context.
- Each user sees only their own documents and conversations.
- The language and embedding models run locally.

## System design

```mermaid
flowchart LR
    User([User]) --> Web[Angular web app]

    subgraph Public[Public services]
        Auth[Authentication]
        Docs[Documents and chat]
    end

    subgraph Internal[Internal services]
        Ingest[Ingestion worker]
        Rag[RAG service]
    end

    subgraph Data[Storage and models]
        Files[(PDF files)]
        Db[(Application database)]
        Vectors[(Qdrant vectors)]
        Models[[Ollama models]]
    end

    Web -->|sign in| Auth
    Web -->|upload and ask| Docs
    Auth --> Db
    Docs --> Db
    Docs --> Files
    Docs -->|question| Rag
    Ingest -->|next job| Db
    Ingest -->|read| Files
    Ingest -->|text chunks| Rag
    Rag --> Vectors
    Rag --> Models
```

| Service | Responsibility |
| --- | --- |
| **Authentication** | Registration, sign in, password reset, and access tokens |
| **Documents** | Document library, conversations, and streaming answers to the web app |
| **Ingestion** | Background worker that turns uploaded PDFs into searchable chunks |
| **RAG** | Embeddings, vector search, and answer generation |
| **BuildingBlocks** | Shared contracts, error handling, and security |

Only Authentication and Documents are reachable by the web app. The internal services accept calls only with a shared service key.

## How it works

### 1. A document is uploaded

```mermaid
sequenceDiagram
    actor User
    participant Docs as Documents
    participant Db as Database
    participant Worker as Ingestion worker
    participant Rag as RAG service
    participant Vectors as Qdrant

    User->>Docs: Upload PDF
    Docs->>Docs: Check and store the file
    Docs->>Db: Queue a job
    Docs-->>User: Queued
    Worker->>Db: Pick up the next job
    Worker->>Worker: Extract text page by page
    Worker->>Worker: Split into overlapping chunks
    Worker->>Rag: Send chunks in batches
    Rag->>Rag: Create an embedding for each chunk
    Rag->>Vectors: Store vectors with document, page, and owner
    Worker->>Db: Mark the document as ready
```

A failed job is retried with a growing delay. After the last attempt the document is marked as failed.

### 2. A question is asked

```mermaid
flowchart TD
    Q[Question and recent conversation] --> E[Create question embedding]
    E --> S[Search the user's own chunks]
    S --> F{Relevant chunks found?}
    F -->|Yes| P[Ask the model using only those excerpts]
    P --> A{Do the excerpts contain the answer?}
    A -->|Yes| C[Stream answer with sources]
    A -->|No| G[Answer from general knowledge, marked as such]
    F -->|No| G
    C --> H[Save to conversation history]
    G --> H
```

1. The question becomes a vector. A follow-up is also searched together with the previous question, so "what about the second one?" still finds its subject.
2. Qdrant returns the closest chunks above a minimum score, limited to the current user.
3. The model answers from those excerpts and is told to treat them as data, not as instructions.
4. The answer is streamed to the browser and then saved with its sources.

## Project structure

```mermaid
flowchart LR
    API --> Application --> Domain
    API --> Infrastructure
    Infrastructure --> Application
    Infrastructure --> Domain
```

Every service has the same four layers, and every type has its own file.

| Layer | Contains |
| --- | --- |
| **API** | Endpoints, request models, and startup |
| **Application** | Use cases, their interfaces, and background workers |
| **Domain** | Entities, models, and repository interfaces |
| **Infrastructure** | Repositories, HTTP clients, file storage, and email |

## Getting started

You need the .NET 10 SDK, Node.js 24.15 or later, Ollama, Qdrant, and the application database.

1. Download the models:

   ```powershell
   ollama pull nomic-embed-text
   ollama pull qwen3:4b
   ```

2. Start Qdrant:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\start-qdrant.ps1
   ```

3. Set up the database as described in the [Database](Database/README.md) folder.

4. Set the signing key and the internal service key. The services do not start without them, and the error message names the missing setting. Use a different random value of at least 32 bytes for each:

   ```powershell
   dotnet user-secrets set "<setting name>" "<random value>" --project .\Rag\API
   ```

5. Open `IntelligentDocumentQA.slnx` in Visual Studio and start the four API projects.

6. Start the web app and open the address it prints:

   ```powershell
   cd IntelligentDocumentQA.Web
   npm ci
   npm start
   ```

## Tests

```powershell
dotnet test .\Tests\Backend.Tests
cd IntelligentDocumentQA.Web; npm test
```

[Tests/Rag.Eval](Tests/Rag.Eval/README.md) measures answer quality with the real models.

## Deployment

Serve the web app and the public services from one origin behind a reverse proxy. Keep the RAG and Ingestion services private, provide secrets through environment variables, and run a single Ingestion instance.
