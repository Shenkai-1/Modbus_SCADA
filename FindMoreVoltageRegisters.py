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

def find_more_voltage_registers():
    """Tìm thêm register điện áp"""
    print("🔍 TÌM THÊM REGISTER ĐIỆN ÁP")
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
    
    # Tìm register cho L2-N và L-L voltages
    target_ranges = [
        # Tìm L2-N (cần ~220V)
        (3020, 3040, "L2-N candidates"),
        # Tìm L1-L2, L2-L3, L3-L1 (cần ~380V)
        (3060, 3080, "L-L voltage candidates"),
        # Tìm LL Average (cần ~380V)
        (3080, 3100, "LL Average candidates"),
        # Tìm thêm register khác
        (3100, 3120, "Additional voltage candidates"),
    ]
    
    valid_voltages = []
    
    for start_addr, end_addr, description in target_ranges:
        print(f"\n🔍 {description} (registers {start_addr}-{end_addr}):")
        print("-" * 50)
        
        for addr in range(start_addr, end_addr, 2):  # Step by 2 for float32
            try:
                rr = client.read_holding_registers(address=addr, count=2, slave=SLAVE_ID)
                
                if not rr.isError() and rr.registers:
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
                                    'value': value,
                                    'method': method,
                                    'raw_registers': rr.registers,
                                    'description': description
                                })
                                print(f"  Register {addr:4d}: ✅ {value:.2f}V ({method})")
                            elif 0.1 <= abs(value) <= 10:
                                print(f"  Register {addr:4d}: ⚠️ {value:.4f}V ({method})")
                            elif 10 <= abs(value) <= 50:
                                print(f"  Register {addr:4d}: ⚠️ {value:.2f}V ({method}) - có thể là điện áp thấp")
                            else:
                                print(f"  Register {addr:4d}: ❌ {value:.4f}V ({method})")
                else:
                    print(f"  Register {addr:4d}: ❌ Lỗi đọc")
                    
            except Exception as e:
                print(f"  Register {addr:4d}: ❌ Lỗi - {e}")
    
    client.close()
    
    if valid_voltages:
        print(f"\n🎯 TÌM THẤY {len(valid_voltages)} ĐIỆN ÁP HỢP LÝ:")
        for voltage in valid_voltages:
            print(f"  Register {voltage['register']}: {voltage['value']:.2f}V ({voltage['method']}) - {voltage['description']}")
    else:
        print(f"\n❌ Không tìm thấy điện áp hợp lý nào!")
    
    return valid_voltages

def main():
    print("🚀 TÌM THÊM REGISTER ĐIỆN ÁP")
    print("="*60)
    
    voltages = find_more_voltage_registers()
    
    if voltages:
        print(f"\n✅ Hoàn thành! Tìm thấy {len(voltages)} điện áp hợp lý")
    else:
        print(f"\n❌ Không tìm thấy điện áp hợp lý")

if __name__ == "__main__":
    main() 