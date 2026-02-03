using DotNetEnv;

using FindThatBook.Services;


// Load .env file
Env.Load();
var builder = WebApplication.CreateBuilder(args);
builder.Configuration
    .AddEnvironmentVariables();




// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "Find That Book API",
        Version = "v1",
        Description = "..."
    });
});

// Register HttpClients for external services
builder.Services.AddHttpClient<IOpenLibraryService, OpenLibraryService>();
builder.Services.AddHttpClient<IGeminiService, GeminiService>();
builder.Services.AddHttpClient<IDeepSeekService, DeepSeekService>();

builder.Services.AddScoped<IOpenLibraryService, OpenLibraryService>();

// Register AI Services as IAiSearchService
builder.Services.AddScoped<IAiSearchService, GeminiService>();
builder.Services.AddScoped<IAiSearchService, DeepSeekService>();
builder.Services.AddScoped<IAiSearchService, OpenIAService>();
builder.Services.AddScoped<IAiSearchService, OllamaService>();

// Also keep original interfaces if needed for backward compatibility or specific injection
builder.Services.AddScoped<IGeminiService, GeminiService>();
builder.Services.AddScoped<IDeepSeekService, DeepSeekService>();
builder.Services.AddScoped<IOpenIAService, OpenIAService>();
builder.Services.AddScoped<IOllamaService, OllamaService>();

builder.Services.AddScoped<IAiSearchOrchestrator, AiSearchOrchestrator>();

builder.Services.AddSingleton<SmartComponents.LocalEmbeddings.LocalEmbedder>();
builder.Services.AddScoped<IEmbeddingsService, EmbeddingsService>();
builder.Services.AddSingleton<IMarkovChainService, MarkovChainService>();

var settings = new Nest.ConnectionSettings(new Uri("http://localhost:9200"))
    .DefaultIndex("books_authors_autocomplete_0.0.0");
var client = new Nest.ElasticClient(settings);
builder.Services.AddSingleton<Nest.IElasticClient>(client);


// Register application services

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

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Find That Book v1");
        c.RoutePrefix = string.Empty; // Swagger UI at root
    });
}

//app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

app.Run();
