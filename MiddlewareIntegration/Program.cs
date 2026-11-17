using MiddlewareIntegration.CanonicalModels.ADT;
using MiddlewareIntegration.Communication;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Engine;
using MiddlewareIntegration.Factories;
using MiddlewareIntegration.Mapping;
using MiddlewareIntegration.Messaging;
using MiddlewareIntegration.Transformers.ADT;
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

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
