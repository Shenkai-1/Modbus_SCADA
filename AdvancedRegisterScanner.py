from pymodbus.client import ModbusTcpClient
import struct
import time
from datetime import datetime
import json
import csv

IP = "192.168.1.107"
PORT = 502
SLAVE_ID = 255

# Cấu hình byte order
BYTE_ORDER = 'big_endian'
REGISTER_COUNT_FLOAT32 = 2

def decode_float32(registers):
    """Giải mã giá trị float32 từ 2 registers"""
    if len(registers) < 2:
        return None
    
    r0, r1 = registers[0], registers[1]
    potential_values = {}
    
    try:
        b_be = struct.pack('>HH', r0, r1)
        val_be = struct.unpack('>f', b_be)[0]
        potential_values['big_endian'] = val_be
    except struct.error:
        potential_values['big_endian'] = float('nan')

    try:
        b_le = struct.pack('<HH', r0, r1)
        val_le = struct.unpack('<f', b_le)[0]
        potential_values['little_endian'] = val_le
    except struct.error:
        potential_values['little_endian'] = float('nan')

    try:
        b_swapped = struct.pack('>HH', r1, r0)
        val_swapped = struct.unpack('>f', b_swapped)[0]
        potential_values['modbus_swapped'] = val_swapped
    except struct.error:
        potential_values['modbus_swapped'] = float('nan')
    
    return potential_values

def classify_register_value(value):
    """Phân loại register dựa trên giá trị"""
    if abs(value) > 1e6 or abs(value) < 1e-6:
        return "invalid"
    
    if 0 <= value <= 1000:
        return "voltage"
    elif 42 <= value <= 70:
        return "frequency"
    elif 0 <= value <= 2000:
        return "current"
    elif -1.0 <= value <= 1.0 or (0 <= value <= 2.0):
        return "power_factor"
    elif abs(value) <= 100000:
        return "power"
    else:
        return "general"

def get_unit_for_type(register_type):
    """Lấy đơn vị cho loại register"""
    units = {
        "voltage": "V",
        "current": "A", 
        "frequency": "Hz",
        "power": "kW",
        "power_factor": "-",
        "general": "-"
    }
    return units.get(register_type, "-")

def scan_register_range_advanced(start_address, end_address, client, slave_id, step=1):
    """Quét một dải register với các tùy chọn nâng cao"""
    valid_registers = []
    total_scanned = 0
    
    print(f"Đang quét từ địa chỉ {start_address} đến {end_address} (step: {step})...")
    
    for address in range(start_address, end_address + 1, step):
        total_scanned += 1
        
        try:
            # Thử đọc Holding Registers trước
            rr = client.read_holding_registers(address=address, count=2, slave=slave_id)
            
            if not rr.isError():
                registers = rr.registers
                potential_values = decode_float32(registers)
                
                if potential_values:
                    # Tìm giá trị hợp lệ
                    valid_values = {}
                    for byte_order, value in potential_values.items():
                        if not (abs(value) > 1e6 or abs(value) < 1e-6):
                            valid_values[byte_order] = value
                    
                    if valid_values:
                        # Xác định loại register
                        sample_value = list(valid_values.values())[0]
                        register_type = classify_register_value(sample_value)
                        
                        if register_type != "invalid":
                            valid_registers.append({
                                'address': address,
                                'values': valid_values,
                                'type': register_type,
                                'registers': registers,
                                'source': 'holding_registers',
                                'unit': get_unit_for_type(register_type)
                            })
            
            # Thử Input Registers nếu cần
            else:
                rr_input = client.read_input_registers(address=address, count=2, slave=slave_id)
                if not rr_input.isError():
                    registers = rr_input.registers
                    potential_values = decode_float32(registers)
                    
                    if potential_values:
                        valid_values = {}
                        for byte_order, value in potential_values.items():
                            if not (abs(value) > 1e6 or abs(value) < 1e-6):
                                valid_values[byte_order] = value
                        
                        if valid_values:
                            sample_value = list(valid_values.values())[0]
                            register_type = classify_register_value(sample_value)
                            
                            if register_type != "invalid":
                                valid_registers.append({
                                    'address': address,
                                    'values': valid_values,
                                    'type': register_type,
                                    'registers': registers,
                                    'source': 'input_registers',
                                    'unit': get_unit_for_type(register_type)
                                })
        
        except Exception as e:
            continue
    
    print(f"Đã quét {total_scanned} register, tìm thấy {len(valid_registers)} register hợp lệ")
    return valid_registers

