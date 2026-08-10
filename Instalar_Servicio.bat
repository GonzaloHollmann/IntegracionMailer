@echo off
SET SERVICE_NAME=ServiceMailerIntegration
SET DISPLAY_NAME=Integracion Mailer St George
SET EXE_PATH=C:\STAR\IntegracionMailer\PUB\IntegracionMailer.exe

sc create %SERVICE_NAME% binPath= "%EXE_PATH%" start= auto DisplayName= "%DISPLAY_NAME%"
sc description %SERVICE_NAME% "Servicio de envio automatico de Facturas y Resumenes"
echo Servicio %SERVICE_NAME% instalado correctamente.
pause