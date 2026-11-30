using AutoSzerelo.Api;
using AutoSzerelo.Api.Repositories;
using AutoSzerelo.Api.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog(options => options
    .MinimumLevel.Information()
    .WriteTo.File("logs/logs.txt")
    .WriteTo.Console());

builder.Services.AddControllers();
// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("AutoSzereloDb")));

builder.Services.AddScoped<IUgyfelRepository, UgyfelRepository>();
builder.Services.AddScoped<IUgyfelService, UgyfelService>();
builder.Services.AddScoped<IMunkaRepository, MunkaRepository>();
builder.Services.AddScoped<IMunkaService, MunkaService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("BlazorApp", policy =>
    {
        policy.WithOrigins("http://localhost:5105", "https://localhost:7296");
        policy.AllowAnyHeader();
        policy.AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseExceptionHandler("/error");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseCors("BlazorApp");
}

app.UseSwagger();
app.UseSwaggerUI();
 
app.UseAuthorization();

app.MapControllers();

app.Run();
