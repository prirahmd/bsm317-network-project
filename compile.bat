@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [HATA] .NET Framework 4.x csc.exe derleyicisi bulunamadı.
    exit /b 1
)

echo Kullanılan derleyici: %CSC%
echo.

if not "%~1"=="" (
    if not exist "%~1" (
        echo [HATA] Dosya bulunamadı: %~1
        exit /b 1
    )
    echo [DERLENİYOR] %~1 ...
    "%CSC%" /langversion:5 /nologo "%~1"
    if errorlevel 1 (
        echo [BAŞARISIZ] %~1
        exit /b 1
    )
    echo [BAŞARILI] %~1
    exit /b 0
)

set /a COUNT=0
set /a FAILED=0

for %%F in (*.cs) do (
    set /a COUNT+=1
    echo [DERLENİYOR] %%F ...
    "%CSC%" /langversion:5 /nologo "%%F"
    if errorlevel 1 (
        echo [BAŞARISIZ] %%F
        set /a FAILED+=1
    ) else (
        echo [BAŞARILI] %%F
    )
    echo.
)

if %COUNT%==0 (
    echo [BİLGİ] Bu klasörde henüz *.cs dosyası yok.
    exit /b 0
)

echo Tamamlandı: %COUNT% dosya derlendi, %FAILED% başarısız.
if %FAILED% GTR 0 exit /b 1
exit /b 0
