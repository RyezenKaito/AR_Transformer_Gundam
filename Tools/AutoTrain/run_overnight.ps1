# AutoTrain qua đêm cho AR Transformer Gundam
# Chạy trong PowerShell tại thư mục gốc project:
#   powershell -ExecutionPolicy Bypass -File Tools\AutoTrain\run_overnight.ps1 -Hours 8
#   powershell -ExecutionPolicy Bypass -File Tools\AutoTrain\run_overnight.ps1 -Smoke        (thử 6 phút)
#   powershell -ExecutionPolicy Bypass -File Tools\AutoTrain\run_overnight.ps1 -Resume Tools\AutoTrain\runs\20261209_2200
# Không cần mở Unity. Script giữ máy không ngủ trong lúc train và tự trả lại khi xong.
param(
    [double]$Hours = 8,
    [string]$Models = "",
    [ValidateSet("", "scratch", "current")][string]$Init = "",
    [switch]$Smoke,
    [string]$Resume = ""
)
$ErrorActionPreference = "Continue"
$Here = Split-Path -Parent $MyInvocation.MyCommand.Path
$Venv = Join-Path $Here ".venv-ai"
$Py = Join-Path $Venv "Scripts\python.exe"
$env:PYTHONUTF8 = "1"
$env:PYTHONIOENCODING = "utf-8"

# 1. Python + môi trường ảo (chỉ tạo lần đầu)
if (-not (Test-Path $Py)) {
    $base = $null
    foreach ($c in @("py -3.12", "py -3.11", "py -3.13", "python")) {
        try {
            $parts = @($c.Split(" "))
            $extra = @(); if ($parts.Length -gt 1) { $extra = $parts[1..($parts.Length - 1)] }
            $v = & $parts[0] @extra -c "import sys;print(sys.version_info[:2]>=(3,10) and sys.version_info[:2]<=(3,13))" 2>$null
            if ($v -eq "True") { $base = $c; break }
        } catch {}
    }
    if (-not $base) { throw "Không tìm thấy Python 3.10-3.13. Cài Python 3.12 từ https://www.python.org/downloads/ (tick 'Add to PATH') rồi chạy lại." }
    Write-Host "Tạo môi trường ảo bằng: $base"
    $parts = @($base.Split(" "))
    $extra = @(); if ($parts.Length -gt 1) { $extra = $parts[1..($parts.Length - 1)] }
    & $parts[0] @extra -m venv $Venv
    & $Py -m pip install --upgrade pip
    & $Py -m pip install -r (Join-Path $Here "requirements.txt")
    if ($LASTEXITCODE -ne 0) { throw "pip install thất bại, xem lỗi ở trên." }
}
& $Py -c "import torch, onnx, onnxruntime, matplotlib; print('torch', torch.__version__, '| onnxruntime', onnxruntime.__version__)"

# 2. Giữ máy thức (không đổi cài đặt nguồn của Windows; chỉ có hiệu lực khi script đang chạy)
Add-Type -Namespace Win32 -Name Power -MemberDefinition '[DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint esFlags);'
$ES_CONTINUOUS = [uint32]"0x80000000"; $ES_SYSTEM_REQUIRED = [uint32]"0x00000001"
[void][Win32.Power]::SetThreadExecutionState($ES_CONTINUOUS -bor $ES_SYSTEM_REQUIRED)

# 3. Chạy pipeline
$argsList = @("-u", (Join-Path $Here "autotrain.py"))
if ($Smoke) { $argsList += "--smoke" } else { $argsList += @("--hours", "$Hours") }
if ($Models) { $argsList += @("--models", $Models) }
if ($Init) { $argsList += @("--init", $Init) }
if ($Resume) { $argsList += @("--resume", $Resume) }
$logDir = Join-Path $Here "runs"; New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$log = Join-Path $logDir ("console_" + (Get-Date -Format "yyyyMMdd_HHmm") + ".log")
Write-Host "Bắt đầu lúc $(Get-Date -Format 'HH:mm'). Log: $log"
$ErrorActionPreference = "Continue"   # Python warnings on stderr must not stop the night
try {
    & $Py @argsList 2>&1 | Tee-Object -FilePath $log
    $code = $LASTEXITCODE
} finally {
    [void][Win32.Power]::SetThreadExecutionState($ES_CONTINUOUS)
}
Write-Host ""
Write-Host "Xong lúc $(Get-Date -Format 'HH:mm') (mã thoát $code). Mở file REPORT.md trong thư mục run mới nhất."
exit $code
