using System.Text.Json.Serialization;
using CreditCardVerifier.Api.Infrastructure;
using CreditCardVerifier.Application.Common;
using CreditCardVerifier.Infrastructure;
using CreditCardVerifier.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var problemDetails = new ValidationProblemDetails(context.ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Dados da requisicao invalidos.",
            Detail = "Revise os campos informados e tente novamente."
        };

        return new BadRequestObjectResult(problemDetails);
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Credit Card Verifier API",
        Version = "v1",
        Description = "API REST para validacao de cartao, persistencia e emissao de evento de cadastro."
    });
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

await app.Services.ApplyMigrationsAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();

public partial class Program;
