from pymodbus.client import ModbusTcpClient
import struct
import time
from datetime import datetime

# Cấu hình thiết bị
IP = "192.168.1.107"
PORT = 502
SLAVE_ID = 255

def decode_float32_all_methods(registers):
    """Thử tất cả các cách giải mã float32"""
    if len(registers) < 2:
        return None
    
    results = []
    
    # Tất cả các cách sắp xếp byte có thể
    combinations = [
        ('big_endian_>f', struct.pack('>HH', registers[0], registers[1])),
        ('little_endian_<f', struct.pack('<HH', registers[0], registers[1])),
        ('modbus_swapped_>f', struct.pack('>HH', registers[1], registers[0])),
        ('little_swapped_<f', struct.pack('<HH', registers[1], registers[0])),
    ]
    
    for name, bytes_data in combinations:
        try:
            # Thử cả big-endian và little-endian cho float
            for float_format in ['>f', '<f']:
                value = struct.unpack(float_format, bytes_data)[0]
                if not (abs(value) > 1e10 or abs(value) < 1e-10):
                    results.append({
                        'value': value,
                        'method': f"{name}_{float_format}",
                        'raw_bytes': bytes_data.hex()
                    })
        except:
            continue
    
    return results

def check_voltage_registers():
    """Kiểm tra các register điện áp"""
    print("🔍 KIỂM TRA REGISTER ĐIỆN ÁP")
    print("="*60)
    print(f"📍 Địa chỉ: {IP}:{PORT}")
    print(f"🆔 Slave ID: {SLAVE_ID}")
    print(f"⏰ Thời gian: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")
    
    client = ModbusTcpClient(IP, port=PORT, timeout=5)
    
    if not client.connect():
        print("❌ Không thể kết nối đến thiết bị!")
        return None
    
    print("✅ Đã kết nối thành công!")
    print()
    
    # Các register điện áp cần kiểm tra
    voltage_registers = {
        # Register hiện tại (có thể sai)
        "L1-N (hiện tại)": 3001,
        "L2-N (hiện tại)": 3003,
        "L3-N (hiện tại)": 3009,
        "L1-L2 (hiện tại)": 3011,
        "L2-L3 (hiện tại)": 3013,
        "L3-L1 (hiện tại)": 3015,
        "LN Avg (hiện tại)": 3019,
        "LL Avg (hiện tại)": 3017,
        
        # Register thay thế có thể đúng
        "L1-N (alt)": 3035,
        "L2-N (alt)": 3037,
        "L3-N (alt)": 3039,
        "L1-L2 (alt)": 3041,
        "L2-L3 (alt)": 3043,
        "L3-L1 (alt)": 3045,
        "LN Avg (alt)": 3047,
        "LL Avg (alt)": 3049,
        
        # Register khác có thể chứa điện áp
        "Voltage 1": 3051,
        "Voltage 2": 3053,
        "Voltage 3": 3055,
        "Voltage 4": 3057,
        "Voltage 5": 3059,
        "Voltage 6": 3061,
    }
    
    valid_voltages = []
    
    for name, addr in voltage_registers.items():
        try:
            rr = client.read_holding_registers(address=addr, count=2, slave=SLAVE_ID)
            
            if not rr.isError() and rr.registers:
                print(f"Register {addr:4d} ({name:20s}): Raw {rr.registers}")
                
                # Thử tất cả cách giải mã
                decoded_results = decode_float32_all_methods(rr.registers)
                
                if decoded_results:
                    for result in decoded_results:
                        value = result['value']
                        method = result['method']
                        
                        # Kiểm tra xem có phải điện áp hợp lý không
                        if 200 <= abs(value) <= 500:  # Điện áp 220V-380V
                            valid_voltages.append({
                                'register': addr,
                                'name': name,
                                'value': value,
                                'method': method,
                                'raw_registers': rr.registers
                            })
                            print(f"  ✅ ĐIỆN ÁP HỢP LÝ: {value:.2f}V ({method})")
                        elif 0.1 <= abs(value) <= 10:
                            print(f"  ⚠️ Điện áp thấp: {value:.4f}V ({method})")
                        else:
                            print(f"  ❌ Không phải điện áp: {value:.4f}V ({method})")
                else:
                    print(f"  ❌ Không thể giải mã")
            else:
                print(f"Register {addr:4d} ({name:20s}): ❌ Lỗi đọc")
                
        except Exception as e:
            print(f"Register {addr:4d} ({name:20s}): ❌ Lỗi - {e}")
    
    client.close()
    
    if valid_voltages:
        print(f"\n🎯 TÌM THẤY {len(valid_voltages)} ĐIỆN ÁP HỢP LÝ:")
        for voltage in valid_voltages:
            print(f"  Register {voltage['register']} ({voltage['name']}): {voltage['value']:.2f}V ({voltage['method']})")
    else:
        print(f"\n❌ Không tìm thấy điện áp hợp lý nào!")
        print("💡 Gợi ý:")
        print("   - Kiểm tra manual thiết bị PM5320")
        print("   - Thử register khác")
        print("   - Kiểm tra cấu hình thiết bị")
    
    return valid_voltages

def main():
    print("🚀 KIỂM TRA REGISTER ĐIỆN ÁP")
    print("="*60)
    
    voltages = check_voltage_registers()
    
    if voltages:
        print(f"\n✅ Hoàn thành! Tìm thấy {len(voltages)} điện áp hợp lý")
    else:
        print(f"\n❌ Không tìm thấy điện áp hợp lý")

if __name__ == "__main__":
    main() 