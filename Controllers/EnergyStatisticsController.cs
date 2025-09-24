using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using PM5320Manager.Models.DTOs;
using PM5320Manager.Services;

namespace PM5320Manager.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EnergyStatisticsController : ControllerBase
    {
        private readonly IEnergyStatisticsService _energyStatisticsService;
        private readonly ILogger<EnergyStatisticsController> _logger;

        public EnergyStatisticsController(IEnergyStatisticsService energyStatisticsService, ILogger<EnergyStatisticsController> logger)
        {
            _energyStatisticsService = energyStatisticsService;
            _logger = logger;
        }

        /// <summary>
        /// Lấy thống kê điện năng cho thiết bị hoặc khu vực
        /// </summary>
        /// <param name="startTime">Thời gian bắt đầu</param>
        /// <param name="endTime">Thời gian kết thúc</param>
        /// <param name="timeUnit">Đơn vị thời gian</param>
        /// <param name="deviceId">ID thiết bị (tùy chọn)</param>
        /// <param name="area">Khu vực (tùy chọn)</param>
        /// <param name="includeInactiveDevices">Bao gồm thiết bị không hoạt động</param>
        /// <returns>Danh sách thống kê điện năng</returns>
        [HttpGet("statistics")]
        public async Task<ActionResult<List<EnergyStatisticsDto>>> GetEnergyStatistics(
            [FromQuery] DateTime startTime,
            [FromQuery] DateTime endTime,
            [FromQuery] string timeUnit = "Hour",
            [FromQuery] int? deviceId = null,
            [FromQuery] string? area = null,
            [FromQuery] bool includeInactiveDevices = false)
        {
            try
            {
                if (startTime >= endTime)
                {
                    return BadRequest("Thời gian bắt đầu phải nhỏ hơn thời gian kết thúc");
                }

                var request = new EnergyStatisticsRequest
                {
                    StartTime = startTime,
                    EndTime = endTime,
                    TimeUnit = timeUnit,
                    DeviceId = deviceId,
                    Area = area,
                    IncludeInactiveDevices = includeInactiveDevices
                };

                var statistics = await _energyStatisticsService.GetEnergyStatisticsAsync(request);
                
                _logger.LogInformation($"Lấy thống kê điện năng: {statistics.Count} kết quả từ {startTime} đến {endTime}");
                
                return Ok(statistics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thống kê điện năng");
                return StatusCode(500, new { error = "Lỗi khi lấy thống kê điện năng" });
            }
        }

        /// <summary>
        /// So sánh tiêu thụ điện năng giữa hai khu vực
        /// </summary>
        /// <param name="area1">Khu vực thứ nhất</param>
        /// <param name="area2">Khu vực thứ hai</param>
        /// <param name="startTime">Thời gian bắt đầu</param>
        /// <param name="endTime">Thời gian kết thúc</param>
        /// <param name="timeUnit">Đơn vị thời gian</param>
        /// <returns>Kết quả so sánh</returns>
        [HttpGet("compare-areas")]
        public async Task<ActionResult<AreaComparisonDto>> CompareAreas(
            [FromQuery] string area1,
            [FromQuery] string area2,
            [FromQuery] DateTime startTime,
            [FromQuery] DateTime endTime,
            [FromQuery] string timeUnit = "Day")
        {
            try
            {
                if (startTime >= endTime)
                {
                    return BadRequest("Thời gian bắt đầu phải nhỏ hơn thời gian kết thúc");
                }

                if (string.IsNullOrEmpty(area1) || string.IsNullOrEmpty(area2))
                {
                    return BadRequest("Tên khu vực không được để trống");
                }

                var request = new AreaComparisonRequest
                {
                    Area1 = area1,
                    Area2 = area2,
                    StartTime = startTime,
                    EndTime = endTime,
                    TimeUnit = timeUnit
                };

                var comparison = await _energyStatisticsService.CompareAreasAsync(request);
                
                _logger.LogInformation($"So sánh khu vực: {area1} vs {area2} từ {startTime} đến {endTime}");
                
                return Ok(comparison);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi so sánh khu vực");
                return StatusCode(500, new { error = "Lỗi khi so sánh khu vực" });
            }
        }

        /// <summary>
        /// Lấy dữ liệu chuỗi thời gian cho điện năng
        /// </summary>
        /// <param name="startTime">Thời gian bắt đầu</param>
        /// <param name="endTime">Thời gian kết thúc</param>
        /// <param name="timeUnit">Đơn vị thời gian</param>
        /// <param name="deviceId">ID thiết bị (tùy chọn)</param>
        /// <param name="area">Khu vực (tùy chọn)</param>
        /// <param name="limit">Giới hạn số điểm dữ liệu</param>
        /// <returns>Dữ liệu chuỗi thời gian</returns>
        [HttpGet("time-series")]
        public async Task<ActionResult<List<TimeSeriesEnergyDto>>> GetTimeSeriesEnergy(
            [FromQuery] DateTime startTime,
            [FromQuery] DateTime endTime,
            [FromQuery] string timeUnit = "Hour",
            [FromQuery] int? deviceId = null,
            [FromQuery] string? area = null,
            [FromQuery] int? limit = 100)
        {
            try
            {
                if (startTime >= endTime)
                {
                    return BadRequest("Thời gian bắt đầu phải nhỏ hơn thời gian kết thúc");
                }

                var request = new TimeSeriesRequest
                {
                    StartTime = startTime,
                    EndTime = endTime,
                    TimeUnit = timeUnit,
                    DeviceId = deviceId,
                    Area = area,
                    Limit = limit
                };

                var timeSeries = await _energyStatisticsService.GetTimeSeriesEnergyAsync(request);
                
                _logger.LogInformation($"Lấy chuỗi thời gian điện năng: {timeSeries.Count} điểm dữ liệu từ {startTime} đến {endTime}");
                
                return Ok(timeSeries);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy dữ liệu chuỗi thời gian");
                return StatusCode(500, new { error = "Lỗi khi lấy dữ liệu chuỗi thời gian" });
            }
        }

        /// <summary>
        /// Tính tổng điện năng tiêu thụ cho thiết bị
        /// </summary>
        /// <param name="deviceId">ID thiết bị</param>
        /// <param name="startTime">Thời gian bắt đầu</param>
        /// <param name="endTime">Thời gian kết thúc</param>
        /// <returns>Tổng điện năng tiêu thụ (kWh)</returns>
        [HttpGet("total-energy/{deviceId}")]
        public async Task<ActionResult<double>> GetTotalEnergy(int deviceId, [FromQuery] DateTime startTime, [FromQuery] DateTime endTime)
        {
            try
            {
                if (startTime >= endTime)
                {
                    return BadRequest("Thời gian bắt đầu phải nhỏ hơn thời gian kết thúc");
                }

                var totalEnergy = await _energyStatisticsService.CalculateTotalEnergyAsync(deviceId, startTime, endTime);
                
                _logger.LogInformation($"Tính tổng điện năng thiết bị {deviceId}: {totalEnergy:F2} kWh");
                
                return Ok(new { deviceId, totalEnergy, unit = "kWh", startTime, endTime });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tính tổng điện năng");
                return StatusCode(500, new { error = "Lỗi khi tính tổng điện năng" });
            }
        }

        /// <summary>
        /// Tính công suất trung bình cho thiết bị
        /// </summary>
        /// <param name="deviceId">ID thiết bị</param>
        /// <param name="startTime">Thời gian bắt đầu</param>
        /// <param name="endTime">Thời gian kết thúc</param>
        /// <returns>Công suất trung bình (kW)</returns>
        [HttpGet("average-power/{deviceId}")]
        public async Task<ActionResult<double>> GetAveragePower(int deviceId, [FromQuery] DateTime startTime, [FromQuery] DateTime endTime)
        {
            try
            {
                if (startTime >= endTime)
                {
                    return BadRequest("Thời gian bắt đầu phải nhỏ hơn thời gian kết thúc");
                }

                var averagePower = await _energyStatisticsService.CalculateAveragePowerAsync(deviceId, startTime, endTime);
                
                _logger.LogInformation($"Tính công suất trung bình thiết bị {deviceId}: {averagePower:F2} kW");
                
                return Ok(new { deviceId, averagePower, unit = "kW", startTime, endTime });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tính công suất trung bình");
                return StatusCode(500, new { error = "Lỗi khi tính công suất trung bình" });
            }
        }

        /// <summary>
        /// Lấy danh sách các khu vực có sẵn
        /// </summary>
        /// <returns>Danh sách khu vực</returns>
        [HttpGet("areas")]
        public async Task<ActionResult<List<string>>> GetAvailableAreas()
        {
            try
            {
                var areas = await _energyStatisticsService.GetAvailableAreasAsync();
                
                _logger.LogInformation($"Lấy danh sách khu vực: {areas.Count} khu vực");
                
                return Ok(areas);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách khu vực");
                return StatusCode(500, new { error = "Lỗi khi lấy danh sách khu vực" });
            }
        }

        /// <summary>
        /// Lấy thống kê điện năng theo giờ
        /// </summary>
        /// <param name="deviceId">ID thiết bị (tùy chọn)</param>
        /// <param name="area">Khu vực (tùy chọn)</param>
        /// <param name="date">Ngày thống kê</param>
        /// <returns>Thống kê theo giờ</returns>
        [HttpGet("hourly")]
        public async Task<ActionResult<List<EnergyStatisticsDto>>> GetHourlyStatistics(
            [FromQuery] int? deviceId = null,
            [FromQuery] string? area = null,
            [FromQuery] DateTime? date = null)
        {
            try
            {
                var targetDate = date ?? DateTime.Now.Date;
                var startTime = targetDate;
                var endTime = targetDate.AddDays(1);

                var request = new EnergyStatisticsRequest
                {
                    StartTime = startTime,
                    EndTime = endTime,
                    TimeUnit = "Hour",
                    DeviceId = deviceId,
                    Area = area
                };

                var statistics = await _energyStatisticsService.GetEnergyStatisticsAsync(request);
                
                _logger.LogInformation($"Lấy thống kê theo giờ: {statistics.Count} kết quả cho ngày {targetDate:yyyy-MM-dd}");
                
                return Ok(statistics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thống kê theo giờ");
                return StatusCode(500, new { error = "Lỗi khi lấy thống kê theo giờ" });
            }
        }

        /// <summary>
        /// Lấy thống kê điện năng theo ngày
        /// </summary>
        /// <param name="deviceId">ID thiết bị (tùy chọn)</param>
        /// <param name="area">Khu vực (tùy chọn)</param>
        /// <param name="startDate">Ngày bắt đầu</param>
        /// <param name="endDate">Ngày kết thúc</param>
        /// <returns>Thống kê theo ngày</returns>
        [HttpGet("daily")]
        public async Task<ActionResult<List<EnergyStatisticsDto>>> GetDailyStatistics(
            [FromQuery] int? deviceId = null,
            [FromQuery] string? area = null,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            try
            {
                var start = startDate ?? DateTime.Now.AddDays(-7).Date;
                var end = endDate ?? DateTime.Now.Date;

                var request = new EnergyStatisticsRequest
                {
                    StartTime = start,
                    EndTime = end.AddDays(1),
                    TimeUnit = "Day",
                    DeviceId = deviceId,
                    Area = area
                };

                var statistics = await _energyStatisticsService.GetEnergyStatisticsAsync(request);
                
                _logger.LogInformation($"Lấy thống kê theo ngày: {statistics.Count} kết quả từ {start:yyyy-MM-dd} đến {end:yyyy-MM-dd}");
                
                return Ok(statistics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thống kê theo ngày");
                return StatusCode(500, new { error = "Lỗi khi lấy thống kê theo ngày" });
            }
        }

        /// <summary>
        /// Lấy thống kê điện năng theo tháng
        /// </summary>
        /// <param name="deviceId">ID thiết bị (tùy chọn)</param>
        /// <param name="area">Khu vực (tùy chọn)</param>
        /// <param name="year">Năm thống kê</param>
        /// <returns>Thống kê theo tháng</returns>
        [HttpGet("monthly")]
        public async Task<ActionResult<List<EnergyStatisticsDto>>> GetMonthlyStatistics(
            [FromQuery] int? deviceId = null,
            [FromQuery] string? area = null,
            [FromQuery] int? year = null)
        {
            try
            {
                var targetYear = year ?? DateTime.Now.Year;
                var startTime = new DateTime(targetYear, 1, 1);
                var endTime = new DateTime(targetYear, 12, 31, 23, 59, 59);

                var request = new EnergyStatisticsRequest
                {
                    StartTime = startTime,
                    EndTime = endTime,
                    TimeUnit = "Month",
                    DeviceId = deviceId,
                    Area = area
                };

                var statistics = await _energyStatisticsService.GetEnergyStatisticsAsync(request);
                
                _logger.LogInformation($"Lấy thống kê theo tháng: {statistics.Count} kết quả cho năm {targetYear}");
                
                return Ok(statistics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thống kê theo tháng");
                return StatusCode(500, new { error = "Lỗi khi lấy thống kê theo tháng" });
            }
        }

        /// <summary>
        /// So sánh điện năng giữa tất cả các khu vực
        /// </summary>
        /// <param name="startTime">Thời gian bắt đầu</param>
        /// <param name="endTime">Thời gian kết thúc</param>
        /// <param name="timeUnit">Đơn vị thời gian</param>
        /// <returns>So sánh điện năng giữa các khu vực</returns>
        [HttpGet("compare-all-areas")]
        public async Task<ActionResult<AllAreasComparisonDto>> CompareAllAreas(
            [FromQuery] DateTime startTime,
            [FromQuery] DateTime endTime,
            [FromQuery] string timeUnit = "Day")
        {
            try
            {
                if (startTime >= endTime)
                {
                    return BadRequest("Thời gian bắt đầu phải nhỏ hơn thời gian kết thúc");
                }

                var areas = await _energyStatisticsService.GetAvailableAreasAsync();
                if (!areas.Any())
                {
                    return NotFound("Không có khu vực nào được tìm thấy");
                }

                var areaComparisons = new List<AreaComparisonDto>();
                var areaStats = new List<AreaEnergyStatisticsDto>();

                // Lấy thống kê cho từng khu vực
                foreach (var area in areas)
                {
                    var statistics = await _energyStatisticsService.GetEnergyStatisticsAsync(new EnergyStatisticsRequest
                    {
                        StartTime = startTime,
                        EndTime = endTime,
                        TimeUnit = timeUnit,
                        Area = area
                    });

                    var totalEnergy = statistics.Sum(s => s.TotalEnergy);
                    var averagePower = statistics.Any() ? statistics.Average(s => s.AveragePower) : 0;
                    var peakPower = statistics.Any() ? statistics.Max(s => s.PeakPower) : 0;
                    var deviceCount = statistics.Count;

                    areaStats.Add(new AreaEnergyStatisticsDto
                    {
                        Area = area,
                        TotalEnergy = totalEnergy,
                        AveragePower = averagePower,
                        PeakPower = peakPower,
                        DeviceCount = deviceCount,
                        Statistics = statistics
                    });
                }

                // Sắp xếp theo tổng điện năng giảm dần
                areaStats = areaStats.OrderByDescending(s => s.TotalEnergy).ToList();

                // Tạo so sánh giữa các khu vực
                for (int i = 0; i < areaStats.Count; i++)
                {
                    for (int j = i + 1; j < areaStats.Count; j++)
                    {
                        var area1 = areaStats[i];
                        var area2 = areaStats[j];
                        var difference = area1.TotalEnergy - area2.TotalEnergy;
                        var percentageDifference = area2.TotalEnergy > 0 ? (difference / area2.TotalEnergy) * 100 : 0;

                        areaComparisons.Add(new AreaComparisonDto
                        {
                            Area1 = area1.Area,
                            Area2 = area2.Area,
                            StartTime = startTime,
                            EndTime = endTime,
                            EnergyArea1 = area1.TotalEnergy,
                            EnergyArea2 = area2.TotalEnergy,
                            Difference = difference,
                            PercentageDifference = percentageDifference,
                            ComparisonUnit = "kWh"
                        });
                    }
                }

                var result = new AllAreasComparisonDto
                {
                    StartTime = startTime,
                    EndTime = endTime,
                    TimeUnit = timeUnit,
                    TotalAreas = areas.Count,
                    AreaStatistics = areaStats,
                    AreaComparisons = areaComparisons,
                    HighestEnergyArea = areaStats.FirstOrDefault()?.Area,
                    LowestEnergyArea = areaStats.LastOrDefault()?.Area,
                    TotalEnergyAllAreas = areaStats.Sum(s => s.TotalEnergy),
                    AverageEnergyPerArea = areaStats.Average(s => s.TotalEnergy)
                };

                _logger.LogInformation($"So sánh điện năng tất cả khu vực: {areas.Count} khu vực từ {startTime} đến {endTime}");

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi so sánh tất cả khu vực");
                return StatusCode(500, new { error = "Lỗi khi so sánh tất cả khu vực" });
            }
        }

        /// <summary>
        /// Lấy bảng xếp hạng tiêu thụ điện năng theo khu vực
        /// </summary>
        /// <param name="startTime">Thời gian bắt đầu</param>
        /// <param name="endTime">Thời gian kết thúc</param>
        /// <param name="timeUnit">Đơn vị thời gian</param>
        /// <returns>Bảng xếp hạng khu vực theo tiêu thụ điện năng</returns>
        [HttpGet("area-ranking")]
        public async Task<ActionResult<List<AreaRankingDto>>> GetAreaRanking(
            [FromQuery] DateTime startTime,
            [FromQuery] DateTime endTime,
            [FromQuery] string timeUnit = "Day")
        {
            try
            {
                if (startTime >= endTime)
                {
                    return BadRequest("Thời gian bắt đầu phải nhỏ hơn thời gian kết thúc");
                }

                var areas = await _energyStatisticsService.GetAvailableAreasAsync();
                if (!areas.Any())
                {
                    return NotFound("Không có khu vực nào được tìm thấy");
                }

                var rankings = new List<AreaRankingDto>();

                foreach (var area in areas)
                {
                    var statistics = await _energyStatisticsService.GetEnergyStatisticsAsync(new EnergyStatisticsRequest
                    {
                        StartTime = startTime,
                        EndTime = endTime,
                        TimeUnit = timeUnit,
                        Area = area
                    });

                    var totalEnergy = statistics.Sum(s => s.TotalEnergy);
                    var averagePower = statistics.Any() ? statistics.Average(s => s.AveragePower) : 0;
                    var peakPower = statistics.Any() ? statistics.Max(s => s.PeakPower) : 0;
                    var deviceCount = statistics.Count;

                    rankings.Add(new AreaRankingDto
                    {
                        Area = area,
                        TotalEnergy = totalEnergy,
                        AveragePower = averagePower,
                        PeakPower = peakPower,
                        DeviceCount = deviceCount,
                        EnergyPerDevice = deviceCount > 0 ? totalEnergy / deviceCount : 0
                    });
                }

                // Sắp xếp theo tổng điện năng giảm dần
                rankings = rankings.OrderByDescending(r => r.TotalEnergy).ToList();

                // Thêm thứ hạng
                for (int i = 0; i < rankings.Count; i++)
                {
                    rankings[i].Rank = i + 1;
                }

                _logger.LogInformation($"Lấy bảng xếp hạng khu vực: {rankings.Count} khu vực từ {startTime} đến {endTime}");

                return Ok(rankings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy bảng xếp hạng khu vực");
                return StatusCode(500, new { error = "Lỗi khi lấy bảng xếp hạng khu vực" });
            }
        }

        /// <summary>
        /// Lấy thống kê điện năng theo khu vực với chi tiết thiết bị
        /// </summary>
        /// <param name="startTime">Thời gian bắt đầu</param>
        /// <param name="endTime">Thời gian kết thúc</param>
        /// <param name="timeUnit">Đơn vị thời gian</param>
        /// <returns>Thống kê điện năng theo khu vực</returns>
        [HttpGet("area-energy-details")]
        public async Task<ActionResult<List<AreaEnergyDetailsDto>>> GetAreaEnergyDetails(
            [FromQuery] DateTime startTime,
            [FromQuery] DateTime endTime,
            [FromQuery] string timeUnit = "Day")
        {
            try
            {
                if (startTime >= endTime)
                {
                    return BadRequest("Thời gian bắt đầu phải nhỏ hơn thời gian kết thúc");
                }

                var areas = await _energyStatisticsService.GetAvailableAreasAsync();
                if (!areas.Any())
                {
                    return NotFound("Không có khu vực nào được tìm thấy");
                }

                var areaDetails = new List<AreaEnergyDetailsDto>();

                foreach (var area in areas)
                {
                    var statistics = await _energyStatisticsService.GetEnergyStatisticsAsync(new EnergyStatisticsRequest
                    {
                        StartTime = startTime,
                        EndTime = endTime,
                        TimeUnit = timeUnit,
                        Area = area
                    });

                    var totalEnergy = statistics.Sum(s => s.TotalEnergy);
                    var averagePower = statistics.Any() ? statistics.Average(s => s.AveragePower) : 0;
                    var peakPower = statistics.Any() ? statistics.Max(s => s.PeakPower) : 0;
                    var minPower = statistics.Any() ? statistics.Min(s => s.MinPower) : 0;
                    var deviceCount = statistics.Count;
                    var activeDevices = statistics.Count(s => s.IsValid);

                    areaDetails.Add(new AreaEnergyDetailsDto
                    {
                        Area = area,
                        TotalEnergy = totalEnergy,
                        AveragePower = averagePower,
                        PeakPower = peakPower,
                        MinPower = minPower,
                        DeviceCount = deviceCount,
                        ActiveDevices = activeDevices,
                        InactiveDevices = deviceCount - activeDevices,
                        EnergyPerDevice = deviceCount > 0 ? totalEnergy / deviceCount : 0,
                        DeviceDetails = statistics.Select(s => new DeviceEnergyDetailDto
                        {
                            DeviceId = s.DeviceId,
                            DeviceName = s.DeviceName,
                            TotalEnergy = s.TotalEnergy,
                            AveragePower = s.AveragePower,
                            PeakPower = s.PeakPower,
                            MinPower = s.MinPower,
                            IsValid = s.IsValid,
                            DataPoints = s.DataPoints
                        }).ToList()
                    });
                }

                // Sắp xếp theo tổng điện năng giảm dần
                areaDetails = areaDetails.OrderByDescending(d => d.TotalEnergy).ToList();

                _logger.LogInformation($"Lấy chi tiết điện năng theo khu vực: {areaDetails.Count} khu vực từ {startTime} đến {endTime}");

                return Ok(areaDetails);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy chi tiết điện năng theo khu vực");
                return StatusCode(500, new { error = "Lỗi khi lấy chi tiết điện năng theo khu vực" });
            }
        }
    }
} 