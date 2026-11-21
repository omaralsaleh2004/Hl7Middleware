using Microsoft.AspNetCore.SignalR.Protocol;
using Microsoft.EntityFrameworkCore;
using MiddlewareIntegration.CanonicalModels.ADT;
using MiddlewareIntegration.Communication;
using MiddlewareIntegration.Data;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Engine;
using MiddlewareIntegration.Factories;
using MiddlewareIntegration.Mapping;
using MiddlewareIntegration.Messaging;
using MiddlewareIntegration.Services;
using MiddlewareIntegration.Transformers.ADT;
using MiddlewareIntegration.Transformers.HL7ToCanonical.ADT;
using MiddlewareIntegration.Transformers.Hl7ToJson;
using MiddlewareIntegration.Transformers.Hl7ToJson.ADT;
using MiddlewareIntegration.Transformers.Interfaces;
using MiddlewareIntegration.Transformers.JsonToHl7;
using System.Text.Json;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<DataContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

builder.Services.AddHttpClient();

builder.Services.AddScoped<IJsonToHl7Transformer,
    AdtA01ToHl7Transformer>();


builder.Services.AddScoped<IHl7ToJsonTransformer,
   AdtA01ToJsonTransformer>();

builder.Services.AddScoped<IHl7ToJsonTransformer, AdtA04ToJsonTransformer>();

builder.Services.AddScoped<
    IJsonToHl7Transformer,
    AdtA04ToHl7Transformer>();

builder.Services.AddScoped<IJsonToHl7Transformer, AdtA02ToHl7Transformer>();

builder.Services.AddScoped<IHl7ToJsonTransformer, AdtA02ToJsonTransformer>();

builder.Services.AddScoped<IJsonToHl7Transformer, AdtA03ToHl7Transformer>();

builder.Services.AddScoped<
    IJsonToHl7Transformer,
    AdtA08ToHl7Transformer>();

builder.Services.AddScoped<IHl7ToJsonTransformer, AdtA08ToJsonTransformer>();

builder.Services.AddScoped<
    IHl7ToJsonTransformer,
    AdtA03ToJsonTransformer>();

builder.Services.AddScoped<IJsonToHl7Transformer, AdtA06ToHl7Transformer>();

builder.Services.AddScoped<IHl7ToJsonTransformer, AdtA06ToJsonTransformer>();

builder.Services.AddScoped<IHl7ToJsonTransformer, AdtA07ToJsonTransformer>();

builder.Services.AddScoped<IJsonToHl7Transformer, AdtA11ToHl7Transformer>();
builder.Services.AddScoped<IHl7ToJsonTransformer, AdtA11ToJsonTransformer>();

builder.Services.AddScoped<IHl7ToJsonTransformer, AdtA12ToJsonTransformer>();

builder.Services.AddScoped<IJsonToHl7Transformer, AdtA13ToHl7Transformer>();

builder.Services.AddScoped<
    IHl7ToJsonTransformer,
    AdtA13ToJsonTransformer>();

builder.Services.AddScoped<
    IJsonToHl7Transformer,
    AdtA07ToHl7Transformer>();

builder.Services.AddScoped<
    IJsonToHl7Transformer,
    AdtA12ToHl7Transformer>();

builder.Services.AddScoped<MessageRouter>();

builder.Services.AddScoped<IntegrationEngine>();

builder.Services.AddHttpClient<IntegrationSender>();
builder.Services.AddScoped<AdtAckTransformer>();
builder.Services.AddScoped<Hl7AckFactory>();

builder.Services.AddSingleton<RabbitMqConnection>();
builder.Services.AddSingleton<RabbitMqPublisher>();

builder.Services.AddScoped<JsonMappingEngine>();
builder.Services.AddScoped<MappingConfigurationLoader>();

// HL7 → Canonical
builder.Services.AddScoped<
    IHl7ToCanonicalTransformer,
    AdtA04ToCanonicalTransformer>();

builder.Services.AddScoped<
    IHl7ToCanonicalTransformer,
    AdtA01ToCanonicalTransformer>();

builder.Services.AddScoped<
    IHl7ToCanonicalTransformer,
    AdtA02ToCanonicalTransformer>();

builder.Services.AddScoped<
    IHl7ToCanonicalTransformer,
    AdtA03ToCanonicalTransformer>();

builder.Services.AddScoped<
    IHl7ToCanonicalTransformer,
    AdtA06ToCanonicalTransformer>();

builder.Services.AddScoped<
    IHl7ToCanonicalTransformer,
    AdtA07ToCanonicalTransformer>();

builder.Services.AddScoped<
    IHl7ToCanonicalTransformer,
    AdtA08ToCanonicalTransformer>();

builder.Services.AddScoped<
    IHl7ToCanonicalTransformer,
    AdtA11ToCanonicalTransformer>();

builder.Services.AddScoped<
    IHl7ToCanonicalTransformer,
    AdtA12ToCanonicalTransformer>();

builder.Services.AddScoped<
    IHl7ToCanonicalTransformer,
    AdtA13ToCanonicalTransformer>();

builder.Services.AddScoped<IntegrationAuditService>();
builder.Services.AddHostedService<IntegrationConfirmationConsumer>();
var app = builder.Build();



// After builder.Build()
// Temporary HL7 → Canonical → JSON test
using var scope = app.Services.CreateScope();

var router = scope.ServiceProvider
    .GetRequiredService<MessageRouter>();

var jsonEngine = scope.ServiceProvider
    .GetRequiredService<JsonMappingEngine>();

var configurationLoader = scope.ServiceProvider
    .GetRequiredService<MappingConfigurationLoader>();

string hl7Message = @"MSH|^~\&|HospitalA|JUST|Middleware|JUST|20261118200000||ADT^A13|MSG-ADT-A13-TEST-001|P|2.5.1
EVN|A13|20261118200000
PID|1||PAT-10001^^^HospitalA^MR
PV1|1|I|CARD^101^B12^JUST||||12345^Doctor^Ahmed||||||||||||VISIT-10001";
var canonical = router.TransformHl7ToCanonical(hl7Message);

var configuration = configurationLoader.Load(
    Path.Combine(
        app.Environment.ContentRootPath,
        "Mapping",
        "Configurations",
        "System1AdtA04OutboundMapping.json"));

var json = router.TransformHl7ToJson("System1", hl7Message);

Console.WriteLine("Outbound JSON:");

Console.WriteLine(
    JsonSerializer.Serialize(
        json,
        new JsonSerializerOptions
        {
            WriteIndented = true
        }));
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
