from pymodbus.client import ModbusTcpClient
import struct
import time
import requests
import json
from datetime import datetime

# Cấu hình thiết bị
IP = "192.168.1.107"
PORT = 502
SLAVE_ID = 255

# Các register quan trọng để so sánh
IMPORTANT_REGISTERS = {
    3035: {"name": "Voltage L-N Avg", "unit": "V", "description": "Điện áp trung bình L-N"},
    3037: {"name": "Current A", "unit": "A", "description": "Dòng điện pha A"},
    3039: {"name": "Current B", "unit": "A", "description": "Dòng điện pha B"},
    3041: {"name": "Current C", "unit": "A", "description": "Dòng điện pha C"},
    3045: {"name": "Current Avg", "unit": "A", "description": "Dòng điện trung bình"},
    3079: {"name": "Power Factor C", "unit": "", "description": "Hệ số công suất pha C"},
    3087: {"name": "Frequency", "unit": "Hz", "description": "Tần số hệ thống"},
}

def decode_float32(registers):
    """Giải mã giá trị float32 từ 2 registers"""
    if len(registers) < 2:
        return None
    
    try:
        # Thử các cách sắp xếp byte khác nhau
        combinations = [
            ('big_endian', struct.pack('>HH', registers[0], registers[1])),
            ('little_endian', struct.pack('<HH', registers[0], registers[1])),
            ('modbus_swapped', struct.pack('>HH', registers[1], registers[0])),
        ]
        
        for name, bytes_data in combinations:
            try:
                value = struct.unpack('>f', bytes_data)[0]
                if not (abs(value) > 1e10 or abs(value) < 1e-10):
                    return value, name
            except:
                continue
        return None, None
    except:
        return None, None

def read_local_data():
    """Đọc dữ liệu trực tiếp từ thiết bị Modbus"""
    print("🔍 Đang đọc dữ liệu trực tiếp từ thiết bị...")
    
    client = ModbusTcpClient(IP, port=PORT, timeout=5)
    
    if not client.connect():
        print("❌ Không thể kết nối đến thiết bị!")
        return None
    
    local_data = {}
    
    for addr, info in IMPORTANT_REGISTERS.items():
        try:
            rr = client.read_holding_registers(address=addr, count=2, slave=SLAVE_ID)
            
            if not rr.isError() and rr.registers:
                value, byte_order = decode_float32(rr.registers)
                if value is not None:
                    local_data[addr] = {
                        "name": info["name"],
                        "unit": info["unit"],
                        "value": value,
                        "byte_order": byte_order,
                        "raw_registers": rr.registers
                    }
                    print(f"✅ Register {addr}: {value:.4f} {info['unit']} ({byte_order})")
                else:
                    print(f"❌ Register {addr}: Không thể giải mã")
            else:
                print(f"❌ Register {addr}: Lỗi đọc")
                
        except Exception as e:
            print(f"❌ Register {addr}: Lỗi - {e}")
    
    client.close()
    return local_data

def read_published_data():
    """Đọc dữ liệu từ API publish (nếu có)"""
    print("\n🔍 Đang đọc dữ liệu từ API publish...")
    
    # Thử các endpoint API phổ biến
    api_endpoints = [
        "http://localhost:51797/api/devicereadings",
        "http://localhost:51797/api/devices/1/readings",
        "http://localhost:51797/api/energy-statistics",
        "http://192.168.1.107:51797/api/devicereadings",
        "http://192.168.1.107:51797/api/devices/1/readings",
    ]
    
    published_data = {}
    
    for endpoint in api_endpoints:
        try:
            print(f"   Thử endpoint: {endpoint}")
            response = requests.get(endpoint, timeout=5)
            
            if response.status_code == 200:
                data = response.json()
                print(f"✅ Thành công từ {endpoint}")
                print(f"   Dữ liệu: {json.dumps(data, indent=2)[:200]}...")
                
                # Phân tích dữ liệu API
                if isinstance(data, list):
                    for item in data:
                        if 'deviceParameterId' in item and 'value' in item:
                            published_data[item['deviceParameterId']] = {
                                "value": item['value'],
                                "timestamp": item.get('readingTime', 'N/A'),
                                "source": endpoint
                            }
                elif isinstance(data, dict):
                    # Xử lý dữ liệu dạng object
                    for key, value in data.items():
                        if isinstance(value, (int, float)):
                            published_data[key] = {
                                "value": value,
                                "source": endpoint
                            }
                
                break
            else:
                print(f"   ❌ Status {response.status_code}")
                
        except Exception as e:
            print(f"   ❌ Lỗi: {e}")
    
    return published_data

