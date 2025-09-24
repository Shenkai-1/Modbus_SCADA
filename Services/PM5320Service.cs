using PM5320Manager.Models;
using System.Net.Sockets;
using System.Net;

namespace PM5320Manager.Services
{
    public class PM5320Service : IPM5320Service
    {
        private readonly ILogger<PM5320Service> _logger;
        private ProtocolConfig _config;

        // Modbus register addresses (theo file Python)
        private const ushort VOLTAGE_L1N_ADDRESS = 3035;
        private const ushort FREQUENCY_ADDRESS = 3109;
        private const ushort CURRENT_A_ADDRESS = 2999;
        private const ushort ACTIVE_POWER_A_ADDRESS = 3053;
        private const ushort POWER_FACTOR_A_ADDRESS = 3077;

        // Register mapping: mapping code <-> register address đúng như modbus.py và parameter.csv
        private readonly Dictionary<string, ushort> _registerMap = new()
        {
            { "VOLTAGE_L1L2_1S", 3019 },
            { "VOLTAGE_L2L3_1S", 3021 },
            { "VOLTAGE_L3L1_1S", 3023 },
            { "VOLTAGE_LL_AVG", 3025 },
            { "VOLTAGE_L1N_1S", 3027 },
            { "VOLTAGE_L2N_1S", 3029 },
            { "VOLTAGE_L3N_1S", 3031 },
            { "VOLTAGE_LN_AVG", 3035 },
            { "CURRENT_A", 2999 },
            { "CURRENT_B", 3001 },
            { "CURRENT_C", 3003 },
            { "CURRENT_N", 3005 },
            { "CURRENT_G", 3007 },
            { "CURRENT_AVG", 3009 },
            { "POWER_FACTOR_A", 3077 },
            { "POWER_FACTOR_B", 3079 },
            { "POWER_FACTOR_C", 3081 },
            { "POWER_FACTOR_TOTAL", 3083 },
            { "ACTIVE_POWER_A", 3053 },
            { "ACTIVE_POWER_B", 3055 },
            { "ACTIVE_POWER_C", 3057 },
            { "ACTIVE_POWER_TOTAL", 3057 },
            { "REACTIVE_POWER_A", 3059 },
            { "REACTIVE_POWER_B", 3061 },
            { "REACTIVE_POWER_C", 3063 },
            { "REACTIVE_POWER_TOTAL", 3065 },
            { "APPARENT_POWER_A", 3067 },
            { "APPARENT_POWER_B", 3069 },
            { "APPARENT_POWER_C", 3071 },
            { "APPARENT_POWER_TOTAL", 3073 },
            { "FREQUENCY", 3109 },
            { "ACTIVE_ENERGY_IMPORT", 3204 },
            { "ACTIVE_ENERGY_EXPORT", 3208 },
            { "ACTIVE_ENERGY_TOTAL", 3212 },
            { "REACTIVE_ENERGY_DELIVERED", 3220 },
            { "APPARENT_ENERGY_DELIVERED", 3236 },
        };

        public PM5320Service(ILogger<PM5320Service> logger)
        {
            _logger = logger;
            _config = new ProtocolConfig();
        }

        public ProtocolConfig GetCurrentConfig()
        {
            return _config;
        }

        public void UpdateConfig(ProtocolConfig config)
        {
            _config = config;
        }

