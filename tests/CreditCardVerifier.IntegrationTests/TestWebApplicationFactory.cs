using CreditCardVerifier.Api;
using CreditCardVerifier.Application.Abstractions.Messaging;
using CreditCardVerifier.Infrastructure.Messaging;
using CreditCardVerifier.Infrastructure.Persistence;
using CreditCardVerifier.Domain.Monitoring;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace CreditCardVerifier.IntegrationTests;

public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private SqliteConnection? _connection;

    public TestIntegrationEventSink IntegrationEventSink => Services.GetRequiredService<TestIntegrationEventSink>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("IntegrationTests");

        builder.ConfigureServices(services =>
        {
            ReplaceDbContext(services);
            ReplaceMassTransit(services);
        });
    }

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        await _connection.OpenAsync();
    }

    public new async Task DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }

    public async Task ResetStateAsync()
    {
        IntegrationEventSink.Clear();

        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CardRegistrationDbContext>();
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.EnsureCreatedAsync();
    }

    public async Task<List<MonitoringEvent>> GetMonitoringEventsAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CardRegistrationDbContext>();
        return await dbContext.MonitoringEvents
            .AsNoTracking()
            .OrderBy(monitoringEvent => monitoringEvent.Id)
            .ToListAsync();
    }

    private void ReplaceDbContext(IServiceCollection services)
    {
        services.RemoveAll(typeof(DbContextOptions<CardRegistrationDbContext>));
        services.RemoveAll(typeof(CardRegistrationDbContext));

        services.AddDbContext<CardRegistrationDbContext>(options =>
        {
            options.UseSqlite(_connection ?? throw new InvalidOperationException("SQLite connection was not initialized."));
        });
    }

    private static void ReplaceMassTransit(IServiceCollection services)
    {
        var descriptors = services
            .Where(descriptor =>
                descriptor.ServiceType == typeof(IHostedService) ||
                descriptor.ServiceType.Namespace?.StartsWith("MassTransit", StringComparison.Ordinal) == true ||
                descriptor.ImplementationType?.Namespace?.StartsWith("MassTransit", StringComparison.Ordinal) == true)
            .ToArray();

        foreach (var descriptor in descriptors)
        {
            services.Remove(descriptor);
        }

        services.RemoveAll(typeof(IIntegrationEventPublisher));
        services.AddScoped<IIntegrationEventPublisher, MassTransitIntegrationEventPublisher>();
        services.AddSingleton<TestIntegrationEventSink>();

        services.AddMassTransit(configurationurator =>
        {
            configurationurator.SetKebabCaseEndpointNameFormatter();
            configurationurator.AddConsumer<TestCardRegisteredConsumer>();
            configurationurator.UsingInMemory((context, inMemoryConfigurator) =>
            {
                inMemoryConfigurator.ConfigureEndpoints(context);
            });
        });
    }
}
