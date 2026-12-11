using GameServerApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Le frontend appelle http://localhost:5000/api
builder.WebHost.UseUrls("http://localhost:5000");

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Configuration de la BDD SQLite
builder.Services.AddDbContext<BDDContext>(options =>
    options.UseSqlite("Data Source=BDD.db"));

// Configuration du PasswordHasher
builder.Services.AddScoped<PasswordHasher<User>>();

// HttpClient pour récupérer items.json
builder.Services.AddHttpClient();

// CORS : autorise le frontend https://csharp.nouvet.fr
const string FrontendCorsPolicy = "Frontend";
builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy =>
        policy.WithOrigins("https://csharp.nouvet.fr")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseCors(FrontendCorsPolicy);

app.MapControllers();

app.Run();
