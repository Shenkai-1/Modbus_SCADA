from pymodbus.client import ModbusTcpClient
import struct
import time
from datetime import datetime

IP = "192.168.1.107"
PORT = 502
SLAVE_ID = 255

def test_single_register(address, client, slave_id):
    """Test đọc một register cụ thể"""
    print(f"\n--- Testing Register {address} ---")
    
    try:
        # Thử Holding Registers
        print(f"Thử đọc Holding Registers từ địa chỉ {address}...")
        rr = client.read_holding_registers(address=address, count=2, slave=slave_id)
        
        if not rr.isError():
            print(f"✅ Đọc thành công Holding Registers: {rr.registers}")
            return rr.registers, "holding"
        else:
            print(f"❌ Lỗi Holding Registers: {rr}")
            
            # Thử Input Registers
            print(f"Thử đọc Input Registers từ địa chỉ {address}...")
            rr_input = client.read_input_registers(address=address, count=2, slave=slave_id)
            
            if not rr_input.isError():
                print(f"✅ Đọc thành công Input Registers: {rr_input.registers}")
                return rr_input.registers, "input"
            else:
                print(f"❌ Lỗi Input Registers: {rr_input}")
                return None, None
                
    except Exception as e:
        print(f"❌ Exception: {e}")
        return None, None

def decode_float32(registers):
    """Giải mã giá trị float32 từ 2 registers"""
    if len(registers) < 2:
        return None
    
    r0, r1 = registers[0], registers[1]
    print(f"Registers: {r0}, {r1}")
    
    potential_values = {}
    
    try:
        b_be = struct.pack('>HH', r0, r1)
        val_be = struct.unpack('>f', b_be)[0]
        potential_values['big_endian'] = val_be
        print(f"Big Endian: {val_be}")
    except struct.error as e:
        print(f"Big Endian error: {e}")
        potential_values['big_endian'] = float('nan')

    try:
        b_le = struct.pack('<HH', r0, r1)
        val_le = struct.unpack('<f', b_le)[0]
        potential_values['little_endian'] = val_le
        print(f"Little Endian: {val_le}")
    except struct.error as e:
        print(f"Little Endian error: {e}")
        potential_values['little_endian'] = float('nan')

    try:
        b_swapped = struct.pack('>HH', r1, r0)
        val_swapped = struct.unpack('>f', b_swapped)[0]
        potential_values['modbus_swapped'] = val_swapped
        print(f"Modbus Swapped: {val_swapped}")
    except struct.error as e:
        print(f"Modbus Swapped error: {e}")
        potential_values['modbus_swapped'] = float('nan')
    
    return potential_values

def main():
    print("=== DEBUG SCAN REGISTERS ===")
    print(f"Địa chỉ: {IP}:{PORT}, Slave ID: {SLAVE_ID}")
    
    client = ModbusTcpClient(IP, port=PORT, timeout=5)
    if not client.connect():
        print(f"❌ Không thể kết nối tới thiết bị Modbus tại {IP}:{PORT}.")
        return
    
    print("✅ Đã kết nối thành công.")
    
    # Test các register cụ thể từ tài liệu
    test_registers = [
        3001, 3003, 3009, 3011, 3013, 3015, 3017, 3019, 3021, 3023,
        3025, 3027, 3029, 3031, 3035, 3037, 3039, 3041, 3043, 3045,
        3047, 3049, 3051, 3053, 3055, 3057, 3059, 3061, 3063, 3065,
        3067, 3069, 3071, 3073, 3075, 3077, 3079, 3081, 3087, 3089,
        3091, 3093, 3095, 3097
    ]
    
    valid_registers = []
    
    for address in test_registers:
        registers, source = test_single_register(address, client, SLAVE_ID)
        
        if registers:
            print(f"✅ Register {address} có dữ liệu: {registers}")
            potential_values = decode_float32(registers)
            
            if potential_values:
                # Tìm giá trị hợp lệ
                valid_values = {}
                for byte_order, value in potential_values.items():
                    if not (abs(value) > 1e6 or abs(value) < 1e-6):
                        valid_values[byte_order] = value
                
                if valid_values:
                    print(f"🎉 Register {address} có giá trị hợp lệ: {valid_values}")
                    valid_registers.append({
                        'address': address,
                        'values': valid_values,
                        'registers': registers,
                        'source': source
                    })
                else:
                    print(f"⚠️ Register {address} không có giá trị hợp lệ")
            else:
                print(f"❌ Register {address} không thể giải mã float32")
        else:
            print(f"❌ Register {address} không có dữ liệu")
    
    client.close()
    print("\n✅ Đã đóng kết nối Modbus.")
    
    if valid_registers:
        print(f"\n🎉 Tìm thấy {len(valid_registers)} register có dữ liệu hợp lệ!")
        for reg in valid_registers:
            print(f"Register {reg['address']}: {reg['values']}")
    else:
        print("\n❌ Không tìm thấy register nào có dữ liệu hợp lệ.")

if __name__ == "__main__":
    main() 