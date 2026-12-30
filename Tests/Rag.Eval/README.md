# Answer quality evaluation

Asks 25 questions with known answers about four invented documents, using the real chunking, embeddings, search, prompts, and chat model. Run it before and after changing any of those.

It needs Ollama and Qdrant, and keeps its data in a separate `rag_eval` collection, so real documents are never touched. Run from the repository root.

Search only. Takes seconds and shows whether the right page is found, and with what score:

    dotnet run --project Tests\Rag.Eval -- --search-only

Full answers. Takes several minutes, because every question goes through the chat model:

    dotnet run --project Tests\Rag.Eval -- save=result.json

Try a setting without editing any file, or run only some cases:

    dotnet run --project Tests\Rag.Eval -- Ollama:ChatModel=qwen3:8b
    dotnet run --project Tests\Rag.Eval -- Retrieval:MinScore=0.5 only=torque,general-greeting

Compare a result with `baseline.json`, and save over that file when a change is an improvement you keep.

## Scoring

A case in `cases.json` passes when the answer contains at least one alternative from every `expect` group, and:

- with a `source`: that page is among the sources shown to the user.
- without a `source`: the answer is not presented as based on the documents.

This checks facts, not style, and one run is not exact: the model words answers differently each time, so rerun a case before trusting a single change. Add a case whenever a real question gets a bad answer.
