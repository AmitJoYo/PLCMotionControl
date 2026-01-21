@echo off
echo.
echo ====================================
echo   Motion Control Simulator
echo ====================================
echo.
echo Starting application...
echo.

cd /d "%~dp0MotionControl.Desktop\bin\Debug\net8.0-windows"
start MotionControl.Desktop.exe

echo.
echo Application launched!
echo Look for the "Industrial Motion Control Dashboard" window.
echo.
pause
