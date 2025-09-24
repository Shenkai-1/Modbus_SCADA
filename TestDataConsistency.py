from pymodbus.client import ModbusTcpClient
import struct
import time
import requests
import json
import urllib3
from datetime import datetime

# Tắt cảnh báo SSL
urllib3.disable_warnings(urllib3.exceptions.InsecureRequestWarning)

# Cấu hình thiết bị
IP = "192.168.1.107"
PORT = 502
SLAVE_ID = 255

# Các register quan trọng để kiểm tra
REGISTERS_TO_CHECK = {
    3035: {"name": "Voltage L-N Avg", "unit": "V"},
    3037: {"name": "Current A", "unit": "A"},
    3039: {"name": "Current B", "unit": "A"},
    3041: {"name": "Current C", "unit": "A"},
    3045: {"name": "Current Avg", "unit": "A"},
    3075: {"name": "Power Factor A", "unit": ""},
    3077: {"name": "Power Factor B", "unit": ""},
    3079: {"name": "Power Factor C", "unit": ""},
    3109: {"name": "Frequency", "unit": "Hz"},  # Corrected register
}

# Mapping giữa register address và parameter code
REGISTER_TO_PARAMETER_MAPPING = {
    3035: "VOLTAGE_LN_AVG",
    3037: "CURRENT_A", 
    3039: "CURRENT_B",
    3041: "CURRENT_C",
    3045: "CURRENT_AVG",
    3075: "POWER_FACTOR_A",
    3077: "POWER_FACTOR_B", 
    3079: "POWER_FACTOR_C",
    3109: "FREQUENCY",  # Corrected register
}

def decode_float32_corrected(registers):
    """Giải mã float32 với logic cải tiến"""
    if len(registers) < 2:
        return None
    
    # Tất cả các cách sắp xếp byte có thể
    combinations = [
        ('big_endian_>f', struct.pack('>HH', registers[0], registers[1])),
        ('little_endian_<f', struct.pack('<HH', registers[0], registers[1])),
        ('modbus_swapped_>f', struct.pack('>HH', registers[1], registers[0])),
        ('little_swapped_<f', struct.pack('<HH', registers[1], registers[0])),
    ]
    
    reasonable_values = []
    
    for name, bytes_data in combinations:
        try:
            # Thử cả big-endian và little-endian cho float
            for float_format in ['>f', '<f']:
                value = struct.unpack(float_format, bytes_data)[0]
                if not (abs(value) > 1e10 or abs(value) < 1e-10):
                    # Kiểm tra tính hợp lý
                    if is_reasonable_value(value):
                        reasonable_values.append((value, f"{name}_{float_format}"))
        except:
            continue
    
    if reasonable_values:
        # Trả về giá trị hợp lý đầu tiên
        return reasonable_values[0][0], reasonable_values[0][1]
    
    return None, None

def is_reasonable_value(value):
    """Kiểm tra tính hợp lý của giá trị"""
    # Điện áp: 0-1000V
    if 0 <= abs(value) <= 1000:
        return True
    
    # Dòng điện: 0-2000A
    if 0 <= abs(value) <= 2000:
        return True
    
    # Tần số: 40-70Hz
    if 40 <= abs(value) <= 70:
        return True
    
    # Hệ số công suất: -1 đến 1
    if -1 <= value <= 1:
        return True
    
    return False

def read_python_data():
    """Đọc dữ liệu bằng Python"""
    print("🐍 Đọc dữ liệu bằng Python...")
    
    client = ModbusTcpClient(IP, port=PORT, timeout=5)
    
    if not client.connect():
        print("❌ Không thể kết nối đến thiết bị!")
        return None
    
    python_data = {}
    
    for addr, info in REGISTERS_TO_CHECK.items():
        try:
            rr = client.read_holding_registers(address=addr, count=2, slave=SLAVE_ID)
            
            if not rr.isError() and rr.registers:
                value, method = decode_float32_corrected(rr.registers)
                if value is not None:
                    python_data[addr] = {
                        "name": info["name"],
                        "unit": info["unit"],
                        "value": value,
                        "method": method,
                        "raw_registers": rr.registers
                    }
                    print(f"✅ Register {addr:4d}: {value:10.4f} {info['unit']:<5} ({method})")
                else:
                    print(f"❌ Register {addr:4d}: Không thể giải mã")
            else:
                print(f"❌ Register {addr:4d}: Lỗi đọc")
                
        except Exception as e:
            print(f"❌ Register {addr:4d}: Lỗi - {e}")
    
    client.close()
    return python_data

