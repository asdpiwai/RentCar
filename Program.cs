using Microsoft.EntityFrameworkCore;
using Rentcar.Data;
using Rentcar.Models.Entities;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<RentcarDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();


var issuer = builder.Configuration["Jwt:Issuer"];
var audience = builder.Configuration["Jwt:Audience"];
var isExpiresMinutesValid = int.TryParse(builder.Configuration["Jwt:ExpiresMinutes"], out int expiresMinutes);
if (issuer is null) throw new Exception("Текст ошибки");
if (audience is null) throw new Exception("Текст ошибки");
if (!isExpiresMinutesValid) throw new Exception("Текст ошибки");


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();


app.Run();