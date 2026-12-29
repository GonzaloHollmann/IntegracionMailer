@echo off
setlocal enabledelayedexpansion

:: --- CONFIGURACIÓN ---
set "SOLUTION_NAME=IntegracionMailer.sln"
set "OUTPUT_DIR=C:\STAR\IntegracionMailer\TEST\PUB"
set "CONFIG_BACKUP=%temp%\IntegracionMailer_TestConfig_%RANDOM%.bak"
set "HAD_CONFIG=0"

echo ====================================================
echo INICIANDO PUBLICACION DE %SOLUTION_NAME% [TEST]
echo ====================================================

:: 1. Intentar encontrar MSBuild automáticamente
set "MSBUILD_PATH="

:: 1.1 Intentar con vswhere (herramienta oficial de Microsoft)
if exist "%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" (
    for /f "usebackq tokens=*" %%i in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe 2^>nul`) do (
        if exist "%%i" if not defined MSBUILD_PATH set "MSBUILD_PATH=%%i"
    )
)
if exist "%ProgramFiles%\Microsoft Visual Studio\Installer\vswhere.exe" (
    if not defined MSBUILD_PATH (
        for /f "usebackq tokens=*" %%i in (`"%ProgramFiles%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe 2^>nul`) do (
            if exist "%%i" if not defined MSBUILD_PATH set "MSBUILD_PATH=%%i"
        )
    )
)

:: 1.2 Búsqueda manual por versiones y ediciones (2022 primero, luego 2019)
if not defined MSBUILD_PATH (
    for %%v in (2022, 2019) do (
        for %%e in (Enterprise, Professional, Community, BuildTools) do (
            if not defined MSBUILD_PATH (
                if exist "C:\Program Files\Microsoft Visual Studio\%%v\%%e\MSBuild\Current\Bin\MSBuild.exe" (
                    set "MSBUILD_PATH=C:\Program Files\Microsoft Visual Studio\%%v\%%e\MSBuild\Current\Bin\MSBuild.exe"
                ) else if exist "C:\Program Files (x86)\Microsoft Visual Studio\%%v\%%e\MSBuild\Current\Bin\MSBuild.exe" (
                    set "MSBUILD_PATH=C:\Program Files (x86)\Microsoft Visual Studio\%%v\%%e\MSBuild\Current\Bin\MSBuild.exe"
                )
            )
        )
    )
)

:: 1.3 Respaldo con MSBuild nativo del .NET Framework 64-bit (siempre presente en Windows)
if not defined MSBUILD_PATH (
    if exist "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" (
        set "MSBUILD_PATH=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
    )
)

:: 1.4 Intento con dotnet msbuild (si está disponible el SDK de .NET)
if not defined MSBUILD_PATH (
    where dotnet >nul 2>&1
    if !errorlevel! equ 0 (
        set "MSBUILD_PATH=dotnet msbuild"
    )
)

if not defined MSBUILD_PATH (
    echo [ERROR] No se encontro MSBuild.exe ni dotnet msbuild. Por favor, asegurese de tener instalado Visual Studio, Build Tools o el SDK de .NET.
    goto :final
)

echo [INFO] Usando MSBuild en: !MSBUILD_PATH!

:: 2. Limpiar carpeta de publicación (preservando el .config si existe)
if exist "%OUTPUT_DIR%" (
    echo [INFO] Limpiando carpeta TEST\PUB...
    if exist "%OUTPUT_DIR%\IntegracionMailer.exe.config" (
        echo [INFO] Respaldando configuracion existente en TEST...
        copy /y "%OUTPUT_DIR%\IntegracionMailer.exe.config" "%CONFIG_BACKUP%" >nul
        set "HAD_CONFIG=1"
    )
    rd /s /q "%OUTPUT_DIR%"
)
mkdir "%OUTPUT_DIR%"

:: 3. Compilar Proyecto
echo [INFO] Compilando solucion en modo Release hacia TEST\PUB...
"!MSBUILD_PATH!" "%~dp0%SOLUTION_NAME%" /p:Configuration=Release /p:Platform="Any CPU" /p:OutputPath="%OUTPUT_DIR%" /m

if %errorlevel% neq 0 (
    echo.
    echo [ERROR] Hubo un problema durante la compilacion.
    :: Restaurar config si lo habiamos respaldado para no perderlo por falla de build
    if "!HAD_CONFIG!"=="1" if exist "%CONFIG_BACKUP%" (
        echo [INFO] Restaurando archivo de configuracion previo en TEST...
        copy /y "%CONFIG_BACKUP%" "%OUTPUT_DIR%\IntegracionMailer.exe.config" >nul
        del /q "%CONFIG_BACKUP%" >nul 2>&1
    )
    goto :final
)

:: 4. Restaurar config si lo habiamos guardado
if "!HAD_CONFIG!"=="1" if exist "%CONFIG_BACKUP%" (
    echo [INFO] Restaurando configuracion previa en TEST...
    copy /y "%CONFIG_BACKUP%" "%OUTPUT_DIR%\IntegracionMailer.exe.config" >nul
    del /q "%CONFIG_BACKUP%" >nul 2>&1
    echo [OK] Configuracion previa de TEST preservada intacta.
) else (
    echo [INFO] No existia configuracion previa en TEST. Se conserva el archivo generado por la compilacion.
)

:: 5. Copiar scripts auxiliares a la carpeta de publicacion TEST
echo [INFO] Copiando scripts de ejecucion y validacion a TEST...
if exist "%~dp0ValidarLayoutTEST.bat" copy /y "%~dp0ValidarLayoutTEST.bat" "%OUTPUT_DIR%\" >nul
if exist "%~dp0EjecutarTEST.bat" copy /y "%~dp0EjecutarTEST.bat" "%OUTPUT_DIR%\" >nul

echo.
echo ====================================================
echo PROCESO FINALIZADO EXITOSAMENTE
echo Los archivos estan en: %OUTPUT_DIR%
echo ====================================================

:final
pause