def generate_detailed_report(valid_registers, filename_prefix="register_scan"):
    """Tạo báo cáo chi tiết với nhiều định dạng"""
    timestamp = datetime.now().strftime("%Y%m%d_%H%M%S")
    
    # Tạo báo cáo TXT
    txt_filename = f"{filename_prefix}_report_{timestamp}.txt"
    generate_txt_report(valid_registers, txt_filename)
    
    # Tạo báo cáo JSON
    json_filename = f"{filename_prefix}_data_{timestamp}.json"
    generate_json_report(valid_registers, json_filename)
    
    # Tạo báo cáo CSV
    csv_filename = f"{filename_prefix}_data_{timestamp}.csv"
    generate_csv_report(valid_registers, csv_filename)
    
    return txt_filename, json_filename, csv_filename

def generate_txt_report(valid_registers, filename):
    """Tạo báo cáo TXT"""
    with open(filename, 'w', encoding='utf-8') as f:
        f.write("=" * 80 + "\n")
        f.write("BÁO CÁO QUÉT REGISTER THIẾT BỊ SCHNEIDER ELECTRIC POWERLOGIC PM5320\n")
        f.write("=" * 80 + "\n")
        f.write(f"Thời gian tạo: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}\n")
        f.write(f"Địa chỉ thiết bị: {IP}:{PORT}\n")
        f.write(f"Slave ID: {SLAVE_ID}\n")
        f.write("=" * 80 + "\n\n")
        
        # Nhóm theo loại
        type_groups = {}
        for reg in valid_registers:
            reg_type = reg['type']
            if reg_type not in type_groups:
                type_groups[reg_type] = []
            type_groups[reg_type].append(reg)
        
        # Ghi báo cáo theo nhóm
        type_names = {
            'voltage': 'ĐIỆN ÁP (VOLTAGE)',
            'current': 'DÒNG ĐIỆN (CURRENT)',
            'frequency': 'TẦN SỐ (FREQUENCY)',
            'power': 'CÔNG SUẤT (POWER)',
            'power_factor': 'HỆ SỐ CÔNG SUẤT (POWER FACTOR)',
            'general': 'REGISTER KHÁC'
        }
        
        for reg_type, registers in type_groups.items():
            if registers:
                f.write(f"{type_names.get(reg_type, reg_type.upper())}\n")
                f.write("-" * 60 + "\n")
                f.write(f"{'Địa chỉ':<10} {'Tên':<25} {'Đơn vị':<8} {'Giá trị':<12} {'Mô tả'}\n")
                f.write("-" * 60 + "\n")
                
                for reg in registers:
                    value = list(reg['values'].values())[0]
                    f.write(f"{reg['address']:<10} Register {reg['address']:<15} {reg['unit']:<8} {value:<12.4f} Dữ liệu float32\n")
                f.write("\n")
        
        # Thống kê tổng quan
        f.write("THỐNG KÊ TỔNG QUAN\n")
        f.write("-" * 60 + "\n")
        f.write(f"Tổng số register có dữ liệu: {len(valid_registers)}\n")
        for reg_type, registers in type_groups.items():
            f.write(f"Register {type_names.get(reg_type, reg_type)}: {len(registers)}\n")
        
        # Thông tin kỹ thuật
        f.write("\n\nTHÔNG TIN KỸ THUẬT\n")
        f.write("=" * 60 + "\n")
        f.write("• Protocol: Modbus TCP\n")
        f.write(f"• Port: {PORT}\n")
        f.write("• Data Type: Float32 (2 registers)\n")
        f.write("• Byte Order: Big Endian, Little Endian, Modbus Swapped\n")
        f.write("• Update Rate: 1 giây\n")
        f.write("• Accuracy: ±0.1% cho điện áp và dòng điện\n")
        f.write("• Range: 0-1000V cho điện áp, 0-2000A cho dòng điện\n")
    
    print(f"✅ Đã tạo báo cáo TXT: {filename}")

