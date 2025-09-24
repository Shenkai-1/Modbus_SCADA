from pymodbus.client import ModbusTcpClient
import struct
import time
from datetime import datetime

# Cấu hình thiết bị
IP = "192.168.1.64"
PORT = 502
SLAVE_ID = 255

# Định nghĩa các register với thông tin chi tiết
REGISTER_DEFINITIONS = {
    # Điện áp (Voltage)
    3001: {"name": "Voltage L1-N", "unit": "V", "description": "Điện áp pha L1-N", "data_type": "float32"},
    3003: {"name": "Voltage L2-N", "unit": "V", "description": "Điện áp pha L2-N", "data_type": "float32"},
    3009: {"name": "Voltage L3-N", "unit": "V", "description": "Điện áp pha L3-N", "data_type": "float32"},
    3011: {"name": "Voltage L1-L2", "unit": "V", "description": "Điện áp pha L1-L2", "data_type": "float32"},
    3013: {"name": "Voltage L2-L3", "unit": "V", "description": "Điện áp pha L2-L3", "data_type": "float32"},
    3015: {"name": "Voltage L3-L1", "unit": "V", "description": "Điện áp pha L3-L1", "data_type": "float32"},
    3017: {"name": "Voltage L-L Avg", "unit": "V", "description": "Điện áp trung bình L-L", "data_type": "float32"},
    3019: {"name": "Voltage L-N Avg", "unit": "V", "description": "Điện áp trung bình L-N", "data_type": "float32"},
    3021: {"name": "Voltage L1-N (1s)", "unit": "V", "description": "Điện áp L1-N (1 giây)", "data_type": "float32"},
    3023: {"name": "Voltage L2-N (1s)", "unit": "V", "description": "Điện áp L2-N (1 giây)", "data_type": "float32"},
    3025: {"name": "Voltage L3-N (1s)", "unit": "V", "description": "Điện áp L3-N (1 giây)", "data_type": "float32"},
    3027: {"name": "Voltage L1-L2 (1s)", "unit": "V", "description": "Điện áp L1-L2 (1 giây)", "data_type": "float32"},
    3029: {"name": "Voltage L2-L3 (1s)", "unit": "V", "description": "Điện áp L2-L3 (1 giây)", "data_type": "float32"},
    3031: {"name": "Voltage L3-L1 (1s)", "unit": "V", "description": "Điện áp L3-L1 (1 giây)", "data_type": "float32"},
    3035: {"name": "Voltage L-N Avg (1s)", "unit": "V", "description": "Điện áp trung bình L-N (1 giây)", "data_type": "float32"},
    
    # Dòng điện (Current)
    3037: {"name": "Current A", "unit": "A", "description": "Dòng điện pha A", "data_type": "float32"},
    3039: {"name": "Current B", "unit": "A", "description": "Dòng điện pha B", "data_type": "float32"},
    3041: {"name": "Current C", "unit": "A", "description": "Dòng điện pha C", "data_type": "float32"},
    3043: {"name": "Current N", "unit": "A", "description": "Dòng điện trung tính", "data_type": "float32"},
    3045: {"name": "Current Avg", "unit": "A", "description": "Dòng điện trung bình", "data_type": "float32"},
    3047: {"name": "Current A (1s)", "unit": "A", "description": "Dòng điện pha A (1 giây)", "data_type": "float32"},
    3049: {"name": "Current B (1s)", "unit": "A", "description": "Dòng điện pha B (1 giây)", "data_type": "float32"},
    
    # Công suất (Power)
    3051: {"name": "Active Power A", "unit": "kW", "description": "Công suất tác dụng pha A", "data_type": "float32"},
    3053: {"name": "Active Power B", "unit": "kW", "description": "Công suất tác dụng pha B", "data_type": "float32"},
    3055: {"name": "Active Power C", "unit": "kW", "description": "Công suất tác dụng pha C", "data_type": "float32"},
    3057: {"name": "Active Power Total", "unit": "kW", "description": "Công suất tác dụng tổng", "data_type": "float32"},
    3059: {"name": "Reactive Power A", "unit": "kVAr", "description": "Công suất phản kháng pha A", "data_type": "float32"},
    3061: {"name": "Reactive Power B", "unit": "kVAr", "description": "Công suất phản kháng pha B", "data_type": "float32"},
    3063: {"name": "Reactive Power C", "unit": "kVAr", "description": "Công suất phản kháng pha C", "data_type": "float32"},
    3065: {"name": "Reactive Power Total", "unit": "kVAr", "description": "Công suất phản kháng tổng", "data_type": "float32"},
    3067: {"name": "Apparent Power A", "unit": "kVA", "description": "Công suất biểu kiến pha A", "data_type": "float32"},
    3069: {"name": "Apparent Power B", "unit": "kVA", "description": "Công suất biểu kiến pha B", "data_type": "float32"},
    3071: {"name": "Apparent Power C", "unit": "kVA", "description": "Công suất biểu kiến pha C", "data_type": "float32"},
    3073: {"name": "Apparent Power Total", "unit": "kVA", "description": "Công suất biểu kiến tổng", "data_type": "float32"},
    3075: {"name": "Power Factor A", "unit": "", "description": "Hệ số công suất pha A", "data_type": "float32"},
    3077: {"name": "Power Factor B", "unit": "", "description": "Hệ số công suất pha B", "data_type": "float32"},
    3079: {"name": "Power Factor C", "unit": "", "description": "Hệ số công suất pha C", "data_type": "float32"},
    3081: {"name": "Power Factor Total", "unit": "", "description": "Hệ số công suất tổng", "data_type": "float32"},
    
    # Tần số (Frequency)
    3087: {"name": "Frequency", "unit": "Hz", "description": "Tần số hệ thống", "data_type": "float32"},
    3089: {"name": "Frequency (1s)", "unit": "Hz", "description": "Tần số hệ thống (1 giây)", "data_type": "float32"},
    
    # Năng lượng (Energy)
    3091: {"name": "Active Energy Import", "unit": "kWh", "description": "Năng lượng tác dụng nhập", "data_type": "float32"},
    3093: {"name": "Active Energy Export", "unit": "kWh", "description": "Năng lượng tác dụng xuất", "data_type": "float32"},
    3095: {"name": "Reactive Energy Import", "unit": "kVArh", "description": "Năng lượng phản kháng nhập", "data_type": "float32"},
    3097: {"name": "Reactive Energy Export", "unit": "kVArh", "description": "Năng lượng phản kháng xuất", "data_type": "float32"},
    
    # Các register khác từ kết quả scan
    3001: {"name": "Register 3001", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3003: {"name": "Register 3003", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3009: {"name": "Register 3009", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3011: {"name": "Register 3011", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3013: {"name": "Register 3013", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3015: {"name": "Register 3015", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3017: {"name": "Register 3017", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3019: {"name": "Register 3019", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3021: {"name": "Register 3021", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3023: {"name": "Register 3023", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3025: {"name": "Register 3025", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3027: {"name": "Register 3027", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3029: {"name": "Register 3029", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3031: {"name": "Register 3031", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3035: {"name": "Register 3035", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3037: {"name": "Register 3037", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3039: {"name": "Register 3039", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3041: {"name": "Register 3041", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3043: {"name": "Register 3043", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3045: {"name": "Register 3045", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3047: {"name": "Register 3047", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3049: {"name": "Register 3049", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3065: {"name": "Register 3065", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3069: {"name": "Register 3069", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3071: {"name": "Register 3071", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3073: {"name": "Register 3073", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3075: {"name": "Register 3075", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3079: {"name": "Register 3079", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3087: {"name": "Register 3087", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
    3091: {"name": "Register 3091", "unit": "", "description": "Dữ liệu float32", "data_type": "float32"},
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

def read_register_value(client, register_address, data_type):
    """Đọc giá trị từ register"""
    try:
        if data_type == "float32":
            rr = client.read_holding_registers(address=register_address, count=2, slave=SLAVE_ID)
            if not rr.isError() and rr.registers:
                value, byte_order = decode_float32(rr.registers)
                return value, byte_order
        else:
            rr = client.read_holding_registers(address=register_address, count=1, slave=SLAVE_ID)
            if not rr.isError() and rr.registers:
                return rr.registers[0], "uint16"
    except:
        pass
    return None, None

def create_register_documentation():
    """Tạo file documentation cho các register"""
    print("🚀 Bắt đầu tạo file documentation cho register...")
    print(f"📍 Địa chỉ: {IP}:{PORT}")
    print(f"🆔 Slave ID: {SLAVE_ID}")
    
    client = ModbusTcpClient(IP, port=PORT, timeout=5)
    
    if not client.connect():
        print("❌ Không thể kết nối đến thiết bị!")
        return
    
    print("✅ Đã kết nối thành công!")
    
    # Tạo file documentation
    filename = f"PM5320_Register_Documentation_{datetime.now().strftime('%Y%m%d_%H%M%S')}.txt"
    
    with open(filename, 'w', encoding='utf-8') as f:
        f.write("=" * 80 + "\n")
        f.write("THIẾT BỊ SCHNEIDER ELECTRIC POWERLOGIC PM5320\n")
        f.write("TÀI LIỆU REGISTER MODBUS\n")
        f.write("=" * 80 + "\n")
        f.write(f"Thời gian tạo: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}\n")
        f.write(f"Địa chỉ thiết bị: {IP}:{PORT}\n")
        f.write(f"Slave ID: {SLAVE_ID}\n")
        f.write("=" * 80 + "\n\n")
        
        # Nhóm register theo loại
        categories = {
            "ĐIỆN ÁP (VOLTAGE)": [],
            "DÒNG ĐIỆN (CURRENT)": [],
            "CÔNG SUẤT (POWER)": [],
            "TẦN SỐ (FREQUENCY)": [],
            "NĂNG LƯỢNG (ENERGY)": [],
            "HỆ SỐ CÔNG SUẤT (POWER FACTOR)": [],
            "REGISTER KHÁC": []
        }
        
        # Phân loại register
        for addr, info in REGISTER_DEFINITIONS.items():
            if "voltage" in info["name"].lower() or "v" in info["unit"].lower():
                categories["ĐIỆN ÁP (VOLTAGE)"].append((addr, info))
            elif "current" in info["name"].lower() or "a" in info["unit"].lower():
                categories["DÒNG ĐIỆN (CURRENT)"].append((addr, info))
            elif "power" in info["name"].lower() or "kw" in info["unit"].lower() or "kva" in info["unit"].lower() or "kvar" in info["unit"].lower():
                categories["CÔNG SUẤT (POWER)"].append((addr, info))
            elif "frequency" in info["name"].lower() or "hz" in info["unit"].lower():
                categories["TẦN SỐ (FREQUENCY)"].append((addr, info))
            elif "energy" in info["name"].lower() or "kwh" in info["unit"].lower() or "kvarh" in info["unit"].lower():
                categories["NĂNG LƯỢNG (ENERGY)"].append((addr, info))
            elif "power factor" in info["name"].lower():
                categories["HỆ SỐ CÔNG SUẤT (POWER FACTOR)"].append((addr, info))
            else:
                categories["REGISTER KHÁC"].append((addr, info))
        
        # Ghi từng nhóm
        for category, registers in categories.items():
            if registers:
                f.write(f"\n{category}\n")
                f.write("-" * 60 + "\n")
                f.write(f"{'Địa chỉ':<8} {'Tên':<25} {'Đơn vị':<8} {'Giá trị':<12} {'Mô tả':<30}\n")
                f.write("-" * 60 + "\n")
                
                for addr, info in sorted(registers):
                    # Đọc giá trị hiện tại
                    value, byte_order = read_register_value(client, addr, info["data_type"])
                    
                    if value is not None:
                        if info["data_type"] == "float32":
                            value_str = f"{value:.4f}"
                        else:
                            value_str = f"{value}"
                        
                        f.write(f"{addr:<8} {info['name']:<25} {info['unit']:<8} {value_str:<12} {info['description']:<30}\n")
                    else:
                        f.write(f"{addr:<8} {info['name']:<25} {info['unit']:<8} {'N/A':<12} {info['description']:<30}\n")
                
                f.write("-" * 60 + "\n")
        
        # Thêm thông tin kỹ thuật
        f.write(f"\n\nTHÔNG TIN KỸ THUẬT\n")
        f.write("=" * 60 + "\n")
        f.write("• Protocol: Modbus TCP\n")
        f.write("• Port: 502\n")
        f.write("• Data Type: Float32 (2 registers), UInt16 (1 register)\n")
        f.write("• Byte Order: Big Endian, Little Endian, Modbus Swapped\n")
        f.write("• Update Rate: 1 giây\n")
        f.write("• Accuracy: ±0.1% cho điện áp và dòng điện\n")
        f.write("• Range: 0-1000V cho điện áp, 0-2000A cho dòng điện\n")
        
        # Thêm hướng dẫn sử dụng
        f.write(f"\n\nHƯỚNG DẪN SỬ DỤNG\n")
        f.write("=" * 60 + "\n")
        f.write("1. Đọc giá trị: Sử dụng Modbus TCP client\n")
        f.write("2. Function Code: 03 (Read Holding Registers)\n")
        f.write("3. Địa chỉ: Sử dụng địa chỉ register trong bảng trên\n")
        f.write("4. Số lượng register: 1 cho UInt16, 2 cho Float32\n")
        f.write("5. Giải mã: Sử dụng byte order phù hợp\n")
        
        # Thêm ví dụ code
        f.write(f"\n\nVÍ DỤ CODE PYTHON\n")
        f.write("=" * 60 + "\n")
        f.write("from pymodbus.client import ModbusTcpClient\n")
        f.write("import struct\n\n")
        f.write("client = ModbusTcpClient('192.168.1.107', port=502)\n")
        f.write("if client.connect():\n")
        f.write("    # Đọc điện áp L1-N\n")
        f.write("    rr = client.read_holding_registers(address=3035, count=2, slave=255)\n")
        f.write("    if not rr.isError():\n")
        f.write("        voltage = struct.unpack('>f', struct.pack('>HH', rr.registers[0], rr.registers[1]))[0]\n")
        f.write("        print(f'Điện áp L1-N: {voltage:.2f} V')\n")
        f.write("    client.close()\n")
    
    client.close()
    
    print(f"✅ Đã tạo file documentation: {filename}")
    print(f"📄 Tổng số register được ghi: {len(REGISTER_DEFINITIONS)}")
    print("🎯 File chứa thông tin chi tiết về địa chỉ, tên, đơn vị, giá trị và mô tả")

if __name__ == "__main__":
    create_register_documentation()