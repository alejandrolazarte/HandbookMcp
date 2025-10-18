using HandbookMcp.Persistence;
using HandbookMcp.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace HandbookMcp.Extensions;

public static class AppExtensions
{
    public static IHost EnsureDatabaseMigrated(this IHost host)
    {
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.Migrate();
        return host;
    }

    public static async Task<IHost> ProccessHandbookDocumentsAsync(this IHost host, string directoryPath)
    {
        using var scope = host.Services.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<DocumentProcessor>();
        await processor.ProcessDirectoryAsync(directoryPath);
        return host;
    }
}