def read_csharp_data():
    """Đọc dữ liệu từ API C#"""
    print("\n🔷 Đọc dữ liệu từ API C#...")
    
    # Thử các endpoint API
    api_endpoints = [
        "https://localhost:51796/api/devicereadings",
        "https://localhost:51796/api/devices/1/readings",
        "https://localhost:51796/api/energy-statistics",
        "https://localhost:51796/api/devices/1",
    ]
    
    csharp_data = {}
    
    for endpoint in api_endpoints:
        try:
            print(f"   Thử endpoint: {endpoint}")
            response = requests.get(endpoint, timeout=5, verify=False)
            
            if response.status_code == 200:
                data = response.json()
                print(f"✅ Thành công từ {endpoint}")
                
                # Phân tích dữ liệu API
                if isinstance(data, dict) and 'readings' in data:
                    for item in data['readings']:
                        if 'deviceParameterId' in item and 'value' in item:
                            csharp_data[item['deviceParameterId']] = {
                                "value": item['value'],
                                "timestamp": item.get('readingTime', 'N/A'),
                                "source": endpoint,
                                "parameterCode": item.get('parameterCode', ''),
                                "isValid": item.get('isValid', False),
                                "errorMessage": item.get('errorMessage', '')
                            }
                elif isinstance(data, list):
                    for item in data:
                        if 'deviceParameterId' in item and 'value' in item:
                            csharp_data[item['deviceParameterId']] = {
                                "value": item['value'],
                                "timestamp": item.get('readingTime', 'N/A'),
                                "source": endpoint
                            }
                elif isinstance(data, dict):
                    # Xử lý dữ liệu dạng object
                    for key, value in data.items():
                        if isinstance(value, (int, float)):
                            csharp_data[key] = {
                                "value": value,
                                "source": endpoint
                            }
                
                break
            else:
                print(f"   ❌ Status {response.status_code}")
                
        except Exception as e:
            print(f"   ❌ Lỗi: {e}")
    
    return csharp_data

def compare_data(python_data, csharp_data):
    """So sánh dữ liệu Python và C#"""
    print("\n" + "="*80)
    print("📊 SO SÁNH DỮ LIỆU PYTHON VÀ C#")
    print("="*80)
    
    if not python_data:
        print("❌ Không có dữ liệu Python để so sánh!")
        return
    
    if not csharp_data:
        print("❌ Không có dữ liệu C# để so sánh!")
        print("💡 Gợi ý: Khởi động ứng dụng C# bằng lệnh 'dotnet run'")
        return
    
    print(f"{'Register':<8} {'Tên':<25} {'Python':<15} {'C#':<15} {'Chênh lệch':<15} {'Đơn vị':<8}")
    print("-" * 80)
    
    differences_found = False
    
    for addr, python_info in python_data.items():
        python_value = python_info["value"]
        python_unit = python_info["unit"]
        python_name = python_info["name"]
        
        # Tìm dữ liệu C# tương ứng bằng parameter code
        parameter_code = REGISTER_TO_PARAMETER_MAPPING.get(addr, "")
        csharp_info = None
        csharp_value = "N/A"
        
        # Tìm trong csharp_data theo parameter code
        for param_id, info in csharp_data.items():
            if info.get("parameterCode") == parameter_code:
                csharp_info = info
                csharp_value = info.get("value", "N/A")
                break
        
        if csharp_value != "N/A":
            try:
                csharp_value = float(csharp_value)
                difference = abs(python_value - csharp_value)
                difference_percent = (difference / python_value) * 100 if python_value != 0 else 0
                
                if difference > 0.01:  # Chênh lệch > 0.01
                    differences_found = True
                    status = "⚠️ KHÁC"
                else:
                    status = "✅ GIỐNG"
                
                print(f"{addr:<8} {python_name:<25} {python_value:<15.4f} {csharp_value:<15.4f} {difference:<15.4f} {python_unit:<8} {status}")
                
            except (ValueError, TypeError):
                print(f"{addr:<8} {python_name:<25} {python_value:<15.4f} {'N/A':<15} {'N/A':<15} {python_unit:<8} ❌ LỖI")
        else:
            print(f"{addr:<8} {python_name:<25} {python_value:<15.4f} {'N/A':<15} {'N/A':<15} {python_unit:<8} ❌ THIẾU")
    
    print("-" * 80)
    
    if differences_found:
        print("\n🔍 NGUYÊN NHÂN CÓ THỂ:")
        print("1. Khác cách giải mã byte order")
        print("2. Khác thời gian đọc dữ liệu")
        print("3. Cache dữ liệu ở API")
        print("4. Lỗi xử lý dữ liệu ở backend")
        print("5. Khác cấu hình thiết bị")
    else:
        print("\n✅ Dữ liệu Python và C# giống nhau!")

def main():
    print("🚀 KIỂM TRA TÍNH NHẤT QUÁN DỮ LIỆU PYTHON VÀ C#")
    print("="*80)
    print(f"⏰ Thời gian: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")
    print(f"📍 Thiết bị: {IP}:{PORT}")
    print(f"🆔 Slave ID: {SLAVE_ID}")
    
    # Đọc dữ liệu Python
    python_data = read_python_data()
    
    # Đọc dữ liệu C#
    csharp_data = read_csharp_data()
    
    # So sánh dữ liệu
    compare_data(python_data, csharp_data)
    
    # Tạo báo cáo
    filename = f"consistency_report_{datetime.now().strftime('%Y%m%d_%H%M%S')}.txt"
    
    with open(filename, 'w', encoding='utf-8') as f:
        f.write("BÁO CÁO TÍNH NHẤT QUÁN DỮ LIỆU PYTHON VÀ C#\n")
        f.write("="*60 + "\n")
        f.write(f"Thời gian: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}\n")
        f.write(f"Thiết bị: {IP}:{PORT}\n\n")
        
        f.write("DỮ LIỆU PYTHON:\n")
        f.write("-"*30 + "\n")
        for addr, info in python_data.items():
            f.write(f"Register {addr}: {info['value']:.4f} {info['unit']} ({info['method']})\n")
        
        f.write("\nDỮ LIỆU C#:\n")
        f.write("-"*30 + "\n")
        for addr, info in csharp_data.items():
            f.write(f"Register {addr}: {info['value']} (từ {info['source']})\n")
    
    print(f"\n💾 Đã lưu báo cáo: {filename}")

if __name__ == "__main__":
    main() 