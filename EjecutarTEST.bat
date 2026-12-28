@echo off
setlocal
echo ====================================================
echo      INICIANDO INTEGRACION MAILER [TEST] (CONSOLA)
echo ====================================================
echo.

set "EXE_DIR=C:\STAR\IntegracionMailer\TEST\PUB"
set "EXE_PATH=%EXE_DIR%\IntegracionMailer.exe"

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

:: Ejecutar la aplicacion en modo interactivo con flag explicito de TEST
IntegracionMailer.exe --console --test

echo.
echo ====================================================
echo              PROCESO TEST FINALIZADO
echo ====================================================
pause
