using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Services.ADT;
using MiddlewareIntegration.Transformers;
using MiddlewareIntegration.Transformers.ADT;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();


builder.Services.AddHttpClient();

builder.Services.AddScoped<IJsonToHl7Transformer<IntegrationRequestDto>, AdtA01Transformer>();

builder.Services.AddScoped<IAdtATransformer, AdtTransformerSelector>();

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
