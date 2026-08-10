@echo off
setlocal
set "projectRoot=C:\STAR\IntegracionMailer"
set "servicePath=%projectRoot%\IntegracionMailer"
set "output=%projectRoot%\PUB"

echo Iniciando Publicacion...
if exist "%output%" (
    echo Limpiando carpeta PUB (preservando config)...
    for /f "delims=" %%f in ('dir /b /a-d "%output%"') do (
        if /i not "%%f"=="IntegracionMailer.exe.config" del /q "%output%\%%f"
    )
)

cd /d "%servicePath%"
"C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" IntegracionMailer.csproj /p:Configuration=Release /p:OutputPath="%output%"

echo.
echo Publicacion completada en: %output%
pause