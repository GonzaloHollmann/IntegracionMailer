@echo off
setlocal
SET SERVICE_NAME=ServiceMailerIntegration
SET DISPLAY_NAME=Integracion Mailer St George

:: Obtener la ruta dinamica del ejecutable en la carpeta PUB
set "projectRoot=%~dp0"
if "%projectRoot:~-1%"=="\" set "projectRoot=%projectRoot:~0,-1%"
SET "EXE_PATH=%projectRoot%\PUB\IntegracionMailer.exe"

echo Verificando existencia del ejecutable en: %EXE_PATH%
if not exist "%EXE_PATH%" (
    echo.
    echo ERROR: No se encontro el ejecutable en la ruta esperada.
    echo Asegurese de haber compilado el proyecto con Publicar.bat antes de instalar el servicio.
    echo.
    pause
    exit /b 1
)

sc create %SERVICE_NAME% binPath= "%EXE_PATH%" start= auto DisplayName= "%DISPLAY_NAME%"
sc description %SERVICE_NAME% "Servicio de envio automatico de Facturas y Resumenes"
echo Servicio %SERVICE_NAME% instalado correctamente.
pause
