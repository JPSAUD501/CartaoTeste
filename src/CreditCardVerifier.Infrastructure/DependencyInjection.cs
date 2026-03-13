using CreditCardVerifier.Application.Abstractions.Messaging;
using CreditCardVerifier.Application.Abstractions.Persistence;
using CreditCardVerifier.Infrastructure.Messaging;
using CreditCardVerifier.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CreditCardVerifier.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPersistence(configuration);
        services.AddScoped<IIntegrationEventPublisher, MassTransitIntegrationEventPublisher>();
        services.AddMassTransit(configurationurator =>
        {
            configurationurator.SetKebabCaseEndpointNameFormatter();
            configurationurator.AddEntityFrameworkOutbox<CardRegistrationDbContext>(outboxConfigurator =>
            {
                outboxConfigurator.UseSqlServer();
                outboxConfigurator.UseBusOutbox();
            });

            configurationurator.UsingRabbitMq((context, rabbitMqConfigurator) =>
            {
                ConfigureRabbitMqHost(rabbitMqConfigurator, configuration);
                rabbitMqConfigurator.ConfigureEndpoints(context);
            });
        });

        return services;
    }

    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("SqlServer")
            ?? throw new InvalidOperationException("Connection string 'SqlServer' was not configured.");

        services.AddSingleton(TimeProvider.System);

        services.AddDbContext<CardRegistrationDbContext>(options =>
        {
            options.UseSqlServer(connectionString);
        });

        services.AddScoped<ICardRegistrationRepository, CardRegistrationRepository>();
        services.AddScoped<IMonitoringEventRecorder, MonitoringEventRecorder>();

        return services;
    }

    private static void ConfigureRabbitMqHost(IRabbitMqBusFactoryConfigurator configurator, IConfiguration configuration)
    {
        var host = configuration["RabbitMq:Host"] ?? "localhost";
        var username = configuration["RabbitMq:Username"] ?? "guest";
        var password = configuration["RabbitMq:Password"] ?? "guest";
        var virtualHost = configuration["RabbitMq:VirtualHost"] ?? "/";
        var port = int.TryParse(configuration["RabbitMq:Port"], out var parsedPort) ? parsedPort : 5672;
        var encodedVirtualHost = virtualHost == "/" ? string.Empty : virtualHost.TrimStart('/');

        configurator.Host(
            new Uri($"rabbitmq://{host}:{port}/{encodedVirtualHost}"),
            hostConfigurator =>
            {
                hostConfigurator.Username(username);
                hostConfigurator.Password(password);
            });
    }
}
