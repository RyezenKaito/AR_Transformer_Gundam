param([int]$Port = 8765)
$ErrorActionPreference = 'Stop'
$python = Join-Path $PSScriptRoot '.venv-ai/Scripts/python.exe'
if (-not (Test-Path -LiteralPath $python)) {
    $python = (Get-Command python -ErrorAction Stop).Source
}
& $python (Join-Path $PSScriptRoot 'dashboard.py') --port $Port --open
exit $LASTEXITCODE
