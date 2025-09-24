from pymodbus.client import ModbusTcpClient
import struct
import time
from datetime import datetime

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

def is_valid_value(value, register_type="general"):
    """Kiểm tra giá trị có hợp lệ không dựa trên loại register"""
    if abs(value) > 1e6 or abs(value) < 1e-6:
        return False
    
    if register_type == "voltage":
        return 0 <= value <= 1000
    elif register_type == "current":
        return 0 <= value <= 2000
    elif register_type == "frequency":
        return 42 <= value <= 70
    elif register_type == "power_factor":
        return -1.0 <= value <= 1.0 or (0 <= value <= 2.0)
    elif register_type == "power":
        return abs(value) <= 100000
    else:
        return True

def scan_register_range(start_address, end_address, client, slave_id):
    """Quét một dải register và tìm các giá trị hợp lệ"""
    valid_registers = []
    
    print(f"Đang quét từ địa chỉ {start_address} đến {end_address}...")
    
    for address in range(start_address, end_address + 1):
        try:
            # Thử đọc Holding Registers trước
            rr = client.read_holding_registers(address=address, count=2, slave=slave_id)
            
            if not rr.isError():
                registers = rr.registers
                potential_values = decode_float32(registers)
                
                if potential_values:
                    # Kiểm tra các giá trị hợp lệ
                    valid_values = {}
                    for byte_order, value in potential_values.items():
                        if is_valid_value(value):
                            valid_values[byte_order] = value
                    
                    if valid_values:
                        # Xác định loại register dựa trên giá trị
                        register_type = "general"
                        sample_value = list(valid_values.values())[0]
                        
                        if 0 <= sample_value <= 1000:
                            register_type = "voltage"
                        elif 42 <= sample_value <= 70:
                            register_type = "frequency"
                        elif 0 <= sample_value <= 2000:
                            register_type = "current"
                        elif -1.0 <= sample_value <= 1.0 or (0 <= sample_value <= 2.0):
                            register_type = "power_factor"
                        elif abs(sample_value) <= 100000:
                            register_type = "power"
                        
                        valid_registers.append({
                            'address': address,
                            'values': valid_values,
                            'type': register_type,
                            'registers': registers
                        })
                        
                        print(f"✅ Register {address}: {valid_values} ({register_type})")
            
            # Nếu không đọc được từ Holding Registers, thử Input Registers
            else:
                rr_input = client.read_input_registers(address=address, count=2, slave=slave_id)
                if not rr_input.isError():
                    registers = rr_input.registers
                    potential_values = decode_float32(registers)
                    
                    if potential_values:
                        valid_values = {}
                        for byte_order, value in potential_values.items():
                            if is_valid_value(value):
                                valid_values[byte_order] = value
                        
                        if valid_values:
                            register_type = "general"
                            sample_value = list(valid_values.values())[0]
                            
                            if 0 <= sample_value <= 1000:
                                register_type = "voltage"
                            elif 42 <= sample_value <= 70:
                                register_type = "frequency"
                            elif 0 <= sample_value <= 2000:
                                register_type = "current"
                            elif -1.0 <= sample_value <= 1.0 or (0 <= sample_value <= 2.0):
                                register_type = "power_factor"
                            elif abs(sample_value) <= 100000:
                                register_type = "power"
                            
                            valid_registers.append({
                                'address': address,
                                'values': valid_values,
                                'type': register_type,
                                'registers': registers,
                                'source': 'input_registers'
                            })
                            
                            print(f"✅ Register {address} (Input): {valid_values} ({register_type})")
        
        except Exception as e:
            continue
    
    return valid_registers