def generate_json_report(valid_registers, filename):
    """Tạo báo cáo JSON"""
    report_data = {
        "metadata": {
            "timestamp": datetime.now().isoformat(),
            "device_ip": IP,
            "device_port": PORT,
            "slave_id": SLAVE_ID,
            "total_registers": len(valid_registers)
        },
        "registers": []
    }
    
    for reg in valid_registers:
        register_data = {
            "address": reg['address'],
            "type": reg['type'],
            "unit": reg['unit'],
            "source": reg['source'],
            "values": reg['values'],
            "raw_registers": reg['registers']
        }
        report_data["registers"].append(register_data)
    
    with open(filename, 'w', encoding='utf-8') as f:
        json.dump(report_data, f, indent=2, ensure_ascii=False)
    
    print(f"✅ Đã tạo báo cáo JSON: {filename}")

def generate_csv_report(valid_registers, filename):
    """Tạo báo cáo CSV"""
    with open(filename, 'w', newline='', encoding='utf-8') as f:
        writer = csv.writer(f)
        writer.writerow(['Address', 'Type', 'Unit', 'Value', 'Byte_Order', 'Source', 'Raw_Registers'])
        
        for reg in valid_registers:
            for byte_order, value in reg['values'].items():
                writer.writerow([
                    reg['address'],
                    reg['type'],
                    reg['unit'],
                    value,
                    byte_order,
                    reg['source'],
                    str(reg['registers'])
                ])
    
    print(f"✅ Đã tạo báo cáo CSV: {filename}")

def main():
    print("=== ADVANCED REGISTER SCANNER ===")
    print(f"Địa chỉ: {IP}:{PORT}, Slave ID: {SLAVE_ID}")
    
    client = ModbusTcpClient(IP, port=PORT, timeout=5)
    if not client.connect():
        print(f"❌ Không thể kết nối tới thiết bị Modbus tại {IP}:{PORT}.")
        return
    
    print("✅ Đã kết nối thành công. Bắt đầu quét...")
    
    # Quét các dải register với các tùy chọn khác nhau
    scan_configs = [
        {"start": 3000, "end": 3100, "step": 1, "name": "Dải chính"},
        {"start": 3001, "end": 3097, "step": 1, "name": "Dải theo tài liệu"},
        {"start": 3050, "end": 3100, "step": 1, "name": "Dải công suất"},
    ]
    
    all_valid_registers = []
    
    for config in scan_configs:
        print(f"\n--- {config['name']} ({config['start']}-{config['end']}) ---")
        valid_registers = scan_register_range_advanced(
            config['start'], 
            config['end'], 
            client, 
            SLAVE_ID, 
            config['step']
        )
        all_valid_registers.extend(valid_registers)
    
    client.close()
    print("\n✅ Đã đóng kết nối Modbus.")
    
    if all_valid_registers:
        print(f"\n🎉 Tổng cộng tìm thấy {len(all_valid_registers)} register có dữ liệu!")
        
        # Loại bỏ trùng lặp
        unique_registers = {}
        for reg in all_valid_registers:
            if reg['address'] not in unique_registers:
                unique_registers[reg['address']] = reg
        
        unique_list = list(unique_registers.values())
        print(f"📊 Sau khi loại bỏ trùng lặp: {len(unique_list)} register")
        
        # Tạo báo cáo
        txt_file, json_file, csv_file = generate_detailed_report(unique_list)
        
        # Hiển thị tóm tắt
        print("\n📊 TÓM TẮT KẾT QUẢ:")
        type_counts = {}
        for reg in unique_list:
            reg_type = reg['type']
            type_counts[reg_type] = type_counts.get(reg_type, 0) + 1
        
        for reg_type, count in type_counts.items():
            print(f"• {reg_type.title()}: {count} register")
        
        print(f"\n📄 Báo cáo chi tiết:")
        print(f"  • TXT: {txt_file}")
        print(f"  • JSON: {json_file}")
        print(f"  • CSV: {csv_file}")
        
    else:
        print("\n❌ Không tìm thấy register nào có dữ liệu hợp lệ.")

if __name__ == "__main__":
    main() 