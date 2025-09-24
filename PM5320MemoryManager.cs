using System.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace PM5320Manager.Services
{
    /// <summary>
    /// Service quản lý memory và performance cho ứng dụng PM5320
    /// </summary>
    public interface IMemoryManagerService
    {
        Task<bool> CheckMemoryPressureAsync();
        Task CleanupOldDataAsync();
        Task ForceGarbageCollectionAsync();
        MemoryInfo GetMemoryInfo();
    }

    public class MemoryInfo
    {
        public long TotalMemoryMB { get; set; }
        public long UsedMemoryMB { get; set; }
        public double UsagePercentage { get; set; }
        public long Gen0Collections { get; set; }
        public long Gen1Collections { get; set; }
        public long Gen2Collections { get; set; }
        public bool IsHighPressure { get; set; }
        public DateTime LastCleanup { get; set; }
    }

    public class MemoryManagerService : IMemoryManagerService
    {
        private readonly ILogger<MemoryManagerService> _logger;
        private readonly IConfiguration _configuration;
        private readonly IServiceScopeFactory _scopeFactory;
        private DateTime _lastCleanup = DateTime.Now;
        private long _memoryThreshold;

        public MemoryManagerService(
            ILogger<MemoryManagerService> logger,
            IConfiguration configuration,
            IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _configuration = configuration;
            _scopeFactory = scopeFactory;
            _memoryThreshold = _configuration.GetValue<long>("MemoryManagement:MemoryThresholdMB", 400) * 1024 * 1024;
        }

        public async Task<bool> CheckMemoryPressureAsync()
        {
            try
            {
                var currentMemory = GC.GetTotalMemory(false);
                var isHighPressure = currentMemory > _memoryThreshold;

                if (isHighPressure)
                {
                    _logger.LogWarning($"High memory pressure detected: {currentMemory / 1024 / 1024}MB");
                    
                    // Trigger cleanup nếu cần
                    var lastCleanupMinutes = (DateTime.Now - _lastCleanup).TotalMinutes;
                    var cleanupInterval = _configuration.GetValue<int>("MemoryManagement:ForceGCIntervalMinutes", 5);
                    
                    if (lastCleanupMinutes > cleanupInterval)
                    {
                        await ForceGarbageCollectionAsync();
                        await CleanupOldDataAsync();
                    }
                }

                return isHighPressure;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking memory pressure");
                return false;
            }
        }

        public async Task CleanupOldDataAsync()
        {
            try
            {
                _logger.LogInformation("Starting database cleanup...");

                using var scope = _scopeFactory.CreateScope();
                using var context = scope.ServiceProvider.GetRequiredService<Data.ApplicationDbContext>();

                var cleanupDays = _configuration.GetValue<int>("PM5320Settings:DatabaseCleanupDays", 30);
                var cutoffDate = DateTime.Now.AddDays(-cleanupDays);

                // Xóa device readings cũ
                var oldReadings = context.DeviceReadings
                    .Where(r => r.ReadingTime < cutoffDate);

                var deletedCount = await oldReadings.CountAsync();
                
                if (deletedCount > 0)
                {
                    context.DeviceReadings.RemoveRange(oldReadings);
                    await context.SaveChangesAsync();
                    _logger.LogInformation($"Cleaned up {deletedCount} old device readings");
                }

                // Xóa alarms đã clear cũ (Status = "Cleared")
                var oldAlarms = context.Alarms
                    .Where(a => a.Status == "Cleared" && a.ClearedAt.HasValue && a.ClearedAt < cutoffDate);

                var deletedAlarms = await oldAlarms.CountAsync();
                
                if (deletedAlarms > 0)
                {
                    context.Alarms.RemoveRange(oldAlarms);
                    await context.SaveChangesAsync();
                    _logger.LogInformation($"Cleaned up {deletedAlarms} old cleared alarms");
                }

                _lastCleanup = DateTime.Now;
                _logger.LogInformation("Database cleanup completed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during database cleanup");
            }
        }

        public async Task ForceGarbageCollectionAsync()
        {
            try
            {
                _logger.LogInformation("Forcing garbage collection...");
                
                var beforeMemory = GC.GetTotalMemory(false);
                
                // Force full GC
                GC.Collect(2, GCCollectionMode.Forced);
                GC.WaitForPendingFinalizers();
                GC.Collect(2, GCCollectionMode.Forced);
                
                var afterMemory = GC.GetTotalMemory(true);
                var freedMemory = (beforeMemory - afterMemory) / 1024 / 1024;
                
                _logger.LogInformation($"GC completed. Freed {freedMemory}MB memory");
                
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during garbage collection");
            }
        }

        public MemoryInfo GetMemoryInfo()
        {
            try
            {
                var totalMemory = GC.GetTotalMemory(false);
                var process = Process.GetCurrentProcess();
                var workingSet = process.WorkingSet64;

                return new MemoryInfo
                {
                    TotalMemoryMB = totalMemory / 1024 / 1024,
                    UsedMemoryMB = workingSet / 1024 / 1024,
                    UsagePercentage = (double)totalMemory / _memoryThreshold * 100,
                    Gen0Collections = GC.CollectionCount(0),
                    Gen1Collections = GC.CollectionCount(1),
                    Gen2Collections = GC.CollectionCount(2),
                    IsHighPressure = totalMemory > _memoryThreshold,
                    LastCleanup = _lastCleanup
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting memory info");
                return new MemoryInfo();
            }
        }
    }

    /// <summary>
    /// Background service để monitor và quản lý memory
    /// </summary>
    public class MemoryMonitorService : BackgroundService
    {
        private readonly ILogger<MemoryMonitorService> _logger;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(10); // Tăng từ 2 phút lên 10 phút

        public MemoryMonitorService(
            ILogger<MemoryMonitorService> logger,
            IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Memory Monitor Service started (low frequency mode)");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // Chỉ check khi thực sự cần thiết
                    var currentMemory = GC.GetTotalMemory(false);
                    if (currentMemory > 400 * 1024 * 1024) // Chỉ check detail khi > 400MB
                    {
                        using var scope = _scopeFactory.CreateScope();
                        var memoryManager = scope.ServiceProvider.GetRequiredService<IMemoryManagerService>();
                        
                        var isHighPressure = await memoryManager.CheckMemoryPressureAsync();
                        if (isHighPressure)
                        {
                            var memoryInfo = memoryManager.GetMemoryInfo();
                            _logger.LogWarning($"Memory usage: {memoryInfo.UsedMemoryMB}MB ({memoryInfo.UsagePercentage:F1}%)");
                            
                            // Trigger cleanup ngay
                            await memoryManager.CleanupOldDataAsync();
                        }
                    }
                    
                    // Longer delay để giảm CPU usage
                    await Task.Delay(_checkInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in Memory Monitor Service");
                    // Longer delay on error
                    await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
                }
            }

            _logger.LogInformation("Memory Monitor Service stopped");
        }
    }
}
