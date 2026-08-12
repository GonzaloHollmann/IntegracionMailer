@echo off
setlocal
echo ====================================================
echo      INICIANDO INTEGRACION MAILER (CONSOLA)
echo ====================================================
echo.

set "projectRoot=%~dp0"
if "%projectRoot:~-1%"=="\" set "projectRoot=%projectRoot:~0,-1%"
set "EXE_DIR=%projectRoot%\PUB"
set "EXE_PATH=%EXE_DIR%\IntegracionMailer.exe"

if not exist "%EXE_PATH%" (
    echo.
    echo ERROR: No se encontro el ejecutable en %EXE_PATH%
    echo Asegurese de haber compilado el proyecto con Publicar.bat primero.
    echo.
    pause
    exit /b 1
)

:: Cambiar a la carpeta PUB
cd /d "%EXE_DIR%"

:: Ejecutar la aplicacion en modo interactivo
IntegracionMailer.exe --console

echo.
echo ====================================================
echo                 PROCESO FINALIZADO
echo ====================================================
pause
