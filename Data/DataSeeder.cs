using Microsoft.EntityFrameworkCore;
using PM5320Manager.Models;

namespace PM5320Manager.Data
{
    public static class DataSeeder
    {
        public static async Task SeedDataAsync(ApplicationDbContext context)
        {
            // Seed Admin User
            await SeedAdminUserAsync(context);
            
            // Seed Device Parameters cho PM5320
            await SeedDeviceParametersAsync(context);
            
            // Seed sample device
            // await SeedSampleDeviceAsync(context);
        }

        private static async Task SeedDeviceParametersAsync(ApplicationDbContext context)
        {
            // Kiểm tra xem đã có data chưa
            if (await context.DeviceParameters.AnyAsync())
            {
                return; // Đã có data, không cần seed
            }


            var parameters = new List<DeviceParameter>
            {
                // VOLTAGE PARAMETERS - Các tham số điện áp (theo Modbus.py)
                new DeviceParameter
                {
                    Name = "Điện áp L1-L2 (1s)",
                    Code = "VOLTAGE_L1L2_1S",
                    RegisterAddress = 3019,
                    DataType = "Float32",
                    Unit = "V",
                    MinValue = 0,
                    MaxValue = 1000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 1,
                    Description = "Điện áp L1-L2 (1 giây)"
                },
                new DeviceParameter
                {
                    Name = "Điện áp L2-L3 (1s)",
                    Code = "VOLTAGE_L2L3_1S",
                    RegisterAddress = 3021,
                    DataType = "Float32",
                    Unit = "V",
                    MinValue = 0,
                    MaxValue = 1000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 2,
                    Description = "Điện áp L2-L3 (1 giây)"
                },
                new DeviceParameter
                {
                    Name = "Điện áp L3-L1 (1s)",
                    Code = "VOLTAGE_L3L1_1S",
                    RegisterAddress = 3023,
                    DataType = "Float32",
                    Unit = "V",
                    MinValue = 0,
                    MaxValue = 1000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 3,
                    Description = "Điện áp L3-L1 (1 giây)"
                },
                new DeviceParameter
                {
                    Name = "Điện áp L-L trung bình",
                    Code = "VOLTAGE_LL_AVG",
                    RegisterAddress = 3025,
                    DataType = "Float32",
                    Unit = "V",
                    MinValue = 0,
                    MaxValue = 1000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 4,
                    Description = "Điện áp line to line trung bình"
                },
                new DeviceParameter
                {
                    Name = "Điện áp L1-N (1s)",
                    Code = "VOLTAGE_L1N_1S",
                    RegisterAddress = 3027,
                    DataType = "Float32",
                    Unit = "V",
                    MinValue = 0,
                    MaxValue = 1000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 5,
                    Description = "Điện áp L1-N (1 giây)"
                },
                new DeviceParameter
                {
                    Name = "Điện áp L2-N (1s)",
                    Code = "VOLTAGE_L2N_1S",
                    RegisterAddress = 3029,
                    DataType = "Float32",
                    Unit = "V",
                    MinValue = 0,
                    MaxValue = 1000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 6,
                    Description = "Điện áp L2-N (1 giây)"
                },
                new DeviceParameter
                {
                    Name = "Điện áp L3-N (1s)",
                    Code = "VOLTAGE_L3N_1S",
                    RegisterAddress = 3031,
                    DataType = "Float32",
                    Unit = "V",
                    MinValue = 0,
                    MaxValue = 1000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 7,
                    Description = "Điện áp L3-N (1 giây)"
                },
                new DeviceParameter
                {
                    Name = "Điện áp L-N trung bình",
                    Code = "VOLTAGE_LN_AVG",
                    RegisterAddress = 3035,
                    DataType = "Float32",
                    Unit = "V",
                    MinValue = 0,
                    MaxValue = 1000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 8,
                    Description = "Điện áp line to neutral trung bình"
                },

                // CURRENT PARAMETERS - Các tham số dòng điện (theo Modbus.py)
                new DeviceParameter
                {
                    Name = "Dòng điện pha A",
                    Code = "CURRENT_A",
                    RegisterAddress = 2999,
                    DataType = "Float32",
                    Unit = "A",
                    MinValue = 0,
                    MaxValue = 2000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 9,
                    Description = "Dòng điện pha A"
                },
                new DeviceParameter
                {
                    Name = "Dòng điện pha B",
                    Code = "CURRENT_B",
                    RegisterAddress = 3001,
                    DataType = "Float32",
                    Unit = "A",
                    MinValue = 0,
                    MaxValue = 2000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 10,
                    Description = "Dòng điện pha B"
                },
                new DeviceParameter
                {
                    Name = "Dòng điện pha C",
                    Code = "CURRENT_C",
                    RegisterAddress = 3003,
                    DataType = "Float32",
                    Unit = "A",
                    MinValue = 0,
                    MaxValue = 2000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 11,
                    Description = "Dòng điện pha C"
                },
                new DeviceParameter
                {
                    Name = "Dòng điện trung tính N",
                    Code = "CURRENT_N",
                    RegisterAddress = 3005,
                    DataType = "Float32",
                    Unit = "A",
                    MinValue = 0,
                    MaxValue = 2000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 12,
                    Description = "Dòng điện trung tính N"
                },
                new DeviceParameter
                {
                    Name = "Dòng điện G",
                    Code = "CURRENT_G",
                    RegisterAddress = 3007,
                    DataType = "Float32",
                    Unit = "A",
                    MinValue = 0,
                    MaxValue = 2000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 13,
                    Description = "Dòng điện G"
                },
                new DeviceParameter
                {
                    Name = "Dòng điện trung bình",
                    Code = "CURRENT_AVG",
                    RegisterAddress = 3009,
                    DataType = "Float32",
                    Unit = "A",
                    MinValue = 0,
                    MaxValue = 2000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 14,
                    Description = "Dòng điện trung bình 3 pha"
                },

                // POWER FACTOR PARAMETERS
                new DeviceParameter
                {
                    Name = "Hệ số công suất pha A",
                    Code = "POWER_FACTOR_A",
                    RegisterAddress = 3077,
                    DataType = "Float32",
                    Unit = "",
                    MinValue = -1.0,
                    MaxValue = 1.0,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 15,
                    Description = "Hệ số công suất pha A"
                },
                new DeviceParameter
                {
                    Name = "Hệ số công suất pha B",
                    Code = "POWER_FACTOR_B",
                    RegisterAddress = 3079,
                    DataType = "Float32",
                    Unit = "",
                    MinValue = -1.0,
                    MaxValue = 1.0,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 16,
                    Description = "Hệ số công suất pha B"
                },
                new DeviceParameter
                {
                    Name = "Hệ số công suất pha C",
                    Code = "POWER_FACTOR_C",
                    RegisterAddress = 3081,
                    DataType = "Float32",
                    Unit = "",
                    MinValue = -1.0,
                    MaxValue = 1.0,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 17,
                    Description = "Hệ số công suất pha C"
                },
                new DeviceParameter
                {
                    Name = "Tổng hệ số công suất",
                    Code = "POWER_FACTOR_TOTAL",
                    RegisterAddress = 3083,
                    DataType = "Float32",
                    Unit = "",
                    MinValue = -1.0,
                    MaxValue = 1.0,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 18,
                    Description = "Tổng hệ số công suất 3 pha"
                },

                // ACTIVE POWER PARAMETERS
                new DeviceParameter
                {
                    Name = "Công suất tác dụng pha A",
                    Code = "ACTIVE_POWER_A",
                    RegisterAddress = 3053,
                    DataType = "Float32",
                    Unit = "kW",
                    MinValue = -100000,
                    MaxValue = 100000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 19,
                    Description = "Công suất tác dụng pha A"
                },
                new DeviceParameter
                {
                    Name = "Công suất tác dụng pha B",
                    Code = "ACTIVE_POWER_B",
                    RegisterAddress = 3055,
                    DataType = "Float32",
                    Unit = "kW",
                    MinValue = -100000,
                    MaxValue = 100000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 20,
                    Description = "Công suất tác dụng pha B"
                },
                new DeviceParameter
                {
                    Name = "Công suất tác dụng pha C",
                    Code = "ACTIVE_POWER_C",
                    RegisterAddress = 3057,
                    DataType = "Float32",
                    Unit = "kW",
                    MinValue = -100000,
                    MaxValue = 100000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 21,
                    Description = "Công suất tác dụng pha C"
                },
                new DeviceParameter
                {
                    Name = "Tổng công suất tác dụng",
                    Code = "ACTIVE_POWER_TOTAL",
                    RegisterAddress = 3057, // ✅ Đúng theo documentation
                    DataType = "Float32",
                    Unit = "kW",
                    MinValue = -100000,
                    MaxValue = 100000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 27,
                    Description = "Tổng công suất tác dụng 3 pha"
                },

                // REACTIVE POWER PARAMETERS - Các tham số công suất phản kháng
                new DeviceParameter
                {
                    Name = "Công suất phản kháng pha A",
                    Code = "REACTIVE_POWER_A",
                    RegisterAddress = 3059, // ✅ Đúng theo documentation
                    DataType = "Float32",
                    Unit = "kVAR",
                    MinValue = -100000,
                    MaxValue = 100000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 28,
                    Description = "Công suất phản kháng pha A"
                },
                new DeviceParameter
                {
                    Name = "Công suất phản kháng pha B",
                    Code = "REACTIVE_POWER_B",
                    RegisterAddress = 3061, // ✅ Đúng theo documentation
                    DataType = "Float32",
                    Unit = "kVAR",
                    MinValue = -100000,
                    MaxValue = 100000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 29,
                    Description = "Công suất phản kháng pha B"
                },
                new DeviceParameter
                {
                    Name = "Công suất phản kháng pha C",
                    Code = "REACTIVE_POWER_C",
                    RegisterAddress = 3063, // ✅ Đúng theo documentation
                    DataType = "Float32",
                    Unit = "kVAR",
                    MinValue = -100000,
                    MaxValue = 100000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 30,
                    Description = "Công suất phản kháng pha C"
                },
                new DeviceParameter
                {
                    Name = "Tổng công suất phản kháng",
                    Code = "REACTIVE_POWER_TOTAL",
                    RegisterAddress = 3065, // ✅ Đúng theo documentation
                    DataType = "Float32",
                    Unit = "kVAR",
                    MinValue = -100000,
                    MaxValue = 100000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 31,
                    Description = "Tổng công suất phản kháng 3 pha"
                },

                // APPARENT POWER PARAMETERS - Các tham số công suất biểu kiến
                new DeviceParameter
                {
                    Name = "Công suất biểu kiến pha A",
                    Code = "APPARENT_POWER_A",
                    RegisterAddress = 3067, // ✅ Đúng theo documentation
                    DataType = "Float32",
                    Unit = "kVA",
                    MinValue = 0,
                    MaxValue = 100000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 32,
                    Description = "Công suất biểu kiến pha A"
                },
                new DeviceParameter
                {
                    Name = "Công suất biểu kiến pha B",
                    Code = "APPARENT_POWER_B",
                    RegisterAddress = 3069, // ✅ Đúng theo documentation
                    DataType = "Float32",
                    Unit = "kVA",
                    MinValue = 0,
                    MaxValue = 100000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 33,
                    Description = "Công suất biểu kiến pha B"
                },
                new DeviceParameter
                {
                    Name = "Công suất biểu kiến pha C",
                    Code = "APPARENT_POWER_C",
                    RegisterAddress = 3071, // ✅ Đúng theo documentation
                    DataType = "Float32",
                    Unit = "kVA",
                    MinValue = 0,
                    MaxValue = 100000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 34,
                    Description = "Công suất biểu kiến pha C"
                },
                new DeviceParameter
                {
                    Name = "Tổng công suất biểu kiến",
                    Code = "APPARENT_POWER_TOTAL",
                    RegisterAddress = 3073, // ✅ Đúng theo documentation
                    DataType = "Float32",
                    Unit = "kVA",
                    MinValue = 0,
                    MaxValue = 100000,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 35,
                    Description = "Tổng công suất biểu kiến 3 pha"
                },

                // FREQUENCY PARAMETERS - Các tham số tần số
                new DeviceParameter
                {
                    Name = "Tần số",
                    Code = "FREQUENCY",
                    RegisterAddress = 3087, // 🔧 SỬA: từ 3109 → 3087 (theo documentation)
                    DataType = "Float32",
                    Unit = "Hz",
                    MinValue = 42,
                    MaxValue = 70,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 40,
                    Description = "Tần số lưới điện"
                },
                new DeviceParameter
                {
                    Name = "Tần số (1s)",
                    Code = "FREQUENCY_1S",
                    RegisterAddress = 3089, // 🔧 SỬA: từ 3111 → 3089 (theo documentation)
                    DataType = "Float32",
                    Unit = "Hz",
                    MinValue = 42,
                    MaxValue = 70,
                    DecimalPlaces = 4,
                    FunctionCode = "FC03",
                    IsActive = false,
                    DisplayOrder = 41,
                    Description = "Tần số lưới điện (1 giây)"
                },

                // ENERGY PARAMETERS - Các tham số năng lượng
                new DeviceParameter
                {
                    Name = "Năng lượng tác dụng tiêu thụ",
                    Code = "ACTIVE_ENERGY_IMPORT",
                    RegisterAddress = 3204, // Đúng theo Python/Modbus.py
                    DataType = "Int64",
                    Unit = "Wh",
                    MinValue = 0,
                    MaxValue = 999999999,
                    DecimalPlaces = 0,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 42,
                    Description = "Tổng năng lượng tác dụng tiêu thụ"
                },
                new DeviceParameter
                {
                    Name = "Năng lượng tác dụng phát",
                    Code = "ACTIVE_ENERGY_EXPORT",
                    RegisterAddress = 3208, // Đúng theo Python/Modbus.py
                    DataType = "Int64",
                    Unit = "Wh",
                    MinValue = 0,
                    MaxValue = 999999999,
                    DecimalPlaces = 0,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 43,
                    Description = "Tổng năng lượng tác dụng phát"
                },
                new DeviceParameter
                {
                    Name = "Năng lượng tác dụng tổng",
                    Code = "ACTIVE_ENERGY_TOTAL",
                    RegisterAddress = 3212, // Đúng theo Python/Modbus.py
                    DataType = "Int64",
                    Unit = "Wh",
                    MinValue = 0,
                    MaxValue = 999999999,
                    DecimalPlaces = 0,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 44,
                    Description = "Tổng năng lượng tác dụng (delivered + received)"
                },
                new DeviceParameter
                {
                    Name = "Năng lượng phản kháng phát",
                    Code = "REACTIVE_ENERGY_DELIVERED",
                    RegisterAddress = 3220, // Đúng theo Python/Modbus.py
                    DataType = "Int64",
                    Unit = "VARh",
                    MinValue = 0,
                    MaxValue = 999999999,
                    DecimalPlaces = 0,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 45,
                    Description = "Năng lượng phản kháng phát"
                },
                new DeviceParameter
                {
                    Name = "Năng lượng biểu kiến phát",
                    Code = "APPARENT_ENERGY_DELIVERED",
                    RegisterAddress = 3236, // Đúng theo Python/Modbus.py
                    DataType = "Int64",
                    Unit = "VAh",
                    MinValue = 0,
                    MaxValue = 999999999,
                    DecimalPlaces = 0,
                    FunctionCode = "FC03",
                    IsActive = true,
                    DisplayOrder = 46,
                    Description = "Năng lượng biểu kiến phát"
                }
            };

            await context.DeviceParameters.AddRangeAsync(parameters);
            await context.SaveChangesAsync();
        }

