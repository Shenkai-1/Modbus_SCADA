@echo off
chcp 65001 >nul
title Modbus Register Scanner

echo.
echo ========================================
echo    MODBUS REGISTER SCANNER
echo ========================================
echo.
echo Cấu hình: COM12, 19200 baud, Slave ID 128
echo.

:menu
echo Chọn chức năng:
echo.
echo 1. Cài đặt thư viện
echo 2. Dò nhanh register
echo 3. Dò toàn diện register
echo 4. Test kết nối
echo 5. Thoát
echo.
set /p choice="Nhập lựa chọn (1-5): "

if "%choice%"=="1" goto install
if "%choice%"=="2" goto quick_scan
if "%choice%"=="3" goto full_scan
if "%choice%"=="4" goto test_connection
if "%choice%"=="5" goto exit
echo Lựa chọn không hợp lệ!
pause
goto menu

:install
echo.
echo Đang cài đặt thư viện...
python install_dependencies.py
pause
goto menu

:quick_scan
echo.
echo Đang chạy dò nhanh register...
python quick_scan.py
pause
goto menu

:full_scan
echo.
echo Đang chạy dò toàn diện register...
echo (Có thể mất vài phút)
python scan_modbus_registers.py
pause
goto menu

:test_connection
echo.
echo Đang test kết nối...
python test_connection.py
pause
goto menu

:exit
echo.
echo Cảm ơn bạn đã sử dụng Modbus Scanner!
pause
exit 