<#
  Prepares this PC: makes .venv, installs the libraries and puts a Live Captions shortcut on the desktop.
  Safe to run again after an update.
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$python = Join-Path $root '.venv\Scripts\python.exe'
if (-not (Test-Path $python)) {
    uv venv --python 3.12 (Join-Path $root '.venv')
    if ($LASTEXITCODE) { throw 'Could not make .venv' }
}
uv pip install --python $python -r (Join-Path $root 'requirements.txt')
if ($LASTEXITCODE) { throw 'Could not install the libraries' }

$link = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path ([Environment]::GetFolderPath('Desktop')) 'Live Captions.lnk'))
$link.TargetPath = Join-Path $root '.venv\Scripts\pythonw.exe'
$link.Arguments = '"' + (Join-Path $root 'app\main.py') + '"'
$link.WorkingDirectory = $root
$link.IconLocation = Join-Path $root 'app\assets\icon.ico'
$link.Save()
Write-Host "Shortcut ready: $($link.FullName)"