        public async Task<PM5320Data> ReadDataAsync()
        {
            try
            {
                switch (_config.Protocol)
                {
                    case Models.ProtocolType.ModbusTcp:
                        return await ReadModbusDataAsync();
                    case Models.ProtocolType.BacnetIp:
                        return await ReadBacnetDataAsync();
                    default:
                        throw new NotSupportedException($"Giao thức {_config.Protocol} không được hỗ trợ");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đọc dữ liệu từ PM5320");
                return new PM5320Data
                {
                    IsConnected = false,
                    ErrorMessage = ex.Message,
                    LastUpdate = DateTime.Now
                };
            }
        }

        private async Task<PM5320Data> ReadModbusDataAsync()
        {
            return await GetDataAsync();
        }



        private static ushort transactionId = 1;

        private async Task<(bool success, ushort reg1, ushort reg2)> ReadModbusRegisters(NetworkStream stream, ushort address)
        {
            try
            {
                var request = new byte[12];
                
                // MBAP Header
                request[0] = (byte)(transactionId >> 8);     // Transaction ID High
                request[1] = (byte)(transactionId & 0xFF);   // Transaction ID Low
                request[2] = 0x00;                           // Protocol ID High
                request[3] = 0x00;                           // Protocol ID Low
                request[4] = 0x00;                           // Length High
                request[5] = 0x06;                           // Length Low (6 bytes follow)
                request[6] = _config.SlaveId;                // Unit ID
                
                // PDU
                request[7] = 0x03;                           // Function Code (Holding Registers)
                request[8] = (byte)(address >> 8);           // Starting Address High
                request[9] = (byte)(address & 0xFF);         // Starting Address Low
                request[10] = 0x00;                          // Quantity High
                request[11] = 0x02;                          // Quantity Low (2 registers)
                
                transactionId++;
                
                // Gửi request
                await stream.WriteAsync(request, 0, request.Length);
                
                // Đọc response
                var response = new byte[13]; // MBAP + FC + byte_count + 4 data bytes
                int totalRead = 0;
                
                while (totalRead < response.Length)
                {
                    int read = await stream.ReadAsync(response, totalRead, response.Length - totalRead);
                    if (read == 0) break;
                    totalRead += read;
                }
                
                if (totalRead >= 9 && response[7] == 0x03 && response[8] == 4)
                {
                    ushort reg1 = (ushort)((response[9] << 8) | response[10]);
                    ushort reg2 = (ushort)((response[11] << 8) | response[12]);
                    return (true, reg1, reg2);
                }
                
                return (false, 0, 0);
            }
            catch (Exception ex)
            {
                _logger.LogDebug("Lỗi khi đọc registers: {Error}", ex.Message);
                return (false, 0, 0);
            }
        }

        // Hàm đọc 4 thanh ghi liên tiếp và giải mã Int64 (big-endian)
        private async Task<(bool success, long value)> ReadModbusRegistersInt64(NetworkStream stream, ushort address)
        {
            try
            {
                var request = new byte[12];
                request[0] = (byte)(transactionId >> 8);
                request[1] = (byte)(transactionId & 0xFF);
                request[2] = 0x00;
                request[3] = 0x00;
                request[4] = 0x00;
                request[5] = 0x06;
                request[6] = _config.SlaveId;
                request[7] = 0x03;
                request[8] = (byte)(address >> 8);
                request[9] = (byte)(address & 0xFF);
                request[10] = 0x00;
                request[11] = 0x04; // 4 registers (8 bytes)
                transactionId++;
                await stream.WriteAsync(request, 0, request.Length);
                var response = new byte[17]; // MBAP + FC + byte_count + 8 data bytes
                int totalRead = 0;
                while (totalRead < response.Length)
                {
                    int read = await stream.ReadAsync(response, totalRead, response.Length - totalRead);
                    if (read == 0) break;
                    totalRead += read;
                }
                if (totalRead >= 13 && response[7] == 0x03 && response[8] == 8)
                {
                    // 8 bytes data: response[9]..[16]
                    byte[] dataBytes = new byte[8];
                    for (int i = 0; i < 8; i++)
                        dataBytes[i] = response[9 + i];
                    if (BitConverter.IsLittleEndian)
                        Array.Reverse(dataBytes);
                    long value = BitConverter.ToInt64(dataBytes, 0);
                    return (true, value);
                }
                return (false, 0);
            }
            catch (Exception ex)
            {
                _logger.LogDebug("Lỗi khi đọc Int64 registers: {Error}", ex.Message);
                return (false, 0);
            }
        }


        private async Task<PM5320Data> ReadBacnetDataAsync()
        {
            var data = new PM5320Data();
            
            try
            {
                // Placeholder cho BACnet implementation
                _logger.LogWarning("BACnet implementation chưa được hoàn thiện");
                
                await Task.Delay(100); // Để tránh warning về async method
                
                data.IsConnected = false;
                data.ErrorMessage = "BACnet implementation đang được phát triển";
                data.LastUpdate = DateTime.Now;
                
                return data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đọc dữ liệu BACnet");
                data.IsConnected = false;
                data.ErrorMessage = ex.Message;
                data.LastUpdate = DateTime.Now;
                return data;
            }
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                switch (_config.Protocol)
                {
                    case Models.ProtocolType.ModbusTcp:
                        return await TestModbusConnectionAsync();
                    case Models.ProtocolType.BacnetIp:
                        return await TestBacnetConnectionAsync();
                    default:
                        return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi test kết nối");
                return false;
            }
        }

        private async Task<bool> TestModbusConnectionAsync()
        {
            try
            {
                _logger.LogInformation("Đang test kết nối Modbus tới {IpAddress}:{Port}", _config.IpAddress, _config.Port);

                using var tcpClient = new TcpClient();
                tcpClient.ReceiveTimeout = _config.Timeout;
                tcpClient.SendTimeout = _config.Timeout;

                await tcpClient.ConnectAsync(_config.IpAddress, _config.Port);

                var stream = tcpClient.GetStream();

                // Ưu tiên test bằng VOLTAGE_L1L2_1S, nếu không có thì lấy key đầu tiên
                ushort testRegister = 0;
                if (_registerMap.ContainsKey("VOLTAGE_L1L2_1S"))
                    testRegister = _registerMap["VOLTAGE_L1L2_1S"];
                else
                    testRegister = _registerMap.Values.First();

                var result = await ReadModbusRegisters(stream, testRegister);
                if (result.success)
                {
                    _logger.LogInformation("Kết nối Modbus thành công và có thể đọc được dữ liệu");
                    return true;
                }
                else
                {
                    _logger.LogWarning("Kết nối thành công nhưng không thể đọc được register");
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi kết nối Modbus tới {IpAddress}:{Port}", _config.IpAddress, _config.Port);
                return false;
            }
        }

        private async Task<bool> TestBacnetConnectionAsync()
        {
            try
            {
                // Placeholder cho BACnet connection test
                _logger.LogWarning("BACnet connection test chưa được implement");
                await Task.Delay(100); // Để tránh warning về async method
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi test kết nối BACnet");
                return false;
            }
        }

        public async Task<PM5320Data> GetDataAsync()
        {
            var data = new PM5320Data();
            
            try
            {
                using var client = new TcpClient();
                client.ReceiveTimeout = 5000;
                client.SendTimeout = 5000;
                
                await client.ConnectAsync(_config.IpAddress, _config.Port);
                _logger.LogInformation($"✅ Connected to PM5320 at {_config.IpAddress}:{_config.Port}");
                
                var stream = client.GetStream();
                
                // Read all documented registers from PM5320
                await ReadAllDocumentedRegisters(stream, data);
                
                data.IsConnected = true;
                data.LastUpdate = DateTime.Now;
                
                _logger.LogInformation($"✅ Successfully read data from PM5320");
                
                return data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"❌ Failed to read data from PM5320");
                return new PM5320Data 
                { 
                    IsConnected = false, 
                    LastUpdate = DateTime.Now,
                    ErrorMessage = ex.Message 
                };
            }
        }

        private async Task ReadSystemStatus(NetworkStream stream, PM5320Data data)
        {
            try
            {
                // Read system status register
                var result = await ReadModbusRegisters(stream, _registerMap["SystemStatus"]);
                if (result.success)
                {
                    _logger.LogInformation($"System Status: {result.reg1:X4} {result.reg2:X4}");
                    // System status indicates if device is working
                    data.IsConnected = true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Could not read system status: {ex.Message}");
            }
        }

        private async Task ReadVoltageData(NetworkStream stream, PM5320Data data)
        {
            try
            {
                // Try to read voltage from known working register
                var result = await ReadModbusRegisters(stream, _registerMap["VoltageL1N"]);
                if (result.success)
                {
                    var voltage = ConvertRegistersToFloat(result.reg1, result.reg2);
                    
                    // Check if voltage is reasonable (0-1000V)
                    if (voltage >= 0 && voltage <= 1000)
                    {
                        data.VoltageL1N = voltage;
                        _logger.LogInformation($"Voltage L1-N: {voltage:F2}V");
                    }
                    else
                    {
                        data.VoltageL1N = 0;
                        _logger.LogWarning($"Voltage reading unreasonable: {voltage:F2}V (raw: {result.reg1:X4} {result.reg2:X4})");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Could not read voltage: {ex.Message}");
            }
        }

        private async Task ReadFrequencyData(NetworkStream stream, PM5320Data data)
        {
            try
            {
                var result = await ReadModbusRegisters(stream, _registerMap["Frequency"]);
                if (result.success)
                {
                    var frequency = ConvertRegistersToFloat(result.reg1, result.reg2);
                    if (IsReasonableValue(frequency))
                    {
                        data.Frequency = frequency;
                        _logger.LogInformation($"Frequency: {frequency:F2}Hz");
                    }
                    else
                    {
                        _logger.LogWarning($"Frequency reading unreasonable: {frequency:F2}Hz (raw: {result.reg1:X4} {result.reg2:X4})");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Could not read frequency: {ex.Message}");
            }
        }

        private async Task ReadCurrentData(NetworkStream stream, PM5320Data data)
        {
            try
            {
                var result = await ReadModbusRegisters(stream, _registerMap["CurrentA"]);
                if (result.success)
                {
                    var current = ConvertRegistersToFloat(result.reg1, result.reg2);
                    if (IsReasonableValue(current))
                    {
                        data.CurrentA = current;
                        _logger.LogInformation($"Current A: {current:F2}A");
                    }
                    else
                    {
                        _logger.LogWarning($"Current reading unreasonable: {current:F2}A (raw: {result.reg1:X4} {result.reg2:X4})");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Could not read current: {ex.Message}");
            }
        }

        private async Task ReadPowerData(NetworkStream stream, PM5320Data data)
        {
            try
            {
                var result = await ReadModbusRegisters(stream, _registerMap["ActivePowerA"]);
                if (result.success)
                {
                    var power = ConvertRegistersToFloat(result.reg1, result.reg2);
                    if (IsReasonableValue(power))
                    {
                        data.ActivePowerA = power;
                        _logger.LogInformation($"Active Power: {power:F2}W");
                    }
                    else
                    {
                        _logger.LogWarning($"Active Power reading unreasonable: {power:F2}W (raw: {result.reg1:X4} {result.reg2:X4})");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Could not read active power: {ex.Message}");
            }
        }

        private async Task ReadPowerFactorData(NetworkStream stream, PM5320Data data)
        {
            try
            {
                var result = await ReadModbusRegisters(stream, _registerMap["PowerFactorA"]);
                if (result.success)
                {
                    var powerFactor = ConvertRegistersToFloat(result.reg1, result.reg2);
                    if (IsReasonableValue(powerFactor))
                    {
                        data.PowerFactorA = powerFactor;
                        _logger.LogInformation($"Power Factor: {powerFactor:F2}");
                    }
                    else
                    {
                        _logger.LogWarning($"Power Factor reading unreasonable: {powerFactor:F2} (raw: {result.reg1:X4} {result.reg2:X4})");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Could not read power factor: {ex.Message}");
            }
        }

        private async Task ReadExtendedData(NetworkStream stream, PM5320Data data)
        {
            try
            {
                // Try to read from extended registers to find meaningful data
                var extendedData = new List<float>();
                
                foreach (var register in new[] { "ExtReg1", "ExtReg2", "ExtReg3", "ExtReg4" })
                {
                    var result = await ReadModbusRegisters(stream, _registerMap[register]);
                    if (result.success)
                    {
                        var value = ConvertRegistersToFloat(result.reg1, result.reg2);
                        extendedData.Add(value);
                        _logger.LogInformation($"{register}: {value:F2} (raw: {result.reg1:X4} {result.reg2:X4})");
                    }
                }
                
                // Try to interpret extended data as electrical measurements
                if (extendedData.Count > 0)
                {
                    // Heuristic: try to find reasonable electrical values
                    for (int i = 0; i < extendedData.Count; i++)
                    {
                        var value = extendedData[i];
                        
                        // Check if it could be frequency (45-65 Hz)
                        if (value >= 45 && value <= 65)
                        {
                            data.Frequency = value;
                            _logger.LogInformation($"Found frequency: {value:F2}Hz");
                        }
                        // Check if it could be current (0-2000A)
                        else if (value >= 0 && value <= 2000)
                        {
                            data.CurrentA = value;
                            _logger.LogInformation($"Found current: {value:F2}A");
                        }
                        // Check if it could be power factor (0-1)
                        else if (value >= 0 && value <= 1)
                        {
                            data.PowerFactorA = value;
                            _logger.LogInformation($"Found power factor: {value:F2}");
                        }
                        // Check if it could be power (0-100kW)
                        else if (value >= 0 && value <= 100000)
                        {
                            data.ActivePowerA = value;
                            _logger.LogInformation($"Found power: {value:F2}W");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Could not read extended data: {ex.Message}");
            }
        }

        private float ConvertRegistersToFloat(ushort reg1, ushort reg2)
        {
            // Thử nhiều cách chuyển đổi byte như Python code
            var potentialValues = new Dictionary<string, float>();
            
            try
            {
                // 1. Big-endian: reg1 là high, reg2 là low
                byte[] bytesBE = {
                    (byte)(reg1 >> 8), (byte)(reg1 & 0xFF),
                    (byte)(reg2 >> 8), (byte)(reg2 & 0xFF)
                };
                if (BitConverter.IsLittleEndian)
                    Array.Reverse(bytesBE);
                potentialValues["big_endian"] = BitConverter.ToSingle(bytesBE, 0);
            }
            catch
            {
                potentialValues["big_endian"] = float.NaN;
            }
            
            try
            {
                // 2. Little-endian: reg1 là low, reg2 là high
                byte[] bytesLE = {
                    (byte)(reg1 & 0xFF), (byte)(reg1 >> 8),
                    (byte)(reg2 & 0xFF), (byte)(reg2 >> 8)
                };
                if (BitConverter.IsLittleEndian)
                    Array.Reverse(bytesLE);
                potentialValues["little_endian"] = BitConverter.ToSingle(bytesLE, 0);
            }
            catch
            {
                potentialValues["little_endian"] = float.NaN;
            }
            
            try
            {
                // 3. Modbus swapped: reg2 là high, reg1 là low
                byte[] bytesSwapped = {
                    (byte)(reg2 >> 8), (byte)(reg2 & 0xFF),
                    (byte)(reg1 >> 8), (byte)(reg1 & 0xFF)
                };
                if (BitConverter.IsLittleEndian)
                    Array.Reverse(bytesSwapped);
                potentialValues["modbus_swapped"] = BitConverter.ToSingle(bytesSwapped, 0);
            }
            catch
            {
                potentialValues["modbus_swapped"] = float.NaN;
            }
            
            // Thử tất cả các cách và chọn giá trị hợp lý nhất
            var reasonableValues = new List<(string method, float value)>();
            
            foreach (var kvp in potentialValues)
            {
                if (!float.IsNaN(kvp.Value) && !float.IsInfinity(kvp.Value))
                {
                    // Kiểm tra tính hợp lý của giá trị
                    if (IsReasonableValue(kvp.Value))
                    {
                        reasonableValues.Add((kvp.Key, kvp.Value));
                    }
                }
            }
            
            // Nếu có giá trị hợp lý, chọn giá trị đầu tiên
            if (reasonableValues.Count > 0)
            {
                var selected = reasonableValues[0];
                _logger.LogDebug($"Using {selected.method} conversion: {selected.value}");
                return selected.value;
            }
            
            // Nếu không có giá trị hợp lý, thử tất cả các giá trị
            foreach (var kvp in potentialValues)
            {
                if (!float.IsNaN(kvp.Value) && !float.IsInfinity(kvp.Value))
                {
                    _logger.LogDebug($"Using {kvp.Key} conversion: {kvp.Value}");
                    return kvp.Value;
                }
            }
            
            // Nếu tất cả đều thất bại, trả về 0
            _logger.LogWarning($"All float conversions failed for registers {reg1:X4} {reg2:X4}");
            return 0f;
        }
        
        private bool IsReasonableValue(float value)
        {
            // Check for NaN or Infinity
            if (float.IsNaN(value) || float.IsInfinity(value))
                return false;
            
            // Check for reasonable electrical values
            // Voltage: 0-1000V
            if (value >= 0 && value <= 1000)
                return true;
            
            // Frequency: 45-65Hz
            if (value >= 40 && value <= 65)
                return true;
            
            // Current: 0-2000A
            if (value >= 0 && value <= 2000)
                return true;
            
            // Power: 0-100000W (100kW)
            if (value >= 0 && value <= 100000)
                return true;
            
            // Power Factor: -1 to 1
            if (value >= -1 && value <= 1)
                return true;
            
            // Temperature: -50 to 150°C
            if (value >= -50 && value <= 150)
                return true;
            
            // Energy: 0-999999 kWh
            if (value >= 0 && value <= 999999)
                return true;
            
            // If none of the above, it might still be valid but unusual
            // Log it for debugging
            _logger.LogDebug($"Unusual value detected: {value}, but allowing it");
            return true;
        }

        private async Task ReadAllDocumentedRegisters(NetworkStream stream, PM5320Data data)
        {
            try
            {
                _logger.LogInformation("Reading all documented registers from PM5320 device...");

                // Voltage
                await ReadRegisterSafely(stream, data, "VOLTAGE_L1L2_1S", (d, v) => d.VoltageL1L2_1s = v);
                await ReadRegisterSafely(stream, data, "VOLTAGE_L2L3_1S", (d, v) => d.VoltageL2L3_1s = v);
                await ReadRegisterSafely(stream, data, "VOLTAGE_L3L1_1S", (d, v) => d.VoltageL3L1_1s = v);
                await ReadRegisterSafely(stream, data, "VOLTAGE_LL_AVG", (d, v) => d.VoltageLLAvg = v);
                await ReadRegisterSafely(stream, data, "VOLTAGE_L1N_1S", (d, v) => d.VoltageL1N1s = v);
                await ReadRegisterSafely(stream, data, "VOLTAGE_L2N_1S", (d, v) => d.VoltageL2N1s = v);
                await ReadRegisterSafely(stream, data, "VOLTAGE_L3N_1S", (d, v) => d.VoltageL3N1s = v);
                await ReadRegisterSafely(stream, data, "VOLTAGE_LN_AVG", (d, v) => d.VoltageLNAvg = v);

                // Current
                await ReadRegisterSafely(stream, data, "CURRENT_A", (d, v) => d.CurrentA = v);
                await ReadRegisterSafely(stream, data, "CURRENT_B", (d, v) => d.CurrentB = v);
                await ReadRegisterSafely(stream, data, "CURRENT_C", (d, v) => d.CurrentC = v);
                await ReadRegisterSafely(stream, data, "CURRENT_N", (d, v) => d.CurrentN = v);
                await ReadRegisterSafely(stream, data, "CURRENT_G", (d, v) => d.CurrentG = v);
                await ReadRegisterSafely(stream, data, "CURRENT_AVG", (d, v) => d.CurrentAvg = v);

                // Power Factor
                await ReadRegisterSafely(stream, data, "POWER_FACTOR_A", (d, v) => d.PowerFactorA = v);
                await ReadRegisterSafely(stream, data, "POWER_FACTOR_B", (d, v) => d.PowerFactorB = v);
                await ReadRegisterSafely(stream, data, "POWER_FACTOR_C", (d, v) => d.PowerFactorC = v);
                await ReadRegisterSafely(stream, data, "POWER_FACTOR_TOTAL", (d, v) => d.PowerFactorTotal = v);

                // Active Power
                await ReadRegisterSafely(stream, data, "ACTIVE_POWER_A", (d, v) => d.ActivePowerA = v);
                await ReadRegisterSafely(stream, data, "ACTIVE_POWER_B", (d, v) => d.ActivePowerB = v);
                await ReadRegisterSafely(stream, data, "ACTIVE_POWER_C", (d, v) => d.ActivePowerC = v);
                await ReadRegisterSafely(stream, data, "ACTIVE_POWER_TOTAL", (d, v) => d.ActivePowerTotal = v);

                // Reactive Power
                await ReadRegisterSafely(stream, data, "REACTIVE_POWER_A", (d, v) => d.ReactivePowerA = v);
                await ReadRegisterSafely(stream, data, "REACTIVE_POWER_B", (d, v) => d.ReactivePowerB = v);
                await ReadRegisterSafely(stream, data, "REACTIVE_POWER_C", (d, v) => d.ReactivePowerC = v);
                await ReadRegisterSafely(stream, data, "REACTIVE_POWER_TOTAL", (d, v) => d.ReactivePowerTotal = v);

                // Apparent Power
                await ReadRegisterSafely(stream, data, "APPARENT_POWER_A", (d, v) => d.ApparentPowerA = v);
                await ReadRegisterSafely(stream, data, "APPARENT_POWER_B", (d, v) => d.ApparentPowerB = v);
                await ReadRegisterSafely(stream, data, "APPARENT_POWER_C", (d, v) => d.ApparentPowerC = v);
                await ReadRegisterSafely(stream, data, "APPARENT_POWER_TOTAL", (d, v) => d.ApparentPowerTotal = v);

                // Frequency
                await ReadRegisterSafely(stream, data, "FREQUENCY", (d, v) => d.Frequency = v);

                // Energy (Int64)
                var int64Regs = new (string code, Action<PM5320Data, long> setProp)[] {
                    ("ACTIVE_ENERGY_IMPORT", (d, v) => d.ActiveEnergyImport = v),
                    ("ACTIVE_ENERGY_EXPORT", (d, v) => d.ActiveEnergyExport = v),
                    ("ACTIVE_ENERGY_TOTAL", (d, v) => d.ActiveEnergyTotal = v),
                    ("REACTIVE_ENERGY_DELIVERED", (d, v) => d.ReactiveEnergyDelivered = v),
                    ("APPARENT_ENERGY_DELIVERED", (d, v) => d.ApparentEnergyDelivered = v),
                };
                foreach (var (code, setProp) in int64Regs)
                {
                    if (_registerMap.TryGetValue(code, out var addr))
                    {
                        var (ok, value) = await ReadModbusRegistersInt64(stream, addr);
                        if (ok) setProp(data, value);
                        else setProp(data, 0);
                    }
                }

                _logger.LogInformation("✅ Completed reading all documented registers");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error reading documented registers from PM5320");
            }
        }

        private async Task ReadRegisterSafely(NetworkStream stream, PM5320Data data, string registerName, Action<PM5320Data, float> setValue)
        {
            try
            {
                if (_registerMap.ContainsKey(registerName))
                {
                    var result = await ReadModbusRegisters(stream, _registerMap[registerName]);
                    if (result.success)
                    {
                        var value = ConvertRegistersToFloat(result.reg1, result.reg2);
                        if (IsReasonableValue(value))
                        {
                            setValue(data, value);
                            _logger.LogDebug($"✅ {registerName} (Addr:{_registerMap[registerName]}): {value:F4}");
                        }
                        else
                        {
                            _logger.LogWarning($"⚠️ {registerName} unreasonable value: {value:F4} (raw: {result.reg1:X4} {result.reg2:X4})");
                        }
                    }
                    else
                    {
                        _logger.LogWarning($"❌ Failed to read {registerName} (Addr:{_registerMap[registerName]})");
                    }
                }
                else
                {
                    _logger.LogWarning($"⚠️ Register {registerName} not found in register map");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"❌ Error reading {registerName}: {ex.Message}");
            }
        }
    }
} 