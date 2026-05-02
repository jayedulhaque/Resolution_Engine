using DotNetClient.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var aiEngineBaseUrl =
    builder.Configuration["AIEngine:BaseUrl"]
    ?? throw new InvalidOperationException("AIEngine:BaseUrl is not configured.");

builder.Services
    .AddHttpClient<AIEngineService>(client =>
    {
        client.BaseAddress = new Uri(aiEngineBaseUrl);
        client.Timeout = TimeSpan.FromSeconds(60);
    });

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();
