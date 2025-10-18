using HandbookMcp.Persistence;
using HandbookMcp.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace HandbookMcp.Services;

public class DocumentProcessor(ILogger<DocumentProcessor> logger, ApplicationDbContext db, IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator, IConfiguration configuration)
{
    private readonly ILogger<DocumentProcessor> _logger = logger;
    private readonly IEmbeddingGenerator<string, Embedding<float>> _embeddingGenerator = embeddingGenerator;
    private readonly ApplicationDbContext _db = db;

    public async Task ProcessDirectoryAsync(string directoryPath)
    {
        if (!Directory.Exists(directoryPath))
        {
            _logger.LogWarning("Directory {Directory} does not exist", directoryPath);
            return;
        }

        var mdFiles = Directory.EnumerateFiles(directoryPath, "*.md", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(directoryPath, "*.mkd", SearchOption.AllDirectories))
            .ToList();

        foreach (var file in mdFiles)
        {
            try
            {
                await ProcessFileAsync(file);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process file {File}", file);
            }
        }
    }

    private async Task ProcessFileAsync(string filePath)
    {
        var content = await File.ReadAllTextAsync(filePath);
        if (string.IsNullOrWhiteSpace(content))
            return;

        var doc = new Document
        {
            Id = Guid.NewGuid(),
            Name = Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath),
            CreationDate = File.GetCreationTimeUtc(filePath)
        };

        _db.Documents.Add(doc);
        await _db.SaveChangesAsync();

        var paragraphs = Regex.Split(content, "\r?\n\r?\n").Where(p => !string.IsNullOrWhiteSpace(p)).ToArray();

        var chunks = new List<DocumentChunk>();
        for (int i = 0; i < paragraphs.Length; i++)
        {
            var para = paragraphs[i].Trim();
            var embedding = await GetEmbeddingAsync(para);

            var chunk = new DocumentChunk
            {
                Id = Guid.NewGuid(),
                DocumentId = doc.Id,
                Index = i,
                PageNumber = null,
                IndexOnPage = i,
                Content = para,
                Embedding = embedding
            };

            chunks.Add(chunk);
        }

        _db.DocumentChunks.AddRange(chunks);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Processed file {File}, created {Chunks} chunks", filePath, chunks.Count);
    }

    private async Task<float[]> GetEmbeddingAsync(string text)
    {
        try
        {
            var embedding = await _embeddingGenerator.GenerateAsync(text);
            return embedding.Vector.ToArray().Select(v => (float)v).ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get embedding from Ollama");
            return Enumerable.Repeat(0f, 1536).ToArray();
        }
    }
}
