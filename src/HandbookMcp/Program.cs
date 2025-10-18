using HandbookMcp.Extensions;
using HandbookMcp.Persistence;
using HandbookMcp.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.AddConsole(consoleLogOptions =>
{
    // Configure all logs to go to stderr
    consoleLogOptions.LogToStandardErrorThreshold = LogLevel.Trace;
});

builder.Configuration
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
    .AddUserSecrets<Program>();

// Register DbContext
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrEmpty(connectionString))
{
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(connectionString));
}
else
{
    // fallback to sqlite for local development
    var fallbackPath = Path.Combine(Directory.GetCurrentDirectory(), "handbook.db");
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlite($"Data Source={fallbackPath}"));
}

var ollamaUrl = builder.Configuration["Ollama:Url"] ?? "http://localhost:11434";

builder.Services.AddKernel()
.AddOllamaChatClient("gpt-oss:20b", new Uri(ollamaUrl))
.AddOllamaEmbeddingGenerator("gpt-oss:20b", new Uri(ollamaUrl));

builder.Services.AddScoped<DocumentProcessor>();
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

var app = builder.Build();
var logger = app.Services.GetRequiredService<ILogger<Program>>();
var configuration = app.Services.GetRequiredService<IConfiguration>();

var gitRepoUrl = configuration["GitRepoUrl"] ?? throw new InvalidOperationException("GitRepoUrl configuration is missing.");

app.EnsureDatabaseMigrated();
 
var targetPath = await GitCloner.CloneAsync(gitRepoUrl, logger);

await app.ProccessHandbookDocumentsAsync(targetPath);
await app.RunAsync();