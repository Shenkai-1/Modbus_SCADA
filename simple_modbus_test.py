#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Script test đơn giản cho Modbus RS485
Cấu hình: COM12, Baud 19200, Slave ID 128
"""

import struct
from pymodbus.client import ModbusSerialClient


def test_modbus_connection():
    """Test kết nối Modbus RS485"""
    
    print("🚀 TEST KẾT NỐI MODBUS RS485")
    print("=" * 40)
    print("Cấu hình:")
    print("- Port: COM12")
    print("- Baudrate: 19200")
    print("- Slave ID: 128")
    print("- Data bits: 8")
    print("- Parity: None")
    print("- Stop bits: 1")
    print("=" * 40)
    
    # Tạo Modbus Serial Client
    client = ModbusSerialClient(
        port='COM12',
        baudrate=19200,
        bytesize=8,
        parity='N',
        stopbits=1,
        timeout=3,
        retries=3
    )
    
    try:
        # Kết nối
        print("🔌 Đang kết nối...")
        if client.connect():
            print("✅ Kết nối thành công!")
            
            # Test đọc một số register
            test_registers = [
                (3001, "Register 3001"),
                (3015, "Register 3015"),
                (3035, "Điện áp L1-N"),
                (3041, "Dòng điện pha A"),
                (3057, "Công suất tác dụng tổng"),
                (3089, "Tần số hệ thống")
            ]
            
            print("\n📊 TEST ĐỌC REGISTER:")
            print("-" * 50)
            
            for address, description in test_registers:
                try:
                    # Đọc 2 register (Float32)
                    result = client.read_holding_registers(
                        address=address,
                        count=2,
                        slave=128
                    )
                    
                    if result.isError():
                        print(f"❌ {description} (Addr {address}): Lỗi - {result}")
                    else:
                        # Chuyển đổi thành float32
                        raw_value = struct.unpack('>f', struct.pack('>HH', 
                                                                   result.registers[0], 
                                                                   result.registers[1]))[0]
                        print(f"✅ {description} (Addr {address}): {raw_value:.4f}")
                        
                except Exception as e:
                    print(f"❌ {description} (Addr {address}): Lỗi - {e}")
            
        else:
            print("❌ Không thể kết nối!")
            print("\n🔧 KIỂM TRA:")
            print("1. Kiểm tra cổng COM12 có tồn tại không")
            print("2. Kiểm tra thiết bị có được kết nối không")
            print("3. Kiểm tra cấu hình baudrate và slave ID")
            print("4. Kiểm tra quyền truy cập cổng COM")
    
    except Exception as e:
        print(f"❌ Lỗi: {e}")
    
    finally:
        # Đóng kết nối
        if client.is_socket_open():
            client.close()
            print("\n🔌 Đã đóng kết nối")


if __name__ == "__main__":
    test_modbus_connection() 