def compare_data(local_data, published_data):
    """So sánh dữ liệu local và published"""
    print("\n" + "="*80)
    print("📊 SO SÁNH DỮ LIỆU LOCAL VÀ PUBLISHED")
    print("="*80)
    
    if not local_data:
        print("❌ Không có dữ liệu local để so sánh!")
        return
    
    if not published_data:
        print("❌ Không có dữ liệu published để so sánh!")
        return
    
    print(f"{'Register':<8} {'Tên':<25} {'Local':<15} {'Published':<15} {'Chênh lệch':<15} {'Đơn vị':<8}")
    print("-" * 80)
    
    differences_found = False
    
    for addr, local_info in local_data.items():
        local_value = local_info["value"]
        local_unit = local_info["unit"]
        local_name = local_info["name"]
        
        # Tìm dữ liệu published tương ứng
        published_info = published_data.get(addr, {})
        published_value = published_info.get("value", "N/A")
        
        if published_value != "N/A":
            try:
                published_value = float(published_value)
                difference = abs(local_value - published_value)
                difference_percent = (difference / local_value) * 100 if local_value != 0 else 0
                
                if difference > 0.01:  # Chênh lệch > 0.01
                    differences_found = True
                    status = "⚠️ KHÁC"
                else:
                    status = "✅ GIỐNG"
                
                print(f"{addr:<8} {local_name:<25} {local_value:<15.4f} {published_value:<15.4f} {difference:<15.4f} {local_unit:<8} {status}")
                
            except (ValueError, TypeError):
                print(f"{addr:<8} {local_name:<25} {local_value:<15.4f} {'N/A':<15} {'N/A':<15} {local_unit:<8} ❌ LỖI")
        else:
            print(f"{addr:<8} {local_name:<25} {local_value:<15.4f} {'N/A':<15} {'N/A':<15} {local_unit:<8} ❌ THIẾU")
    
    print("-" * 80)
    
    if differences_found:
        print("\n🔍 PHÂN TÍCH NGUYÊN NHÂN CÓ THỂ:")
        print("1. Khác thời gian đọc dữ liệu")
        print("2. Khác cách giải mã byte order")
        print("3. Khác đơn vị đo lường")
        print("4. Cache dữ liệu ở API")
        print("5. Lỗi xử lý dữ liệu ở backend")
        print("6. Khác cấu hình thiết bị")
    else:
        print("\n✅ Dữ liệu local và published giống nhau!")

def check_network_connectivity():
    """Kiểm tra kết nối mạng"""
    print("🌐 KIỂM TRA KẾT NỐI MẠNG")
    print("="*50)
    
    # Kiểm tra kết nối đến thiết bị
    import socket
    try:
        sock = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        sock.settimeout(5)
        result = sock.connect_ex((IP, PORT))
        sock.close()
        
        if result == 0:
            print(f"✅ Kết nối đến thiết bị {IP}:{PORT} - OK")
        else:
            print(f"❌ Không thể kết nối đến thiết bị {IP}:{PORT}")
    except Exception as e:
        print(f"❌ Lỗi kiểm tra kết nối: {e}")
    
    # Kiểm tra kết nối đến API
    try:
        response = requests.get("http://localhost:51797", timeout=5)
        print(f"✅ Kết nối đến API localhost:51797 - Status {response.status_code}")
    except Exception as e:
        print(f"❌ Không thể kết nối đến API: {e}")

def main():
    print("🚀 KIỂM TRA SỰ KHÁC BIỆT DỮ LIỆU LOCAL VÀ PUBLISHED")
    print("="*80)
    print(f"⏰ Thời gian: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")
    print(f"📍 Thiết bị: {IP}:{PORT}")
    print(f"🆔 Slave ID: {SLAVE_ID}")
    
    # Kiểm tra kết nối mạng
    check_network_connectivity()
    
    # Đọc dữ liệu local
    local_data = read_local_data()
    
    # Đọc dữ liệu published
    published_data = read_published_data()
    
    # So sánh dữ liệu
    compare_data(local_data, published_data)
    
    # Tạo báo cáo
    filename = f"data_comparison_report_{datetime.now().strftime('%Y%m%d_%H%M%S')}.txt"
    
    with open(filename, 'w', encoding='utf-8') as f:
        f.write("BÁO CÁO SO SÁNH DỮ LIỆU LOCAL VÀ PUBLISHED\n")
        f.write("="*60 + "\n")
        f.write(f"Thời gian: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}\n")
        f.write(f"Thiết bị: {IP}:{PORT}\n\n")
        
        f.write("DỮ LIỆU LOCAL:\n")
        f.write("-"*30 + "\n")
        for addr, info in local_data.items():
            f.write(f"Register {addr}: {info['value']:.4f} {info['unit']} ({info['byte_order']})\n")
        
        f.write("\nDỮ LIỆU PUBLISHED:\n")
        f.write("-"*30 + "\n")
        for addr, info in published_data.items():
            f.write(f"Register {addr}: {info['value']} (từ {info['source']})\n")
    
    print(f"\n💾 Đã lưu báo cáo: {filename}")

if __name__ == "__main__":
    main() 