@echo off
setlocal
echo ====================================================
echo  VERIFICACION DE LAYOUT [TEST] - INTEGRACION MAILER
echo ====================================================
echo.

set "projectRoot=%~dp0"
if "%projectRoot:~-1%"=="\" set "projectRoot=%projectRoot:~0,-1%"
set "EXE_DIR=C:\STAR\IntegracionMailer\TEST\PUB"
set "EXE_PATH=%EXE_DIR%\IntegracionMailer.exe"

:: Si no existe en la ruta fija C:\STAR, verificar si esta en TEST\PUB relativo o ejecutable directo
if not exist "%EXE_PATH%" (
    if exist "%projectRoot%\TEST\PUB\IntegracionMailer.exe" (
        set "EXE_DIR=%projectRoot%\TEST\PUB"
        set "EXE_PATH=%projectRoot%\TEST\PUB\IntegracionMailer.exe"
    ) else if exist "%projectRoot%\IntegracionMailer.exe" (
        set "EXE_DIR=%projectRoot%"
        set "EXE_PATH=%projectRoot%\IntegracionMailer.exe"
    ) else if exist "%projectRoot%\IntegracionMailer\bin\Release\IntegracionMailer.exe" (
        set "EXE_DIR=%projectRoot%\IntegracionMailer\bin\Release"
        set "EXE_PATH=%projectRoot%\IntegracionMailer\bin\Release\IntegracionMailer.exe"
    )
)

if not exist "%EXE_PATH%" (
    echo.
    echo ERROR: No se encontro el ejecutable en:
    echo %EXE_PATH%
    echo Asegurese de haber compilado con PublicarTEST.bat primero.
    echo.
    pause
    exit /b 1
)

:: Cambiar a la carpeta TEST\PUB
cd /d "%EXE_DIR%"

:: Ejecutar en modo diagnostico de Layout con flag explicito de TEST
IntegracionMailer.exe --console --test --check-layout

echo.
echo ====================================================
echo           VERIFICACION TEST FINALIZADA
echo ====================================================
pause
