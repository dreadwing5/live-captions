<# Copies server/server.py to the RTX computer. The next start of the app uses it. #>
$ErrorActionPreference = 'Stop'
scp -q -o BatchMode=yes (Join-Path (Split-Path $PSScriptRoot -Parent) 'server\server.py') rtx:live_captions/server.py
if ($LASTEXITCODE) { throw 'Could not copy the file. Is the RTX computer on?' }
Write-Host 'Server updated.'
