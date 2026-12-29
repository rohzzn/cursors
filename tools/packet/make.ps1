<#
Makes the pictures in packet\: the packet the app comes in, torn open step by step.

It needs Blender 5.3, Python with numpy, scipy and Pillow, and Satoshi in fonts\ (see fonts\README.md). It takes about
five minutes with a graphics card, and leaves its photographs in obj\packet.

    powershell -ExecutionPolicy Bypass -File tools\packet\make.ps1
#>
param(
    [string]$Blender = (Join-Path $env:ProgramFiles 'Blender Foundation\Blender 5.3\blender.exe'),
    [string]$Python = 'python'
)

$ErrorActionPreference = 'Stop'

function Invoke-Step([string]$Program, [string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program $Arguments didn't work" }
}

function Get-Script([string]$Name) { Join-Path $PSScriptRoot "$Name.py" }

Invoke-Step $Python (Get-Script 'printed')
Invoke-Step $Blender '-b', '--factory-startup', '--python-exit-code', '1', '--python', (Get-Script 'pouch')
Invoke-Step $Python (Get-Script 'tear')
Invoke-Step $Blender '-b', '--factory-startup', '--python-exit-code', '1', '--python', (Get-Script 'light')
Invoke-Step $Python (Get-Script 'pack')
