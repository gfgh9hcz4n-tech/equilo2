# code_review.ps1 — отправка фрагментов кода на ревью в облачную модель (Groq, OpenAI-совместимый API).
# Ключ читается из .keys\groq.key и никуда не пересылается, кроме API Groq.
# Использование: .\code_review.ps1 [-File <путь>] [-OutFile <путь>] [-Model <имя>] [-ChunkLines <N>]
param(
  [string]$File = 'C:\Users\Pavel\Documents\Strata\Workspace\Equilo-исходники\Equilo.decompiled.пояснено.cs',
  [string]$OutFile = 'C:\Users\Pavel\Documents\Strata\Workspace\Equilo-ревью.md',
  [string]$Model = 'openai/gpt-oss-20b',
  [int]$ChunkLines = 350
)

$ErrorActionPreference = 'Stop'
$key = (Get-Content 'C:\Users\Pavel\Documents\Strata\Workspace\.keys\groq.key' -Raw).Trim()
$url = 'https://api.groq.com/openai/v1/chat/completions'

$sys = @'
Ты — старший ревьюер кода на C#. Перед тобой фрагмент декомпилированной программы Equilo v1.3.0 (аудио-обработчик системного звука на Windows: WASAPI, MMDevice/COM, DSP на FFT, виртуальный кабель VB-CABLE). Ревьюй: СНАЧАЛА корректность (баги, необработанные исключения, гонки состояний, утечки COM-ресурсов, логические ошибки), ПОТОМ стиль и читаемость. Каждое замечание оформляй строго так:
- [строка N] КАТЕГОРИЯ (БАГ / РИСК / СТИЛЬ / ВОПРОС) — суть — рекомендация.
Номер строки: реальная строка файла = смещение фрагмента + позиция строки внутри фрагмента (смещение указано в задании). Отвечай по-русски, компактно, без вступлений и заключений. Если во фрагменте нет замечаний, напиши одной строкой: «Фрагмент корректен».
Фрагмент может быть обрезан посередине конструкции из-за разбиения файла на части — не сообщай о синтаксических ошибках в местах очевидного обрезания; оценивай код как часть целого файла.
'@

$lines = Get-Content $File -Encoding UTF8
$total = $lines.Count
$report = [System.Collections.Generic.List[string]]::new()
$report.Add("# Ревью: Equilo.decompiled.пояснено.cs")
$report.Add("Модель: $Model · дата: $(Get-Date -Format 'dd.MM.yyyy HH:mm') · строк в файле: $total")
$report.Add("")

$utf8 = [System.Text.UTF8Encoding]::new($false)
$bodyPath = Join-Path $env:TEMP 'review_body.json'

for ($i = 0; $i -lt $total; $i += $ChunkLines) {
  $end = [Math]::Min($i + $ChunkLines, $total) - 1
  $offset = $i + 1
  $text = ($lines[$i..$end]) -join "`n"
  $user = "Файл Equilo.decompiled.пояснено.cs (всего $total строк). Твой фрагмент: реальные строки $offset–$($end+1).`n" + '```csharp' + "`n" + $text + "`n" + '```'
  $payload = @{
    model       = $Model
    messages    = @( @{ role = 'system'; content = $sys }, @{ role = 'user'; content = $user } )
    temperature = 0.2
    max_tokens  = 3000
    reasoning_effort = 'low'
  } | ConvertTo-Json -Depth 8 -Compress
  [System.IO.File]::WriteAllText($bodyPath, $payload, $utf8)

  Write-Output ("Отправляю фрагмент строк $offset–$($end+1) ...")
  $resp = $null
  for ($attempt = 1; $attempt -le 3 -and -not $resp; $attempt++) {
    $raw = & curl.exe -s --max-time 120 -H "Authorization: Bearer $key" -H 'Content-Type: application/json' --data-binary "@$bodyPath" $url
    $parsed = $null
    try { $parsed = $raw | ConvertFrom-Json } catch { }
    if ($parsed -and $parsed.choices) { $resp = $parsed; break }
    if ($parsed -and $parsed.error) { Write-Output ("  ошибка API: " + $parsed.error.message) }
    Start-Sleep -Seconds (15 * $attempt)
  }

  if ($resp) {
    $report.Add($resp.choices[0].message.content)
  } else {
    $report.Add("ОШИБКА: не удалось получить ответ на фрагмент строк $offset–$($end+1)")
  }
  $report.Add("")
  if ($i + $ChunkLines -lt $total) { Start-Sleep -Seconds 30 }
}

[System.IO.File]::WriteAllLines($OutFile, $report, $utf8)
Write-Output ("Отчёт записан: $OutFile")