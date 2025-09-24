using PM5320Manager.Models.DTOs;

namespace PM5320Manager.Services
{
    public interface IEnergyStatisticsService
    {
        /// <summary>
        /// Lấy thống kê điện năng cho thiết bị hoặc khu vực
        /// </summary>
        Task<List<EnergyStatisticsDto>> GetEnergyStatisticsAsync(EnergyStatisticsRequest request);

        /// <summary>
        /// So sánh tiêu thụ điện năng giữa hai khu vực
        /// </summary>
        Task<AreaComparisonDto> CompareAreasAsync(AreaComparisonRequest request);

        /// <summary>
        /// Lấy dữ liệu chuỗi thời gian cho điện năng
        /// </summary>
        Task<List<TimeSeriesEnergyDto>> GetTimeSeriesEnergyAsync(TimeSeriesRequest request);

        /// <summary>
        /// Tính tổng điện năng tiêu thụ
        /// </summary>
        Task<double> CalculateTotalEnergyAsync(int deviceId, DateTime startTime, DateTime endTime);

        /// <summary>
        /// Tính công suất trung bình
        /// </summary>
        Task<double> CalculateAveragePowerAsync(int deviceId, DateTime startTime, DateTime endTime);

        /// <summary>
        /// Lấy danh sách các khu vực có sẵn
        /// </summary>
        Task<List<string>> GetAvailableAreasAsync();
    }
} 