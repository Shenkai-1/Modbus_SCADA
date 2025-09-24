from pymodbus.client import ModbusTcpClient
import struct
import time
from datetime import datetime

# Cấu hình thiết bị
IP = "192.168.1.107"
PORT = 502
SLAVE_ID = 255

# Các register quan trọng để kiểm tra
REGISTERS_TO_CHECK = {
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

def read_device_data():
    """Đọc dữ liệu trực tiếp từ thiết bị"""
    print("🔍 Đang đọc dữ liệu trực tiếp từ thiết bị Modbus...")
    print(f"📍 Địa chỉ: {IP}:{PORT}")
    print(f"🆔 Slave ID: {SLAVE_ID}")
    print(f"⏰ Thời gian: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")
    print("="*80)
    
    client = ModbusTcpClient(IP, port=PORT, timeout=5)
    
    if not client.connect():
        print("❌ Không thể kết nối đến thiết bị!")
        return None
    
    print("✅ Đã kết nối thành công!")
    print()
    
    device_data = {}
    
    for addr, info in REGISTERS_TO_CHECK.items():
        try:
            rr = client.read_holding_registers(address=addr, count=2, slave=SLAVE_ID)
            
            if not rr.isError() and rr.registers:
                value, byte_order = decode_float32(rr.registers)
                if value is not None:
                    device_data[addr] = {
                        "name": info["name"],
                        "unit": info["unit"],
                        "value": value,
                        "byte_order": byte_order,
                        "raw_registers": rr.registers,
                        "description": info["description"]
                    }
                    print(f"✅ Register {addr:4d}: {value:10.4f} {info['unit']:<5} - {info['name']:<25} ({byte_order})")
                else:
                    print(f"❌ Register {addr:4d}: Không thể giải mã")
            else:
                print(f"❌ Register {addr:4d}: Lỗi đọc")
                
        except Exception as e:
            print(f"❌ Register {addr:4d}: Lỗi - {e}")
    
    client.close()
    return device_data

def analyze_data_consistency(device_data):
    """Phân tích tính nhất quán của dữ liệu"""
    print("\n" + "="*80)
    print("📊 PHÂN TÍCH TÍNH NHẤT QUÁN CỦA DỮ LIỆU")
    print("="*80)
    
    if not device_data:
        print("❌ Không có dữ liệu để phân tích!")
        return
    
    # Kiểm tra điện áp
    voltage_registers = [3035]
    voltage_values = []
    for addr in voltage_registers:
        if addr in device_data:
            voltage_values.append(device_data[addr]["value"])
    
    if voltage_values:
        avg_voltage = sum(voltage_values) / len(voltage_values)
        print(f"⚡ Điện áp trung bình: {avg_voltage:.2f} V")
        for addr in voltage_registers:
            if addr in device_data:
                value = device_data[addr]["value"]
                print(f"   Register {addr}: {value:.2f} V")
    
    # Kiểm tra dòng điện
    current_registers = [3037, 3039, 3041, 3045]
    current_values = []
    for addr in current_registers:
        if addr in device_data:
            current_values.append(device_data[addr]["value"])
    
    if current_values:
        avg_current = sum(current_values) / len(current_values)
        print(f"\n🔌 Dòng điện:")
        for addr in current_registers:
            if addr in device_data:
                value = device_data[addr]["value"]
                print(f"   Register {addr}: {value:.4f} A")
        print(f"   Trung bình: {avg_current:.4f} A")
    
    # Kiểm tra tần số
    if 3087 in device_data:
        frequency = device_data[3087]["value"]
        print(f"\n📡 Tần số: {frequency:.2f} Hz")
        
        # Kiểm tra tần số có hợp lý không
        if 45 <= frequency <= 65:
            print("   ✅ Tần số trong phạm vi bình thường (45-65 Hz)")
        else:
            print("   ⚠️ Tần số ngoài phạm vi bình thường!")
    
    # Kiểm tra hệ số công suất
    if 3079 in device_data:
        power_factor = device_data[3079]["value"]
        print(f"\n⚡ Hệ số công suất: {power_factor:.4f}")
        
        # Kiểm tra hệ số công suất có hợp lý không
        if -1 <= power_factor <= 1:
            print("   ✅ Hệ số công suất trong phạm vi hợp lý (-1 đến 1)")
        else:
            print("   ⚠️ Hệ số công suất ngoài phạm vi hợp lý!")

def check_data_quality(device_data):
    """Kiểm tra chất lượng dữ liệu"""
    print("\n" + "="*80)
    print("🔍 KIỂM TRA CHẤT LƯỢNG DỮ LIỆU")
    print("="*80)
    
    if not device_data:
        print("❌ Không có dữ liệu để kiểm tra!")
        return
    
    issues_found = []
    
    for addr, info in device_data.items():
        value = info["value"]
        name = info["name"]
        unit = info["unit"]
        
        # Kiểm tra giá trị zero hoặc quá nhỏ
        if abs(value) < 0.001 and unit in ["V", "A", "kW", "kVA"]:
            issues_found.append(f"Register {addr} ({name}): Giá trị quá nhỏ ({value:.6f} {unit})")
        
        # Kiểm tra giá trị quá lớn
        if unit == "V" and abs(value) > 1000:
            issues_found.append(f"Register {addr} ({name}): Điện áp quá cao ({value:.2f} V)")
        elif unit == "A" and abs(value) > 2000:
            issues_found.append(f"Register {addr} ({name}): Dòng điện quá cao ({value:.2f} A)")
        elif unit == "Hz" and (value < 40 or value > 70):
            issues_found.append(f"Register {addr} ({name}): Tần số bất thường ({value:.2f} Hz)")
    
    if issues_found:
        print("⚠️ CÁC VẤN ĐỀ PHÁT HIỆN:")
        for issue in issues_found:
            print(f"   • {issue}")
    else:
        print("✅ Không phát hiện vấn đề về chất lượng dữ liệu!")

def save_report(device_data):
    """Lưu báo cáo"""
    filename = f"device_data_report_{datetime.now().strftime('%Y%m%d_%H%M%S')}.txt"
    
    with open(filename, 'w', encoding='utf-8') as f:
        f.write("BÁO CÁO DỮ LIỆU THIẾT BỊ MODBUS\n")
        f.write("="*50 + "\n")
        f.write(f"Thời gian: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}\n")
        f.write(f"Thiết bị: {IP}:{PORT}\n")
        f.write(f"Slave ID: {SLAVE_ID}\n\n")
        
        f.write("DỮ LIỆU ĐỌC ĐƯỢC:\n")
        f.write("-"*50 + "\n")
        
        for addr in sorted(device_data.keys()):
            info = device_data[addr]
            f.write(f"Register {addr:4d}: {info['value']:10.4f} {info['unit']:<5} - {info['name']}\n")
            f.write(f"           Byte Order: {info['byte_order']}\n")
            f.write(f"           Raw Data: {info['raw_registers']}\n\n")
    
    print(f"\n💾 Đã lưu báo cáo: {filename}")

def main():
    print("🚀 KIỂM TRA DỮ LIỆU THIẾT BỊ MODBUS")
    print("="*80)
    
    # Đọc dữ liệu từ thiết bị
    device_data = read_device_data()
    
    if device_data:
        # Phân tích tính nhất quán
        analyze_data_consistency(device_data)
        
        # Kiểm tra chất lượng dữ liệu
        check_data_quality(device_data)
        
        # Lưu báo cáo
        save_report(device_data)
        
        print(f"\n✅ Hoàn thành kiểm tra {len(device_data)} register!")
    else:
        print("\n❌ Không thể đọc dữ liệu từ thiết bị!")

if __name__ == "__main__":
    main() 