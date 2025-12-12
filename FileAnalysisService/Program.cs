// ============================================================================
// FileAnalysisService/Program.cs
// ============================================================================

using Microsoft.EntityFrameworkCore;
using FileAnalysisService.Data;
using FileAnalysisService.Services;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Регистрация сервисов
builder.Services.AddControllers();
builder.Services.AddHttpClient();

// Entity Framework Core с SQLite
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Data Source=analysis.db";

builder.Services.AddDbContext<AnalysisDbContext>(options =>
    options.UseSqlite(connectionString)
);

// Регистрация PlagiarismAnalyzer в DI контейнер
builder.Services.AddScoped<PlagiarismAnalyzer>();

// Swagger/OpenAPI
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "File Analysis Service",
        Version = "v1.0",
        Description = "Сервис для анализа плагиата в работах студентов"
    });
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Инициализация БД
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AnalysisDbContext>();
    dbContext.Database.EnsureCreated();
    app.Logger.LogInformation("Database initialized successfully");
}

    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "File Analysis Service v1");
        c.RoutePrefix = "swagger";
    });


app.UseCors("AllowAll");
app.UseRouting();
app.MapControllers();

app.Run("http://0.0.0.0:5102");
