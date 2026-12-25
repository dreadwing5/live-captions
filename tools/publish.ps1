<# Builds publish\LiveCaptions.exe: one file that runs on any 64-bit Windows PC with nothing installed. #>
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
dotnet publish (Join-Path $root 'src\LiveCaptions') -c Release -r win-x64 --self-contained -o (Join-Path $root 'publish') `
    -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none
if ($LASTEXITCODE) { throw 'Publish failed' }
Remove-Item (Join-Path $root 'publish\*.pdb')
