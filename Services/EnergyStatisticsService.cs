using Microsoft.EntityFrameworkCore;
using PM5320Manager.Data;
using PM5320Manager.Models;
using PM5320Manager.Models.DTOs;

namespace PM5320Manager.Services
{
    public class EnergyStatisticsService : IEnergyStatisticsService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<EnergyStatisticsService> _logger;

        public EnergyStatisticsService(ApplicationDbContext context, ILogger<EnergyStatisticsService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<EnergyStatisticsDto>> GetEnergyStatisticsAsync(EnergyStatisticsRequest request)
        {
            try
            {
                var query = _context.DeviceReadings
                    .Include(r => r.Device)
                    .Include(r => r.DeviceParameter)
                    .Where(r => r.ReadingTime >= request.StartTime && r.ReadingTime <= request.EndTime)
                    .Where(r => r.DeviceParameter.Code == "ACTIVE_POWER_A" || r.DeviceParameter.Code == "TOTAL_ACTIVE_POWER");

                if (request.DeviceId.HasValue)
                {
                    query = query.Where(r => r.DeviceId == request.DeviceId.Value);
                }

                if (!string.IsNullOrEmpty(request.Area))
                {
                    query = query.Where(r => r.Device.AreaNavigation != null && r.Device.AreaNavigation.Name == request.Area);
                }

                if (!request.IncludeInactiveDevices)
                {
                    query = query.Where(r => r.Device.IsActive);
                }

                var readings = await query.ToListAsync();

                var statistics = new List<EnergyStatisticsDto>();

                // Nhóm theo thiết bị
                var deviceGroups = readings.GroupBy(r => r.DeviceId);

                foreach (var deviceGroup in deviceGroups)
                {
                    var device = deviceGroup.First().Device;
                    var deviceReadings = deviceGroup.OrderBy(r => r.ReadingTime).ToList();

                    if (deviceReadings.Count < 2)
                    {
                        statistics.Add(new EnergyStatisticsDto
                        {
                            DeviceId = device.Id,
                            DeviceName = device.Name,
                            Area = device.AreaNavigation?.Name ?? "Unknown",
                            StartTime = request.StartTime,
                            EndTime = request.EndTime,
                            TimeUnit = request.TimeUnit ?? "Hour",
                            TotalEnergy = 0,
                            AveragePower = 0,
                            PeakPower = 0,
                            MinPower = 0,
                            DataPoints = deviceReadings.Count,
                            IsValid = false,
                            ErrorMessage = "Không đủ dữ liệu để tính toán"
                        });
                        continue;
                    }

                    // Tính toán thống kê
                    var powers = deviceReadings.Select(r => r.Value).ToList();
                    var totalEnergy = CalculateEnergyFromPowerReadings(deviceReadings);
                    var averagePower = powers.Average();
                    var peakPower = powers.Max();
                    var minPower = powers.Min();

                    statistics.Add(new EnergyStatisticsDto
                    {
                        DeviceId = device.Id,
                        DeviceName = device.Name,
                        Area = device.AreaNavigation?.Name ?? "Unknown",
                        StartTime = request.StartTime,
                        EndTime = request.EndTime,
                        TimeUnit = request.TimeUnit ?? "Hour",
                        TotalEnergy = totalEnergy,
                        AveragePower = averagePower,
                        PeakPower = peakPower,
                        MinPower = minPower,
                        DataPoints = deviceReadings.Count,
                        IsValid = true
                    });
                }

                return statistics;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thống kê điện năng");
                return new List<EnergyStatisticsDto>();
            }
        }

        public async Task<AreaComparisonDto> CompareAreasAsync(AreaComparisonRequest request)
        {
            try
            {
                var area1Stats = await GetEnergyStatisticsAsync(new EnergyStatisticsRequest
                {
                    StartTime = request.StartTime,
                    EndTime = request.EndTime,
                    TimeUnit = request.TimeUnit ?? "Day",
                    Area = request.Area1
                });

                var area2Stats = await GetEnergyStatisticsAsync(new EnergyStatisticsRequest
                {
                    StartTime = request.StartTime,
                    EndTime = request.EndTime,
                    TimeUnit = request.TimeUnit ?? "Day",
                    Area = request.Area2
                });

                var energyArea1 = area1Stats.Sum(s => s.TotalEnergy);
                var energyArea2 = area2Stats.Sum(s => s.TotalEnergy);
                var difference = energyArea1 - energyArea2;
                var percentageDifference = energyArea2 > 0 ? (difference / energyArea2) * 100 : 0;

                return new AreaComparisonDto
                {
                    Area1 = request.Area1,
                    Area2 = request.Area2,
                    StartTime = request.StartTime,
                    EndTime = request.EndTime,
                    EnergyArea1 = energyArea1,
                    EnergyArea2 = energyArea2,
                    Difference = difference,
                    PercentageDifference = percentageDifference,
                    ComparisonUnit = "kWh"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi so sánh khu vực");
                return new AreaComparisonDto
                {
                    Area1 = request.Area1,
                    Area2 = request.Area2,
                    StartTime = request.StartTime,
                    EndTime = request.EndTime,
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<List<TimeSeriesEnergyDto>> GetTimeSeriesEnergyAsync(TimeSeriesRequest request)
        {
            try
            {
                var query = _context.DeviceReadings
                    .Include(r => r.Device)
                    .Include(r => r.DeviceParameter)
                    .Where(r => r.ReadingTime >= request.StartTime && r.ReadingTime <= request.EndTime)
                    .Where(r => r.DeviceParameter.Code == "ACTIVE_POWER_A" || r.DeviceParameter.Code == "TOTAL_ACTIVE_POWER");

                if (request.DeviceId.HasValue)
                {
                    query = query.Where(r => r.DeviceId == request.DeviceId.Value);
                }

                if (!string.IsNullOrEmpty(request.Area))
                {
                    query = query.Where(r => r.Device.AreaNavigation != null && r.Device.AreaNavigation.Name == request.Area);
                }

                var readings = await query
                    .OrderBy(r => r.ReadingTime)
                    .Take(request.Limit ?? 100)
                    .ToListAsync();

                var timeSeries = new List<TimeSeriesEnergyDto>();

                // Nhóm theo khoảng thời gian
                var groupedReadings = GroupReadingsByTimeUnit(readings, request.TimeUnit);

                foreach (var group in groupedReadings)
                {
                    var timePoint = group.Key;
                    var groupReadings = group.ToList();

                    if (groupReadings.Count > 0)
                    {
                        var device = groupReadings.First().Device;
                        var averagePower = groupReadings.Average(r => r.Value);
                        var totalEnergy = CalculateEnergyFromPowerReadings(groupReadings);

                        timeSeries.Add(new TimeSeriesEnergyDto
                        {
                            TimePoint = timePoint,
                            Energy = totalEnergy,
                            Power = averagePower,
                            DeviceId = device.Id,
                            DeviceName = device.Name,
                            Area = device.AreaNavigation?.Name ?? "Unknown"
                        });
                    }
                }

                return timeSeries;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy dữ liệu chuỗi thời gian");
                return new List<TimeSeriesEnergyDto>();
            }
        }

        public async Task<double> CalculateTotalEnergyAsync(int deviceId, DateTime startTime, DateTime endTime)
        {
            try
            {
                var readings = await _context.DeviceReadings
                    .Include(r => r.DeviceParameter)
                    .Where(r => r.DeviceId == deviceId)
                    .Where(r => r.ReadingTime >= startTime && r.ReadingTime <= endTime)
                    .Where(r => r.DeviceParameter.Code == "ACTIVE_POWER_A" || r.DeviceParameter.Code == "TOTAL_ACTIVE_POWER")
                    .OrderBy(r => r.ReadingTime)
                    .ToListAsync();

                return CalculateEnergyFromPowerReadings(readings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tính tổng điện năng");
                return 0;
            }
        }

        public async Task<double> CalculateAveragePowerAsync(int deviceId, DateTime startTime, DateTime endTime)
        {
            try
            {
                var readings = await _context.DeviceReadings
                    .Include(r => r.DeviceParameter)
                    .Where(r => r.DeviceId == deviceId)
                    .Where(r => r.ReadingTime >= startTime && r.ReadingTime <= endTime)
                    .Where(r => r.DeviceParameter.Code == "ACTIVE_POWER_A" || r.DeviceParameter.Code == "TOTAL_ACTIVE_POWER")
                    .ToListAsync();

                return readings.Any() ? readings.Average(r => r.Value) : 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tính công suất trung bình");
                return 0;
            }
        }

        public async Task<List<string>> GetAvailableAreasAsync()
        {
            try
            {
                return await _context.Devices
                    .Where(d => d.AreaNavigation != null)
                    .Select(d => d.AreaNavigation!.Name)
                    .Distinct()
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách khu vực");
                return new List<string>();
            }
        }

        private double CalculateEnergyFromPowerReadings(List<DeviceReading> readings)
        {
            if (readings.Count < 2)
                return 0;

            double totalEnergy = 0;

            for (int i = 0; i < readings.Count - 1; i++)
            {
                var current = readings[i];
                var next = readings[i + 1];

                var timeSpan = next.ReadingTime - current.ReadingTime;
                var averagePower = (current.Value + next.Value) / 2.0;
                var energy = averagePower * timeSpan.TotalHours;

                totalEnergy += energy;
            }

            return totalEnergy;
        }

        private IEnumerable<IGrouping<DateTime, DeviceReading>> GroupReadingsByTimeUnit(List<DeviceReading> readings, string timeUnit)
        {
            return timeUnit.ToUpper() switch
            {
                "HOUR" => readings.GroupBy(r => new DateTime(r.ReadingTime.Year, r.ReadingTime.Month, r.ReadingTime.Day, r.ReadingTime.Hour, 0, 0)),
                "DAY" => readings.GroupBy(r => new DateTime(r.ReadingTime.Year, r.ReadingTime.Month, r.ReadingTime.Day)),
                "MONTH" => readings.GroupBy(r => new DateTime(r.ReadingTime.Year, r.ReadingTime.Month, 1)),
                "YEAR" => readings.GroupBy(r => new DateTime(r.ReadingTime.Year, 1, 1)),
                _ => readings.GroupBy(r => new DateTime(r.ReadingTime.Year, r.ReadingTime.Month, r.ReadingTime.Day, r.ReadingTime.Hour, 0, 0))
            };
        }
    }
} 