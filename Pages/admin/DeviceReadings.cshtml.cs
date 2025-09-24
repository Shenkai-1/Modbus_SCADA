using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PM5320Manager.Data;
using PM5320Manager.Models;
using PM5320Manager.Services;
using System.Text;

namespace PM5320Manager.Pages.Admin
{
    public class DeviceReadingsModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ISessionService _sessionService;

        public DeviceReadingsModel(ApplicationDbContext context, ISessionService sessionService)
        {
            _context = context;
            _sessionService = sessionService;
        }

        [BindProperty]
        public List<DeviceReadingViewModel> DeviceReadings { get; set; } = new List<DeviceReadingViewModel>();

        [BindProperty]
        public List<ReadingDeviceViewModel> Devices { get; set; } = new List<ReadingDeviceViewModel>();

        [BindProperty]
        public List<ParameterViewModel> Parameters { get; set; } = new List<ParameterViewModel>();

        [TempData]
        public string? ErrorMessage { get; set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        // Pagination
        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 50;
        public int TotalPages { get; set; }
        public int TotalRecords { get; set; }

        // Filters
        public int? FilterDeviceId { get; set; }
        public string? FilterDeviceName { get; set; }
        public int? FilterParameterId { get; set; }
        public string? FilterParameterName { get; set; }
        public DateTime? FilterStartDate { get; set; }
        public DateTime? FilterEndDate { get; set; }
        public bool HasFilters => FilterDeviceId.HasValue || FilterParameterId.HasValue || FilterStartDate.HasValue || FilterEndDate.HasValue;
        public string QueryString { get; set; } = string.Empty;

        public async Task<IActionResult> OnGetAsync(
            int? page, int? deviceId, int? parameterId, 
            DateTime? startDate, DateTime? endDate, bool? clear)
        {
            // Kiểm tra quyền admin
            var currentUser = await _sessionService.GetCurrentUserAsync();
            if (currentUser == null || currentUser.Role != "Admin")
            {
                return RedirectToPage("/Login");
            }

            // Xử lý bộ lọc
            if (clear == true)
            {
                return RedirectToPage();
            }

            CurrentPage = page ?? 1;
            FilterDeviceId = deviceId;
            FilterParameterId = parameterId;
            FilterStartDate = startDate;
            FilterEndDate = endDate;

            await LoadDataAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAddReadingAsync(
            int DeviceId, int DeviceParameterId, double Value, 
            DateTime ReadingTime, string ReadingStatus, bool IsValid = true, string? ErrorMessage = null)
        {
            try
            {
                var reading = new DeviceReading
                {
                    DeviceId = DeviceId,
                    DeviceParameterId = DeviceParameterId,
                    Value = Value,
                    ReadingTime = ReadingTime,
                    ReadingStatus = ReadingStatus,
                    IsValid = IsValid,
                    ErrorMessage = ErrorMessage
                };

                _context.DeviceReadings.Add(reading);
                await _context.SaveChangesAsync();

                SuccessMessage = "Thêm dữ liệu đọc thành công!";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Lỗi khi thêm dữ liệu đọc: {ex.Message}";
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostEditReadingAsync(
            int Id, int DeviceId, int DeviceParameterId, double Value,
            DateTime ReadingTime, string ReadingStatus, bool IsValid, string? ErrorMessage = null)
        {
            try
            {
                var reading = await _context.DeviceReadings.FindAsync(Id);
                if (reading == null)
                {
                    ErrorMessage = "Không tìm thấy dữ liệu đọc!";
                    return RedirectToPage();
                }

                reading.DeviceId = DeviceId;
                reading.DeviceParameterId = DeviceParameterId;
                reading.Value = Value;
                reading.ReadingTime = ReadingTime;
                reading.ReadingStatus = ReadingStatus;
                reading.IsValid = IsValid;
                reading.ErrorMessage = ErrorMessage;

                await _context.SaveChangesAsync();

                SuccessMessage = "Cập nhật dữ liệu đọc thành công!";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Lỗi khi cập nhật dữ liệu đọc: {ex.Message}";
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostDeleteReadingAsync(int Id)
        {
            try
            {
                var reading = await _context.DeviceReadings.FindAsync(Id);
                if (reading == null)
                {
                    ErrorMessage = "Không tìm thấy dữ liệu đọc!";
                    return RedirectToPage();
                }

                _context.DeviceReadings.Remove(reading);
                await _context.SaveChangesAsync();

                SuccessMessage = "Xóa dữ liệu đọc thành công!";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Lỗi khi xóa dữ liệu đọc: {ex.Message}";
            }

            return RedirectToPage();
        }

        private async Task LoadDataAsync()
        {
            // Build query with filters
            var query = _context.DeviceReadings
                .Include(r => r.Device)
                .Include(r => r.DeviceParameter)
                .AsQueryable();

            if (FilterDeviceId.HasValue)
            {
                query = query.Where(r => r.DeviceId == FilterDeviceId.Value);
                var device = await _context.Devices.FindAsync(FilterDeviceId.Value);
                FilterDeviceName = device?.Name;
            }

            if (FilterParameterId.HasValue)
            {
                query = query.Where(r => r.DeviceParameterId == FilterParameterId.Value);
                var parameter = await _context.DeviceParameters.FindAsync(FilterParameterId.Value);
                FilterParameterName = parameter?.Name;
            }

            if (FilterStartDate.HasValue)
            {
                query = query.Where(r => r.ReadingTime >= FilterStartDate.Value);
            }

            if (FilterEndDate.HasValue)
            {
                query = query.Where(r => r.ReadingTime <= FilterEndDate.Value);
            }

            // Get total count for pagination
            TotalRecords = await query.CountAsync();
            TotalPages = (int)Math.Ceiling((double)TotalRecords / PageSize);

            // Apply pagination
            var readings = await query
                .OrderByDescending(r => r.ReadingTime)
                .Skip((CurrentPage - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            // Load view models
            DeviceReadings = readings.Select(r => new DeviceReadingViewModel
            {
                Id = r.Id,
                DeviceId = r.DeviceId,
                DeviceParameterId = r.DeviceParameterId,
                Value = r.Value,
                ReadingTime = r.ReadingTime,
                IsValid = r.IsValid,
                ErrorMessage = r.ErrorMessage,
                ReadingStatus = r.ReadingStatus,
                DeviceName = r.Device.Name,
                DeviceIpAddress = r.Device.IpAddress,
                ParameterName = r.DeviceParameter.Name,
                ParameterCode = r.DeviceParameter.Code,
                Unit = r.DeviceParameter.Unit,
                DecimalPlaces = r.DeviceParameter.DecimalPlaces
            }).ToList();

            // Load devices and parameters for dropdowns
            Devices = await _context.Devices
                .Where(d => d.IsActive)
                .Select(d => new ReadingDeviceViewModel
                {
                    Id = d.Id,
                    Name = d.Name,
                    IpAddress = d.IpAddress
                })
                .OrderBy(d => d.Name)
                .ToListAsync();

            Parameters = await _context.DeviceParameters
                .Where(p => p.IsActive)
                .Select(p => new ParameterViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Code = p.Code
                })
                .OrderBy(p => p.Name)
                .ToListAsync();

            // Build query string for pagination
            var queryParams = new List<string>();
            if (FilterDeviceId.HasValue) queryParams.Add($"deviceId={FilterDeviceId}");
            if (FilterParameterId.HasValue) queryParams.Add($"parameterId={FilterParameterId}");
            if (FilterStartDate.HasValue) queryParams.Add($"startDate={FilterStartDate.Value:yyyy-MM-ddTHH:mm}");
            if (FilterEndDate.HasValue) queryParams.Add($"endDate={FilterEndDate.Value:yyyy-MM-ddTHH:mm}");
            
            if (queryParams.Any())
            {
                QueryString = "&" + string.Join("&", queryParams);
            }
        }
    }

    public class DeviceReadingViewModel
    {
        public int Id { get; set; }
        public int DeviceId { get; set; }
        public int DeviceParameterId { get; set; }
        public double Value { get; set; }
        public DateTime ReadingTime { get; set; }
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }
        public string ReadingStatus { get; set; } = string.Empty;
        public string DeviceName { get; set; } = string.Empty;
        public string DeviceIpAddress { get; set; } = string.Empty;
        public string ParameterName { get; set; } = string.Empty;
        public string ParameterCode { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public int DecimalPlaces { get; set; }
    }

    public class ReadingDeviceViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
    }

    public class ParameterViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
    }
} 