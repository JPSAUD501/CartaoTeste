using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CreditCardVerifier.Infrastructure.Persistence;

public static partial class MigrationExtensions
{
    public static async Task ApplyMigrationsAsync(this IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseMigration");
        var dbContext = scope.ServiceProvider.GetRequiredService<CardRegistrationDbContext>();

        var delay = TimeSpan.FromSeconds(5);
        const int maxAttempts = 10;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                await ApplySchemaAsync(dbContext, cancellationToken);
                LogMessages.DatabaseMigrationFinished(logger, attempt);
                return;
            }
            catch (Exception exception) when (attempt < maxAttempts)
            {
                LogMessages.DatabaseMigrationRetry(logger, exception, attempt, delay.TotalSeconds);
                await Task.Delay(delay, cancellationToken);
            }
        }

        await ApplySchemaAsync(dbContext, cancellationToken);
    }

    private static Task ApplySchemaAsync(CardRegistrationDbContext dbContext, CancellationToken cancellationToken) =>
        dbContext.Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true
            ? dbContext.Database.EnsureCreatedAsync(cancellationToken)
            : dbContext.Database.MigrateAsync(cancellationToken);

    private static partial class LogMessages
    {
        [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Database migration finished on attempt {Attempt}.")]
        public static partial void DatabaseMigrationFinished(ILogger logger, int attempt);

        [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Database migration attempt {Attempt} failed. Retrying in {DelaySeconds} seconds.")]
        public static partial void DatabaseMigrationRetry(ILogger logger, Exception exception, int attempt, double delaySeconds);
    }
}
