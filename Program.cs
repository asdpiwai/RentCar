using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Rentcar.Data;
using System.Security.Cryptography.Xml;
using System.Text;



var builder = WebApplication.CreateBuilder(args);

var issuer = builder.Configuration["Jwt:Issuer"];
var audience = builder.Configuration["Jwt:Audience"];
var isExpiresMinutesValid = int.TryParse(builder.Configuration["Jwt:ExpiresMinutes"], out int expiresMinutes);
var key = builder.Configuration["Jwt:Key"];

if (string.IsNullOrWhiteSpace(issuer)) throw new InvalidOperationException("Jwt:Issuer не задан");
if (string.IsNullOrWhiteSpace(audience)) throw new InvalidOperationException("Jwt:Audience не задан");
if (!isExpiresMinutesValid) throw new InvalidOperationException("Jwt:ExpiresMinutes не задан");
if (expiresMinutes <= 0) throw new InvalidOperationException("Jwt:ExpiresMinutes должен быть строго больше 0");
if (string.IsNullOrWhiteSpace(key)) throw new InvalidOperationException("Jwt:Key не задан");

builder.Services.AddDbContext<RentcarDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
    {
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
        });
        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                     Reference = new OpenApiReference
                     {
                         Type = ReferenceType.SecurityScheme,
                         Id = "Bearer"
                     }
                },
                Array.Empty<string>()
            }
        });
    });
builder.Services.AddControllers();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        };
    });
builder.Services.AddAuthorization(); 

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();


app.Run();