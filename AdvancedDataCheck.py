from pymodbus.client import ModbusTcpClient
import struct
import time
from datetime import datetime

# Cấu hình thiết bị
IP = "192.168.1.107"
PORT = 502
SLAVE_ID = 255

# Mở rộng danh sách register để kiểm tra
EXTENDED_REGISTERS = {
    # Điện áp - thử nhiều register
    3001: {"name": "Voltage L1-N", "unit": "V"},
    3003: {"name": "Voltage L2-N", "unit": "V"},
    3009: {"name": "Voltage L3-N", "unit": "V"},
    3011: {"name": "Voltage L1-L2", "unit": "V"},
    3013: {"name": "Voltage L2-L3", "unit": "V"},
    3015: {"name": "Voltage L3-L1", "unit": "V"},
    3017: {"name": "Voltage L-L Avg", "unit": "V"},
    3019: {"name": "Voltage L-N Avg", "unit": "V"},
    3021: {"name": "Voltage L1-N (1s)", "unit": "V"},
    3023: {"name": "Voltage L2-N (1s)", "unit": "V"},
    3025: {"name": "Voltage L3-N (1s)", "unit": "V"},
    3035: {"name": "Voltage L-N Avg (1s)", "unit": "V"},
    
    # Dòng điện
    3037: {"name": "Current A", "unit": "A"},
    3039: {"name": "Current B", "unit": "A"},
    3041: {"name": "Current C", "unit": "A"},
    3043: {"name": "Current N", "unit": "A"},
    3045: {"name": "Current Avg", "unit": "A"},
    3047: {"name": "Current A (1s)", "unit": "A"},
    3049: {"name": "Current B (1s)", "unit": "A"},
    
    # Tần số - thử nhiều register
    3087: {"name": "Frequency", "unit": "Hz"},
    3089: {"name": "Frequency (1s)", "unit": "Hz"},
    
    # Hệ số công suất
    3075: {"name": "Power Factor A", "unit": ""},
    3077: {"name": "Power Factor B", "unit": ""},
    3079: {"name": "Power Factor C", "unit": ""},
    3081: {"name": "Power Factor Total", "unit": ""},
}

