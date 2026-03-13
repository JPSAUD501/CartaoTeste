using CreditCardVerifier.Consumer.Consumers;
using CreditCardVerifier.Infrastructure;
using CreditCardVerifier.Infrastructure.Persistence;
using MassTransit;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddMassTransit(configurationurator =>
{
    configurationurator.SetKebabCaseEndpointNameFormatter();
    configurationurator.AddConsumer<CardRegisteredIntegrationEventConsumer>();
    configurationurator.UsingRabbitMq((context, rabbitMqConfigurator) =>
    {
        var host = builder.Configuration["RabbitMq:Host"] ?? "localhost";
        var username = builder.Configuration["RabbitMq:Username"] ?? "guest";
        var password = builder.Configuration["RabbitMq:Password"] ?? "guest";
        var virtualHost = builder.Configuration["RabbitMq:VirtualHost"] ?? "/";
        var port = int.TryParse(builder.Configuration["RabbitMq:Port"], out var parsedPort) ? parsedPort : 5672;
        var encodedVirtualHost = virtualHost == "/" ? string.Empty : virtualHost.TrimStart('/');

        rabbitMqConfigurator.Host(
            new Uri($"rabbitmq://{host}:{port}/{encodedVirtualHost}"),
            hostConfigurator =>
            {
                hostConfigurator.Username(username);
                hostConfigurator.Password(password);
            });

        rabbitMqConfigurator.ConfigureEndpoints(context);
    });
});

using var host = builder.Build();
await host.Services.ApplyMigrationsAsync(host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping);
await host.RunAsync();
