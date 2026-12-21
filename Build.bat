@echo off
chcp 65001 >nul
title WinAutoClicker V1.4 Small EXE Build
cd /d "%~dp0"

echo Publishing smaller framework-dependent single-file EXE...
echo Target PC must have .NET 8 Desktop Runtime (x64).
dotnet publish -c Release -r win-x64 --self-contained false ^
  /p:PublishSingleFile=true ^
  /p:DebugType=None ^
  /p:DebugSymbols=false

if errorlevel 1 (
  echo BUILD FAILED. Please check .NET 8 SDK installation.
  pause
  exit /b 1
)

echo BUILD SUCCESS.
echo Output: bin\Release\net8.0-windows\win-x64\publish\WinAutoClicker.exe
explorer "%~dp0bin\Release\net8.0-windows\win-x64\publish"
pause
