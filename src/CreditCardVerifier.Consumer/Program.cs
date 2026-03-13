using CreditCardVerifier.Consumer.Consumers;
using MassTransit;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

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

await builder.Build().RunAsync();
