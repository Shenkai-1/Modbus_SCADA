#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Script cài đặt các thư viện cần thiết cho Modbus Scanner
"""

import subprocess
import sys
import os

def install_package(package):
    """Cài đặt package bằng pip"""
    try:
        print(f"📦 Đang cài đặt {package}...")
        subprocess.check_call([sys.executable, "-m", "pip", "install", package])
        print(f"✅ {package} đã được cài đặt thành công!")
        return True
    except subprocess.CalledProcessError as e:
        print(f"❌ Lỗi cài đặt {package}: {e}")
        return False

def check_package(package):
    """Kiểm tra package đã được cài đặt chưa"""
    try:
        __import__(package)
        print(f"✅ {package} đã được cài đặt")
        return True
    except ImportError:
        print(f"❌ {package} chưa được cài đặt")
        return False

def main():
    """Hàm chính"""
    print("🚀 CÀI ĐẶT THƯ VIỆN MODBUS SCANNER")
    print("=" * 50)
    
    # Danh sách packages cần cài đặt
    packages = [
        "pymodbus",
        "pyserial"
    ]
    
    print("🔍 Kiểm tra thư viện hiện tại...")
    print("-" * 40)
    
    missing_packages = []
    
    for package in packages:
        if not check_package(package.replace("-", "_")):
            missing_packages.append(package)
    
    if not missing_packages:
        print("\n✅ Tất cả thư viện đã được cài đặt!")
        print("\n🎉 Bạn có thể chạy các script Modbus:")
        print("   - python quick_scan.py")
        print("   - python scan_modbus_registers.py")
        print("   - python test_connection.py")
        return
    
    print(f"\n📦 Cần cài đặt {len(missing_packages)} thư viện:")
    for package in missing_packages:
        print(f"   - {package}")
    
    print("\n🔧 Bắt đầu cài đặt...")
    print("-" * 40)
    
    success_count = 0
    
    for package in missing_packages:
        if install_package(package):
            success_count += 1
    
    print(f"\n📊 KẾT QUẢ: {success_count}/{len(missing_packages)} thư viện được cài đặt thành công")
    
    if success_count == len(missing_packages):
        print("\n🎉 Cài đặt hoàn tất!")
        print("\n🚀 Bạn có thể chạy các script Modbus:")
        print("   - python quick_scan.py")
        print("   - python scan_modbus_registers.py")
        print("   - python test_connection.py")
    else:
        print("\n⚠️  Một số thư viện cài đặt thất bại")
        print("💡 Thử chạy lại script hoặc cài đặt thủ công:")
        for package in missing_packages:
            print(f"   pip install {package}")

if __name__ == "__main__":
    main() 