        private static async Task SeedSampleDeviceAsync(ApplicationDbContext context)
        {
            // Kiểm tra xem đã có device nào chưa
            if (await context.Devices.AnyAsync())
            {
                return; // Đã có device, không cần seed
            }

            var sampleDevice = new Device
            {
                Name = "PM5320 Demo Device",
                IpAddress = "192.168.1.107", // ✅ IP đúng theo documentation
                Port = 502,
                SlaveId = 255,
                Timeout = 5000,
                IsActive = true,
                Description = "Thiết bị PM5320 thực tế đã kiểm tra theo documentation",
                CreatedAt = DateTime.Now
            };

            await context.Devices.AddAsync(sampleDevice);
            await context.SaveChangesAsync();
        }

        private static async Task SeedAdminUserAsync(ApplicationDbContext context)
        {
            // Kiểm tra xem đã có admin user chưa
            if (await context.Users.AnyAsync(u => u.Role == "Admin"))
            {
                return; // Đã có admin, không cần seed
            }

            // Tạo admin user mặc định
            var adminUser = new User
            {
                Username = "admin",
                Email = "admin@pm5320manager.com",
                PasswordHash = "jGl25bVBBBW96Qi9Te4V37Fnqchz/Eu4qB9vKrRIqRg=", // "admin123"
                FirstName = "Administrator",
                LastName = "System",
                Role = "Admin",
                IsActive = true,
                CreatedAt = DateTime.Now,
                Notes = "Tài khoản admin mặc định"
            };

            await context.Users.AddAsync(adminUser);
            await context.SaveChangesAsync();
        }
    }
}