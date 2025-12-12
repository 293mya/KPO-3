// ============================================================================
// APIGateway/Program.cs
// ============================================================================

using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Регистрация сервисов
builder.Services.AddControllers();
builder.Services.AddHttpClient();

// Swagger/OpenAPI
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Plagiarism Checker - API Gateway",
        Version = "v1.0",
        Description = "Центральный шлюз для управления микросервисами проверки плагиата",
        Contact = new OpenApiContact
        {
            Name = "Support Team",
            Email = "maya@plagiarism-checker.lru"
        }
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


    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Plagiarism Checker API v1");
        c.RoutePrefix = string.Empty;
    });


app.UseCors("AllowAll");
app.UseRouting();
app.MapControllers();

app.Run("http://0.0.0.0:5100");
