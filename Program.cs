using Microsoft.EntityFrameworkCore;
using PM5320Manager.Data;
using PM5320Manager.Services;
using PM5320Manager.Hubs;

var builder = WebApplication.CreateBuilder(args);

// Cấu hình múi giờ cho Vietnam (+7)
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = new System.Globalization.CultureInfo("vi-VN");
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = new System.Globalization.CultureInfo("vi-VN");

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddControllers();
builder.Services.AddSignalR();

// Add DbContext với pool và timeout
builder.Services.AddDbContextPool<ApplicationDbContext>(options =>
{
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection"));
    options.EnableSensitiveDataLogging(false); // Tắt trong production
    options.EnableServiceProviderCaching(true);
    options.EnableDetailedErrors(false); // Tắt trong production
}, poolSize: 64); // Giới hạn connection pool

// Add Session với timeout ngắn hơn
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(20); // Giảm từ 30 xuống 20
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// Add HttpContextAccessor
builder.Services.AddHttpContextAccessor();

// Add Services với Singleton cho services không cần state
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddScoped<IPM5320Service, PM5320Service>();
builder.Services.AddScoped<IEnergyStatisticsService, EnergyStatisticsService>();
builder.Services.AddScoped<IAlarmService, AlarmService>();

// Add Memory Management Services
builder.Services.AddScoped<IMemoryManagerService, MemoryManagerService>();

// Add Background Services
builder.Services.AddHostedService<PM5320RealtimeService>();
builder.Services.AddHostedService<MemoryMonitorService>();

// Thêm Memory Cache
builder.Services.AddMemoryCache(options =>
{
    options.SizeLimit = 100; // Giới hạn 100 entries
    options.CompactionPercentage = 0.25; // Dọn dẹp 25% khi đầy
});

// Thêm Response Caching
builder.Services.AddResponseCaching(options =>
{
    options.MaximumBodySize = 1024 * 1024; // 1MB
    options.UseCaseSensitivePaths = false;
});

// Configure Kestrel limits
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.Limits.MaxConcurrentConnections = 100;
    serverOptions.Limits.MaxConcurrentUpgradedConnections = 100;
    serverOptions.Limits.MaxRequestBodySize = 10 * 1024 * 1024; // 10MB
    serverOptions.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(2);
    serverOptions.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(1);
});

// Add Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Version = "v1",
        Title = "PM5320 Manager API",
        Description = "API để quản lý thiết bị PM5320 và dữ liệu đọc",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "PM5320 Manager",
            Email = "support@pm5320manager.com"
        }
    });

    // Enable XML comments
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }
});

// Add logging với giới hạn
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Giới hạn log level trong production
if (builder.Environment.IsProduction())
{
    builder.Logging.SetMinimumLevel(LogLevel.Warning);
}

var app = builder.Build();

// Ensure database is created and seeded
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await context.Database.EnsureCreatedAsync();
    
    // Seed initial data
    await DataSeeder.SeedDataAsync(context);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
    
    // Thêm Response Caching trong production
    app.UseResponseCaching();
}

// Enable Swagger in both Development and Production
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "PM5320 Manager API V1");
    c.RoutePrefix = "swagger";
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Add Session middleware
app.UseSession();

app.UseAuthorization();

// Redirect root to Dashboard
app.MapGet("/", context =>
{
    context.Response.Redirect("/Dashboard");
    return Task.CompletedTask;
});

app.MapRazorPages();
app.MapControllers();
app.MapHub<PM5320Hub>("/pm5320hub");

await app.RunAsync(); 