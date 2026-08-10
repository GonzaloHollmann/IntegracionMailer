@echo off
echo ====================================================
echo      INICIANDO INTEGRACION MAILER (CONSOLA)
echo ====================================================
echo.

:: Cambiar la ruta a la carpeta donde esté compilado el ejecutable
cd /d "%~dp0IntegracionMailer\bin\Release\"

:: Ejecutar la aplicacion en modo interactivo
IntegracionMailer.exe --console

echo.
echo ====================================================
echo                 PROCESO FINALIZADO
echo ====================================================
pause
