#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Kiểm tra phiên bản pymodbus và cú pháp
"""

def check_pymodbus_version():
    """Kiểm tra phiên bản pymodbus"""
    try:
        import pymodbus
        print(f"✅ pymodbus version: {pymodbus.__version__}")
        return True
    except ImportError:
        print("❌ pymodbus chưa được cài đặt")
        return False

def test_modbus_client():
    """Test tạo ModbusSerialClient"""
    try:
        from pymodbus.client import ModbusSerialClient
        
        print("\n🔧 Test tạo ModbusSerialClient...")
        
        # Thử cú pháp cũ
        try:
            client1 = ModbusSerialClient(
                method='rtu',
                port='COM12',
                baudrate=19200
            )
            print("✅ Cú pháp cũ (method='rtu') - OK")
        except Exception as e:
            print(f"❌ Cú pháp cũ - Lỗi: {e}")
        
        # Thử cú pháp mới
        try:
            client2 = ModbusSerialClient(
                port='COM12',
                baudrate=19200
            )
            print("✅ Cú pháp mới (không có method) - OK")
        except Exception as e:
            print(f"❌ Cú pháp mới - Lỗi: {e}")
        
        return True
        
    except Exception as e:
        print(f"❌ Lỗi import ModbusSerialClient: {e}")
        return False

def main():
    print("🔍 KIỂM TRA PYMODBUS")
    print("=" * 30)
    
    if check_pymodbus_version():
        test_modbus_client()
    else:
        print("Vui lòng cài đặt pymodbus: pip install pymodbus")

if __name__ == "__main__":
    main() 