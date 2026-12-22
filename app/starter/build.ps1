# Baut den Starter (bin\GimboStart.exe) mit MSVC; der Kern bettet ihn ein, das Setup liefert ihn mit. Er verlangt selbst Adminrechte:
# so löscht er die .NET-Variablen auch bei Starts von Hand, bevor Gimbo erhöht läuft.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$env:PATH = "$(Split-Path $vswhere);$env:PATH" # vcvars sucht vswhere im PATH
$vs = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (-not $vs) { throw 'MSVC (Visual Studio Build Tools mit C++) nicht gefunden' }
New-Item -ItemType Directory -Force bin | Out-Null
$cl = 'rc /nologo /fobin\start.res start.rc && cl /nologo /O1 /MT /W4 /WX /GS /guard:cf /utf-8 /DUNICODE /D_UNICODE /Fobin\ start.c bin\start.res /link /SUBSYSTEM:WINDOWS /DYNAMICBASE /NXCOMPAT /CETCOMPAT /guard:cf /Brepro ' +
      '/MANIFEST:EMBED "/MANIFESTUAC:level=''requireAdministrator'' uiAccess=''false''" /OUT:bin\GimboStart.exe'
cmd /c "`"$vs\VC\Auxiliary\Build\vcvars64.bat`" >nul && $cl"
if ($LASTEXITCODE -ne 0) { throw "Starter: cl scheiterte (Exit-Code $LASTEXITCODE)" }
Get-Item bin\GimboStart.exe | Format-Table Name, Length
