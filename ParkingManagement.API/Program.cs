using Microsoft.EntityFrameworkCore;
using ParkingManagement.Infrastructure.Data;
using ParkingManagement.Infrastructure.Services;
using ParkingManagement.Infrastructure.BackgroundServices;
using RabbitMQ.Client;
using System.Reflection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

var builder = WebApplication.CreateBuilder(args);

// ==================== CONFIGURACIÓN DE SERVICIOS ====================

// 1. Entity Framework Core + MySQL (Pomelo)
builder.Services.AddDbContext<ParkingDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    var serverVersion = new MySqlServerVersion(new Version(8, 0, 36));

    options.UseMySql(connectionString, serverVersion, mySqlOptions =>
    {
        mySqlOptions.EnableRetryOnFailure(
            maxRetryCount: 10,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null);
    });
});

// 2. RabbitMQ Connection Factory
builder.Services.AddSingleton<IConnectionFactory>(sp =>
{
    return new ConnectionFactory()
    {
        HostName = builder.Configuration["RabbitMQ:Host"] ?? "localhost",
        Port = builder.Configuration.GetValue<int>("RabbitMQ:Port", 5672),
        UserName = builder.Configuration["RabbitMQ:Username"] ?? "admin",
        Password = builder.Configuration["RabbitMQ:Password"] ?? "admin"
    };
});

// 3. Infraestructura y Servicios de Dominio
builder.Services.AddSingleton<IRabbitMQPersistentConnection, RabbitMQPersistentConnection>();
builder.Services.AddScoped<ParkingManagement.Domain.Services.IParkingDomainService, ParkingManagement.Infrastructure.Services.ParkingDomainService>();

// 4. MediatR (CQRS)
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));

// 5. Background Services
builder.Services.AddHostedService<OutboxProcessor>();
builder.Services.AddHostedService<ReservationConsumer>();

// 6. Observabilidad con OpenTelemetry + Prometheus
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService(
        serviceName: "ParkingManagement.API",
        serviceVersion: Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0"))
    .WithMetrics(metrics =>
    {
        metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddRuntimeInstrumentation()
            .AddProcessInstrumentation()
            .AddPrometheusExporter();
    });

// 7. Controllers + Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Parking Management API", Version = "v1" });
});

var app = builder.Build();

// ==================== PIPELINE ====================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// En Docker solemos desactivar HttpsRedirection si el terminador SSL está fuera
// app.UseHttpsRedirection(); 

app.UseRouting();
app.UseAuthorization();
app.MapControllers();
app.MapPrometheusScrapingEndpoint("/metrics");

// ==================== Crear/Actualizar Base de Datos con Retries ====================

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    var context = services.GetRequiredService<ParkingDbContext>();

    int retries = 10;
    while (retries > 0)
    {
        try
        {
            logger.LogInformation("Intentando aplicar migraciones... (Intentos restantes: {Retries})", retries);
            context.Database.Migrate();
            logger.LogInformation("Migraciones aplicadas exitosamente.");
            break;
        }
        catch (Exception ex)
        {
            retries--;
            logger.LogWarning(ex, "Error al aplicar migraciones. Reintentando en 5 segundos...");
            Thread.Sleep(5000);
            if (retries == 0)
            {
                logger.LogCritical(ex, "No se pudieron aplicar las migraciones tras múltiples intentos. La aplicación podría fallar.");
                // No lanzamos excepción para que el contenedor no entre en crash loop infinito, 
                // pero la API fallará en runtime si la DB no está lista.
            }
        }
    }
}

app.Run();
