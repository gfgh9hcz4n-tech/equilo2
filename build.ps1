# build.ps1 — пересборка Equilo2.exe из src\Equilo.decompiled.пояснено.cs.
#
# Исходник использует синтаксис C# 7+, поэтому нужен Roslyn-компилятор:
# штатный csc.exe из C:\Windows\Microsoft.NET\Framework64\v4.0.31923 — это C#5
# и он падает на современном синтаксисе. По умолчанию Roslyn берётся из
# Visual Studio BuildTools; путь можно переопределить ключом -Csc.
param(
    [string]$Csc,
    [string]$Src,
    [string]$Dest
)

# Значения по умолчанию вычисляются здесь, а не в param(): в Windows
# PowerShell $PSScriptRoot в param() недоступен (он $null во время разбора
# параметров), и вызовы команд в значениях по умолчанию не все версии
# принимают.
if (-not $Csc)  { $Csc = 'C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe' }
if (-not $Src)  { $Src = Join-Path $PSScriptRoot 'src\Equilo.decompiled.пояснено.cs' }
if (-not $Dest) { $Dest = Join-Path $PSScriptRoot 'build\Equilo2.exe' }

# Каталог назначения мог не существовать — csc не создаёт его сам
$outDir = Split-Path $Dest -Parent
if ($outDir -and -not (Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir -Force | Out-Null }

$ErrorActionPreference = 'Stop'
if (-not (Test-Path $Csc)) { throw "Roslyn-компилятор не найден: $Csc — укажите путь ключом -Csc" }
if (-not (Test-Path $Src)) { throw "Исходник не найден: $Src" }

# Ссылки на сборки .NET Framework 4 из GAC. Пути склеиваются интерполяцией,
# а не Join-Path: в списке через запятую вызов команды Join-Path собирает
# все пути в один массив-аргумент и падает (проверено на Windows PowerShell 5.1).
$gac = Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL'
$refs = @(
    "$gac\System\v4.0_4.0.0.0__b77a5c561934e089\System.dll",
    "$gac\System.Core\v4.0_4.0.0.0__b77a5c561934e089\System.Core.dll",
    "$gac\System.Drawing\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Drawing.dll",
    "$gac\System.Windows.Forms\v4.0_4.0.0.0__b77a5c561934e089\System.Windows.Forms.dll",
    "$gac\System.IO.Compression\v4.0_4.0.0.0__b77a5c561934e089\System.IO.Compression.dll",
    "$gac\System.IO.Compression.FileSystem\v4.0_4.0.0.0__b77a5c561934e089\System.IO.Compression.FileSystem.dll"
)

$cscArgs = @('/nologo', '/target:winexe', "/out:$Dest")
foreach ($r in $refs) {
    if (-not (Test-Path $r)) { throw "Ссылочная сборка не найдена: $r" }
    $cscArgs += "/r:$r"
}

# Иконка: встраивается как ресурс app.ico (откуда приложение само пишет
# icon-<sha1>.ico рядом с собой при первом запуске) и как иконка exe
$icon = Join-Path $PSScriptRoot 'assets\icon-e64ae074.ico'
if (Test-Path $icon) {
    $cscArgs += '/win32icon:' + $icon
    $cscArgs += '/resource:' + $icon + ',app.ico'
} else {
    Write-Warning 'assets\icon-e64ae074.ico не найден — сборка без иконки'
}

$cscArgs += $Src
& $Csc @cscArgs
if ($LASTEXITCODE -ne 0) { throw "Сборка не удалась: код возврата csc $LASTEXITCODE" }

Write-Host ("Сборка готова: " + $Dest)
Write-Host ("SHA256: " + (Get-FileHash $Dest -Algorithm SHA256).Hash)
Write-Host ("Размер: " + (Get-Item $Dest).Length + " байт")