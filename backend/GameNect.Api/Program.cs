using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GameNect.Api.Context;
using GameNect.Api.Entities;
using GameNect.Api.Exceptions;
using GameNect.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Inserisci il token JWT."
    });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
});

builder.Services.AddDbContext<GameNectDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

builder.Services.Configure<RouteOptions>(options => { options.LowercaseUrls = true; });

builder.Services.AddControllers();

// Gestione logger 
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Gestione jwt 
var jwtSection = builder.Configuration.GetSection("Jwt");

var issuer = jwtSection["Issuer"]
             ?? throw new InvalidOperationException("Configurazione Jwt:Issuer mancante.");

var audience = jwtSection["Audience"]
               ?? throw new InvalidOperationException("Configurazione Jwt:Audience mancante.");

var signingKey = jwtSection["SigningKey"]
                 ?? throw new InvalidOperationException("Configurazione Jwt:SigningKey mancante.");

if (Encoding.UTF8.GetByteCount(signingKey) < 32)
    throw new InvalidOperationException(
        "Jwt:SigningKey deve contenere almeno 32 byte.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            // Token deve provenire dall'emittente atteso, che deve corrispondere all'Issuer
            ValidateIssuer = true,
            ValidIssuer = issuer,

            // Verifica del token che deve essere destinato all'API corretta, quindi corrispondente ad Audience
            ValidateAudience = true,
            ValidAudience = audience,

            // Verifica del token che deve essere stato firmato da chi possiede la chiave 
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(signingKey)),

            // Rifiuto dei token scaduti
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),

            // Quale claim del token deve trattare come nome dell’utente 
            NameClaimType = "sub"
        };

        opt.MapInboundClaims = false;

        opt.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var userIdValue = context.Principal?
                    .FindFirstValue(JwtRegisteredClaimNames.Sub);

                if (!int.TryParse(userIdValue, out var userId))
                {
                    context.Fail("Token non valido");
                    return;
                }

                var dbContext = context.HttpContext.RequestServices
                    .GetRequiredService<GameNectDbContext>();

                var userExists = await dbContext.Users
                    .AsNoTracking()
                    .AnyAsync(u =>
                        u.UserId == userId &&
                        u.DeletedAt == null);

                if (!userExists)
                    context.Fail("Account non più disponibile");
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<JwtTokenService>(_ =>
    new JwtTokenService(signingKey, issuer, audience));

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IFollowService, FollowService>();
builder.Services.AddScoped<IPostService, PostService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.UseHttpsRedirection();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

app.Run();