def decode_float32_all_methods(registers):
    """Thử tất cả các cách giải mã float32"""
    if len(registers) < 2:
        return None
    
    results = []
    
    # Tất cả các cách sắp xếp byte có thể
    combinations = [
        ('big_endian', struct.pack('>HH', registers[0], registers[1])),
        ('little_endian', struct.pack('<HH', registers[0], registers[1])),
        ('modbus_swapped', struct.pack('>HH', registers[1], registers[0])),
        ('little_swapped', struct.pack('<HH', registers[1], registers[0])),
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

def read_and_analyze_registers():
    """Đọc và phân tích tất cả register"""
    print("🔍 ĐANG KIỂM TRA CHI TIẾT CÁC REGISTER")
    print("="*80)
    print(f"📍 Địa chỉ: {IP}:{PORT}")
    print(f"🆔 Slave ID: {SLAVE_ID}")
    print(f"⏰ Thời gian: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")
    
    client = ModbusTcpClient(IP, port=PORT, timeout=5)
    
    if not client.connect():
        print("❌ Không thể kết nối đến thiết bị!")
        return None
    
    print("✅ Đã kết nối thành công!")
    print()
    
    all_results = {}
    
    for addr, info in EXTENDED_REGISTERS.items():
        try:
            rr = client.read_holding_registers(address=addr, count=2, slave=SLAVE_ID)
            
            if not rr.isError() and rr.registers:
                print(f"Register {addr:4d} ({info['name']}):")
                print(f"  Raw registers: {rr.registers}")
                
                # Thử tất cả cách giải mã
                decoded_results = decode_float32_all_methods(rr.registers)
                
                if decoded_results:
                    print(f"  Các giá trị có thể:")
                    for i, result in enumerate(decoded_results):
                        value = result['value']
                        method = result['method']
                        unit = info['unit']
                        
                        # Đánh giá tính hợp lý của giá trị
                        is_reasonable = False
                        reason = ""
                        
                        if unit == "V":
                            if 0 <= abs(value) <= 1000:
                                is_reasonable = True
                                reason = "Điện áp hợp lý"
                            else:
                                reason = "Điện áp ngoài phạm vi"
                        elif unit == "A":
                            if 0 <= abs(value) <= 2000:
                                is_reasonable = True
                                reason = "Dòng điện hợp lý"
                            else:
                                reason = "Dòng điện ngoài phạm vi"
                        elif unit == "Hz":
                            if 40 <= abs(value) <= 70:
                                is_reasonable = True
                                reason = "Tần số hợp lý"
                            else:
                                reason = "Tần số ngoài phạm vi"
                        elif unit == "":
                            if -1 <= value <= 1:
                                is_reasonable = True
                                reason = "Hệ số công suất hợp lý"
                            else:
                                reason = "Hệ số công suất ngoài phạm vi"
                        
                        status = "✅" if is_reasonable else "❌"
                        print(f"    {status} {value:10.4f} {unit:<5} ({method}) - {reason}")
                    
                    # Lưu kết quả tốt nhất
                    best_result = None
                    for result in decoded_results:
                        value = result['value']
                        unit = info['unit']
                        
                        if unit == "V" and 0 <= abs(value) <= 1000:
                            best_result = result
                            break
                        elif unit == "A" and 0 <= abs(value) <= 2000:
                            best_result = result
                            break
                        elif unit == "Hz" and 40 <= abs(value) <= 70:
                            best_result = result
                            break
                        elif unit == "" and -1 <= value <= 1:
                            best_result = result
                            break
                    
                    if best_result:
                        all_results[addr] = {
                            "name": info["name"],
                            "unit": info["unit"],
                            "value": best_result["value"],
                            "method": best_result["method"],
                            "raw_registers": rr.registers,
                            "all_possibilities": decoded_results
                        }
                        print(f"  ✅ Chọn: {best_result['value']:.4f} {info['unit']} ({best_result['method']})")
                    else:
                        print(f"  ⚠️ Không có giá trị hợp lý nào được tìm thấy")
                else:
                    print(f"  ❌ Không thể giải mã")
            else:
                print(f"Register {addr:4d}: ❌ Lỗi đọc")
                
        except Exception as e:
            print(f"Register {addr:4d}: ❌ Lỗi - {e}")
        
        print()
    
    client.close()
    return all_results

def analyze_frequency_issue(results):
    """Phân tích vấn đề tần số"""
    print("\n" + "="*80)
    print("🔍 PHÂN TÍCH VẤN ĐỀ TẦN SỐ")
    print("="*80)
    
    frequency_registers = [3087, 3089]
    
    for addr in frequency_registers:
        if addr in results:
            info = results[addr]
            print(f"\nRegister {addr} ({info['name']}):")
            print(f"  Giá trị hiện tại: {info['value']:.4f} Hz")
            print(f"  Phương pháp: {info['method']}")
            print(f"  Raw registers: {info['raw_registers']}")
            
            # Hiển thị tất cả khả năng
            print("  Tất cả khả năng:")
            for possibility in info['all_possibilities']:
                value = possibility['value']
                method = possibility['method']
                if 40 <= abs(value) <= 70:
                    print(f"    ✅ {value:.4f} Hz ({method}) - TẦN SỐ HỢP LÝ!")
                else:
                    print(f"    ❌ {value:.4f} Hz ({method})")
    
    # Gợi ý register khác cho tần số
    print(f"\n💡 GỢI Ý: Thử các register khác cho tần số:")
    print(f"   - Register 3089: Frequency (1s)")
    print(f"   - Register 3000-3100: Các register khác")
    print(f"   - Kiểm tra manual thiết bị PM5320")

def analyze_power_factor_issue(results):
    """Phân tích vấn đề hệ số công suất"""
    print("\n" + "="*80)
    print("🔍 PHÂN TÍCH VẤN ĐỀ HỆ SỐ CÔNG SUẤT")
    print("="*80)
    
    pf_registers = [3075, 3077, 3079, 3081]
    
    for addr in pf_registers:
        if addr in results:
            info = results[addr]
            print(f"\nRegister {addr} ({info['name']}):")
            print(f"  Giá trị hiện tại: {info['value']:.4f}")
            print(f"  Phương pháp: {info['method']}")
            print(f"  Raw registers: {info['raw_registers']}")
            
            # Hiển thị tất cả khả năng
            print("  Tất cả khả năng:")
            for possibility in info['all_possibilities']:
                value = possibility['value']
                method = possibility['method']
                if -1 <= value <= 1:
                    print(f"    ✅ {value:.4f} ({method}) - HỆ SỐ CÔNG SUẤT HỢP LÝ!")
                else:
                    print(f"    ❌ {value:.4f} ({method})")

def save_detailed_report(results):
    """Lưu báo cáo chi tiết"""
    filename = f"detailed_analysis_report_{datetime.now().strftime('%Y%m%d_%H%M%S')}.txt"
    
    with open(filename, 'w', encoding='utf-8') as f:
        f.write("BÁO CÁO PHÂN TÍCH CHI TIẾT DỮ LIỆU MODBUS\n")
        f.write("="*60 + "\n")
        f.write(f"Thời gian: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}\n")
        f.write(f"Thiết bị: {IP}:{PORT}\n")
        f.write(f"Slave ID: {SLAVE_ID}\n\n")
        
        for addr in sorted(results.keys()):
            info = results[addr]
            f.write(f"Register {addr}: {info['name']}\n")
            f.write(f"  Giá trị: {info['value']:.4f} {info['unit']}\n")
            f.write(f"  Phương pháp: {info['method']}\n")
            f.write(f"  Raw registers: {info['raw_registers']}\n")
            f.write(f"  Tất cả khả năng:\n")
            
            for possibility in info['all_possibilities']:
                f.write(f"    {possibility['value']:.4f} ({possibility['method']})\n")
            f.write("\n")
    
    print(f"\n💾 Đã lưu báo cáo chi tiết: {filename}")

def main():
    print("🚀 KIỂM TRA CHI TIẾT DỮ LIỆU MODBUS")
    print("="*80)
    
    # Đọc và phân tích tất cả register
    results = read_and_analyze_registers()
    
    if results:
        # Phân tích vấn đề tần số
        analyze_frequency_issue(results)
        
        # Phân tích vấn đề hệ số công suất
        analyze_power_factor_issue(results)
        
        # Lưu báo cáo chi tiết
        save_detailed_report(results)
        
        print(f"\n✅ Hoàn thành phân tích {len(results)} register!")
        print(f"📊 Tìm thấy {len([r for r in results.values() if r['unit'] == 'Hz'])} register tần số")
        print(f"📊 Tìm thấy {len([r for r in results.values() if r['unit'] == ''])} register hệ số công suất")
    else:
        print("\n❌ Không thể đọc dữ liệu từ thiết bị!")

if __name__ == "__main__":
    main() 