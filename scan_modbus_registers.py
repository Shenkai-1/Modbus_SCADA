#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Script dò tìm các register có dữ liệu trên thiết bị Modbus RTU
Cấu hình: COM12, Baud 19200, Slave ID 128
"""

import sys
import time
import struct
from typing import List, Tuple, Optional

def test_imports():
    """Kiểm tra và cài đặt các thư viện cần thiết"""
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

class ModbusRegisterScanner:
    """Lớp dò tìm register Modbus"""
    
    def __init__(self, port='COM12', baudrate=19200, slave_id=128):
        self.port = port
        self.baudrate = baudrate
        self.slave_id = slave_id
        self.client = None
        self.found_registers = []
        
    def connect(self) -> bool:
        """Kết nối đến thiết bị Modbus"""
        try:
            from pymodbus.client import ModbusSerialClient
            
            self.client = ModbusSerialClient(
                port=self.port,
                baudrate=self.baudrate,
                bytesize=8,
                parity='N',
                stopbits=1,
                timeout=1,  # Timeout ngắn để scan nhanh
                retries=1
            )
            
            if self.client.connect():
                print(f"✅ Kết nối thành công đến {self.port}")
                return True
            else:
                print(f"❌ Không thể kết nối đến {self.port}")
                return False
                
        except Exception as e:
            print(f"❌ Lỗi kết nối: {e}")
            return False
    
    def disconnect(self):
        """Đóng kết nối"""
        if self.client and self.client.is_socket_open():
            self.client.close()
            print("🔌 Đã đóng kết nối")
    
    def read_register(self, address: int, count: int = 1) -> Optional[List[int]]:
        """Đọc register tại địa chỉ cụ thể"""
        try:
            result = self.client.read_holding_registers(
                address=address,
                count=count,
                slave=self.slave_id
            )
            
            if not result.isError():
                return result.registers
            return None
            
        except Exception:
            return None
    
    def scan_single_register(self, address: int) -> bool:
        """Dò một register đơn lẻ"""
        registers = self.read_register(address, 1)
        if registers:
            value = registers[0]
            # Kiểm tra nếu register có dữ liệu (không phải 0 hoặc 65535)
            if value != 0 and value != 65535:
                self.found_registers.append((address, value))
                return True
        return False
    
    def scan_register_range(self, start_addr: int, end_addr: int, step: int = 1) -> List[Tuple[int, int]]:
        """Dò một dải register"""
        print(f"\n🔍 DÒ REGISTER TỪ {start_addr} ĐẾN {end_addr}")
        print("=" * 50)
        
        found_count = 0
        total_registers = (end_addr - start_addr) // step + 1
        
        for i, addr in enumerate(range(start_addr, end_addr + 1, step)):
            if self.scan_single_register(addr):
                found_count += 1
                print(f"✅ Register {addr}: {self.found_registers[-1][1]}")
            
            # Hiển thị tiến độ
            if (i + 1) % 50 == 0 or i == total_registers - 1:
                progress = ((i + 1) / total_registers) * 100
                print(f"📊 Tiến độ: {progress:.1f}% ({i + 1}/{total_registers})")
        
        print(f"\n📊 KẾT QUẢ: Tìm thấy {found_count} register có dữ liệu")
        return self.found_registers
    
    def scan_common_ranges(self) -> List[Tuple[int, int]]:
        """Dò các dải register phổ biến"""
        print("🚀 BẮT ĐẦU DÒ REGISTER MODBUS")
        print("=" * 50)
        print(f"Cấu hình: {self.port}, {self.baudrate} baud, Slave ID {self.slave_id}")
        print("=" * 50)
        
        # Các dải register phổ biến
        ranges_to_scan = [
            (1, 100, "Register cơ bản"),
            (1000, 1100, "Register 1000 series"),
            (3000, 3100, "Register 3000 series (thường dùng cho điện)"),
            (4000, 4100, "Register 4000 series"),
            (5000, 5100, "Register 5000 series"),
            (6000, 6100, "Register 6000 series"),
            (10000, 10100, "Register 10000 series"),
            (30000, 30100, "Register 30000 series"),
            (40000, 40100, "Register 40000 series"),
        ]
        
        all_found = []
        
        for start, end, description in ranges_to_scan:
            print(f"\n🔍 {description} ({start}-{end})")
            found = self.scan_register_range(start, end)
            all_found.extend(found)
            
            if found:
                print(f"✅ Tìm thấy {len(found)} register trong dải này")
            else:
                print("❌ Không tìm thấy register nào")
        
        return all_found
    
    def analyze_register_data(self, registers: List[Tuple[int, int]]):
        """Phân tích dữ liệu register tìm được"""
        if not registers:
            print("\n❌ Không tìm thấy register nào có dữ liệu")
            return
        
        print(f"\n📊 PHÂN TÍCH DỮ LIỆU ({len(registers)} register)")
        print("=" * 60)
        
        # Nhóm theo dải địa chỉ
        ranges = {}
        for addr, value in registers:
            range_key = f"{addr // 1000 * 1000}-{(addr // 1000 + 1) * 1000 - 1}"
            if range_key not in ranges:
                ranges[range_key] = []
            ranges[range_key].append((addr, value))
        
        for range_name, regs in ranges.items():
            print(f"\n📍 Dải {range_name}: {len(regs)} register")
            print("-" * 40)
            
            # Hiển thị 10 register đầu tiên của mỗi dải
            for addr, value in regs[:10]:
                # Thử chuyển đổi thành float32 nếu có thể
                try:
                    if addr + 1 in [r[0] for r in registers]:
                        # Có thể là float32 (2 register)
                        next_reg = next(r[1] for r in registers if r[0] == addr + 1)
                        float_value = struct.unpack('>f', struct.pack('>HH', value, next_reg))[0]
                        print(f"  Register {addr:5d}: {value:6d} (Float: {float_value:8.4f})")
                    else:
                        print(f"  Register {addr:5d}: {value:6d}")
                except:
                    print(f"  Register {addr:5d}: {value:6d}")
            
            if len(regs) > 10:
                print(f"  ... và {len(regs) - 10} register khác")
        
        # Thống kê
        print(f"\n📈 THỐNG KÊ:")
        print(f"  - Tổng số register có dữ liệu: {len(registers)}")
        print(f"  - Số dải register: {len(ranges)}")
        print(f"  - Giá trị nhỏ nhất: {min(r[1] for r in registers)}")
        print(f"  - Giá trị lớn nhất: {max(r[1] for r in registers)}")
        
        # Tìm các register có giá trị đặc biệt
        special_values = []
        for addr, value in registers:
            if value > 10000 or value < -1000:
                special_values.append((addr, value))
        
        if special_values:
            print(f"\n🔍 REGISTER CÓ GIÁ TRỊ ĐẶC BIỆT:")
            for addr, value in special_values[:10]:
                print(f"  Register {addr}: {value}")

def main():
    """Hàm chính"""
    print("🚀 MODBUS REGISTER SCANNER")
    print("=" * 50)
    
    if not test_imports():
        print("\n❌ Vui lòng cài đặt các thư viện cần thiết")
        return
    
    # Tạo scanner
    scanner = ModbusRegisterScanner(
        port='COM12',
        baudrate=19200,
        slave_id=128
    )
    
    try:
        # Kết nối
        if not scanner.connect():
            print("\n❌ Không thể kết nối đến thiết bị")
            print("\n💡 Kiểm tra:")
            print("1. Cổng COM12 có tồn tại không")
            print("2. Thiết bị có được kết nối không")
            print("3. Slave ID có đúng không")
            print("4. Baudrate có đúng không")
            return
        
        # Dò register
        found_registers = scanner.scan_common_ranges()
        
        # Phân tích kết quả
        scanner.analyze_register_data(found_registers)
        
        # Lưu kết quả vào file
        if found_registers:
            filename = f"modbus_registers_{int(time.time())}.txt"
            with open(filename, 'w', encoding='utf-8') as f:
                f.write(f"KẾT QUẢ DÒ REGISTER MODBUS\n")
                f.write(f"Thời gian: {time.strftime('%Y-%m-%d %H:%M:%S')}\n")
                f.write(f"Cấu hình: {scanner.port}, {scanner.baudrate} baud, Slave ID {scanner.slave_id}\n")
                f.write("=" * 50 + "\n\n")
                
                for addr, value in found_registers:
                    f.write(f"Register {addr:5d}: {value:6d}\n")
            
            print(f"\n💾 Đã lưu kết quả vào file: {filename}")
        
        print("\n✅ Hoàn thành dò register!")
        
    except KeyboardInterrupt:
        print("\n⏹️  Dừng bởi người dùng")
    except Exception as e:
        print(f"\n❌ Lỗi: {e}")
    finally:
        scanner.disconnect()

if __name__ == "__main__":
    main() 