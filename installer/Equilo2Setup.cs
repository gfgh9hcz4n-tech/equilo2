// Equilo2Setup.cs — однокликовый установщик Equilo2 «два клика».
//
// Внутри exe зашит payload.zip: Equilo2.exe и весь пакет VB-CABLE (vendor\VBCABLE).
// При запуске (двойной клик) установщик:
//   1. распаковывает payload во временную папку;
//   2. проверяет, есть ли виртуальный кабель (WMI, тот же критерий, что у install.ps1);
//      если нет — запускает его установщик с повышением прав (UAC) и напоминает о перезагрузке;
//   3. останавливает работающую копию Equilo2;
//   4. копирует Equilo2.exe в %LocalAppData%\Programs\Equilo;
//   5. прописывает автозапуск в HKCU\...\Run (значение с --tray);
//   6. настройки НЕ подставляет — юзер выберет всё сам в интерфейсе (как и install.ps1);
//   7. запускает программу в трее и чистит временную папку.
//
// Права администратора не требуются ни для одного шага, кроме установки кабеля
// (только если кабеля нет — тогда elevates через «runas»).
//
// Сборка: installer\build-setup.ps1 (кладёт build\Equilo2Setup.exe).

using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Management;
using System.Reflection;
using System.Text;
using System.Threading;
using Microsoft.Win32;

static class Equilo2Setup
{
    const string PayloadResource = "payload.zip";
    const string CableManualUrl = "https://vb-audio.com/CABLE/";

    static int Main()
    {
        try
        {
            Console.OutputEncoding = Encoding.UTF8;
            Install();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Ошибка установки: " + ex.Message);
            Pause();
            return 1;
        }
        Pause();
        return 0;
    }

    static void Pause()
    {
        Console.WriteLine();
        Console.WriteLine("Нажми Enter, чтобы закрыть это окно...");
        try { Console.ReadLine(); } catch { }
    }

    static void Install()
    {
        Console.WriteLine("=== Установка Equilo2 ===");
        Console.WriteLine();

        // --- 0. распаковать встроенный пакет ---
        string tmp = Path.Combine(Path.GetTempPath(), "Equilo2Setup_" + Process.GetCurrentProcess().Id);
        if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        Directory.CreateDirectory(tmp);

        using (var ms = new MemoryStream())
        {
            using (var res = Assembly.GetExecutingAssembly().GetManifestResourceStream(PayloadResource))
            {
                if (res == null) throw new Exception("Внутренний пакет не найден — сборка повреждена.");
                res.CopyTo(ms);
            }
            ms.Position = 0;
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                zip.ExtractToDirectory(tmp);
        }

        // --- 1. VB-CABLE: есть? нет? ---
        // Критерий тот же, что у install.ps1: устройство с «CABLE» в имени (WMI ≈ Get-PnpDevice).
        bool cableChecked;
        bool cablePresent = false;
        try
        {
            cableChecked = true;
            int n = 0;
            using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity WHERE Name LIKE '%CABLE%'"))
                foreach (ManagementObject mo in searcher.Get()) n++;
            cablePresent = n > 0;
        }
        catch
        {
            cableChecked = false;
        }

        bool needReboot = false;
        if (!cableChecked)
        {
            Console.WriteLine("Не смог проверить виртуальный кабель.");
            Console.WriteLine("Если его нет — поставь вручную: " + CableManualUrl);
        }
        else if (!cablePresent)
        {
            Console.WriteLine("VB-CABLE не найден — запускаю его установщик (подтверди окно UAC).");
            // Разрядность подбираем по системе: на 32-битной Windows x64-установщик падает
            string setup = Environment.Is64BitOperatingSystem
                ? Path.Combine(tmp, "VBCABLE_Setup_x64.exe")
                : Path.Combine(tmp, "VBCABLE_Setup.exe");
            if (!File.Exists(setup)) setup = Path.Combine(tmp, "VBCABLE_Setup_x64.exe");
            if (!File.Exists(setup)) setup = Path.Combine(tmp, "VBCABLE_Setup.exe");
            if (!File.Exists(setup))
            {
                Console.WriteLine("Установщик кабеля не найден в пакете — поставь вручную: " + CableManualUrl);
            }
            else
            {
                try
                {
                    var psi = new ProcessStartInfo(setup) { UseShellExecute = true, Verb = "runas" };
                    using (Process p = Process.Start(psi))
                        p.WaitForExit();
                    Console.WriteLine("Установщик VB-CABLE завершился.");
                    Console.WriteLine("ВАЖНО: ПЕРЕЗАГРУЗИ компьютер — без неё кабель не заработает.");
                    needReboot = true;
                }
                catch
                {
                    Console.WriteLine("Установщик кабеля не запустился (похоже, UAC отменён).");
                    Console.WriteLine("Поставь кабель вручную: " + CableManualUrl);
                }
            }
        }
        else
        {
            Console.WriteLine("VB-CABLE уже установлен — отлично, ничего не делаю.");
        }

        // --- 2. остановить работающую копию, чтобы файл exe не был занят ---
        var running = Process.GetProcessesByName("Equilo2");
        if (running.Length > 0)
        {
            Console.WriteLine("Останавливаю Equilo2 (процессов: " + running.Length + ")...");
            foreach (Process p in running)
                try { p.Kill(); } catch { }
            Thread.Sleep(1500);
        }

        // --- 3. папки + копия программы ---
        string installDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs", "Equilo");
        Directory.CreateDirectory(installDir);
        string exeDst = Path.Combine(installDir, "Equilo2.exe");
        File.Copy(Path.Combine(tmp, "Equilo2.exe"), exeDst, true);
        Console.WriteLine("Программа установлена: " + exeDst);

        // --- 4. настройки НЕ подставляем: юзер выберет всё сам в приложении ---
        string settingsDst = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Equilo", "settings.txt");
        if (File.Exists(settingsDst))
            Console.WriteLine("Твои настройки уже есть — не трогаю.");
        else
            Console.WriteLine("Настройки не заданы — выбери режим звука в приложении (трей).");

        // --- 5. автозапуск в реестре ---
        using (var runKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
            runKey.SetValue("Equilo2", "\"" + exeDst + "\" --tray");
        Console.WriteLine("Автозапуск включён (HKCU\\...\\Run\\Equilo2).");

        // --- 6. запуск в трей ---
        Process.Start(exeDst, "--tray");
        Console.WriteLine("Equilo2 запущен в трее.");

        // --- 7. уборка ---
        try { Directory.Delete(tmp, true); } catch { }

        Console.WriteLine();
        Console.WriteLine("Готово.");
        if (needReboot)
        {
            Console.WriteLine("НАПОМНИНАЮ: ты только что установил VB-CABLE — ПЕРЕЗАГРУЗИ компьютер,");
            Console.WriteLine("иначе кабель (и весь звук через Equilo2) не заработает.");
        }
    }
}