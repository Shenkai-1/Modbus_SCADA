@echo off
chcp 65001 >nul
echo 🚀 TEST MODBUS RS485 CONNECTION
echo ================================================
echo.

echo 📦 Kiểm tra dependencies...
python install_dependencies.py

echo.
echo 🧪 Test kết nối...
python test_connection.py

echo.
pause 