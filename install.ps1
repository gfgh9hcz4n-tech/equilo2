# install.ps1 — установка Equilo2 «с нуля».
# Копирует готовую сборку в %LocalAppData%\Programs\Equilo, кладёт настройки
# по умолчанию (settings-default.txt) в %AppData%\Equilo\settings.txt и
# включает автозапуск. Если settings.txt уже есть — он сохраняется.
#
# Запуск (из корня репозитория):
#   powershell -ExecutionPolicy Bypass -File .\install.ps1

$ErrorActionPreference = 'Stop'

$repoRoot    = $PSScriptRoot
$exeSrc      = Join-Path $repoRoot 'build\Equilo2.exe'
$seedSrc     = Join-Path $repoRoot 'settings-default.txt'
$installDir  = Join-Path $env:LOCALAPPDATA 'Programs\Equilo'
$dataDir     = Join-Path $env:APPDATA 'Equilo'
$exeDst      = Join-Path $installDir 'Equilo2.exe'
$settingsDst = Join-Path $dataDir 'settings.txt'

Write-Host '=== Установка Equilo2 ===' -ForegroundColor Green

# --- 0. исходники на месте? ---
if (-not (Test-Path -LiteralPath $exeSrc)) {
    throw ('Нет файла ' + $exeSrc + '. Собери его скриптом .\build.ps1')
}
if (-not (Test-Path -LiteralPath $seedSrc)) {
    throw ('Нет файла ' + $seedSrc)
}

# --- 1. VB-CABLE (без него обработка звука не работает) ---
$cable = $null
try { $cable = Get-PnpDevice -FriendlyName '*CABLE*' -ErrorAction SilentlyContinue } catch { }
if (-not $cable) {
    Write-Warning 'VB-CABLE не найден. Установите его (https://vb-audio.com/CABLE/) — без виртуального кабеля звук не обрабатывается.'
} else {
    Write-Host 'VB-CABLE найден — отлично.'
}

# --- 2. остановить работающую копию, чтобы файл exe не был занят ---
$running = @(Get-Process -Name 'Equilo2' -ErrorAction SilentlyContinue)
if ($running.Count -gt 0) {
    Write-Host ('Останавливаю Equilo2 (процессов: ' + $running.Count + ')...')
    Stop-Process -Name 'Equilo2' -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 2
}

# --- 3. папки + копия программы ---
New-Item -ItemType Directory -Path $installDir -Force | Out-Null
New-Item -ItemType Directory -Path $dataDir -Force | Out-Null
Copy-Item -LiteralPath $exeSrc -Destination $exeDst -Force
Write-Host ('Программа установлена: ' + $exeDst)

# --- 4. настройки: кладём defaults только если их ещё нет ---
if (Test-Path -LiteralPath $settingsDst) {
    Write-Host 'settings.txt уже есть — оставляю твои настройки (не затираю).'
} else {
    Copy-Item -LiteralPath $seedSrc -Destination $settingsDst
    Write-Host ('Настройки по умолчанию записаны: ' + $settingsDst)
}

# --- 5. автозапуск в реестре ---
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if (-not (Test-Path $runKey)) { New-Item -Path $runKey -Force | Out-Null }
New-ItemProperty -Path $runKey -Name 'Equilo2' -Value ('"' + $exeDst + '" --tray') -PropertyType String -Force | Out-Null
Write-Host 'Автозапуск включён (HKCU\...\Run\Equilo2).'

# --- 6. запуск в трей ---
Start-Process -FilePath $exeDst -ArgumentList '--tray'
Write-Host 'Equilo2 запущен в трее.' -ForegroundColor Green
Write-Host ''
Write-Host 'Готово. Программа работает с настройками по умолчанию.'
Write-Host 'Автовключение последнего режима: вкладка «Программа» → «Включать при запуске».'
Write-Host 'Файл настроек: ' + $settingsDst