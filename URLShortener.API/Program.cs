using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;
using UrlShortener.Api.Domain;
using UrlShortener.Api.Middleware;
using UrlShortener.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

// AddControllers().AddJsonOptions() выше настраивает только реальную
// (де)сериализацию контроллеров (Microsoft.AspNetCore.Mvc.JsonOptions).
// Генератор схемы OpenAPI (AddOpenApi ниже) читает настройки из ДРУГОГО
// набора опций (Microsoft.AspNetCore.Http.Json.JsonOptions) — без этого
// блока Swagger показывал бы camelCase-примеры (longUrl), которые реально
// API не принимает (ждёт long_url) — ровно так и произошло на практике.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IRandomSlugGenerator, RandomSlugGenerator>();
builder.Services.AddScoped<LinkService>();
builder.Services.AddScoped<ClickTrackingService>();
builder.Services.AddScoped<StatsService>();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "UrlShortener.Api v1"));
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
