using RivaAssessment.Middleware;
using RivaAssessment.Repositories;
using RivaAssessment.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register the legacy billing repository
builder.Services.AddSingleton<ILegacyBillingRepository, LegacyBillingRepository>();

// Credit & refill services
builder.Services.AddSingleton<ICreditService, CreditService>();
builder.Services.AddSingleton<ICreditRefillService, CreditRefillService>();
builder.Services.AddHostedService<CreditRefillBackgroundService>();

// Authentication service with explicit timeout configuration
builder.Services.AddSingleton<IAuthenticationService>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<AuthenticationService>>();
    return new AuthenticationService(logger, TimeSpan.FromMinutes(30));
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Riva Assessment API v1");
        c.RoutePrefix = "swagger"; // Swagger UI will be available at /swagger
    });
}

// Register the Credit Enforcement Middleware
app.UseMiddleware<CreditEnforcementMiddleware>();

app.MapControllers();
app.Run();
