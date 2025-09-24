from pymodbus.client import ModbusTcpClient
import struct

def read_modbus_registers(client, address, count, slave_id=255, data_type='float32'):
    """Đọc các holding registers và giải mã theo kiểu dữ liệu."""
    try:
        rr = client.read_holding_registers(address=address, count=count, slave=slave_id)
        if rr.isError():
            print(f"❌ Lỗi đọc register tại địa chỉ {address}: {rr}")
            return None

        if len(rr.registers) != count:
            print(f"⚠️ Lỗi: Số lượng register đọc được không khớp tại {address}")
            return None

        # Ghép các thanh ghi thành bytes
        reg_bytes = b''.join([r.to_bytes(2, byteorder='big') for r in rr.registers])

        if data_type == 'float32':
            return struct.unpack('>f', reg_bytes)[0]
        elif data_type == 'int64':
            return struct.unpack('>q', reg_bytes)[0]
        else:
            print(f"⚠️ Chưa hỗ trợ kiểu dữ liệu {data_type}")
            return None

    except Exception as e:
        print(f"❌ Lỗi khi đọc register tại {address}: {e}")
        return None


# Thông tin kết nối thiết bị Modbus
client = ModbusTcpClient('192.168.1.64', port=502)
slave_id = 255

if client.connect():
    print("✅ Đã kết nối thành công tới thiết bị Modbus.")
    
    # VOLTAGE
    print("\n--- ĐIỆN ÁP (VOLTAGE) ---")
    print(f"Voltage L1-L2 (1s): {read_modbus_registers(client, 3019, 2):.4f} V")
    print(f"Voltage L2-L3 (1s): {read_modbus_registers(client, 3021, 2):.4f} V")
    print(f"Voltage L3-L1 (1s): {read_modbus_registers(client, 3023, 2):.4f} V")
    print(f"Voltage L-L Avg: {read_modbus_registers(client, 3025, 2):.4f} V")
    print(f"Voltage L1-N (1s): {read_modbus_registers(client, 3027, 2):.4f} V")
    print(f"Voltage L2-N (1s): {read_modbus_registers(client, 3029, 2):.4f} V")
    print(f"Voltage L3-N (1s): {read_modbus_registers(client, 3031, 2):.4f} V")
    print(f"Voltage L-N Avg: {read_modbus_registers(client, 3035, 2):.4f} V")

    # CURRENT
    print("\n--- DÒNG ĐIỆN (CURRENT) ---")
    print(f"Current A: {read_modbus_registers(client, 2999, 2):.4f} A")
    print(f"Current B: {read_modbus_registers(client, 3001, 2):.4f} A")
    print(f"Current C: {read_modbus_registers(client, 3003, 2):.4f} A")
    print(f"Current N: {read_modbus_registers(client, 3005, 2):.4f} A")
    print(f"Current G: {read_modbus_registers(client, 3007, 2):.4f} A")
    print(f"Current AVG: {read_modbus_registers(client, 3009, 2):.4f} A")

    # POWER FACTOR
    print("\n--- CÔNG SUẤT (POWER) ---")
    print(f"Power Factor A: {read_modbus_registers(client, 3077, 2):.4f}")
    print(f"Power Factor B: {read_modbus_registers(client, 3079, 2):.4f}")
    print(f"Power Factor C: {read_modbus_registers(client, 3081, 2):.4f}")
    print(f"Power Factor Total: {read_modbus_registers(client, 3083, 2):.4f}")

    # ACTIVE POWER
    print(f"Active Power A: {read_modbus_registers(client, 3053, 2):.4f}")
    print(f"Active Power B: {read_modbus_registers(client, 3055, 2):.4f}")
    print(f"Active Power C: {read_modbus_registers(client, 3057, 2):.4f}")

    # ENERGY - DẠNG int64
    print("\n--- NĂNG LƯỢNG (ENERGY - INT64) ---")
    print(f"Active Energy Delivered: {read_modbus_registers(client, 3204, 4, data_type='int64')} Wh")
    print(f"Active Energy Received: {read_modbus_registers(client, 3208, 4, data_type='int64')} Wh")
    print(f"Active Energy Delivered + Received: {read_modbus_registers(client, 3212, 4, data_type='int64')} Wh")
    print(f"Reactive Energy Delivered: {read_modbus_registers(client, 3220, 4, data_type='int64')} VARh")
    print(f"Apparent Energy Delivered: {read_modbus_registers(client, 3236, 4, data_type='int64')} VAh")

    # FREQUENCY
    print("\n--- TẦN SỐ (FREQUENCY) ---")
    print(f"Frequency: {read_modbus_registers(client, 3109, 2):.4f} Hz")

    client.close()
    print("\n✅ Đã đóng kết nối Modbus.")
else:
    print("❌ Không thể kết nối tới thiết bị Modbus. Vui lòng kiểm tra IP và cổng.")
