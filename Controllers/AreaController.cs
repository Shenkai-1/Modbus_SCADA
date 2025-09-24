using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using PM5320Manager.Data;
using PM5320Manager.Models;
using PM5320Manager.Models.DTOs;

namespace PM5320Manager.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AreaController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AreaController> _logger;

        public AreaController(ApplicationDbContext context, ILogger<AreaController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/area
        [HttpGet]
        public async Task<ActionResult<IEnumerable<AreaDto>>> GetAreas()
        {
            var areas = await _context.Areas
                .OrderBy(a => a.Name)
                .Select(a => new AreaDto
                {
                    Id = a.Id,
                    Name = a.Name,
                    Description = a.Description,
                    IsActive = a.IsActive,
                    CreatedAt = a.CreatedAt,
                    LastUpdated = a.LastUpdated,
                    DeviceCount = a.Devices.Count
                })
                .ToListAsync();
            return Ok(areas);
        }

        // GET: api/area/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<AreaWithDevicesDto>> GetArea(int id)
        {
            var area = await _context.Areas
                .Include(a => a.Devices)
                .Where(a => a.Id == id)
                .Select(a => new AreaWithDevicesDto
                {
                    Id = a.Id,
                    Name = a.Name,
                    Description = a.Description,
                    IsActive = a.IsActive,
                    CreatedAt = a.CreatedAt,
                    LastUpdated = a.LastUpdated,
                    Devices = a.Devices.Select(d => new DeviceDto
                    {
                        Id = d.Id,
                        Name = d.Name,
                        IpAddress = d.IpAddress,
                        Port = d.Port,
                        SlaveId = d.SlaveId,
                        Timeout = d.Timeout,
                        IsActive = d.IsActive,
                        CreatedAt = d.CreatedAt,
                        LastUpdated = d.LastUpdated,
                        Description = d.Description,
                        AreaId = d.AreaId,
                        AreaName = d.AreaNavigation != null ? d.AreaNavigation.Name : null
                    }).ToList()
                })
                .FirstOrDefaultAsync();
            if (area == null)
                return NotFound($"Không tìm thấy khu vực với ID: {id}");
            return Ok(area);
        }

        // POST: api/area
        [HttpPost]
        public async Task<ActionResult<AreaDto>> CreateArea([FromBody] AreaCreateDto dto)
        {
            if (await _context.Areas.AnyAsync(a => a.Name == dto.Name))
                return BadRequest($"Khu vực với tên '{dto.Name}' đã tồn tại");
            var area = new Area
            {
                Name = dto.Name,
                Description = dto.Description,
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            _context.Areas.Add(area);
            await _context.SaveChangesAsync();
            var result = new AreaDto
            {
                Id = area.Id,
                Name = area.Name,
                Description = area.Description,
                IsActive = area.IsActive,
                CreatedAt = area.CreatedAt,
                LastUpdated = area.LastUpdated,
                DeviceCount = 0
            };
            return CreatedAtAction(nameof(GetArea), new { id = area.Id }, result);
        }

        // PUT: api/area/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateArea(int id, [FromBody] AreaUpdateDto dto)
        {
            var area = await _context.Areas.FindAsync(id);
            if (area == null)
                return NotFound($"Không tìm thấy khu vực với ID: {id}");
            area.Name = dto.Name;
            area.Description = dto.Description;
            area.IsActive = dto.IsActive;
            area.LastUpdated = DateTime.Now;
            await _context.SaveChangesAsync();
            return Ok(new { message = "Cập nhật khu vực thành công" });
        }

        // DELETE: api/area/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteArea(int id)
        {
            var area = await _context.Areas.Include(a => a.Devices).FirstOrDefaultAsync(a => a.Id == id);
            if (area == null)
                return NotFound($"Không tìm thấy khu vực với ID: {id}");
            if (area.Devices.Any())
                return BadRequest("Không thể xóa khu vực đang có thiết bị");
            _context.Areas.Remove(area);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Xóa khu vực thành công" });
        }

        // GET: api/area/by-name/{name}
        [HttpGet("by-name/{name}")]
        public async Task<ActionResult<AreaWithDevicesDto>> GetAreaByName(string name)
        {
            // Tìm trong bảng Areas trước
            var area = await _context.Areas
                .Include(a => a.Devices)
                .Where(a => a.Name == name)
                .Select(a => new AreaWithDevicesDto
                {
                    Id = a.Id,
                    Name = a.Name,
                    Description = a.Description,
                    IsActive = a.IsActive,
                    CreatedAt = a.CreatedAt,
                    LastUpdated = a.LastUpdated,
                    Devices = a.Devices.Select(d => new DeviceDto
                    {
                        Id = d.Id,
                        Name = d.Name,
                        IpAddress = d.IpAddress,
                        Port = d.Port,
                        SlaveId = d.SlaveId,
                        Timeout = d.Timeout,
                        IsActive = d.IsActive,
                        CreatedAt = d.CreatedAt,
                        LastUpdated = d.LastUpdated,
                        Description = d.Description,
                        AreaId = d.AreaId,
                        AreaName = d.AreaNavigation != null ? d.AreaNavigation.Name : null
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            if (area != null)
                return Ok(area);

            // Nếu không tìm thấy trong bảng Areas, tìm trong trường Area của Devices
            var devicesInArea = await _context.Devices
                .Include(d => d.AreaNavigation)
                .Where(d => d.AreaNavigation != null && d.AreaNavigation.Name == name)
                .Select(d => new DeviceDto
                {
                    Id = d.Id,
                    Name = d.Name,
                    IpAddress = d.IpAddress,
                    Port = d.Port,
                    SlaveId = d.SlaveId,
                    Timeout = d.Timeout,
                    IsActive = d.IsActive,
                    CreatedAt = d.CreatedAt,
                    LastUpdated = d.LastUpdated,
                    Description = d.Description,
                    AreaId = d.AreaId,
                    AreaName = d.AreaNavigation != null ? d.AreaNavigation.Name : null
                })
                .ToListAsync();

            if (!devicesInArea.Any())
                return NotFound($"Không tìm thấy khu vực với tên: {name}");

            // Tạo kết quả từ trường Area
            var result = new AreaWithDevicesDto
            {
                Id = 0, // Tạm thời
                Name = name,
                Description = $"Khu vực từ trường Area: {name}",
                IsActive = true,
                CreatedAt = DateTime.Now,
                LastUpdated = null,
                Devices = devicesInArea
            };

            return Ok(result);
        }

        // POST: api/area/sync-from-devices
        [HttpPost("sync-from-devices")]
        public async Task<IActionResult> SyncAreasFromDevices()
        {
            try
            {
                // Lấy tất cả tên khu vực từ trường Area của Devices
                var areaNames = await _context.Devices
                    .Where(d => d.AreaNavigation != null)
                    .Select(d => d.AreaNavigation!.Name)
                    .Distinct()
                    .ToListAsync();

                var createdCount = 0;
                var updatedCount = 0;

                foreach (var areaName in areaNames)
                {
                    var existingArea = await _context.Areas
                        .FirstOrDefaultAsync(a => a.Name == areaName);

                    if (existingArea == null)
                    {
                        // Tạo khu vực mới
                        var newArea = new Area
                        {
                            Name = areaName,
                            Description = $"Đồng bộ từ thiết bị: {areaName}",
                            IsActive = true,
                            CreatedAt = DateTime.Now
                        };
                        _context.Areas.Add(newArea);
                        createdCount++;
                    }
                    else
                    {
                        // Cập nhật khu vực hiện có
                        existingArea.LastUpdated = DateTime.Now;
                        updatedCount++;
                    }
                }

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Đồng bộ khu vực thành công",
                    createdCount,
                    updatedCount,
                    totalAreas = areaNames.Count
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đồng bộ khu vực từ thiết bị");
                return StatusCode(500, new { error = "Lỗi khi đồng bộ khu vực" });
            }
        }

        // GET: api/area/all-names
        [HttpGet("all-names")]
        public async Task<ActionResult<List<string>>> GetAllAreaNames()
        {
            try
            {
                // Lấy từ bảng Areas
                var areaNamesFromTable = await _context.Areas
                    .Where(a => a.IsActive)
                    .Select(a => a.Name)
                    .ToListAsync();

                // Lấy từ trường Area của Devices
                var areaNamesFromDevices = await _context.Devices
                    .Where(d => d.AreaNavigation != null)
                    .Select(d => d.AreaNavigation!.Name)
                    .Distinct()
                    .ToListAsync();

                // Kết hợp và loại bỏ trùng lặp
                var allAreaNames = areaNamesFromTable
                    .Union(areaNamesFromDevices)
                    .OrderBy(name => name)
                    .ToList();

                return Ok(allAreaNames);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách tên khu vực");
                return StatusCode(500, new { error = "Lỗi khi lấy danh sách tên khu vực" });
            }
        }
    }
} 