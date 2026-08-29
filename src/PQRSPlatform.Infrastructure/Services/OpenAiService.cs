using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using PQRSPlatform.Domain.Enums;
using PQRSPlatform.Domain.Interfaces;
using PQRSPlatform.Domain.Models;
using PQRSPlatform.Infrastructure.Data;

namespace PQRSPlatform.Infrastructure.Services;

public class OpenAiService : IAiService
{
    private readonly HttpClient _httpClient;
    private readonly AppDbContext _context;
    private readonly string _embeddingModel;
    private readonly string _chatModel;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    public OpenAiService(HttpClient httpClient, AppDbContext context, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _context = context;

        var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
            ?? configuration["OpenAi:ApiKey"];
        if (!string.IsNullOrEmpty(apiKey))
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        _httpClient.BaseAddress = new Uri("https://api.openai.com/");

        _embeddingModel = Environment.GetEnvironmentVariable("OPENAI_EMBEDDING_MODEL")
            ?? configuration["OpenAi:EmbeddingModel"]
            ?? "text-embedding-3-small";
        _chatModel = Environment.GetEnvironmentVariable("OPENAI_CHAT_MODEL")
            ?? configuration["OpenAi:Model"]
            ?? "gpt-4o-mini";
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text)
    {
        var request = new
        {
            model = _embeddingModel,
            input = text
        };

        var response = await _httpClient.PostAsJsonAsync("v1/embeddings", request, JsonOptions);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize OpenAI embedding response.");

        return result.Data[0].Embedding;
    }

    public async Task<TicketClassification> ClassifyTicketAsync(string description)
    {
        var systemPrompt = """
            You are a ticket classification system for a PQRS (Petitions, Complaints, Claims, Suggestions) platform.
            Analyze the ticket description and return a JSON object with:
            - type: one of "Question", "Complaint", "Claim", "Suggestion", "Other"
            - priority: one of "Low", "Medium", "High", "Critical"
            - sentiment: one of "Positive", "Neutral", "Negative"
            - summary: a brief one-line summary of the ticket (max 200 chars)
            
            Return ONLY the JSON object, no markdown, no explanation.
            """;

        var request = new
        {
            model = _chatModel,
            messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = $"Classify this ticket:\n\n{description}" }
            },
            temperature = 0.2
        };

        var response = await _httpClient.PostAsJsonAsync("v1/chat/completions", request, JsonOptions);
        response.EnsureSuccessStatusCode();

        var completion = await response.Content.ReadFromJsonAsync<ChatCompletionResponse>(JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize OpenAI chat completion response.");

        var content = completion.Choices[0].Message.Content;

        var classification = JsonSerializer.Deserialize<ClassificationDto>(content, JsonOptions)
            ?? JsonSerializer.Deserialize<ClassificationDto>(ExtractJsonObject(content), JsonOptions)
            ?? throw new InvalidOperationException($"Failed to parse classification: {content}");

        return new TicketClassification
        {
            Type = Enum.Parse<TicketType>(classification.Type, ignoreCase: true),
            Priority = Enum.Parse<TicketPriority>(classification.Priority, ignoreCase: true),
            Sentiment = Enum.Parse<Sentiment>(classification.Sentiment, ignoreCase: true),
            Summary = classification.Summary
        };
    }

    public async Task<IEnumerable<SearchResult>> SearchKnowledgeBaseAsync(float[] embedding, Guid tenantId, int topK)
    {
        var queryVector = new Pgvector.Vector(embedding);

        return await _context.KnowledgeArticles
            .Where(a => a.TenantId == tenantId)
            .Select(a => new SearchResult
            {
                Article = a,
                Similarity = (float)(1 - a.Embedding!.CosineDistance(queryVector))
            })
            .OrderByDescending(r => r.Similarity)
            .Take(topK)
            .ToListAsync();
    }

    public async Task<string> GenerateRagResponseAsync(string userMessage, string knowledgeContext)
    {
        var systemPrompt = string.IsNullOrEmpty(knowledgeContext)
            ? """
                You are a helpful support assistant. The user has a question but no relevant information was found in the knowledge base.
                Provide a helpful, polite response acknowledging their concern and let them know a support ticket can be created.
                Keep your response concise and professional.
                """
            : $"""
                You are a helpful support assistant. Use the following knowledge base context to answer the user's question.
                Only use information from the provided context. If the context doesn't fully answer the question, acknowledge
                what you know and offer to create a support ticket.

                KNOWLEDGE BASE CONTEXT:
                {knowledgeContext}

                Guidelines:
                - Be concise and helpful
                - Base your response on the knowledge base content
                - If the context is not sufficient, offer to create a ticket
                - Be polite and professional
                """;

        var request = new
        {
            model = _chatModel,
            messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userMessage }
            },
            temperature = 0.3,
            max_tokens = 500
        };

        var response = await _httpClient.PostAsJsonAsync("v1/chat/completions", request, JsonOptions);
        response.EnsureSuccessStatusCode();

        var completion = await response.Content.ReadFromJsonAsync<ChatCompletionResponse>(JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize OpenAI chat completion response.");

        return completion.Choices[0].Message.Content;
    }

    private static string ExtractJsonObject(string content)
    {
        var first = content.IndexOf('{');
        var last = content.LastIndexOf('}');
        return (first >= 0 && last > first) ? content[first..(last + 1)] : content;
    }

    private sealed class EmbeddingResponse
    {
        [JsonPropertyName("data")]
        public List<EmbeddingData> Data { get; set; } = [];
    }

    private sealed class EmbeddingData
    {
        [JsonPropertyName("embedding")]
        public float[] Embedding { get; set; } = [];
    }

    private sealed class ChatCompletionResponse
    {
        [JsonPropertyName("choices")]
        public List<Choice> Choices { get; set; } = [];
    }

    private sealed class Choice
    {
        [JsonPropertyName("message")]
        public Message Message { get; set; } = null!;
    }

    private sealed class Message
    {
        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
    }

    private sealed class ClassificationDto
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = "Other";

        [JsonPropertyName("priority")]
        public string Priority { get; set; } = "Medium";

        [JsonPropertyName("sentiment")]
        public string Sentiment { get; set; } = "Neutral";

        [JsonPropertyName("summary")]
        public string Summary { get; set; } = string.Empty;
    }
}
