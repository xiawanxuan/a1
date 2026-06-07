@echo off
echo ========================================
echo   Mars Base - Windows Build Script
echo ========================================
echo.

set UNITY_PATH="C:\Program Files\Unity\Hub\Editor\2022.3.20f1\Editor\Unity.exe"
set PROJECT_PATH=%~dp0
set BUILD_PATH=%PROJECT_PATH%Build\Windows\
set BUILD_NAME=MarsBase.exe

echo Project Path: %PROJECT_PATH%
echo Build Path: %BUILD_PATH%
echo.

if not exist "%BUILD_PATH%" mkdir "%BUILD_PATH%"

echo Building Windows version...
%UNITY_PATH% -batchmode -quit -projectPath "%PROJECT_PATH%" -buildWindows64Player "%BUILD_PATH%%BUILD_NAME%" -logFile build.log

if %ERRORLEVEL% EQU 0 (
    echo.
    echo ========================================
    echo   Build Successful!
    echo   Output: %BUILD_PATH%%BUILD_NAME%
    echo ========================================
) else (
    echo.
    echo ========================================
    echo   Build Failed!
    echo   Check build.log for details.
    echo ========================================
)

echo.
pause
