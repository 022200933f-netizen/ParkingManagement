using Microsoft.EntityFrameworkCore;
using ParkingManagement.Application.Handlers;
using ParkingManagement.Infrastructure.Data;
using RabbitMQ.Client;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// ==================== CONFIGURACIÓN DE SERVICIOS ====================

// 1. Entity Framework Core + MySQL (Pomelo)
builder.Services.AddDbContext<ParkingDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    var serverVersion = new MySqlServerVersion(new Version(8, 0, 36)); // Cambia según tu versión de MySQL

    options.UseMySql(connectionString, serverVersion, mySqlOptions =>
    {
        mySqlOptions.EnableRetryOnFailure();
    });
});

// ==================== RabbitMQ (versión 7 - asíncrona) ====================
builder.Services.AddSingleton<IConnectionFactory>(sp =>
{
    return new ConnectionFactory()
    {
        HostName = builder.Configuration["RabbitMQ:Host"] ?? "localhost",
        Port = builder.Configuration.GetValue<int>("RabbitMQ:Port", 5672),
        UserName = builder.Configuration["RabbitMQ:Username"] ?? "guest",
        Password = builder.Configuration["RabbitMQ:Password"] ?? "guest"
    };
});

// Nota: No registramos IConnection como Singleton porque en v7 es mejor crearlo bajo demanda o usar un Hosted Service.
// Por simplicidad del proyecto, crearemos la conexión dentro del Handler.
// 3. Handlers
builder.Services.AddScoped<CreateReservationHandler>();

// 4. Controllers + Swagger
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

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// ==================== Crear/Actualizar Base de Datos ====================

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<ParkingDbContext>();
    context.Database.Migrate();   // Crea tablas automáticamente
}

app.Run();