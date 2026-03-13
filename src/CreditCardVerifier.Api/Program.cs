using System.Text.Json.Serialization;
using CreditCardVerifier.Api.Dashboard;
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
    .AddMvcOptions(options =>
    {
        options.Filters.Add<InvalidModelStateMonitoringFilter>();
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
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
builder.Services.AddSignalR();
builder.Services.AddScoped<DashboardDataService>();
builder.Services.AddTransient<CardRequestMonitoringMiddleware>();
builder.Services.AddSingleton<InvalidModelStateMonitoringFilter>();
builder.Services.AddHostedService<MonitoringBroadcastService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStaticFiles();
app.UseMiddleware<CardRequestMonitoringMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapHub<MonitoringHub>("/hubs/monitoring");
app.MapGet(
    "/dashboard",
    async context =>
    {
        var filePath = Path.Combine(context.RequestServices.GetRequiredService<IWebHostEnvironment>().WebRootPath, "dashboard", "index.html");
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.SendFileAsync(filePath);
    });

await app.Services.ApplyMigrationsAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();

public partial class Program;
