<#
.SYNOPSIS
    Descarga el CLI standalone de Tailwind CSS y daisyUI a tools/ y opcionalmente compila en modo observación.

.DESCRIPTION
    La constitución exige Tailwind CSS v4 sin Node (CLI standalone) + daisyUI.
    Versiones fijadas en specs/001-acceso-usuarios/research.md (R1, R15).

.PARAMETER Watch
    Compila Styles/app.css en modo observación (desarrollo).
#>
param(
    [switch]$Watch
)

$ErrorActionPreference = 'Stop'
$versionTailwind = '4.3.3'
$versionDaisyUi = '5.7.47'

$raiz = Split-Path -Parent $PSScriptRoot
$herramientas = Join-Path $raiz 'tools'
New-Item -ItemType Directory -Force -Path $herramientas | Out-Null

$ejecutable = Join-Path $herramientas 'tailwindcss-windows-x64.exe'
if (-not (Test-Path $ejecutable)) {
    Write-Host "Descargando Tailwind CSS $versionTailwind..."
    Invoke-WebRequest -Uri "https://github.com/tailwindlabs/tailwindcss/releases/download/v$versionTailwind/tailwindcss-windows-x64.exe" -OutFile $ejecutable
}

foreach ($archivo in 'daisyui.mjs', 'daisyui-theme.mjs') {
    $destino = Join-Path $herramientas $archivo
    if (-not (Test-Path $destino)) {
        Write-Host "Descargando $archivo $versionDaisyUi..."
        Invoke-WebRequest -Uri "https://github.com/saadeghi/daisyui/releases/download/v$versionDaisyUi/$archivo" -OutFile $destino
    }
}

if ($Watch) {
    $web = Join-Path $raiz 'src/EventosCostaRica.Web'
    Push-Location $web
    try {
        & $ejecutable -i Styles/app.css -o wwwroot/css/app.css --watch
    }
    finally {
        Pop-Location
    }
}
else {
    Write-Host 'Herramientas listas en tools/. Ejecuta con -Watch para compilar en modo observación.'
}
