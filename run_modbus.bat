@echo off
chcp 65001 >nul
echo 🚀 KHỞI ĐỘNG MODBUS RS485 READER
echo ================================================
echo.

REM Kiểm tra Python có được cài đặt không
python --version >nul 2>&1
if errorlevel 1 (
    echo ❌ Python chưa được cài đặt hoặc không có trong PATH
    echo Vui lòng cài đặt Python từ https://python.org
    pause
    exit /b 1
)

REM Kiểm tra và cài đặt dependencies
echo 📦 Kiểm tra dependencies...
pip show pymodbus >nul 2>&1
if errorlevel 1 (
    echo ⬇️  Cài đặt pymodbus...
    pip install pymodbus>=3.5.0
)

pip show pyserial >nul 2>&1
if errorlevel 1 (
    echo ⬇️  Cài đặt pyserial...
    pip install pyserial>=3.5
)

echo.
echo ✅ Dependencies đã sẵn sàng!
echo.

REM Menu lựa chọn
:menu
echo 📋 CHỌN CHỨC NĂNG:
echo 1. Test kết nối nhanh
echo 2. Chạy script chính
echo 3. Thoát
echo.
set /p choice="👉 Chọn (1-3): "

if "%choice%"=="1" (
    echo.
    echo 🚀 Chạy test kết nối...
    python simple_modbus_test.py
    echo.
    pause
    goto menu
)

if "%choice%"=="2" (
    echo.
    echo 🚀 Chạy script chính...
    python modbus_rs485_reader.py
    echo.
    pause
    goto menu
)

if "%choice%"=="3" (
    echo 👋 Tạm biệt!
    exit /b 0
)

echo ❌ Lựa chọn không hợp lệ
goto menu 