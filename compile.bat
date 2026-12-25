@echo off
setlocal enabledelayedexpansion

set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] Kompiler csc.exe .NET Framework 4.x tidak ditemukan.
    exit /b 1
)

echo Menggunakan kompiler: %CSC%
echo.

if not "%~1"=="" (
    if not exist "%~1" (
        echo [ERROR] File tidak ditemukan: %~1
        exit /b 1
    )
    echo [BUILD] %~1 ...
    "%CSC%" /langversion:5 /nologo "%~1"
    if errorlevel 1 (
        echo [FAIL] %~1
        exit /b 1
    )
    echo [PASS] %~1
    exit /b 0
)

set /a COUNT=0
set /a FAILED=0

for %%F in (*.cs) do (
    set /a COUNT+=1
    echo [BUILD] %%F ...
    "%CSC%" /langversion:5 /nologo "%%F"
    if errorlevel 1 (
        echo [FAIL] %%F
        set /a FAILED+=1
    ) else (
        echo [PASS] %%F
    )
    echo.
)

if %COUNT%==0 (
    echo [INFO] Belum ada file *.cs di folder ini.
    exit /b 0
)

echo Selesai: %COUNT% file dikompilasi, %FAILED% gagal.
if %FAILED% GTR 0 exit /b 1
exit /b 0
