@echo off
chcp 65001 >nul
echo 🚀 CHẠY MODBUS RS485 SIMPLE
echo ================================================
echo.

echo 📦 Kiểm tra pymodbus...
python -c "import pymodbus; print('✅ pymodbus OK')" 2>nul
if errorlevel 1 (
    echo ❌ pymodbus chưa cài đặt
    echo ⬇️  Đang cài đặt...
    pip install pymodbus pyserial
)

echo.
echo 🧪 Chạy test Modbus...
python simple_modbus_fixed.py

echo.
pause 