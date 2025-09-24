@echo off
echo Starting PM5320 Manager...
echo.
echo Restoring NuGet packages...
dotnet restore
echo.
echo Building application...
dotnet build
echo.
echo Starting web server...
echo Application will be available at:
echo   - https://localhost:5001
echo   - http://localhost:5000
echo.
echo Press Ctrl+C to stop the server
echo.
dotnet run
pause 