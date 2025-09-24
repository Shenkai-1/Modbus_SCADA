#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Script test kết nối Modbus đơn giản
"""

import sys
import time

def test_imports():
    """Test import các thư viện cần thiết"""
    print("🔍 KIỂM TRA THƯ VIỆN...")
    
    try:
        import pymodbus
        print("✅ pymodbus - OK")
    except ImportError:
        print("❌ pymodbus - CHƯA CÀI ĐẶT")
        print("   Chạy: pip install pymodbus")
        return False
    
    try:
        import serial
        print("✅ pyserial - OK")
    except ImportError:
        print("❌ pyserial - CHƯA CÀI ĐẶT")
        print("   Chạy: pip install pyserial")
        return False
    
    try:
        from pymodbus.client import ModbusSerialClient
        print("✅ ModbusSerialClient - OK")
    except ImportError:
        print("❌ ModbusSerialClient - LỖI")
        return False
    
    return True

def test_modbus_connection():
    """Test kết nối Modbus"""
    if not test_imports():
        return False
    
    print("\n🚀 TEST KẾT NỐI MODBUS RS485")
    print("=" * 40)
    print("Cấu hình:")
    print("- Port: COM12")
    print("- Baudrate: 19200")
    print("- Slave ID: 128")
    print("- Data bits: 8")
    print("- Parity: None")
    print("- Stop bits: 1")
    print("=" * 40)
    
    try:
        from pymodbus.client import ModbusSerialClient
        import struct
        
        # Tạo Modbus Serial Client - Sử dụng cú pháp mới
        client = ModbusSerialClient(
            port='COM12',
            baudrate=19200,
            bytesize=8,
            parity='N',
            stopbits=1,
            timeout=3,
            retries=3
        )
        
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
            
            success_count = 0
            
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
                        success_count += 1
                        
                except Exception as e:
                    print(f"❌ {description} (Addr {address}): Lỗi - {e}")
            
            print(f"\n📊 KẾT QUẢ: {success_count}/{len(test_registers)} register đọc thành công")
            
            if success_count > 0:
                print("🎉 Kết nối Modbus hoạt động tốt!")
            else:
                print("⚠️  Kết nối thành công nhưng không đọc được register")
                print("   Kiểm tra Slave ID và địa chỉ register")
            
        else:
            print("❌ Không thể kết nối!")
            print("\n🔧 KIỂM TRA:")
            print("1. Kiểm tra cổng COM12 có tồn tại không")
            print("2. Kiểm tra thiết bị có được kết nối không")
            print("3. Kiểm tra cấu hình baudrate và slave ID")
            print("4. Kiểm tra quyền truy cập cổng COM")
            print("5. Kiểm tra driver USB-to-RS485")
    
    except Exception as e:
        print(f"❌ Lỗi: {e}")
        return False
    
    finally:
        # Đóng kết nối
        try:
            if client.is_socket_open():
                client.close()
                print("\n🔌 Đã đóng kết nối")
        except:
            pass
    
    return True

def main():
    """Hàm chính"""
    print("🚀 TEST MODBUS RS485 CONNECTION")
    print("=" * 50)
    
    if test_modbus_connection():
        print("\n✅ Test hoàn thành!")
    else:
        print("\n❌ Test thất bại!")
        print("\n💡 Gợi ý:")
        print("1. Chạy: python install_dependencies.py")
        print("2. Kiểm tra kết nối vật lý")
        print("3. Kiểm tra cấu hình thiết bị")

if __name__ == "__main__":
    main() 