def generate_report(valid_registers):
    """Tạo báo cáo từ các register hợp lệ"""
    timestamp = datetime.now().strftime("%Y%m%d_%H%M%S")
    filename = f"register_scan_report_{timestamp}.txt"
    
    with open(filename, 'w', encoding='utf-8') as f:
        f.write("=" * 80 + "\n")
        f.write("BÁO CÁO QUÉT REGISTER THIẾT BỊ SCHNEIDER ELECTRIC POWERLOGIC PM5320\n")
        f.write("=" * 80 + "\n")
        f.write(f"Thời gian tạo: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}\n")
        f.write(f"Địa chỉ thiết bị: {IP}:{PORT}\n")
        f.write(f"Slave ID: {SLAVE_ID}\n")
        f.write("=" * 80 + "\n\n")
        
        # Nhóm theo loại
        voltage_registers = [r for r in valid_registers if r['type'] == 'voltage']
        current_registers = [r for r in valid_registers if r['type'] == 'current']
        frequency_registers = [r for r in valid_registers if r['type'] == 'frequency']
        power_registers = [r for r in valid_registers if r['type'] == 'power']
        power_factor_registers = [r for r in valid_registers if r['type'] == 'power_factor']
        general_registers = [r for r in valid_registers if r['type'] == 'general']
        
        # Ghi báo cáo theo nhóm
        if voltage_registers:
            f.write("ĐIỆN ÁP (VOLTAGE)\n")
            f.write("-" * 60 + "\n")
            f.write(f"{'Địa chỉ':<10} {'Tên':<25} {'Đơn vị':<8} {'Giá trị':<12} {'Mô tả'}\n")
            f.write("-" * 60 + "\n")
            for reg in voltage_registers:
                value = list(reg['values'].values())[0]
                f.write(f"{reg['address']:<10} Register {reg['address']:<15} V {value:<12.4f} Dữ liệu float32\n")
            f.write("\n")
        
        if current_registers:
            f.write("DÒNG ĐIỆN (CURRENT)\n")
            f.write("-" * 60 + "\n")
            f.write(f"{'Địa chỉ':<10} {'Tên':<25} {'Đơn vị':<8} {'Giá trị':<12} {'Mô tả'}\n")
            f.write("-" * 60 + "\n")
            for reg in current_registers:
                value = list(reg['values'].values())[0]
                f.write(f"{reg['address']:<10} Register {reg['address']:<15} A {value:<12.4f} Dữ liệu float32\n")
            f.write("\n")
        
        if frequency_registers:
            f.write("TẦN SỐ (FREQUENCY)\n")
            f.write("-" * 60 + "\n")
            f.write(f"{'Địa chỉ':<10} {'Tên':<25} {'Đơn vị':<8} {'Giá trị':<12} {'Mô tả'}\n")
            f.write("-" * 60 + "\n")
            for reg in frequency_registers:
                value = list(reg['values'].values())[0]
                f.write(f"{reg['address']:<10} Register {reg['address']:<15} Hz {value:<12.4f} Dữ liệu float32\n")
            f.write("\n")
        
        if power_registers:
            f.write("CÔNG SUẤT (POWER)\n")
            f.write("-" * 60 + "\n")
            f.write(f"{'Địa chỉ':<10} {'Tên':<25} {'Đơn vị':<8} {'Giá trị':<12} {'Mô tả'}\n")
            f.write("-" * 60 + "\n")
            for reg in power_registers:
                value = list(reg['values'].values())[0]
                f.write(f"{reg['address']:<10} Register {reg['address']:<15} kW {value:<12.4f} Dữ liệu float32\n")
            f.write("\n")
        
        if power_factor_registers:
            f.write("HỆ SỐ CÔNG SUẤT (POWER FACTOR)\n")
            f.write("-" * 60 + "\n")
            f.write(f"{'Địa chỉ':<10} {'Tên':<25} {'Đơn vị':<8} {'Giá trị':<12} {'Mô tả'}\n")
            f.write("-" * 60 + "\n")
            for reg in power_factor_registers:
                value = list(reg['values'].values())[0]
                f.write(f"{reg['address']:<10} Register {reg['address']:<15} - {value:<12.4f} Dữ liệu float32\n")
            f.write("\n")
        
        if general_registers:
            f.write("REGISTER KHÁC\n")
            f.write("-" * 60 + "\n")
            f.write(f"{'Địa chỉ':<10} {'Tên':<25} {'Đơn vị':<8} {'Giá trị':<12} {'Mô tả'}\n")
            f.write("-" * 60 + "\n")
            for reg in general_registers:
                value = list(reg['values'].values())[0]
                f.write(f"{reg['address']:<10} Register {reg['address']:<15} - {value:<12.4f} Dữ liệu float32\n")
            f.write("\n")
        
        # Thống kê tổng quan
        f.write("THỐNG KÊ TỔNG QUAN\n")
        f.write("-" * 60 + "\n")
        f.write(f"Tổng số register có dữ liệu: {len(valid_registers)}\n")
        f.write(f"Register điện áp: {len(voltage_registers)}\n")
        f.write(f"Register dòng điện: {len(current_registers)}\n")
        f.write(f"Register tần số: {len(frequency_registers)}\n")
        f.write(f"Register công suất: {len(power_registers)}\n")
        f.write(f"Register hệ số công suất: {len(power_factor_registers)}\n")
        f.write(f"Register khác: {len(general_registers)}\n")
        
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
    
    print(f"\n✅ Đã tạo báo cáo: {filename}")
    return filename

