# install.ps1 — установка Equilo2 «с нуля».
# Копирует готовую сборку в %LocalAppData%\Programs\Equilo, включает автозапуск
# и при отсутствии кабеля ставит VB-CABLE из встроенного пакета (vendor\VBCABLE).
# Настройки НЕ подставляем: приложение стартует с нейтральных значений (пресет
# universal, язык определяется по системе), а юзер выбирает всё в интерфейсе —
# при первом изменении они сохранятся в %AppData%\Equilo\settings.txt.
# Существующие настройки (если ставил раньше) не затираются.
#
# Запуск (из корня репозитория):
#   powershell -ExecutionPolicy Bypass -File .\install.ps1

$ErrorActionPreference = 'Stop'

$repoRoot    = $PSScriptRoot
$exeSrc      = Join-Path $repoRoot 'build\Equilo2.exe'
$installDir  = Join-Path $env:LOCALAPPDATA 'Programs\Equilo'
$dataDir     = Join-Path $env:APPDATA 'Equilo'
$exeDst      = Join-Path $installDir 'Equilo2.exe'
$settingsDst = Join-Path $dataDir 'settings.txt'

Write-Host '=== Установка Equilo2 ===' -ForegroundColor Green

# --- 0. исходники на месте? ---
if (-not (Test-Path -LiteralPath $exeSrc)) {
    throw ('Нет файла ' + $exeSrc + '. Собери его скриптом .\build.ps1')
}

# --- 1. VB-CABLE (виртуальный кабель; без него обработка звука не работает) ---
# Пакет VB-CABLE встроен в репозиторий (vendor\VBCABLE): распространение пакета
# «как есть» в составе другого ПО разрешено лицензией VB-Audio (donationware).
# Источник: www.vb-cable.com.  VB-CABLE — donationware, любая поддержка автора приветствуется.
# У установщика VB-CABLE нет тихого режима, поэтому если кабеля ещё нет, мы
# запускаем его установщик из встроенного пакета. Это потребует прав
# администратора (окно UAC) и перезагрузки компьютера после установки.
$cableReboot = $false
$cableDev = @()
try { $cableDev = @(Get-PnpDevice -FriendlyName '*CABLE*' -ErrorAction SilentlyContinue) } catch { }
if ($cableDev.Count -eq 0) {
    $setup = Join-Path $repoRoot 'vendor\VBCABLE\VBCABLE_Setup_x64.exe'
    try { if (-not [Environment]::Is64BitOperatingSystem) { $setup = Join-Path $repoRoot 'vendor\VBCABLE\VBCABLE_Setup.exe' } } catch { }
    if (Test-Path -LiteralPath $setup) {
        Write-Host ''
        Write-Host 'VB-CABLE не найден — запускаю установщик из встроенного пакета (vendor\VBCABLE).'
        Write-Host 'Подтверди окно UAC (нужны права администратора) и дождись окончания установки.'
        $started = $false
        try {
            Start-Process -FilePath $setup -Verb RunAs -Wait
            $started = $true
            Write-Host 'Установщик VB-CABLE завершился.'
        }
        catch {
            Write-Warning 'Установщик VB-CABLE не запустился (вероятно, отменено подтверждение UAC). Поставь кабель вручную: https://vb-audio.com/CABLE/'
        }
        if ($started) {
            $after = @(); try { $after = @(Get-PnpDevice -FriendlyName '*CABLE*' -ErrorAction SilentlyContinue) } catch { }
            if ($after.Count -gt 0) {
                Write-Host 'Кабель установлен. ПЕРЕЗАГРУЗИ компьютер — без перезагрузки он не заработает.' -ForegroundColor Green
            } else {
                Write-Host 'Установщик отработал. Если кабель не виден — он появится после ПЕРЕЗАГРУЗКИ компьютера.' -ForegroundColor Yellow
            }
            $cableReboot = $true
        }
    } else {
        Write-Warning 'Установщик VB-CABLE не найден в vendor\VBCABLE. Поставь кабель вручную: https://vb-audio.com/CABLE/'
    }
} else {
    Write-Host 'VB-CABLE уже установлен — отлично, ничего не делаю.'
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

# --- 4. настройки НЕ подставляем: юзер выберет всё сам в приложении ---
# settings.txt не создаём — приложение стартует с нейтральных значений
# (пресет universal, язык по системе, авто-включение выкл); при первом
# изменении юзера оно сохранится в %AppData%\Equilo\settings.txt.
# Существующий файл (если ставил раньше) не трогаем.
if (Test-Path -LiteralPath $settingsDst) {
    Write-Host 'settings.txt уже есть — оставляю твои настройки (не затираю).'
} else {
    Write-Host 'Настройки не заданы — выбери режим, устройство и уровни в приложении.'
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
Write-Host 'Готово. Программа работает на нейтральных настройках — выбери своё в интерфейсе.'
Write-Host 'Автовключение последнего режима: вкладка «Программа» → «Включать при запуске».'
Write-Host 'Файл настроек: ' + $settingsDst
if ($cableReboot) {
    Write-Host ''
    Write-Host 'ВАЖНО: ты только что установил VB-CABLE — ПЕРЕЗАГРУЗИ компьютер, чтобы кабель заработал.' -ForegroundColor Yellow
}