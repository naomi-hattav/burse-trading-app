using System.Text.Json.Serialization;
using Burse.Application.Interfaces;
using Burse.Application.Services;
using Burse.Infrastructure.BackgroundServices;
using Burse.Infrastructure.Data;
using Burse.Infrastructure.State;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Burse Trading API",
        Version = "v1",
        Description = "A simple trading exchange API built with Clean Architecture."
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularClient", policy =>
    {
        policy.WithOrigins(
                "http://localhost:4200",
                "https://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.Configure<BurseDataOptions>(builder.Configuration.GetSection(BurseDataOptions.SectionName));
builder.Services.Configure<PriceUpdateOptions>(builder.Configuration.GetSection(PriceUpdateOptions.SectionName));

builder.Services.AddSingleton<IBurseDataLoader, JsonBurseDataLoader>();
builder.Services.AddSingleton<IExchangeStore, InMemoryExchangeStore>();
builder.Services.AddScoped<IMarketService, MarketService>();
builder.Services.AddScoped<ITraderService, TraderService>();
builder.Services.AddScoped<ITradingService, TradingService>();
builder.Services.AddHostedService<PriceUpdateBackgroundService>();

builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler(exceptionApp =>
{
    exceptionApp.Run(async context =>
    {
        var exception = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
        var (statusCode, title) = exception switch
        {
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Resource not found"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Invalid request"),
            InvalidOperationException => (StatusCodes.Status409Conflict, "Business rule violation"),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error")
        };

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var problem = Results.Problem(
            title: title,
            detail: exception?.Message,
            statusCode: statusCode);

        await problem.ExecuteAsync(context);
    });
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AngularClient");
app.MapControllers();

app.Run();