def main():
    print("Bắt đầu quét register từ thiết bị Schneider Electric PowerLogic PM5320...")
    print(f"Địa chỉ: {IP}:{PORT}, Slave ID: {SLAVE_ID}")
    
    client = ModbusTcpClient(IP, port=PORT, timeout=5)
    if not client.connect():
        print(f"❌ Không thể kết nối tới thiết bị Modbus tại {IP}:{PORT}.")
        return
    
    print("✅ Đã kết nối thành công. Bắt đầu quét...")
    
    # Quét các dải register phổ biến
    ranges_to_scan = [
        (3000, 3100),  # Dải register chính (theo tài liệu)
        (3050, 3100),  # Dải register công suất
        (3001, 3097),  # Dải register theo tài liệu
    ]
    
    all_valid_registers = []
    
    for start_addr, end_addr in ranges_to_scan:
        print(f"\n--- Quét dải {start_addr}-{end_addr} ---")
        valid_registers = scan_register_range(start_addr, end_addr, client, SLAVE_ID)
        all_valid_registers.extend(valid_registers)
        print(f"Tìm thấy {len(valid_registers)} register hợp lệ trong dải này")
    
    client.close()
    print("\n✅ Đã đóng kết nối Modbus.")
    
    if all_valid_registers:
        print(f"\n🎉 Tổng cộng tìm thấy {len(all_valid_registers)} register có dữ liệu!")
        
        # Tạo báo cáo
        report_file = generate_report(all_valid_registers)
        
        # Hiển thị tóm tắt
        print("\n📊 TÓM TẮT KẾT QUẢ:")
        voltage_count = len([r for r in all_valid_registers if r['type'] == 'voltage'])
        current_count = len([r for r in all_valid_registers if r['type'] == 'current'])
        frequency_count = len([r for r in all_valid_registers if r['type'] == 'frequency'])
        power_count = len([r for r in all_valid_registers if r['type'] == 'power'])
        power_factor_count = len([r for r in all_valid_registers if r['type'] == 'power_factor'])
        general_count = len([r for r in all_valid_registers if r['type'] == 'general'])
        
        print(f"• Điện áp: {voltage_count} register")
        print(f"• Dòng điện: {current_count} register")
        print(f"• Tần số: {frequency_count} register")
        print(f"• Công suất: {power_count} register")
        print(f"• Hệ số công suất: {power_factor_count} register")
        print(f"• Khác: {general_count} register")
        print(f"\n📄 Báo cáo chi tiết: {report_file}")
        
    else:
        print("\n❌ Không tìm thấy register nào có dữ liệu hợp lệ.")

if __name__ == "__main__":
    main() 