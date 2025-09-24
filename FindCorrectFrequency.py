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

def find_frequency_register():
    """Tìm register tần số đúng"""
    print("🔍 TÌM REGISTER TẦN SỐ ĐÚNG")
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
    
    # Thử các register có thể chứa tần số
    frequency_candidates = [
        3087, 3089,  # Frequency registers
        3109, 3111,  # Alternative frequency registers
        3000, 3001, 3002, 3003,  # Early registers
        3090, 3091, 3092, 3093,  # Late registers
        4000, 4001, 4002, 4003,  # Extended range
        5000, 5001, 5002, 5003,  # Further extended
    ]
    
    valid_frequencies = []
    
    for addr in frequency_candidates:
        try:
            rr = client.read_holding_registers(address=addr, count=2, slave=SLAVE_ID)
            
            if not rr.isError() and rr.registers:
                print(f"Register {addr:4d}: Raw {rr.registers}")
                
                # Thử tất cả cách giải mã
                decoded_results = decode_float32_all_methods(rr.registers)
                
                if decoded_results:
                    for result in decoded_results:
                        value = result['value']
                        method = result['method']
                        
                        # Kiểm tra xem có phải tần số hợp lý không
                        if 40 <= abs(value) <= 70:
                            valid_frequencies.append({
                                'register': addr,
                                'value': value,
                                'method': method,
                                'raw_registers': rr.registers
                            })
                            print(f"  ✅ TẦN SỐ HỢP LÝ: {value:.2f} Hz ({method})")
                        elif 0.1 <= abs(value) <= 2:
                            print(f"  ⚠️ Tần số thấp: {value:.4f} Hz ({method})")
                        else:
                            print(f"  ❌ Không phải tần số: {value:.4f} ({method})")
                else:
                    print(f"  ❌ Không thể giải mã")
            else:
                print(f"Register {addr:4d}: ❌ Lỗi đọc")
                
        except Exception as e:
            print(f"Register {addr:4d}: ❌ Lỗi - {e}")
    
    client.close()
    
    if valid_frequencies:
        print(f"\n🎯 TÌM THẤY {len(valid_frequencies)} TẦN SỐ HỢP LÝ:")
        for freq in valid_frequencies:
            print(f"  Register {freq['register']}: {freq['value']:.2f} Hz ({freq['method']})")
    else:
        print(f"\n❌ Không tìm thấy tần số hợp lý nào!")
        print("💡 Gợi ý:")
        print("   - Kiểm tra manual thiết bị PM5320")
        print("   - Thử register khác")
        print("   - Kiểm tra cấu hình thiết bị")
    
    return valid_frequencies

def main():
    print("🚀 TÌM REGISTER TẦN SỐ ĐÚNG")
    print("="*60)
    
    frequencies = find_frequency_register()
    
    if frequencies:
        print(f"\n✅ Hoàn thành! Tìm thấy {len(frequencies)} tần số hợp lý")
    else:
        print(f"\n❌ Không tìm thấy tần số hợp lý")

if __name__ == "__main__":
    main() 