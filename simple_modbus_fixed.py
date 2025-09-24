#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Script Modbus RS485 đơn giản - Phiên bản sửa lỗi
Cấu hình: COM12, Baud 19200, Slave ID 128
"""

import struct
import time

def test_modbus():
    """Test kết nối Modbus"""
    print("🚀 TEST MODBUS RS485")
    print("=" * 40)
    
    try:
        # Import thư viện
        from pymodbus.client import ModbusSerialClient
        print("✅ Import pymodbus thành công")
        
        # Tạo client với cú pháp đơn giản
        client = ModbusSerialClient(
            port='COM12',
            baudrate=19200,
            bytesize=8,
            parity='N',
            stopbits=1,
            timeout=3
        )
        
        print("🔌 Đang kết nối...")
        
        if client.connect():
            print("✅ Kết nối thành công!")
            
            # Test đọc register
            test_registers = [
                (3001, "Register 3001"),
                (3015, "Register 3015"),
                (3035, "Điện áp L1-N"),
                (3041, "Dòng điện pha A"),
                (3057, "Công suất tác dụng tổng"),
                (3089, "Tần số hệ thống")
            ]
            
            print("\n📊 ĐỌC REGISTER:")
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
                        print(f"❌ {description} (Addr {address}): Lỗi")
                    else:
                        # Chuyển đổi thành float32
                        raw_value = struct.unpack('>f', struct.pack('>HH', 
                                                                   result.registers[0], 
                                                                   result.registers[1]))[0]
                        print(f"✅ {description} (Addr {address}): {raw_value:.4f}")
                        success_count += 1
                        
                except Exception as e:
                    print(f"❌ {description} (Addr {address}): {e}")
            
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
    
    except ImportError as e:
        print(f"❌ Lỗi import: {e}")
        print("Vui lòng cài đặt: pip install pymodbus pyserial")
    
    except Exception as e:
        print(f"❌ Lỗi: {e}")
    
    finally:
        # Đóng kết nối
        try:
            if 'client' in locals() and client.is_socket_open():
                client.close()
                print("\n🔌 Đã đóng kết nối")
        except:
            pass

if __name__ == "__main__":
    test_modbus() 