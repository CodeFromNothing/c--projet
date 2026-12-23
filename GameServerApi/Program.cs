using System.Text;
using GameServerApi.Middlewares;
using GameServerApi.Models;
using GameServerApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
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

// Génération des tokens JWT
builder.Services.AddScoped<JwtService>();

// Services métier : toute la logique et les accès à la BDD
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<GameService>();
builder.Services.AddScoped<InventoryService>();

// Validation des tokens JWT : même clé, émetteur et audience que JwtService
string jwtKey = builder.Configuration["JWTKey"]
    ?? throw new InvalidOperationException("La variable de configuration JWTKey est manquante.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = JwtService.ISSUER,
            ValidateAudience = true,
            ValidAudience = JwtService.AUDIENCE,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
builder.Services.AddAuthorization();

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

// L'ordre compte : CORS d'abord (pour que les réponses d'erreur aient les en-têtes CORS),
// puis le middleware d'erreurs (attrape les exceptions de tout ce qui suit),
// puis authentification (lit le token), puis autorisation (vérifie l'accès)
app.UseCors(FrontendCorsPolicy);
app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
