#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Script đọc register Modbus RS485 cho thiết bị PM5320
Cấu hình: COM12, Baud 19200, Slave ID 128
"""

import struct
import time
from datetime import datetime
from pymodbus.client import ModbusSerialClient
from pymodbus.exceptions import ModbusException


class PM5320ModbusReader:
    def __init__(self, port='COM12', baudrate=19200, slave_id=128):
        """
        Khởi tạo Modbus Serial Client
        
        Args:
            port (str): Cổng COM (mặc định: COM12)
            baudrate (int): Tốc độ baud (mặc định: 19200)
            slave_id (int): ID của slave (mặc định: 128)
        """
        self.port = port
        self.baudrate = baudrate
        self.slave_id = slave_id
        
        # Cấu hình Modbus Serial Client
        self.client = ModbusSerialClient(
            port=port,
            baudrate=baudrate,
            bytesize=8,
            parity='N',
            stopbits=1,
            timeout=3,
            retries=3
        )
        
        # Định nghĩa các register quan trọng
        self.registers = {
            # ĐIỆN ÁP (VOLTAGE)
            'voltage_l1_n': {'address': 3035, 'description': 'Điện áp L1-N', 'unit': 'V'},
            'voltage_l2_n': {'address': 3037, 'description': 'Điện áp L2-N', 'unit': 'V'},
            'voltage_l3_n': {'address': 3039, 'description': 'Điện áp L3-N', 'unit': 'V'},
            
            # DÒNG ĐIỆN (CURRENT)
            'current_l1': {'address': 3041, 'description': 'Dòng điện pha A', 'unit': 'A'},
            'current_l2': {'address': 3043, 'description': 'Dòng điện pha B', 'unit': 'A'},
            'current_l3': {'address': 3045, 'description': 'Dòng điện pha C', 'unit': 'A'},
            'current_neutral': {'address': 3047, 'description': 'Dòng điện trung tính', 'unit': 'A'},
            
            # CÔNG SUẤT (POWER)
            'active_power_a': {'address': 3051, 'description': 'Công suất tác dụng pha A', 'unit': 'kW'},
            'active_power_b': {'address': 3053, 'description': 'Công suất tác dụng pha B', 'unit': 'kW'},
            'active_power_c': {'address': 3055, 'description': 'Công suất tác dụng pha C', 'unit': 'kW'},
            'active_power_total': {'address': 3057, 'description': 'Công suất tác dụng tổng', 'unit': 'kW'},
            
            # CÔNG SUẤT PHẢN KHÁNG
            'reactive_power_a': {'address': 3059, 'description': 'Công suất phản kháng pha A', 'unit': 'kVAr'},
            'reactive_power_b': {'address': 3061, 'description': 'Công suất phản kháng pha B', 'unit': 'kVAr'},
            'reactive_power_c': {'address': 3063, 'description': 'Công suất phản kháng pha C', 'unit': 'kVAr'},
            
            # CÔNG SUẤT BIỂU KIẾN
            'apparent_power_a': {'address': 3067, 'description': 'Công suất biểu kiến pha A', 'unit': 'kVA'},
            
            # HỆ SỐ CÔNG SUẤT
            'power_factor_b': {'address': 3077, 'description': 'Hệ số công suất pha B', 'unit': ''},
            'power_factor_total': {'address': 3081, 'description': 'Hệ số công suất tổng', 'unit': ''},
            
            # TẦN SỐ
            'frequency': {'address': 3089, 'description': 'Tần số hệ thống', 'unit': 'Hz'},
            
            # CÁC REGISTER KHÁC
            'register_3001': {'address': 3001, 'description': 'Register 3001', 'unit': ''},
            'register_3003': {'address': 3003, 'description': 'Register 3003', 'unit': ''},
            'register_3009': {'address': 3009, 'description': 'Register 3009', 'unit': ''},
            'register_3011': {'address': 3011, 'description': 'Register 3011', 'unit': ''},
            'register_3013': {'address': 3013, 'description': 'Register 3013', 'unit': ''},
            'register_3015': {'address': 3015, 'description': 'Register 3015', 'unit': ''},
        }
    
    def connect(self):
        """Kết nối đến thiết bị Modbus"""
        try:
            if self.client.connect():
                print(f"✅ Đã kết nối thành công đến {self.port}")
                print(f"📊 Cấu hình: Baud={self.baudrate}, Slave ID={self.slave_id}")
                return True
            else:
                print(f"❌ Không thể kết nối đến {self.port}")
                return False
        except Exception as e:
            print(f"❌ Lỗi kết nối: {e}")
            return False
    
    def disconnect(self):
        """Ngắt kết nối"""
        if self.client.is_socket_open():
            self.client.close()
            print("🔌 Đã ngắt kết nối")
    
    def read_float32_register(self, address):
        """
        Đọc register dạng Float32 (2 register)
        
        Args:
            address (int): Địa chỉ register
            
        Returns:
            float: Giá trị đọc được hoặc None nếu lỗi
        """
        try:
            # Đọc 2 register liên tiếp (Float32 = 2 register)
            result = self.client.read_holding_registers(
                address=address, 
                count=2, 
                slave=self.slave_id
            )
            
            if result.isError():
                print(f"❌ Lỗi đọc register {address}: {result}")
                return None
            
            # Chuyển đổi 2 register thành float32
            # Sử dụng byte order: Big Endian (Modbus standard)
            raw_value = struct.unpack('>f', struct.pack('>HH', 
                                                       result.registers[0], 
                                                       result.registers[1]))[0]
            return raw_value
            
        except Exception as e:
            print(f"❌ Lỗi đọc register {address}: {e}")
            return None
    
    def read_all_registers(self):
        """Đọc tất cả các register đã định nghĩa"""
        if not self.client.is_socket_open():
            print("❌ Chưa kết nối đến thiết bị")
            return None
        
        print(f"\n📊 ĐỌC DỮ LIỆU TỪ THIẾT BỊ PM5320")
        print(f"⏰ Thời gian: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")
        print("=" * 80)
        
        results = {}
        
        for key, register_info in self.registers.items():
            value = self.read_float32_register(register_info['address'])
            
            if value is not None:
                unit = register_info['unit']
                description = register_info['description']
                
                if unit:
                    print(f"📍 {description}: {value:.4f} {unit}")
                else:
                    print(f"📍 {description}: {value:.4f}")
                
                results[key] = {
                    'value': value,
                    'description': description,
                    'unit': unit,
                    'address': register_info['address']
                }
            else:
                print(f"❌ {register_info['description']}: Lỗi đọc dữ liệu")
                results[key] = None
        
        return results
    
    def read_specific_registers(self, register_keys):
        """
        Đọc các register cụ thể
        
        Args:
            register_keys (list): Danh sách key của register cần đọc
        """
        if not self.client.is_socket_open():
            print("❌ Chưa kết nối đến thiết bị")
            return None
        
        print(f"\n📊 ĐỌC REGISTER CỤ THỂ")
        print(f"⏰ Thời gian: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")
        print("=" * 60)
        
        results = {}
        
        for key in register_keys:
            if key in self.registers:
                register_info = self.registers[key]
                value = self.read_float32_register(register_info['address'])
                
                if value is not None:
                    unit = register_info['unit']
                    description = register_info['description']
                    
                    if unit:
                        print(f"📍 {description}: {value:.4f} {unit}")
                    else:
                        print(f"📍 {description}: {value:.4f}")
                    
                    results[key] = {
                        'value': value,
                        'description': description,
                        'unit': unit,
                        'address': register_info['address']
                    }
                else:
                    print(f"❌ {description}: Lỗi đọc dữ liệu")
                    results[key] = None
            else:
                print(f"❌ Không tìm thấy register key: {key}")
        
        return results
    
    def continuous_monitoring(self, interval=5, duration=None):
        """
        Giám sát liên tục
        
        Args:
            interval (int): Khoảng thời gian giữa các lần đọc (giây)
            duration (int): Thời gian giám sát (giây), None = vô hạn
        """
        if not self.client.is_socket_open():
            print("❌ Chưa kết nối đến thiết bị")
            return
        
        print(f"\n🔄 BẮT ĐẦU GIÁM SÁT LIÊN TỤC")
        print(f"⏱️  Khoảng thời gian: {interval} giây")
        if duration:
            print(f"⏰ Thời gian giám sát: {duration} giây")
        print("=" * 60)
        
        start_time = time.time()
        count = 0
        
        try:
            while True:
                count += 1
                current_time = datetime.now().strftime('%H:%M:%S')
                
                print(f"\n📊 LẦN ĐỌC THỨ {count} - {current_time}")
                print("-" * 40)
                
                # Đọc các register quan trọng
                important_keys = [
                    'voltage_l1_n', 'voltage_l2_n', 'voltage_l3_n',
                    'current_l1', 'current_l2', 'current_l3',
                    'active_power_total', 'frequency'
                ]
                
                self.read_specific_registers(important_keys)
                
                # Kiểm tra thời gian
                if duration and (time.time() - start_time) >= duration:
                    print(f"\n⏰ Đã hoàn thành giám sát sau {duration} giây")
                    break
                
                print(f"\n⏱️  Chờ {interval} giây...")
                time.sleep(interval)
                
        except KeyboardInterrupt:
            print(f"\n⏹️  Dừng giám sát bởi người dùng")
        except Exception as e:
            print(f"\n❌ Lỗi trong quá trình giám sát: {e}")


def main():
    """Hàm chính"""
    print("🚀 KHỞI ĐỘNG MODBUS RS485 READER")
    print("=" * 50)
    
    # Tạo instance reader
    reader = PM5320ModbusReader(
        port='COM12',
        baudrate=19200,
        slave_id=128
    )
    
    try:
        # Kết nối
        if reader.connect():
            print("\n" + "=" * 50)
            
            # Menu lựa chọn
            while True:
                print("\n📋 MENU LỰA CHỌN:")
                print("1. Đọc tất cả register")
                print("2. Đọc register cụ thể")
                print("3. Giám sát liên tục")
                print("4. Thoát")
                
                choice = input("\n👉 Chọn chức năng (1-4): ").strip()
                
                if choice == '1':
                    reader.read_all_registers()
                    
                elif choice == '2':
                    print("\n📋 DANH SÁCH REGISTER CÓ SẴN:")
                    for i, (key, info) in enumerate(reader.registers.items(), 1):
                        print(f"{i:2d}. {key}: {info['description']}")
                    
                    keys_input = input("\n👉 Nhập key register (cách nhau bởi dấu phẩy): ").strip()
                    keys = [key.strip() for key in keys_input.split(',')]
                    reader.read_specific_registers(keys)
                    
                elif choice == '3':
                    try:
                        interval = int(input("⏱️  Khoảng thời gian (giây): ") or "5")
                        duration_input = input("⏰ Thời gian giám sát (giây, Enter = vô hạn): ").strip()
                        duration = int(duration_input) if duration_input else None
                        
                        reader.continuous_monitoring(interval, duration)
                    except ValueError:
                        print("❌ Giá trị không hợp lệ")
                        
                elif choice == '4':
                    print("👋 Tạm biệt!")
                    break
                    
                else:
                    print("❌ Lựa chọn không hợp lệ")
    
    except KeyboardInterrupt:
        print("\n⏹️  Dừng chương trình bởi người dùng")
    except Exception as e:
        print(f"\n❌ Lỗi: {e}")
    finally:
        reader.disconnect()


if __name__ == "__main__":
    main() 