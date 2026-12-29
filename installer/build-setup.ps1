# build-setup.ps1 — сборка однокликового установщика build\Equilo2Setup.exe.
#
# Что делает:
#   1. пакует build\Equilo2.exe и весь vendor\VBCABLE в плоский payload.zip
#      (все имена файлов уникальны, папок нет — при распаковке всё ляжет в одну папку);
#   2. компилирует installer\Equilo2Setup.cs через Roslyn, встраивая payload
#      как ресурс "payload.zip";
#   3. печатает SHA256 и размер готового exe.
#
# Roslyn по умолчанию из VS BuildTools (как в build.ps1), путь можно дать ключом -Csc.

param(
    [string]$Csc
)

if (-not $Csc) { $Csc = 'C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe' }
$repoRoot = Split-Path $PSScriptRoot -Parent
$src      = Join-Path $repoRoot 'installer\Equilo2Setup.cs'
$appExe   = Join-Path $repoRoot 'build\Equilo2.exe'
$vendor   = Join-Path $repoRoot 'vendor\VBCABLE'
$icon     = Join-Path $repoRoot 'assets\icon-e64ae074.ico'
$outDir   = Join-Path $repoRoot 'build'
$out      = Join-Path $outDir 'Equilo2Setup.exe'
$payload  = Join-Path $env:TEMP 'equilo2-setup-payload.zip'

$ErrorActionPreference = 'Stop'
if (-not (Test-Path $Csc))    { throw "Roslyn-компилятор не найден: $Csc — укажи путь ключом -Csc" }
if (-not (Test-Path $src))    { throw "Исходник не найден: $src" }
if (-not (Test-Path $appExe)) { throw "Нет $appExe — сначала прогони build.ps1" }
if (-not (Test-Path $vendor)) { throw "Нет $vendor" }
if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }

# --- 1. payload: плоский zip (файлы в корне, без вложенных папок) ---
Remove-Item $payload -Force -ErrorAction SilentlyContinue
$files = @($appExe) + (Get-ChildItem $vendor -File | Select-Object -ExpandProperty FullName)
Compress-Archive -Path $files -DestinationPath $payload -Force

# --- 2. ссылки на сборки .NET Framework 4 (GAC, как в build.ps1) ---
$gac = Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL'
$refs = @(
    "$gac\System\v4.0_4.0.0.0__b77a5c561934e089\System.dll",
    "$gac\System.Core\v4.0_4.0.0.0__b77a5c561934e089\System.Core.dll",
    "$gac\System.Management\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Management.dll",
    "$gac\System.IO.Compression\v4.0_4.0.0.0__b77a5c561934e089\System.IO.Compression.dll",
    "$gac\System.IO.Compression.FileSystem\v4.0_4.0.0.0__b77a5c561934e089\System.IO.Compression.FileSystem.dll"
)
# System.Management в GAC встречается не всегда — запасной путь из фреймворка
if (-not (Test-Path $refs[2])) {
    $refs[2] = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.31923\System.Management.dll'
    if (-not (Test-Path $refs[2])) { throw 'System.Management.dll не найден ни в GAC, ни во фреймворке' }
}
foreach ($r in $refs[0..1] + $refs[3..4]) {
    if (-not (Test-Path $r)) { throw "Ссылочная сборка не найдена: $r" }
}

# --- 3. компиляция ---
$cscArgs = @('/nologo', '/target:exe', '/codepage:65001', "/out:$out",
             "/resource:$payload,payload.zip")
foreach ($r in $refs) { $cscArgs += "/r:$r" }
if (Test-Path $icon) { $cscArgs += '/win32icon:' + $icon }
$cscArgs += $src

& $Csc @cscArgs
if ($LASTEXITCODE -ne 0) { throw "Сборка не удалась: код возврата csc $LASTEXITCODE" }
Remove-Item $payload -Force -ErrorAction SilentlyContinue

Write-Host ("Установщик готов: " + $out)
Write-Host ("SHA256: " + (Get-FileHash $out -Algorithm SHA256).Hash)
Write-Host ("Размер: " + (Get-Item $out).Length + " байт")