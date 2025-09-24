#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Script dò nhanh register Modbus
Cấu hình: COM12, Baud 19200, Slave ID 128
"""

import time
import struct

def quick_scan():
    """Dò nhanh các register phổ biến"""
    print("🚀 QUICK MODBUS SCANNER")
    print("=" * 40)
    print("Cấu hình: COM12, 19200 baud, Slave ID 128")
    print("=" * 40)
    
    try:
        from pymodbus.client import ModbusSerialClient
        
        # Kết nối
        client = ModbusSerialClient(
            port='COM12',
            baudrate=19200,
            bytesize=8,
            parity='N',
            stopbits=1,
            timeout=2,
            retries=2
        )
        
        if not client.connect():
            print("❌ Không thể kết nối!")
            return
        
        print("✅ Kết nối thành công!")
        
        # Các register phổ biến để dò
        test_registers = [
            # Register cơ bản
            (1, "Register 1"),
            (2, "Register 2"),
            (3, "Register 3"),
            (10, "Register 10"),
            (100, "Register 100"),
            
            # Register 1000 series
            (1000, "Register 1000"),
            (1001, "Register 1001"),
            (1010, "Register 1010"),
            (1100, "Register 1100"),
            
            # Register 3000 series (thường dùng cho điện)
            (3001, "Register 3001"),
            (3002, "Register 3002"),
            (3015, "Register 3015"),
            (3035, "Điện áp L1-N"),
            (3041, "Dòng điện pha A"),
            (3057, "Công suất tác dụng tổng"),
            (3089, "Tần số hệ thống"),
            (3100, "Register 3100"),
            
            # Register 4000 series
            (4000, "Register 4000"),
            (4001, "Register 4001"),
            (4010, "Register 4010"),
            (4100, "Register 4100"),
            
            # Register 5000 series
            (5000, "Register 5000"),
            (5001, "Register 5001"),
            (5010, "Register 5010"),
            (5100, "Register 5100"),
            
            # Register 6000 series
            (6000, "Register 6000"),
            (6001, "Register 6001"),
            (6010, "Register 6010"),
            (6100, "Register 6100"),
            
            # Register 10000 series
            (10000, "Register 10000"),
            (10001, "Register 10001"),
            (10010, "Register 10010"),
            (10100, "Register 10100"),
            
            # Register 30000 series
            (30000, "Register 30000"),
            (30001, "Register 30001"),
            (30010, "Register 30010"),
            (30100, "Register 30100"),
            
            # Register 40000 series
            (40000, "Register 40000"),
            (40001, "Register 40001"),
            (40010, "Register 40010"),
            (40100, "Register 40100"),
        ]
        
        found_registers = []
        
        print("\n🔍 DÒ REGISTER:")
        print("-" * 50)
        
        for addr, description in test_registers:
            try:
                result = client.read_holding_registers(
                    address=addr,
                    count=1,
                    slave=128
                )
                
                if not result.isError():
                    value = result.registers[0]
                    if value != 0 and value != 65535:  # Bỏ qua giá trị 0 và 65535
                        found_registers.append((addr, value, description))
                        print(f"✅ {description} (Addr {addr}): {value}")
                    else:
                        print(f"❌ {description} (Addr {addr}): Không có dữ liệu")
                else:
                    print(f"❌ {description} (Addr {addr}): Lỗi đọc")
                    
            except Exception as e:
                print(f"❌ {description} (Addr {addr}): Lỗi - {e}")
            
            time.sleep(0.1)  # Delay nhỏ để tránh quá tải
        
        print(f"\n📊 KẾT QUẢ: Tìm thấy {len(found_registers)} register có dữ liệu")
        
        if found_registers:
            print("\n📋 DANH SÁCH REGISTER CÓ DỮ LIỆU:")
            print("-" * 60)
            
            for addr, value, desc in found_registers:
                print(f"Register {addr:5d}: {value:6d} - {desc}")
            
            # Thử đọc float32 cho các register liên tiếp
            print("\n🔍 THỬ ĐỌC FLOAT32:")
            print("-" * 40)
            
            for addr, value, desc in found_registers:
                try:
                    # Thử đọc 2 register liên tiếp để tạo float32
                    result = client.read_holding_registers(
                        address=addr,
                        count=2,
                        slave=128
                    )
                    
                    if not result.isError() and len(result.registers) >= 2:
                        float_value = struct.unpack('>f', struct.pack('>HH', 
                                                                   result.registers[0], 
                                                                   result.registers[1]))[0]
                        print(f"Register {addr:5d}: {value:6d} -> Float: {float_value:8.4f}")
                        
                except Exception:
                    pass
        
        client.close()
        print("\n✅ Hoàn thành dò register!")
        
    except ImportError:
        print("❌ Vui lòng cài đặt pymodbus: pip install pymodbus")
    except Exception as e:
        print(f"❌ Lỗi: {e}")

if __name__ == "__main__":
    quick_scan() 