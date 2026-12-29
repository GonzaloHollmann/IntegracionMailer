@echo off
setlocal
echo ====================================================
echo    VERIFICACION DE LAYOUT - INTEGRACION MAILER
echo ====================================================
echo.

set "projectRoot=%~dp0"
if "%projectRoot:~-1%"=="\" set "projectRoot=%projectRoot:~0,-1%"
set "EXE_DIR=%projectRoot%\PUB"
set "EXE_PATH=%EXE_DIR%\IntegracionMailer.exe"

:: Si no existe en PUB, verificar si el script esta corriendo dentro de la misma carpeta del ejecutable o en bin\Release
if not exist "%EXE_PATH%" (
    if exist "%projectRoot%\IntegracionMailer.exe" (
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
    echo Asegurese de haber compilado el proyecto con Publicar.bat primero.
    echo.
    pause
    exit /b 1
)

:: Cambiar a la carpeta del ejecutable
cd /d "%EXE_DIR%"

:: Ejecutar en modo diagnostico de Layout (sin procesar lotes ni enviar correos)
IntegracionMailer.exe --console --check-layout

echo.
echo ====================================================
echo             VERIFICACION FINALIZADA
echo ====================================================
pause
