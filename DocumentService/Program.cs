using DocumentService;
using DocumentService.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using System.Text.Encodings.Web;

try
{
    Console.WriteLine("[INFO] Начало инициализации...");

    var builder = WebApplication.CreateBuilder(args);

    // Логирование
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole();
    builder.Logging.SetMinimumLevel(LogLevel.Information);

    Console.WriteLine("[INFO] Builder создан");

    // DateTime для PostgreSQL
    AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
    Console.WriteLine("[INFO] Npgsql timestamp behavior установлен");

    // База данных
    var connectionString = builder.Configuration.GetConnectionString("DocumentContext");
    Console.WriteLine($"[INFO] Строка подключения: {connectionString}");

    builder.Services.AddDbContext<DocumentContext>(options =>
    {
        options.UseNpgsql(connectionString);
        options.EnableSensitiveDataLogging(); 
        options.LogTo(Console.WriteLine, LogLevel.Warning);
    });
    Console.WriteLine("[INFO] DbContext зарегистрирован");

    // Сервисы
    builder.Services.AddScoped<IDocumentService, DocumentServiceScr>();
    builder.Services.AddScoped<ISpecificationService, SpecificationsServiceSrc>();
    Console.WriteLine("[INFO] Сервисы зарегистрированы");

    // Контроллеры
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
            options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
            options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        });
    Console.WriteLine("[INFO] Контроллеры зарегистрированы");

    // Swagger
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
    Console.WriteLine("[INFO] Swagger зарегистрирован");

    // CORS
    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
            policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
    });
    Console.WriteLine("[INFO] CORS зарегистрирован");

    var app = builder.Build();
    Console.WriteLine("[INFO] App построен (builder.Build())");

    // Глобальная обработка ошибок
    app.UseExceptionHandler(errorApp =>
    {
        errorApp.Run(async context =>
        {
            context.Response.StatusCode = 500;
            context.Response.ContentType = "application/json";

            var exceptionHandlerFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
            if (exceptionHandlerFeature != null)
            {
                Console.WriteLine($"[ERROR] Необработанное исключение: {exceptionHandlerFeature.Error.Message}");
                Console.WriteLine($"[STACK] {exceptionHandlerFeature.Error.StackTrace}");

                await context.Response.WriteAsJsonAsync(new
                {
                    error = "Внутренняя ошибка сервера",
                    message = exceptionHandlerFeature.Error.Message
                });
            }
        });
    });
    Console.WriteLine("[INFO] Exception handler настроен");

    // Тест подключения к БД
    Console.WriteLine("[INFO] Проверка подключения к базе данных...");
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<DocumentContext>();
        await dbContext.Database.CanConnectAsync();
        Console.WriteLine("[SUCCESS] Подключение к базе данных установлено!");
    }

    // Middleware
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
        Console.WriteLine("[INFO] Swagger включён (Development mode)");
    }

    app.UseHttpsRedirection();
    Console.WriteLine("[INFO] HTTPS редирект включён");

    app.UseCors();
    Console.WriteLine("[INFO] CORS включён");

    app.UseAuthorization();
    Console.WriteLine("[INFO] Authorization включён");

    app.MapControllers();
    Console.WriteLine("[INFO] Контроллеры замаплены");

    Console.WriteLine("[INFO] API запускается на https://localhost:7248");

    await app.RunAsync();

    Console.WriteLine("[INFO] API остановлен нормально");
}
catch (Exception ex)
{
    Console.WriteLine($"[CRITICAL] Критическая ошибка: {ex.GetType().Name}");
    Console.WriteLine($"[MESSAGE] {ex.Message}");
    Console.WriteLine($"[STACK TRACE]");
    Console.WriteLine(ex.StackTrace);

    if (ex.InnerException != null)
    {
        Console.WriteLine($"[INNER EXCEPTION] {ex.InnerException.Message}");
        Console.WriteLine(ex.InnerException.StackTrace);
    }

    Console.WriteLine("\nНажмите любую клавишу для выхода...");
    Console.ReadKey();
    Environment.Exit(-1);
}
