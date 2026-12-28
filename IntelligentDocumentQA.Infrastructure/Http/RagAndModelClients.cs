using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using IntelligentDocumentQA.Domain.Models;
using IntelligentDocumentQA.Services.Abstractions;
using IntelligentDocumentQA.Services.Models;

namespace IntelligentDocumentQA.Infrastructure.Http;

public sealed class RagHttpClient(HttpClient client) : IRagClient, IRagIndexer
{
    public async Task<AnswerResult> AskAsync(RagAskCommand request,CancellationToken ct)
    {
        using var response=await client.PostAsJsonAsync("/internal/ask",new{request.UserId,request.Question,request.ConversationId,request.TopK},ct);response.EnsureSuccessStatusCode();return await response.Content.ReadFromJsonAsync<AnswerResult>(cancellationToken:ct)??throw new InvalidOperationException("RAG returned an empty response.");
    }
    public async Task DeleteDocumentAsync(Guid id,string userId,CancellationToken ct)
    {
        using var response=await client.DeleteAsync($"/internal/index/{id}?userId={Uri.EscapeDataString(userId)}",ct);response.EnsureSuccessStatusCode();
    }
    public async Task IndexAsync(IReadOnlyList<IndexChunk> chunks,CancellationToken ct)
    {
        using var response=await client.PostAsJsonAsync("/internal/index",new{chunks},ct);response.EnsureSuccessStatusCode();
    }
}

public sealed class OllamaEmbeddingGenerator(HttpClient client,IConfiguration config) : IEmbeddingGenerator
{
    public async Task<float[]> EmbedAsync(string text,CancellationToken ct)
    {
        using var response=await client.PostAsJsonAsync("/api/embed",new{model=config["Ollama:EmbeddingModel"]??"nomic-embed-text",input=text},ct);response.EnsureSuccessStatusCode();using var stream=await response.Content.ReadAsStreamAsync(ct);using var json=await JsonDocument.ParseAsync(stream,cancellationToken:ct);return json.RootElement.GetProperty("embeddings")[0].EnumerateArray().Select(x=>x.GetSingle()).ToArray();
    }
}

public sealed class OllamaAnswerGenerator(HttpClient client,IConfiguration config) : IAnswerGenerator
{
    public async Task<string> GenerateAsync(string prompt,CancellationToken ct)
    {
        using var response=await client.PostAsJsonAsync("/api/generate",new{model=config["Ollama:ChatModel"]??"qwen3:4b",system=prompt.StartsWith("[[ROUTE]]",StringComparison.Ordinal) ? "Classify the user question. Return exactly DOCUMENTS if it asks about, summarizes, compares, or extracts information from uploaded files or prior document content. Return exactly GENERAL for greetings, small talk, general knowledge, simple calculations, or current date/time requests. Output only one label." : prompt.StartsWith("[[GENERAL]]",StringComparison.Ordinal) ? "Answer the user directly and naturally using your general knowledge. Keep it concise. For current facts you cannot verify, say so clearly. Do not mention document search." : "Answer using only the supplied document excerpts. Return only a concise final answer in at most two sentences. Cite the document name and page when the excerpts support the answer. If they do not, say the documents do not contain enough information. Do not include analysis, reasoning, planning, or a preamble.",prompt,stream=false,think=false,options=new{num_predict=192}},ct);response.EnsureSuccessStatusCode();using var stream=await response.Content.ReadAsStreamAsync(ct);using var json=await JsonDocument.ParseAsync(stream,cancellationToken:ct);return json.RootElement.GetProperty("response").GetString()??string.Empty;
    }
}

public sealed class QdrantVectorStore(HttpClient client,IConfiguration config) : IVectorStore
{
    private string Collection=>config["Qdrant:Collection"]??"document_chunks";
    public async Task EnsureCollectionAsync(CancellationToken ct)
    {
        using var check=await client.GetAsync($"/collections/{Collection}",ct);if(check.StatusCode==System.Net.HttpStatusCode.NotFound){using var create=await client.PutAsJsonAsync($"/collections/{Collection}",new{vectors=new{size=config.GetValue("Qdrant:VectorSize",768),distance="Cosine"}},ct);create.EnsureSuccessStatusCode();}else check.EnsureSuccessStatusCode();
    }
    public async Task UpsertAsync(IReadOnlyList<IndexChunk> chunks,IReadOnlyList<float[]> vectors,CancellationToken ct)
    {
        for(var i=0;i<chunks.Count;i++){var c=chunks[i];var point=new{id=c.ChunkId.ToString(),vector=vectors[i],payload=new{documentId=c.DocumentId.ToString(),userId=c.UserId,documentName=c.DocumentName,pageNumber=c.PageNumber,chunkIndex=c.ChunkIndex,text=c.Text}};using var response=await client.PutAsJsonAsync($"/collections/{Collection}/points?wait=true",new{points=new[]{point}},ct);response.EnsureSuccessStatusCode();}
    }
    public async Task<IReadOnlyList<RetrievedChunk>> SearchAsync(string userId,float[] vector,int limit,float minScore,CancellationToken ct)
    {
        using var response=await client.PostAsJsonAsync($"/collections/{Collection}/points/query",new{query=vector,limit,with_payload=true,score_threshold=minScore,filter=new{must=new[]{new{key="userId",match=new{value=userId}}}}},ct);response.EnsureSuccessStatusCode();using var stream=await response.Content.ReadAsStreamAsync(ct);using var json=await JsonDocument.ParseAsync(stream,cancellationToken:ct);return json.RootElement.GetProperty("result").GetProperty("points").EnumerateArray().Select(p=>{var payload=p.GetProperty("payload");return new RetrievedChunk(Guid.Parse(p.GetProperty("id").GetString()!),Guid.Parse(payload.GetProperty("documentId").GetString()!),payload.GetProperty("userId").GetString()!,payload.GetProperty("documentName").GetString()!,payload.GetProperty("pageNumber").GetInt32(),payload.GetProperty("chunkIndex").GetInt32(),payload.GetProperty("text").GetString()??string.Empty,p.GetProperty("score").GetSingle());}).ToArray();
    }
    public async Task DeleteDocumentAsync(Guid id,string userId,CancellationToken ct)
    {
        var filter=new{filter=new{must=new object[]{new{key="documentId",match=new{value=id.ToString()}},new{key="userId",match=new{value=userId}}}}};using var response=await client.PostAsJsonAsync($"/collections/{Collection}/points/delete?wait=true",filter,ct);response.EnsureSuccessStatusCode();
    }
}

