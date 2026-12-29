// ============================================================================
// Equilo.exe v1.3.0 — декомпилированный код, полученный через ILSpy
// (ICSharpCode.Decompiler 11.3, декабрь 2026). Это НЕ оригинальные исходники,
// а восстановленный из исполняемого файла код: имена классов, методов и полей
// сохранены (обфускации нет), декомпиляция полная и без ошибок — на месте все
// типы и методы; часть локальных переменных переименована декоратором.
// Русские комментарии добавлены для разбора. Оригинал декомпиляции
// (Equilo.decompiled.cs) нетронут, но в этот файл по итогам облачного
// ревью (28.12.2026) внесены исправления подтверждённых ошибок — каждое
// помечено «ИСПРАВЛЕНО (Астра)».
// ============================================================================
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: AssemblyProduct("Equilo2")]
[assembly: CompilationRelaxations(8)]
[assembly: AssemblyTitle("Equilo2")]
[assembly: AssemblyFileVersion("1.3.0.0")]
[assembly: AssemblyVersion("1.3.0.0")]
namespace RovnyZvuk;

// Направление потока MMDevice: Render — вывод звука на устройство, Capture — захват.
public enum EDataFlow
{
	Render,
	Capture
}
// Роль устройства в Windows (Console/Multimedia/Communications): Equilo
// переключает дефолт для всех трёх ролей сразу.
public enum ERole
{
	Console,
	Multimedia,
	Communications
}
// Ключ свойства устройства: GUID-формат (fmtid) + номер (pid); через него
// из PropertyStore достаётся friendly-name и другие свойства.
internal struct PropertyKey
{
	public Guid fmtid;

	public int pid;
}
[StructLayout(LayoutKind.Explicit, Size = 24)]
// COM-вариант (PropVariant): код типа vt + union-указатель на данные. Имя
// устройства приходит как VT_BSTR (vt == 31); после чтения память очищается.
internal struct PropVariant
{
	[FieldOffset(0)]
	public short vt;

	[FieldOffset(8)]
	public IntPtr ptr;
}
[StructLayout(LayoutKind.Sequential, Pack = 1)]
// Описание PCM-формата. Equilo работает со стерео 48 кГц, 32-бит float
// (wFormatTag = 3 — IEEE float).
internal struct WaveFormatEx
{
	public ushort wFormatTag;

	public ushort nChannels;

	public uint nSamplesPerSec;

	public uint nAvgBytesPerSec;

	public ushort nBlockAlign;

	public ushort wBitsPerSample;

	public ushort cbSize;
}
[ComImport]
[Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
// COM-класс MMDeviceEnumerator — входная точка MMDevice API: перечисление
// устройств и поиск устройства по умолчанию.
internal class MMDeviceEnumeratorCom
{
}
[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
// COM-интерфейс перечислителя устройств: EnumAudioEndpoints, GetDevice,
// GetDefaultAudioEndpoint.
internal interface IMMDeviceEnumerator
{
	[PreserveSig]
	int EnumAudioEndpoints(EDataFlow flow, int mask, out IMMDeviceCollection devices);

	[PreserveSig]
	int GetDefaultAudioEndpoint(EDataFlow flow, ERole role, out IMMDevice device);

	[PreserveSig]
	int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
}
[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
// Коллекция аудиоустройств: GetCount() и Item(i) — доступ по индексу.
internal interface IMMDeviceCollection
{
	[PreserveSig]
	int GetCount(out int count);

	[PreserveSig]
	int Item(int i, out IMMDevice device);
}
[ComImport]
[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
// Аудиоустройство: GetId, OpenPropertyStore, Activate — активация COM-
// интерфейсов (аудиоклиента, громкости и т.д.).
internal interface IMMDevice
{
	[PreserveSig]
	int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);

	[PreserveSig]
	int OpenPropertyStore(int access, out IPropertyStore store);

	[PreserveSig]
	int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);

	[PreserveSig]
	int GetState(out int state);
}
[ComImport]
[Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
// Хранилище свойств устройства (имя, описание и т.п.): GetValue по ключу.
internal interface IPropertyStore
{
	[PreserveSig]
	int GetCount(out int n);

	[PreserveSig]
	int GetAt(int i, out PropertyKey key);

	[PreserveSig]
	int GetValue(ref PropertyKey key, out PropVariant v);
}
[ComImport]
[Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
// WASAPI-клиент (IAudioClient): Initialize настраивает формат и буфер,
// Start/Stop запускают и останавливают поток, GetService даёт
// render/capture-клиент.
internal interface IAudioClient
{
	[PreserveSig]
	int Initialize(int share, uint flags, long duration, long period, IntPtr format, IntPtr session);

	[PreserveSig]
	int GetBufferSize(out int frames);

	[PreserveSig]
	int GetStreamLatency(out long latency);

	[PreserveSig]
	int GetCurrentPadding(out int frames);

	[PreserveSig]
	int IsFormatSupported(int share, IntPtr format, out IntPtr closest);

	[PreserveSig]
	int GetMixFormat(out IntPtr format);

	[PreserveSig]
	int GetDevicePeriod(out long def, out long min);

	[PreserveSig]
	int Start();

	[PreserveSig]
	int Stop();

	[PreserveSig]
	int Reset();

	[PreserveSig]
	int SetEventHandle(IntPtr h);

	[PreserveSig]
	int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
}
[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2")]
// Рендер-клиент: GetBuffer/ReleaseBuffer — выдача буфера под запись.
internal interface IAudioRenderClient
{
	[PreserveSig]
	int GetBuffer(int frames, out IntPtr data);

	[PreserveSig]
	int ReleaseBuffer(int frames, int flags);
}
[ComImport]
[Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
// Capture-клиент: GetBuffer/ReleaseBuffer — чтение захваченных сэмплов
// (в loopback-режиме — того, что уже играет на устройстве).
internal interface IAudioCaptureClient
{
	[PreserveSig]
	int GetBuffer(out IntPtr data, out int frames, out int flags, out long pos, out long qpc);

	[PreserveSig]
	int ReleaseBuffer(int frames);

	[PreserveSig]
	int GetNextPacketSize(out int frames);
}
[ComImport]
[Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
// Громкость и mute устройства: Equilo копирует и синхронизирует их при
// переключении маршрута.
internal interface IAudioEndpointVolume
{
	[PreserveSig]
	int RegisterControlChangeNotify(IntPtr p);

	[PreserveSig]
	int UnregisterControlChangeNotify(IntPtr p);

	[PreserveSig]
	int GetChannelCount(out int n);

	[PreserveSig]
	int SetMasterVolumeLevel(float db, IntPtr ctx);

	[PreserveSig]
	int SetMasterVolumeLevelScalar(float v, IntPtr ctx);

	[PreserveSig]
	int GetMasterVolumeLevel(out float db);

	[PreserveSig]
	int GetMasterVolumeLevelScalar(out float v);

	[PreserveSig]
	int SetChannelVolumeLevel(int ch, float db, IntPtr ctx);

	[PreserveSig]
	int SetChannelVolumeLevelScalar(int ch, float v, IntPtr ctx);

	[PreserveSig]
	int GetChannelVolumeLevel(int ch, out float db);

	[PreserveSig]
	int GetChannelVolumeLevelScalar(int ch, out float v);

	[PreserveSig]
	int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, IntPtr ctx);

	[PreserveSig]
	int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
}
[ComImport]
[Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
// COM-класс PolicyConfig: через него получается недокументированный интерфейс
// IPolicyConfig — единственный способ менять устройство по умолчанию.
internal class PolicyConfigCom
{
}
[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid("f8679f50-850a-41cf-9c72-430f290290c8")]
// Недокументированный интерфейс маршрутизации: SetDefaultEndpoint(id, role)
// назначает устройство дефолтным — так Equilo «встраивает» VB-CABLE в систему.
internal interface IPolicyConfig
{
	[PreserveSig]
	int GetMixFormat();

	[PreserveSig]
	int GetDeviceFormat();

	[PreserveSig]
	int ResetDeviceFormat();

	[PreserveSig]
	int SetDeviceFormat();

	[PreserveSig]
	int GetProcessingPeriod();

	[PreserveSig]
	int SetProcessingPeriod();

	[PreserveSig]
	int GetShareMode();

	[PreserveSig]
	int SetShareMode();

	[PreserveSig]
	int GetPropertyValue();

	[PreserveSig]
	int SetPropertyValue();

	[PreserveSig]
	int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, ERole role);

	[PreserveSig]
	int SetEndpointVisibility();
}
// Описание аудиоустройства: Id, имя и признаки — IsVirtual (виртуальное,
// напр. VB-CABLE) и Skip (не подходит, напр. Oculus/Steam Streaming).
public class AudioDevice
{
	public string Id;

	public string Name;

	public bool IsVirtual;

	public bool Skip;

	public override string ToString()
	{
		return Name;
	}
}
// Статический доступ к звуковой подсистеме: перечисление устройств, выбор
// виртуального, громкость/mute, смена устройства по умолчанию.
public static class Audio
{
	private static readonly string[] VirtualMarks = new string[4] { "cable input", "vb-audio", "voicemeeter", "virtual cable" };

	private static readonly string[] SkipMarks = new string[3] { "oculus", "steam streaming", "virtual audio" };

	[DllImport("ole32.dll")]
	private static extern int PropVariantClear(ref PropVariant v);

	internal static IMMDeviceEnumerator Enumerator()
	{
		return (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
	}

	internal static void Check(int hr, string what)
	{
		if (hr < 0)
		{
			throw new COMException(what + " (0x" + hr.ToString("X8") + ")", hr);
		}
	}

	private static AudioDevice Describe(IMMDevice d)
	{
		// ИСПРАВЛЕНО (Астра, облачное ревью): hr проверяется на каждом шаге,
		// IPropertyStore освобождается в finally.
		AudioDevice audioDevice = new AudioDevice();
		Check(d.GetId(out audioDevice.Id), "Устройство");
		IPropertyStore store = null;
		try
		{
			Check(d.OpenPropertyStore(0, out store), "Свойства");
			PropertyKey key = new PropertyKey
			{
				fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),
				pid = 14
			};
			Check(store.GetValue(ref key, out var v), "Чтение имени");
			// vt == 31 — VT_BSTR: COM-строка с именем устройства из PropertyStore;
			// после чтения вариант очищается PropVariantClear.
			audioDevice.Name = ((v.vt == 31) ? Marshal.PtrToStringUni(v.ptr) : "?");
			PropVariantClear(ref v);
		}
		finally
		{
			if (store != null)
			{
				Marshal.ReleaseComObject(store);
			}
		}
		string text = audioDevice.Name.ToLowerInvariant();
		string[] virtualMarks = VirtualMarks;
		foreach (string value in virtualMarks)
		{
			if (text.Contains(value))
			{
				audioDevice.IsVirtual = true;
			}
		}
		if (!audioDevice.IsVirtual)
		{
			string[] skipMarks = SkipMarks;
			foreach (string value2 in skipMarks)
			{
				if (text.Contains(value2))
				{
					audioDevice.Skip = true;
				}
			}
		}
		return audioDevice;
	}

	public static List<AudioDevice> Outputs()
	{
		// ИСПРАВЛЕНО (Астра, облачное ревью): COM-объекты (перечислитель, коллекция
		// устройств и каждое устройство) освобождаются; hr GetCount/Item проверяется.
		List<AudioDevice> list = new List<AudioDevice>();
		IMMDeviceEnumerator enumerator = Enumerator();
		IMMDeviceCollection devices = null;
		try
		{
			Check(enumerator.EnumAudioEndpoints(EDataFlow.Render, 1, out devices), "Список устройств");
			Check(devices.GetCount(out var count), "Число устройств");
			for (int i = 0; i < count; i++)
			{
				Check(devices.Item(i, out var device), "Устройство №" + i);
				try
				{
					list.Add(Describe(device));
				}
				finally
				{
					Marshal.ReleaseComObject(device);
				}
			}
		}
		finally
		{
			if (devices != null)
			{
				Marshal.ReleaseComObject(devices);
			}
			Marshal.ReleaseComObject(enumerator);
		}
		return list;
	}

	public static AudioDevice PickVirtual()
	{
		AudioDevice result = null;
		int num = -1;
		foreach (AudioDevice item in Outputs())
		{
			if (item.IsVirtual)
			{
				string text = item.Name.ToLowerInvariant();
				int num2 = 1;
				if (text.Contains("vb-audio virtual cable"))
				{
					num2 += 2;
				}
				if (text.Contains("16 ch") || text.Contains("16ch") || text.Contains("8 ch"))
				{
					num2 -= 2;
				}
				if (num2 > num)
				{
					num = num2;
					result = item;
				}
			}
		}
		return result;
	}

	public static AudioDevice Default()
	{
		// ИСПРАВЛЕНО (Астра, облачное ревью): COM-объекты освобождаются.
		IMMDeviceEnumerator enumerator = Enumerator();
		IMMDevice device = null;
		try
		{
			int defaultAudioEndpoint = enumerator.GetDefaultAudioEndpoint(EDataFlow.Render, ERole.Multimedia, out device);
			if (defaultAudioEndpoint >= 0)
			{
				return Describe(device);
			}
			return null;
		}
		finally
		{
			if (device != null)
			{
				Marshal.ReleaseComObject(device);
			}
			Marshal.ReleaseComObject(enumerator);
		}
	}

	public static void SetDefault(string id)
	{
		// ИСПРАВЛЕНО (Астра, облачное ревью): COM policyConfig освобождается.
		IPolicyConfig policyConfig = (IPolicyConfig)new PolicyConfigCom();
		try
		{
			Check(policyConfig.SetDefaultEndpoint(id, ERole.Console), "Смена устройства");
			Check(policyConfig.SetDefaultEndpoint(id, ERole.Multimedia), "Смена устройства");
		}
		finally
		{
			Marshal.ReleaseComObject(policyConfig);
		}
	}

	internal static IMMDevice Get(string id)
	{
		// ИСПРАВЛЕНО (Астра, облачное ревью): перечислитель освобождается;
		// возвращаемое устройство остаётся у вызывающего кода (тот освобождает).
		IMMDeviceEnumerator enumerator = Enumerator();
		try
		{
			Check(enumerator.GetDevice(id, out var device), "Устройство");
			return device;
		}
		finally
		{
			Marshal.ReleaseComObject(enumerator);
		}
	}

	internal static IAudioEndpointVolume Volume(string id)
	{
		// ИСПРАВЛЕНО (Астра, облачное ревью): устройство освобождается после Activate;
		// возвращаемый интерфейс принадлежит вызывающему коду.
		Guid iid = typeof(IAudioEndpointVolume).GUID;
		IMMDevice device = Get(id);
		try
		{
			Check(device.Activate(ref iid, 23, IntPtr.Zero, out var o), "Громкость");
			return (IAudioEndpointVolume)o;
		}
		finally
		{
			Marshal.ReleaseComObject(device);
		}
	}

	public static float GetVolume(string id)
	{
		// ИСПРАВЛЕНО (Астра, облачное ревью): COM-интерфейс громкости освобождается.
		IAudioEndpointVolume volume = Volume(id);
		try
		{
			volume.GetMasterVolumeLevelScalar(out var v);
			return v;
		}
		finally
		{
			Marshal.ReleaseComObject(volume);
		}
	}

	public static float GetVolumeDb(string id)
	{
		// ИСПРАВЛЕНО (Астра, облачное ревью): COM-интерфейс громкости освобождается.
		IAudioEndpointVolume volume = Volume(id);
		try
		{
			volume.GetMasterVolumeLevel(out var db);
			return db;
		}
		finally
		{
			Marshal.ReleaseComObject(volume);
		}
	}

	public static bool GetMute(string id)
	{
		// ИСПРАВЛЕНО (Астра, облачное ревью): COM-интерфейс громкости освобождается.
		IAudioEndpointVolume volume = Volume(id);
		try
		{
			volume.GetMute(out var mute);
			return mute;
		}
		finally
		{
			Marshal.ReleaseComObject(volume);
		}
	}

	public static void SetVolume(string id, float v)
	{
		// ИСПРАВЛЕНО (Астра, облачное ревью): COM-интерфейс громкости освобождается.
		IAudioEndpointVolume volume = Volume(id);
		try
		{
			volume.SetMasterVolumeLevelScalar(v, IntPtr.Zero);
		}
		finally
		{
			Marshal.ReleaseComObject(volume);
		}
	}

	public static void SetMute(string id, bool m)
	{
		// ИСПРАВЛЕНО (Астра, облачное ревью): COM-интерфейс громкости освобождается.
		IAudioEndpointVolume volume = Volume(id);
		try
		{
			volume.SetMute(m, IntPtr.Zero);
		}
		finally
		{
			Marshal.ReleaseComObject(volume);
		}
	}
}
[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid("41D949AB-9862-444A-80F6-C261334DA5EB")]
// Обработчик завершения асинхронной активации аудиоинтерфейса.
internal interface IActivateAudioInterfaceCompletionHandler
{
	[PreserveSig]
	int ActivateCompleted(IActivateAudioInterfaceAsyncOperation op);
}
[ComImport]
[Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
// Операция асинхронной активации: GetActivateResult отдаёт HRESULT и сам интерфейс.
internal interface IActivateAudioInterfaceAsyncOperation
{
	[PreserveSig]
	int GetActivateResult(out int hr, [MarshalAs(UnmanagedType.IUnknown)] out object o);
}
[ComImport]
[Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
// COM-маркер AgileObject: объект можно вызывать из любого потока, не блокируя
// текущую apartment.
internal interface IAgileObject
{
}
[ComVisible(true)]
[ClassInterface(ClassInterfaceType.None)]
// Реализация обработчика активации: по завершении просто будит ожидающий
// поток через ManualResetEvent.
internal class ActivateHandler : IActivateAudioInterfaceCompletionHandler, IAgileObject
{
	public readonly ManualResetEvent Done = new ManualResetEvent(initialState: false);

	public int ActivateCompleted(IActivateAudioInterfaceAsyncOperation op)
	{
		Done.Set();
		return 0;
	}
}
// Параметры process-loopback (VAD\Process_Loopback): type = 1, pid — какой
// процесс исключить из перехвата, mode = 1 — режим захвата.
internal struct LoopbackParams
{
	public int type;

	public int pid;

	public int mode;
}
[StructLayout(LayoutKind.Explicit, Size = 24)]
// VT_BLOB (vt = 65): бинарный блок для передачи параметров в
// ActivateAudioInterfaceAsync.
internal struct PropBlob
{
	[FieldOffset(0)]
	public short vt;

	[FieldOffset(8)]
	public int size;

	[FieldOffset(16)]
	public IntPtr data;
}
// Поток WASAPI: рендер (вывод на устройство) или capture (захват, в том
// числе loopback — чтение того, что уже играет). Ядро звукового конвейера.
public class Stream : IDisposable
{
	public const int Rate = 48000;

	private IAudioClient client;

	private IAudioRenderClient render;

	private IAudioCaptureClient capture;

	private int size;

	public int BufferFrames => size;

	// Открывает устройство и настраивает WASAPI-поток: стерео 48 кГц float, буфер
	// bufferMs; loopback = захват того, что уже играет на устройстве.
	public Stream(string id, bool loopback, int bufferMs)
	{
		Guid iid = typeof(IAudioClient).GUID;
		// ИСПРАВЛЕНО (Астра, облачное ревью): устройство освобождается после Activate.
		IMMDevice device = Audio.Get(id);
		// ИСПРАВЛЕНО (Астра): o вынесена на уровень конструктора — фикс COM-утечки
		// обёрнул Activate в try/finally, и «out var o» перестала быть видимой вне блока.
		object o = null;
		try
		{
			Audio.Check(device.Activate(ref iid, 23, IntPtr.Zero, out o), "Открытие устройства");
			client = (IAudioClient)o;
		}
		finally
		{
			Marshal.ReleaseComObject(device);
		}
		WaveFormatEx structure = new WaveFormatEx
		{
			wFormatTag = 3,
			nChannels = 2,
			nSamplesPerSec = 48000u,
			wBitsPerSample = 32,
			nBlockAlign = 8,
			nAvgBytesPerSec = 384000u
		};
		IntPtr intPtr = Marshal.AllocHGlobal(Marshal.SizeOf(structure));
		try
		{
			Marshal.StructureToPtr(structure, intPtr, fDeleteOld: false);
			// Флаги WASAPI: 0x88000000 — базовый набор (старший бит AUTOCONVERTPCM:
			// автоконвертация в PCM); при loopback добавляется 0x00020000.
			uint num = 2281701376u;
			if (loopback)
			{
				num |= 0x20000;
			}
			Audio.Check(client.Initialize(0, num, (long)bufferMs * 10000L, 0L, intPtr, IntPtr.Zero), "Запуск звука");
		}
		finally
		{
			Marshal.FreeHGlobal(intPtr);
		}
		client.GetBufferSize(out size);
		Guid iid2 = (loopback ? typeof(IAudioCaptureClient).GUID : typeof(IAudioRenderClient).GUID);
		// ИСПРАВЛЕНО (Астра): o переиспользуется из области конструктора (см. начало Stream).
		Audio.Check(client.GetService(ref iid2, out o), "Служба звука");
		if (loopback)
		{
			capture = (IAudioCaptureClient)o;
		}
		else
		{
			render = (IAudioRenderClient)o;
		}
	}

	[DllImport("Mmdevapi.dll", ExactSpelling = true)]
	private static extern int ActivateAudioInterfaceAsync([MarshalAs(UnmanagedType.LPWStr)] string path, ref Guid iid, ref PropBlob p, IActivateAudioInterfaceCompletionHandler h, out IActivateAudioInterfaceAsyncOperation op);

	// Системный перехват звука: ActivateAudioInterfaceAsync c «VAD\Process_Loopback» —
	// kernel-level loopback всего компьютера, исключающий собственный PID, чтобы не
	// зациклить вывод Equilo.
	public Stream(int excludePid, int bufferMs)
	{
		LoopbackParams structure = new LoopbackParams
		{
			type = 1,
			pid = excludePid,
			mode = 1
		};
		IntPtr intPtr = Marshal.AllocHGlobal(12);
		IntPtr intPtr2 = Marshal.AllocHGlobal(18);
		try
		{
			Marshal.StructureToPtr(structure, intPtr, fDeleteOld: false);
			PropBlob p = new PropBlob
			{
				vt = 65,
				size = 12,
				data = intPtr
			};
			Guid iid = typeof(IAudioClient).GUID;
			ActivateHandler activateHandler = new ActivateHandler();
			Audio.Check(ActivateAudioInterfaceAsync("VAD\\Process_Loopback", ref iid, ref p, activateHandler, out var op), "Перехват");
			if (!activateHandler.Done.WaitOne(3000))
			{
				throw new COMException("Перехват: нет ответа");
			}
			Audio.Check(op.GetActivateResult(out var hr, out var o), "Перехват");
			Audio.Check(hr, "Перехват");
			client = (IAudioClient)o;
			Marshal.StructureToPtr(new WaveFormatEx
			{
				wFormatTag = 3,
				nChannels = 2,
				nSamplesPerSec = 48000u,
				wBitsPerSample = 32,
				nBlockAlign = 8,
				nAvgBytesPerSec = 384000u
			}, intPtr2, fDeleteOld: false);
			Audio.Check(client.Initialize(0, 2281832448u, (long)bufferMs * 10000L, 0L, intPtr2, IntPtr.Zero), "Перехват");
			Guid iid2 = typeof(IAudioCaptureClient).GUID;
			Audio.Check(client.GetService(ref iid2, out o), "Перехват");
			capture = (IAudioCaptureClient)o;
		}
		finally
		{
			Marshal.FreeHGlobal(intPtr);
			Marshal.FreeHGlobal(intPtr2);
		}
	}

	public object Service(Guid iid)
	{
		Audio.Check(client.GetService(ref iid, out var o), "Служба звука");
		return o;
	}

	public void Start()
	{
		Audio.Check(client.Start(), "Старт");
	}

	public int Padding()
	{
		Audio.Check(client.GetCurrentPadding(out var frames), "Буфер");
		return frames;
	}

	// Копирует обработанные сэмплы в рендер-буфер устройства.
	public void Write(float[] data, int frames)
	{
		if (frames > 0)
		{
			Audio.Check(render.GetBuffer(frames, out var data2), "Вывод");
			Marshal.Copy(data, 0, data2, frames * 2);
			Audio.Check(render.ReleaseBuffer(frames, 0), "Вывод");
		}
	}

	// Читает пакет из capture-буфера; при флаге отключения устройства (flags & 2)
	// вместо данных отдаёт тишину.
	public int Read(ref float[] buf)
	{
		Audio.Check(capture.GetNextPacketSize(out var frames), "Захват");
		if (frames == 0)
		{
			return 0;
		}
		Audio.Check(capture.GetBuffer(out var data, out var frames2, out var flags, out var _, out var _), "Захват");
		if (buf.Length < frames2 * 2)
		{
			buf = new float[frames2 * 2];
		}
		if ((flags & 2) != 0)
		{
			Array.Clear(buf, 0, frames2 * 2);
		}
		else
		{
			Marshal.Copy(data, buf, 0, frames2 * 2);
		}
		Audio.Check(capture.ReleaseBuffer(frames2), "Захват");
		return frames2;
	}

	// Останавливает поток и освобождает capture/render-клиент и устройство.
	public void Dispose()
	{
		try
		{
			if (client != null)
			{
				client.Stop();
			}
		}
		catch
		{
		}
		if (render != null)
		{
			Marshal.ReleaseComObject(render);
		}
		if (capture != null)
		{
			Marshal.ReleaseComObject(capture);
		}
		if (client != null)
		{
			Marshal.ReleaseComObject(client);
		}
		render = null;
		capture = null;
		client = null;
	}
}
// Настройки обработки: Speech/Impact/Music — усиление речи/выстрелов/музыки
// (в процентах), Strength — общее усиление, Volume — итоговая громкость,
// Duck — приглушение музыки во время речи, Bypass — обход обработки.
public class Settings
{
	public volatile float Speech = 100f;

	public volatile float Impact = 110f;

	public volatile float Music = 110f;

	public volatile float Strength = 100f;

	public volatile float Volume = 100f;

	public volatile bool Duck = true;

	public volatile bool Bypass;
}
// Собственная реализация БПФ (радикальная, N — степень двойки): спектральный
// анализ в Processor.
internal class Fft
{
	private readonly int n;

	private readonly int[] rev;

	private readonly float[] c;

	private readonly float[] s;

	public Fft(int n)
	{
		this.n = n;
		rev = new int[n];
		c = new float[n / 2];
		s = new float[n / 2];
		int i;
		for (i = 0; 1 << i < n; i++)
		{
		}
		for (int j = 0; j < n; j++)
		{
			int num = 0;
			for (int k = 0; k < i; k++)
			{
				if ((j & (1 << k)) != 0)
				{
					num |= 1 << i - 1 - k;
				}
			}
			rev[j] = num;
		}
		for (int l = 0; l < n / 2; l++)
		{
			c[l] = (float)Math.Cos(Math.PI * 2.0 * (double)l / (double)n);
			s[l] = (float)Math.Sin(Math.PI * 2.0 * (double)l / (double)n);
		}
	}

	// Прямой БПФ: перестановка битов и «бабочки»; спектр возвращается в re/im.
	public void Run(float[] re, float[] im)
	{
		for (int i = 0; i < n; i++)
		{
			int num = rev[i];
			if (num > i)
			{
				float num2 = re[i];
				re[i] = re[num];
				re[num] = num2;
				num2 = im[i];
				im[i] = im[num];
				im[num] = num2;
			}
		}
		for (int num3 = 2; num3 <= n; num3 <<= 1)
		{
			int num4 = num3 / 2;
			int num5 = n / num3;
			for (int j = 0; j < n; j += num3)
			{
				int num6 = 0;
				int num7 = 0;
				while (num6 < num4)
				{
					int num8 = j + num6;
					int num9 = num8 + num4;
					float num10 = re[num9] * c[num7] + im[num9] * s[num7];
					float num11 = im[num9] * c[num7] - re[num9] * s[num7];
					re[num9] = re[num8] - num10;
					im[num9] = im[num8] - num11;
					re[num8] += num10;
					im[num8] += num11;
					num6++;
					num7 += num5;
				}
			}
		}
	}
}
// Пиковый лимитер с опережением на 96 сэмплов: считает требуемое подавление
// и плавно его отпускает — защита от клиппинга после усиления.
internal class Limiter
{
	private const int L = 96;

	private readonly float ceil;

	private readonly float[] dl = new float[96];

	private readonly float[] dr = new float[96];

	private readonly float[] need = new float[96];

	private readonly float[] box = new float[96];

	private int pos;

	private double sum = 96.0;

	private float rel = 1f;

	public Limiter(float ceiling)
	{
		ceil = ceiling;
		for (int i = 0; i < 96; i++)
		{
			need[i] = 1f;
			box[i] = 1f;
		}
	}

	// Обработка пары сэмплов: пик считается с опережением на 96 сэмплов, требуемое
	// подавление — скользящий минимум, затем плавный релиз и итоговое приглушение.
	public void Process(ref float l, ref float r)
	{
		float num = Math.Max(Math.Abs(l), Math.Abs(r));
		need[pos] = ((num > ceil) ? (ceil / num) : 1f);
		float num2 = 1f;
		for (int i = 0; i < 96; i++)
		{
			if (need[i] < num2)
			{
				num2 = need[i];
			}
		}
		rel = ((num2 < rel) ? num2 : (rel + (num2 - rel) * 0.0004f));
		if (rel > num2)
		{
			rel = num2;
		}
		sum += rel - box[pos];
		box[pos] = rel;
		float num3 = (float)(sum / 96.0);
		float num4 = dl[pos];
		float num5 = dr[pos];
		dl[pos] = l;
		dr[pos] = r;
		pos = (pos + 1) % 96;
		l = num4 * num3;
		r = num5 * num3;
		if (l > ceil)
		{
			l = ceil;
		}
		else if (l < 0f - ceil)
		{
			l = 0f - ceil;
		}
		if (r > ceil)
		{
			r = ceil;
		}
		else if (r < 0f - ceil)
		{
			r = 0f - ceil;
		}
	}
}
// «Мозг» обработки звука: STFT-анализ спектра, распознавание речи/выстрелов/
// музыки, расчёт частотных усилений, приглушение музыки во время речи (ducking),
// лимитер.
public class Processor
{
	private const float Fs = 48000f;

	public const float Target = -22f;

	private const float SpeechCal = 2f;

	private const int NB = 24;

	public readonly int N;

	public readonly int H;

	public readonly int K;

	public readonly bool Fast;

	private readonly float Dt;

	private readonly Settings set;

	private readonly Fft fft;

	private readonly float[] win;

	private readonly float[] kw;

	private readonly float[] band;

	private readonly float[] rw;

	private readonly float[] inL;

	private readonly float[] inR;

	private readonly float[] outL;

	private readonly float[] outR;

	private readonly float[] re;

	private readonly float[] im;

	private readonly float[] ar;

	private readonly float[] ai;

	private readonly float[] lr;

	private readonly float[] li;

	private readonly float[] rr;

	private readonly float[] ri;

	private readonly float[] pLL;

	private readonly float[] pRR;

	private readonly float[] pLR;

	private readonly float[] P;

	private readonly float[] cm;

	private readonly float[] B;

	private readonly float[] slow;

	private readonly float[] S;

	private readonly float[] E;

	private readonly float[] G;

	private readonly float aCross;

	private readonly float smS;

	private readonly float smE;

	private readonly float aB;

	private readonly int k80;

	private readonly int k4000;

	private readonly int lagLo;

	private readonly int lagHi;

	private readonly int fhN;

	private readonly int bgSkip;

	private readonly Limiter lim = new Limiter(0.89f);

	private readonly int Hist;

	private readonly int[] bEdge = new int[25];

	private readonly float[][] bHist;

	private int bPos;

	private readonly float[] lvHist;

	private int lvPos;

	private float dAvg = 3f;

	private float hAvg;

	private float pSpeech;

	private float hang;

	private float cfAvg = 0.5f;

	private readonly float[] fastHist;

	private int fhPos;

	private float impact;

	private float longLv = -30f;

	private float impactHold;

	private float sLv = -24f;

	private float eLv = -80f;

	private float mLv = -30f;

	private float tLv = -22f;

	private float gS;

	private float gE;

	private float gM;

	private float gT;

	private float duck;

	private float nAvg;

	private bool sInit;

	private bool mInit;

	public volatile float MeterS = -90f;

	public volatile float MeterE = -90f;

	public volatile float MeterM = -90f;

	public volatile float MeterIn = -90f;

	public volatile float MeterOut = -90f;

	public volatile float SpeechProb;

	public volatile float ImpactProb;

	public float FH;

	public float FD;

	public float FMod;

	public float FCf;

	public float FFlat;

	public float FRise;

	public float FTop;

	public int Latency => N + 96;

	public Processor(Settings s)
		: this(s, fast: false)
	{
	}

	public Processor(Settings s, bool fast)
	{
		set = s;
		Fast = fast;
		N = (fast ? 1024 : 2048);
		H = N / 4;
		K = N / 2 + 1;
		Dt = (float)H / 48000f;
		fft = new Fft(N);
		win = new float[N];
		rw = new float[N];
		inL = new float[N];
		inR = new float[N];
		outL = new float[N];
		outR = new float[N];
		re = new float[N];
		im = new float[N];
		ar = new float[N];
		ai = new float[N];
		kw = new float[K];
		band = new float[K];
		lr = new float[K];
		li = new float[K];
		rr = new float[K];
		ri = new float[K];
		pLL = new float[K];
		pRR = new float[K];
		pLR = new float[K];
		P = new float[K];
		cm = new float[K];
		B = new float[K];
		slow = new float[K];
		S = new float[K];
		E = new float[K];
		G = new float[K];
		aCross = Coef(0.0324f);
		smS = Coef(0.0154f);
		smE = Coef(0.0299f);
		aB = Coef(0.0248f);
		Hist = (int)Math.Round(1.0 / (double)Dt);
		fhN = (int)Math.Round(0.683 / (double)Dt);
		bgSkip = (int)Math.Round(0.043 / (double)Dt);
		bHist = new float[(int)Math.Round(0.064 / (double)Dt) + 1][];
		lvHist = new float[Hist];
		fastHist = new float[fhN];
		k80 = (int)Math.Round((float)(94 * N) / 48000f);
		k4000 = (int)Math.Round((float)(3984 * N) / 48000f);
		lagLo = 120;
		lagHi = Math.Min(620, N - 1);
		for (int i = 0; i < N; i++)
		{
			win[i] = (float)Math.Sin(Math.PI * ((double)i + 0.5) / (double)N);
		}
		for (int j = 0; j < K; j++)
		{
			double num = (float)j * 48000f / (float)N;
			double num2 = num * num / (num * num + 3600.0);
			double num3 = 1.0 + 0.585 * (num * num) / (num * num + 2250000.0);
			kw[j] = (float)(num2 * num2 * num3 * num3);
			band[j] = (float)(Smooth(80.0, 160.0, num) * (1.0 - 0.6 * Smooth(7000.0, 12000.0, num)));
		}
		for (int k = 0; k <= 24; k++)
		{
			bEdge[k] = (int)Math.Round(150.0 * Math.Pow(43.333333333333336, (double)k / 24.0) * (double)N / 48000.0) + k / 3;
		}
		for (int l = 1; l <= 24; l++)
		{
			if (bEdge[l] <= bEdge[l - 1])
			{
				bEdge[l] = bEdge[l - 1] + 1;
			}
		}
		for (int m = 0; m < bHist.Length; m++)
		{
			bHist[m] = new float[24];
		}
		for (int n = 0; n < Hist; n++)
		{
			lvHist[n] = -65f;
		}
		for (int num4 = 0; num4 < fastHist.Length; num4++)
		{
			fastHist[num4] = -70f;
		}
		for (int num5 = 0; num5 < N; num5++)
		{
			double num6 = 0.0;
			for (int num7 = 0; num7 + num5 < N; num7++)
			{
				num6 += (double)(win[num7] * win[num7 + num5]);
			}
			rw[num5] = (float)num6;
		}
		for (int num8 = N - 1; num8 >= 0; num8--)
		{
			rw[num8] /= rw[0];
		}
	}

	private static double Smooth(double a, double b, double x)
	{
		double num = (x - a) / (b - a);
		if (num < 0.0)
		{
			num = 0.0;
		}
		if (num > 1.0)
		{
			num = 1.0;
		}
		return num * num * (3.0 - 2.0 * num);
	}

	private static float Clamp(float x, float a, float b)
	{
		if (!(x < a))
		{
			if (!(x > b))
			{
				return x;
			}
			return b;
		}
		return a;
	}

	private static float Db(double e)
	{
		if (!(e < 1E-09))
		{
			return (float)(10.0 * Math.Log10(e));
		}
		return -90f;
	}

	private static float Lin(float db)
	{
		return (float)Math.Pow(10.0, db / 20f);
	}

	private float Coef(float sec)
	{
		return 1f - (float)Math.Exp((0f - Dt) / sec);
	}

	// Главный проход блока STFT: наложение сэмплов на окно, анализ спектра,
	// применение частотных усилений G[], синтез, лимитер и индикатор уровня.
	public void Hop(float[] src, float[] dst)
	{
		Array.Copy(inL, H, inL, 0, N - H);
		Array.Copy(inR, H, inR, 0, N - H);
		for (int i = 0; i < H; i++)
		{
			inL[N - H + i] = src[2 * i];
			inR[N - H + i] = src[2 * i + 1];
		}
		for (int j = 0; j < N; j++)
		{
			re[j] = inL[j] * win[j];
			im[j] = inR[j] * win[j];
		}
		fft.Run(re, im);
		for (int k = 0; k < K; k++)
		{
			int num = (N - k) & (N - 1);
			lr[k] = 0.5f * (re[k] + re[num]);
			li[k] = 0.5f * (im[k] - im[num]);
			rr[k] = 0.5f * (im[k] + im[num]);
			ri[k] = -0.5f * (re[k] - re[num]);
		}
		Analyse();
		for (int l = 0; l < K; l++)
		{
			float num2 = G[l];
			float num3 = lr[l] * num2;
			float num4 = li[l] * num2;
			float num5 = rr[l] * num2;
			float num6 = ri[l] * num2;
			re[l] = num3 - num6;
			im[l] = num4 + num5;
			if (l > 0 && l < N / 2)
			{
				re[N - l] = num3 + num6;
				im[N - l] = num5 - num4;
			}
		}
		fft.Run(im, re);
		float num7 = 0.5f / (float)N;
		for (int m = 0; m < N; m++)
		{
			outL[m] += re[m] * win[m] * num7;
			outR[m] += im[m] * win[m] * num7;
		}
		float num8 = (set.Bypass ? 1f : (set.Volume / 100f));
		double num9 = 0.0;
		for (int n = 0; n < H; n++)
		{
			float l2 = outL[n] * num8;
			float r = outR[n] * num8;
			if (float.IsNaN(l2) || float.IsInfinity(l2))
			{
				l2 = 0f;
			}
			if (float.IsNaN(r) || float.IsInfinity(r))
			{
				r = 0f;
			}
			lim.Process(ref l2, ref r);
			dst[2 * n] = l2;
			dst[2 * n + 1] = r;
			num9 += (double)(l2 * l2 + r * r);
		}
		MeterOut = Db(num9 / (double)H / 2.0);
		Array.Copy(outL, H, outL, 0, N - H);
		Array.Copy(outR, H, outR, 0, N - H);
		Array.Clear(outL, N - H, H);
		Array.Clear(outR, N - H, H);
	}

	// Спектральный анализ: мощности полос, когерентность каналов, вероятность речи,
	// распознавание «выстрела» поиском задержки по автокорреляции, спектральный поток
	// по лог-полосам; в конце формирует итоговые усиления G[].
	private void Analyse()
	{
		float num = 2f / ((float)N * (float)N * 0.5f) * 0.5f;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		double num5 = 0.0;
		double num6 = 0.0;
		double num7 = 0.0;
		double num8 = 0.0;
		int num9 = 0;
		for (int i = 0; i < K; i++)
		{
			float num10 = lr[i] * lr[i] + li[i] * li[i];
			float num11 = rr[i] * rr[i] + ri[i] * ri[i];
			float num12 = lr[i] * rr[i] + li[i] * ri[i];
			pLL[i] += aCross * (num10 - pLL[i]);
			pRR[i] += aCross * (num11 - pRR[i]);
			pLR[i] += aCross * (num12 - pLR[i]);
			float num13 = 2f * pLR[i] / (pLL[i] + pRR[i] + 1E-12f);
			cm[i] = (float)Smooth(0.35, 0.85, num13);
			P[i] = (num10 + num11) * num;
			num2 += (double)(P[i] * kw[i]);
			num6 += (double)P[i];
			float num14 = (float)i * 48000f / (float)N;
			if (num14 < 180f)
			{
				num5 += (double)P[i];
			}
			if (num14 > 200f && num14 < 4500f)
			{
				num3 += (double)P[i];
				num4 += (double)(P[i] * cm[i]);
			}
			if (num14 > 250f && num14 < 9000f)
			{
				num7 += Math.Log((double)P[i] + 1E-13);
				num8 += (double)P[i];
				num9++;
			}
		}
		float num15 = Db(num2);
		float num16 = Db(num4);
		MeterIn = num15;
		float num17 = (float)(Math.Exp(num7 / (double)num9) / (num8 / (double)num9 + 1E-13));
		float num18 = (float)(num5 / (num6 + 1E-12));
		bool flag = num15 > -62f;
		for (int j = 0; j < N; j++)
		{
			ar[j] = 0f;
			ai[j] = 0f;
		}
		for (int k = k80; k < k4000; k++)
		{
			float num19 = (float)Math.Sqrt(P[k] * cm[k]);
			num19 *= (float)Math.Sqrt(num19);
			ar[k] = num19;
			ar[N - k] = num19;
		}
		fft.Run(ar, ai);
		float num20 = 0f;
		if (ar[0] > 1E-12f)
		{
			for (int l = lagLo; l < lagHi; l++)
			{
				float num21 = ar[l] / ar[0] / rw[l];
				if (num21 > num20)
				{
					num20 = num21;
				}
			}
		}
		float[] array = bHist[bPos];
		float[] array2 = bHist[(bPos + 1) % bHist.Length];
		float num22 = 0f;
		int num23 = 0;
		for (int m = 0; m < 24; m++)
		{
			double num24 = 0.0;
			for (int n = bEdge[m]; n < bEdge[m + 1]; n++)
			{
				num24 += (double)(P[n] * cm[n]);
			}
			float val = Math.Max(Db(num24), num16 - 45f);
			float num25 = Math.Abs((array[m] = Math.Max(val, -75f)) - array2[m]);
			if (num25 > 15f)
			{
				num25 = 15f;
			}
			num22 += num25;
			num23++;
		}
		bPos = (bPos + 1) % bHist.Length;
		float num26 = num22 / (float)num23;
		lvHist[lvPos] = Math.Max(num16, -65f);
		lvPos = (lvPos + 1) % Hist;
		float num27 = 0f;
		float num28 = 0f;
		float num29 = -65f;
		for (int num30 = 0; num30 < Hist; num30++)
		{
			num27 += lvHist[num30];
			if (lvHist[num30] > num29)
			{
				num29 = lvHist[num30];
			}
		}
		num27 = 0f;
		int num31 = 0;
		for (int num32 = 0; num32 < Hist; num32++)
		{
			float num33 = Math.Max(lvHist[num32], num29 - 30f);
			num27 += num33;
			num31++;
		}
		num27 /= (float)num31;
		for (int num34 = 0; num34 < Hist; num34++)
		{
			float num35 = Math.Max(lvHist[num34], num29 - 30f) - num27;
			num28 += num35 * num35;
		}
		float num36 = (float)Math.Sqrt(num28 / (float)num31);
		float num37 = (float)(num4 / (num3 + 1E-12));
		if (num16 > num29 - 25f)
		{
			dAvg += Coef(0.35f) * (num26 - dAvg);
			hAvg += Coef(0.25f) * (num20 - hAvg);
			cfAvg += Coef(0.25f) * (num37 - cfAvg);
		}
		FH = hAvg;
		FD = dAvg;
		FMod = num36;
		FCf = cfAvg;
		FFlat = num17;
		float num38 = 0f;
		for (int num39 = bgSkip; num39 < fhN; num39++)
		{
			num38 += fastHist[(fhPos + fhN - 1 - num39 + fhN) % fhN];
		}
		num38 /= (float)(fhN - bgSkip);
		float num40 = num15 - Math.Max(num38, -50f);
		fastHist[fhPos] = num15;
		fhPos = (fhPos + 1) % fhN;
		FRise = num40;
		FTop = longLv;
		bool flag2 = num17 > 0.11f || (num18 > 0.55f && num20 < 0.97f && num17 > 0.02f);
		bool flag3 = num15 > longLv + 3f && num15 > -34f;
		float num41 = ((flag && flag3 && flag2) ? Clamp((num40 - 4f) / 4f, 0f, 1f) : 0f);
		if (num41 > impact)
		{
			impact = num41;
			impactHold = 0.12f;
		}
		else if (impactHold > 0f)
		{
			impactHold -= Dt;
		}
		else
		{
			impact += Coef((flag2 && num15 > longLv) ? 0.5f : 0.12f) * (num41 - impact);
		}
		if (num15 > -50f && impact < 0.3f)
		{
			longLv += Coef((num15 > longLv) ? 1f : 4f) * (num15 - longLv);
		}
		ImpactProb = impact;
		float num42 = 2f * (Math.Min(hAvg, 0.75f) - 0.6f) + 0.35f * (dAvg - 5f) + 0.35f * (num36 - 6.3f) + 2f * (cfAvg - 0.75f);
		float num43 = ((flag && num16 > -60f) ? (1f / (1f + (float)Math.Exp(-2.2f * num42))) : 0f);
		if (num16 < num29 - 22f)
		{
			num43 = Math.Min(num43, 0.3f);
		}
		pSpeech += Coef((num43 > pSpeech) ? 0.05f : 0.22f) * (num43 - pSpeech);
		SpeechProb = pSpeech;
		hang = ((pSpeech > 0.5f) ? 0.35f : Math.Max(0f, hang - Dt));
		double num44 = 0.0;
		double num45 = 0.0;
		double num46 = 0.0;
		float num47 = ((pSpeech > 0.5f) ? Coef(2.5f) : Coef(0.35f));
		for (int num48 = 0; num48 < K; num48++)
		{
			B[num48] += ((P[num48] < B[num48]) ? aB : num47) * (P[num48] - B[num48]);
			float val2 = Clamp((P[num48] - 1.2f * B[num48]) / (P[num48] + 1E-13f) * 1.6f, 0f, 1f);
			float num49 = Clamp(1.15f * (P[num48] - 1.5f * slow[num48]) / (P[num48] + 1E-13f), 0f, 1f) * impact;
			if (impact < 0.2f)
			{
				slow[num48] += Coef(0.4f) * (P[num48] - slow[num48]);
			}
			float num50 = pSpeech * band[num48] * cm[num48] * Math.Max(val2, 0.35f);
			num50 *= 1f - 0.85f * num49;
			S[num48] += smS * (num50 - S[num48]);
			E[num48] = ((num49 > E[num48]) ? num49 : (E[num48] + smE * (num49 - E[num48])));
			float num51 = 1f - S[num48];
			float num52 = E[num48] * num51;
			num44 += (double)(P[num48] * kw[num48] * S[num48]);
			num45 += (double)(P[num48] * kw[num48] * num52);
			num46 += (double)(P[num48] * kw[num48] * (num51 - num52));
		}
		float num53 = Db(num44);
		float num54 = Db(num45);
		float num55 = Db(num46);
		MeterS = num53;
		MeterE = num54;
		MeterM = num55;
		float num56 = Clamp(set.Strength / 100f, 0f, 1f);
		if (pSpeech > 0.6f && num53 > -52f && num53 > sLv - 22f)
		{
			if (!sInit)
			{
				sLv = num53;
				sInit = true;
			}
			sLv += Coef((num53 > sLv) ? 0.12f : 1f) * (num53 - sLv);
		}
		else if (pSpeech > 0.6f && num53 > -58f)
		{
			sLv += Coef(1.5f) * (num53 - sLv);
		}
		eLv = ((num54 > eLv) ? num54 : (eLv + Coef(0.18f) * (num54 - eLv)));
		if (num55 > -56f && impact < 0.5f)
		{
			if (!mInit)
			{
				mLv = num55;
				mInit = true;
			}
			mLv += Coef((num55 > mLv) ? 0.1f : 1.8f) * (num55 - mLv);
		}
		gS = Clamp(-20f - sLv, -24f, 18f);
		gE = Clamp(-22f - eLv, -34f, 3f);
		float val3 = Clamp(-22f - mLv, -24f, 12f);
		nAvg += Coef(0.4f) * (((flag && impact < 0.3f) ? num17 : nAvg) - nAvg);
		float num57 = (float)Smooth(0.08, 0.16, nAvg);
		float num58 = ((pSpeech > 0.5f) ? 0f : num57);
		val3 = Math.Min(val3, 12f - 10f * num57);
		if (num55 < -56f)
		{
			val3 = Math.Min(val3, 2f);
		}
		gM += ((val3 < gM) ? 0.5f : Coef(0.6f)) * (val3 - gM);
		float num59 = ((set.Duck && (pSpeech > 0.5f || hang > 0f)) ? (-9f * num56) : 0f);
		duck += Coef((num59 < duck) ? 0.08f : 0.45f) * (num59 - duck);
		float num60 = Lin(gS * num56);
		float num61 = Lin(gE * num56);
		float num62 = Lin(gM * num56);
		float num63 = Lin(duck);
		double num64 = 0.0;
		for (int num65 = 0; num65 < K; num65++)
		{
			float num66 = 1f - S[num65];
			float num67 = E[num65] * num66;
			float num68 = num66 - num67;
			float num69 = num60 * S[num65] + num61 * num67 + num62 * num63 * num68;
			G[num65] = num69;
			num64 += (double)(P[num65] * kw[num65] * num69 * num69);
		}
		float num70 = Db(num64);
		if (num70 > -50f)
		{
			tLv += Coef((num70 > tLv) ? 0.08f : 0.9f) * (num70 - tLv);
		}
		float num71 = 2f * Clamp((pSpeech - 0.3f) * 2.5f, 0f, 1f);
		float num72 = Clamp(-22f + num71 - tLv, -14f, 5f - 4f * num58);
		float num73 = num70 + num72 - (-22f + num71 + 3.5f);
		if (num73 > 0f)
		{
			num72 -= num73;
		}
		gT += ((num72 < gT) ? 1f : Coef(0.35f)) * (num72 - gT);
		float num74 = Lin(gT * num56);
		float num75 = set.Speech / 100f;
		float num76 = set.Impact / 100f;
		float num77 = set.Music / 100f;
		bool bypass = set.Bypass;
		// Итоговые усиления G[] всех полос: смесь речевого, «выстрельного» и
		// музыкального (ползунки пользователя); при Bypass все усиления = 1.
		for (int num78 = 0; num78 < K; num78++)
		{
			if (bypass)
			{
				G[num78] = 1f;
				continue;
			}
			float num79 = 1f - S[num78];
			float num80 = E[num78] * num79;
			float num81 = num79 - num80;
			G[num78] = num74 * (num60 * S[num78] * num75 + num61 * num80 * num76 + num62 * num63 * num81 * num77);
		}
	}
}
// Оркестратор аудио: фоновый поток Loop читает звук (системный process-
// loopback или loopback VB-CABLE), обрабатывает блоками и пишет на выход,
// управляя буферами и приоритетом потока.
public class Engine
{
	private int TargetFill = 1600;

	public bool Fast;

	private readonly Settings set;

	private Thread th;

	private volatile bool stop;

	public volatile string Error;

	public volatile bool Kernel;

	public volatile int Underruns;

	public volatile int Empty;

	public volatile int Drops;

	public volatile int MaxGapMs;

	public volatile int FillMs;

	public Processor Proc;

	public string InId;

	public string OutId;

	public bool Running
	{
		get
		{
			if (th != null && th.IsAlive)
			{
				return Error == null;
			}
			return false;
		}
	}

	[DllImport("winmm.dll")]
	private static extern int timeBeginPeriod(int ms);

	[DllImport("winmm.dll")]
	private static extern int timeEndPeriod(int ms);

	[DllImport("avrt.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr AvSetMmThreadCharacteristics(string task, ref int index);

	public Engine(Settings s)
	{
		set = s;
	}

	// Запуск обработки: создаёт Processor и запускает приоритетный аудио-поток Loop;
	// целевое заполнение буфера зависит от режима Fast.
	public void Start(string inId, string outId)
	{
		InId = inId;
		OutId = outId;
		Error = null;
		stop = false;
		Underruns = 0;
		Proc = new Processor(set, Fast);
		TargetFill = (Fast ? 960 : 1600);
		th = new Thread(Loop);
		th.IsBackground = true;
		th.Priority = ThreadPriority.Highest;
		th.SetApartmentState(ApartmentState.MTA);
		th.Start();
	}

	public void Stop()
	{
		stop = true;
		if (th != null)
		{
			th.Join(2000);
		}
		th = null;
	}

	// Аудио-цикл: пробует системный process-loopback (Kernel=true), при неудаче —
	// loopback VB-CABLE; читает, обрабатывает блоками Hop, буферизует и пишет на
	// выход с плавной ресинхронизацией скорости.
	private void Loop()
	{
		timeBeginPeriod(1);
		Stream stream = null;
		Stream stream2 = null;
		Stream stream3 = null;
		try
		{
			int index = 0;
			AvSetMmThreadCharacteristics("Pro Audio", ref index);
			stream = new Stream(InId, loopback: false, 200);
			try
			{
				stream2 = new Stream(Process.GetCurrentProcess().Id, 200);
				Kernel = true;
			}
			catch (Exception)
			{
				stream2 = new Stream(InId, loopback: true, 200);
				Kernel = false;
			}
			stream3 = new Stream(OutId, loopback: false, 120);
			float[] data = new float[stream.BufferFrames * 2];
			float[] buf = new float[9600];
			float[] array = new float[96000];
			int num = 0;
			float[] array2 = new float[Proc.H * 2];
			float[] array3 = new float[Proc.H * 2];
			float[] array4 = new float[96000];
			int num2 = 0;
			double num3 = 1.0;
			float[] array5 = new float[stream3.BufferFrames * 2];
			double num4 = TargetFill;
			bool flag = false;
			stream.Write(data, stream.BufferFrames);
			stream2.Start();
			stream.Start();
			stream3.Start();
			Stopwatch stopwatch = Stopwatch.StartNew();
			while (!stop)
			{
				int num5 = (int)stopwatch.ElapsedMilliseconds;
				stopwatch.Restart();
				if (flag && num5 > MaxGapMs)
				{
					MaxGapMs = num5;
				}
				int num6 = stream.BufferFrames - stream.Padding();
				if (num6 > 480)
				{
					stream.Write(data, num6);
				}
				int num7;
				while ((num7 = stream2.Read(ref buf)) > 0)
				{
					if ((num + num7) * 2 > array.Length)
					{
						num = 0;
					}
					Array.Copy(buf, 0, array, num * 2, num7 * 2);
					num += num7;
				}
				int num8 = 0;
				while (num - num8 >= Proc.H)
				{
					Array.Copy(array, num8 * 2, array2, 0, Proc.H * 2);
					num8 += Proc.H;
					Proc.Hop(array2, array3);
					if ((num2 + Proc.H) * 2 > array4.Length)
					{
						num2 = 0;
						num3 = 1.0;
					}
					Array.Copy(array3, 0, array4, num2 * 2, Proc.H * 2);
					num2 += Proc.H;
				}
				if (num8 > 0)
				{
					Array.Copy(array, num8 * 2, array, 0, (num - num8) * 2);
					num -= num8;
				}
				int num9 = stream3.Padding();
				int num10 = Math.Max(0, num2 - 3 - (int)num3);
				if (num9 == 0)
				{
					if (flag)
					{
						Empty++;
						if (num10 < 64)
						{
							Underruns++;
						}
					}
					if (num10 > 0)
					{
						int num11 = Math.Max(0, TargetFill - num10 - num);
						Array.Clear(array5, 0, num11 * 2);
						stream3.Write(array5, num11);
						num9 = num11;
						flag = true;
						num4 = TargetFill;
					}
				}
				int num12 = num9 + num10 + num;
				num4 += 0.004 * ((double)num12 - num4);
				FillMs = num12 / 48;
				if (num12 > TargetFill * 4)
				{
					Drops++;
					int val = num12 - TargetFill;
					val = Math.Min(val, num10);
					num3 += (double)val;
					num10 -= val;
					num4 = TargetFill;
				}
				double num13 = (num4 - (double)TargetFill) / (double)TargetFill;
				if (num13 > 1.0)
				{
					num13 = 1.0;
				}
				if (num13 < -1.0)
				{
					num13 = -1.0;
				}
				// Плавная ресинхронизация: отклонение num13 (заполнение буфера)
				// корректирует скорость чтения/записи, устраняя дрейф без щелчков.
				double num14 = 1.0 + num13 * 0.004;
				int num15 = Math.Min(2880, stream3.BufferFrames) - num9;
				int i;
				for (i = 0; i < num15; i++)
				{
					if ((int)num3 + 2 >= num2)
					{
						break;
					}
					int num16 = (int)num3;
					float num17 = (float)(num3 - (double)num16);
					for (int j = 0; j < 2; j++)
					{
						float num18 = array4[(num16 - 1) * 2 + j];
						float num19 = array4[num16 * 2 + j];
						float num20 = array4[(num16 + 1) * 2 + j];
						float num21 = array4[(num16 + 2) * 2 + j];
						float num22 = 0.5f * (num20 - num18);
						float num23 = num18 - 2.5f * num19 + 2f * num20 - 0.5f * num21;
						float num24 = 0.5f * (num21 - num18) + 1.5f * (num19 - num20);
						array5[i * 2 + j] = ((num24 * num17 + num23) * num17 + num22) * num17 + num19;
					}
					num3 += num14;
				}
				stream3.Write(array5, i);
				int num25 = Math.Min((int)num3 - 1, num2);
				if (num25 > 4096 || (num25 > 0 && num2 * 2 > array4.Length / 2))
				{
					Array.Copy(array4, num25 * 2, array4, 0, (num2 - num25) * 2);
					num2 -= num25;
					num3 -= (double)num25;
				}
				Thread.Sleep(3);
			}
		}
		catch (Exception ex2)
		{
			Error = ex2.Message;
		}
		finally
		{
			stream?.Dispose();
			stream2?.Dispose();
			stream3?.Dispose();
			timeEndPeriod(1);
		}
	}
}
// Маршрутизация звука: Take() делает VB-CABLE устройством по умолчанию
// (сохраняя исходный маршрут в restore.txt), Restore() возвращает всё как было.
public static class Route
{
	public static string DataDir => Dir;

	private static string Dir
	{
		get
		{
			string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
			string text = Path.Combine(folderPath, "Equilo");
			string text2 = Path.Combine(folderPath, "RovnyZvuk");
			if (!Directory.Exists(text) && Directory.Exists(text2))
			{
				try
				{
					Directory.Move(text2, text);
				}
				catch
				{
				}
			}
			Directory.CreateDirectory(text);
			return text;
		}
	}

	public static string SettingsFile => Path.Combine(Dir, "settings.txt");

	private static string Mark => Path.Combine(Dir, "restore.txt");

	// Делает виртуальное устройство (VB-CABLE) устройством по умолчанию: сохраняет
	// исходный маршрут, громкость и mute в restore.txt, копирует громкость с выхода
	// и переключает дефолт.
	public static void Take(string virtId, string outId)
	{
		if (!File.Exists(Mark))
		{
			File.WriteAllLines(Mark, new string[4]
			{
				outId,
				virtId,
				Audio.GetVolume(virtId).ToString(CultureInfo.InvariantCulture),
				Audio.GetMute(virtId) ? "1" : "0"
			});
		}
		else
		{
			string[] array = File.ReadAllLines(Mark);
			array[0] = outId;
			File.WriteAllLines(Mark, array);
		}
		Audio.SetVolume(virtId, Audio.GetVolume(outId));
		Audio.SetMute(virtId, Audio.GetMute(outId));
		Audio.SetDefault(virtId);
	}

	// Возвращает исходное устройство по умолчанию и громкость из restore.txt;
	// вызывается при выключении, удалении и процессом-наблюдателем при падении.
	public static void Restore()
	{
		if (!File.Exists(Mark))
		{
			return;
		}
		string[] array = File.ReadAllLines(Mark);
		AudioDevice audioDevice = Audio.Default();
		if (audioDevice == null || audioDevice.IsVirtual)
		{
			string text = null;
			foreach (AudioDevice item in Audio.Outputs())
			{
				if (item.Id == array[0])
				{
					text = item.Id;
					break;
				}
				if (text == null && !item.IsVirtual && !item.Skip)
				{
					text = item.Id;
				}
			}
			if (text != null)
			{
				Audio.SetDefault(text);
			}
		}
		try
		{
			Audio.SetVolume(array[1], float.Parse(array[2], CultureInfo.InvariantCulture));
			Audio.SetMute(array[1], array[3] == "1");
		}
		catch
		{
		}
		File.Delete(Mark);
	}
}
// Локализация RU/EN: словарь строк по ключам; язык выбирается по текущей
// культуре Windows.
public static class L
{
	public static bool En = !CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("ru", StringComparison.OrdinalIgnoreCase);

	private static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
	{
		{
			"app",
			new string[2] { "Equilo2", "Equilo2" }
		},
		{
			"on",
			new string[2] { "Включить", "Turn on" }
		},
		{
			"off",
			new string[2] { "Выключить", "Turn off" }
		},
		{
			"st.off",
			new string[2] { "Выключено", "Off" }
		},
		{
			"st.on",
			new string[2] { "Работает", "Working" }
		},
		{
			"title",
			new string[2] { "EQUILO", "EQUILO" }
		},
		{
			"st.hint",
			new string[2] { "Нажмите «Включить» и запустите фильм", "Press “Turn on” and start a movie" }
		},
		{
			"st.onhint",
			new string[2] { "Обрабатывается весь звук компьютера", "All computer sound is processed" }
		},
		{
			"st.bypass",
			new string[2] { "Исходный звук", "Original sound" }
		},
		{
			"st.err",
			new string[2] { "Выключено из-за ошибки: ", "Turned off because of an error: " }
		},
		{
			"now.silence",
			new string[2] { "Сейчас: тишина", "Now: silence" }
		},
		{
			"now.impact",
			new string[2] { "Сейчас: выстрел или удар", "Now: shot or hit" }
		},
		{
			"now.speech",
			new string[2] { "Сейчас: говорят", "Now: speech" }
		},
		{
			"now.music",
			new string[2] { "Сейчас: музыка или фон", "Now: music or background" }
		},
		{
			"p0",
			new string[2] { "Всё ровно, +10%", "All even, +10%" }
		},
		{
			"p1",
			new string[2] { "Речь чётче", "Clearer speech" }
		},
		{
			"p2",
			new string[2] { "Ночь", "Night" }
		},
		{
			"p3",
			new string[2] { "Без обработки", "Unprocessed" }
		},
		{
			"p0.tip",
			new string[2] { "Громкость одинаковая, всё кроме разговоров на 10% громче", "Same loudness, everything except speech 10% louder" }
		},
		{
			"p1.tip",
			new string[2] { "Разговоры громче, фон и выстрелы тише", "Speech louder, background and shots quieter" }
		},
		{
			"p2.tip",
			new string[2] { "Тихие выстрелы и музыка, речь хорошо слышно", "Quiet shots and music, speech is easy to hear" }
		},
		{
			"p3.tip",
			new string[2] { "Звук как в исходном фильме", "Sound as in the original movie" }
		},
		{
			"s.speech",
			new string[2] { "Разговоры", "Speech" }
		},
		{
			"s.impact",
			new string[2] { "Выстрелы и взрывы", "Shots and explosions" }
		},
		{
			"s.music",
			new string[2] { "Музыка и фон", "Music and background" }
		},
		{
			"s.level",
			new string[2] { "Выравнивание", "Leveling" }
		},
		{
			"s.level.hint",
			new string[2] { "0% — как в фильме, 100% — всё одинаково", "0% — as in the movie, 100% — all equal" }
		},
		{
			"s.volume",
			new string[2] { "Общая громкость", "Master volume" }
		},
		{
			"duck",
			new string[2] { "Приглушать музыку и фон, пока говорят", "Lower music and background while people speak" }
		},
		{
			"cmp",
			new string[2] { "Послушать исходный звук", "Listen to the original sound" }
		},
		{
			"cmp.back",
			new string[2] { "Вернуть обработку", "Back to processed sound" }
		},
		{
			"out",
			new string[2] { "Куда выводить звук", "Output device" }
		},
		{
			"foot",
			new string[2] { "Двойной щелчок по ползунку — вернуть 100%. Звук запаздывает примерно на 0,1 с; в VLC это исправляют клавиши J и K. Крестик прячет окно в значок у часов.", "Double-click a slider to reset it to 100%. Sound is delayed by about 0.1 s; in VLC fix it with the J and K keys. The close button hides the window to the icon near the clock." }
		},
		{
			"m.prog",
			new string[2] { "Программа", "Program" }
		},
		{
			"m.autostart",
			new string[2] { "Запускать вместе с Windows", "Start with Windows" }
		},
		{
			"m.autoon",
			new string[2] { "Включать при запуске", "Turn on at startup" }
		},
		{
			"m.hide",
			new string[2] { "Спрятать в значок у часов", "Hide to the icon near the clock" }
		},
		{
			"m.exit",
			new string[2] { "Выход", "Exit" }
		},
		{
			"m.lang",
			new string[2] { "Язык", "Language" }
		},
		{
			"m.help",
			new string[2] { "Справка", "Help" }
		},
		{
			"m.howto",
			new string[2] { "Как пользоваться", "How to use" }
		},
		{
			"m.cable",
			new string[2] { "Установить VB-CABLE", "Install VB-CABLE" }
		},
		{
			"m.uninstall",
			new string[2] { "Удалить программу…", "Uninstall…" }
		},
		{
			"m.about",
			new string[2] { "О программе", "About" }
		},
		{
			"m.open",
			new string[2] { "Открыть", "Open" }
		},
		{
			"howto",
			new string[2] { "1. Нажмите «Включить» и запустите фильм в любом плеере или браузере.\n2. Ползунки: 100% — громкость речи. Выстрелы и музыка по умолчанию на 10% громче.\n3. «Выравнивание» 0% — звук как в фильме, 100% — всё одинаково громко.\n4. «Послушать исходный звук» — сравнить.\n5. Крестик прячет окно в значок у часов, программа продолжает работать. Совсем закрыть — «Программа → Выход».\n\nЗвук всех программ идёт через виртуальное устройство VB-CABLE, Equilo обрабатывает его и выводит в выбранные динамики или наушники.", "1. Press “Turn on” and start a movie in any player or browser.\n2. Sliders: 100% = speech loudness. Shots and music are 10% louder by default.\n3. “Leveling” 0% = sound as in the movie, 100% = everything equally loud.\n4. “Listen to the original sound” to compare.\n5. The close button hides the window to the icon near the clock; the program keeps working. To quit use “Program → Exit”.\n\nAll sound goes through the VB-CABLE virtual device; Equilo processes it and plays it on the chosen speakers or headphones." }
		},
		{
			"about",
			new string[2] { "Equilo {0}\nВыравнивает громкость фильмов: разговоры, выстрелы, музыка.\n\nВиртуальное устройство: VB-CABLE от VB-Audio (www.vb-cable.com) — бесплатная программа с добровольной оплатой (donationware). Если она вам полезна, поддержите автора на сайте.", "Equilo {0}\nEvens out movie loudness: speech, shots, music.\n\nVirtual device: VB-CABLE by VB-Audio (www.vb-cable.com) — donationware. If you find it useful, please support the author on the website." }
		},
		{
			"tray.hint",
			new string[2] { "Программа работает дальше. Значок — у часов; щёлкните его, чтобы открыть окно.", "The program keeps working. Click the icon near the clock to open the window." }
		},
		{
			"need.cable",
			new string[2] { "Для работы нужно виртуальное звуковое устройство VB-CABLE (бесплатное, от VB-Audio).\n\nСкачать с официального сайта и установить сейчас? Windows спросит разрешение.", "Equilo needs the VB-CABLE virtual sound device (free, by VB-Audio).\n\nDownload it from the official site and install now? Windows will ask for permission." }
		},
		{
			"no.out",
			new string[2] { "Не найдены динамики или наушники.", "No speakers or headphones found." }
		},
		{
			"fail.on",
			new string[2] { "Не получилось включить: ", "Could not turn on: " }
		},
		{
			"un.ask",
			new string[2] { "Удалить Equilo с этого компьютера?", "Remove Equilo from this computer?" }
		},
		{
			"un.cable",
			new string[2] { "Удалить и VB-CABLE (он может быть нужен другим программам)", "Also remove VB-CABLE (other programs may use it)" }
		},
		{
			"un.done",
			new string[2] { "Программа удалена.", "Equilo has been removed." }
		},
		{
			"un.reboot",
			new string[2] { "VB-CABLE удалён. Перезагрузите компьютер, чтобы завершить удаление.", "VB-CABLE removed. Restart the computer to finish." }
		},
		{
			"theme",
			new string[2] { "Тема", "Theme" }
		},
		{
			"th.dark",
			new string[2] { "Тёмная", "Dark" }
		},
		{
			"th.light",
			new string[2] { "Светлая", "Light" }
		},
		{
			"th.auto",
			new string[2] { "Как в системе", "As Windows" }
		},
		{
			"modes",
			new string[2] { "Режимы", "Modes" }
		},
		{
			"g.movie",
			new string[2] { "Кино", "Movies" }
		},
		{
			"g.other",
			new string[2] { "Другое", "Other" }
		},
		{
			"night",
			new string[2] { "Ночью тише", "Quieter at night" }
		},
		{
			"night.tip",
			new string[2] { "Выстрелы и музыка тише, работает поверх любого режима", "Shots and music quieter, works on top of any mode" }
		},
		{
			"mode.universal",
			new string[2] { "Универсальный", "Universal" }
		},
		{
			"mode.action",
			new string[2] { "Боевик", "Action" }
		},
		{
			"mode.comedy",
			new string[2] { "Комедия", "Comedy" }
		},
		{
			"mode.drama",
			new string[2] { "Мелодрама", "Drama" }
		},
		{
			"mode.musical",
			new string[2] { "Мюзикл", "Musical" }
		},
		{
			"mode.horror",
			new string[2] { "Ужасы", "Horror" }
		},
		{
			"mode.cartoon",
			new string[2] { "Мультфильм", "Cartoon" }
		},
		{
			"mode.sport",
			new string[2] { "Спорт", "Sports" }
		},
		{
			"mode.games",
			new string[2] { "Игры", "Games" }
		},
		{
			"mode.news",
			new string[2] { "Новости и видео", "News and video" }
		},
		{
			"mode.custom",
			new string[2] { "Свой", "Custom" }
		},
		{
			"mode.universal.tip",
			new string[2] { "Всё ровно, всё кроме разговоров на 10% громче", "All even, everything except speech 10% louder" }
		},
		{
			"mode.action.tip",
			new string[2] { "Взрывы не оглушают, речь слышно", "Explosions don't deafen, speech stays clear" }
		},
		{
			"mode.comedy.tip",
			new string[2] { "Главное — реплики и шутки", "Lines and jokes come first" }
		},
		{
			"mode.drama.tip",
			new string[2] { "Тихие сцены остаются тихими, музыка важна", "Quiet scenes stay quiet, music matters" }
		},
		{
			"mode.musical.tip",
			new string[2] { "Песни не глушатся, динамика сохранена", "Songs aren't lowered, dynamics kept" }
		},
		{
			"mode.horror.tip",
			new string[2] { "Напряжение остаётся, но без резких скачков", "Tension stays, without sudden jumps" }
		},
		{
			"mode.cartoon.tip",
			new string[2] { "Мягко, без громких пиков", "Soft, without loud peaks" }
		},
		{
			"mode.sport.tip",
			new string[2] { "Комментатор поверх шума стадиона", "Commentator above the stadium noise" }
		},
		{
			"mode.games.tip",
			new string[2] { "Быстрая обработка: задержка около 0,06 с вместо 0,1 с. Шаги и голоса слышно, выстрелы мягче", "Fast processing: about 0.06 s delay instead of 0.1 s. Steps and voices audible, shots softer" }
		},
		{
			"mode.news.tip",
			new string[2] { "Голос всегда на первом плане", "Voice always in front" }
		},
		{
			"mode.custom.tip",
			new string[2] { "Ваши настройки — включается сам, когда двигаете ползунки", "Your settings — selected automatically when you move sliders" }
		},
		{
			"i.title",
			new string[2] { "Установка Equilo", "Equilo setup" }
		},
		{
			"i.text",
			new string[2] { "Программа выравнивает громкость фильмов и даёт отдельные ползунки для разговоров, выстрелов и музыки.\n\nБудет сделано:\n• программа скопируется в вашу папку программ (права администратора не нужны);\n• появятся ярлыки и пункт удаления в «Параметры → Приложения»;\n• с официального сайта vb-audio.com скачается и установится виртуальное звуковое устройство VB-CABLE (≈1,3 МБ). Windows спросит разрешение на установку драйвера. VB-CABLE — бесплатная программа с добровольной оплатой (www.vb-cable.com).", "Equilo evens out movie loudness and gives separate sliders for speech, shots and music.\n\nSetup will:\n• copy the program to your programs folder (no administrator rights needed);\n• create shortcuts and an entry in Settings → Apps;\n• download the VB-CABLE virtual sound device from the official vb-audio.com site (≈1.3 MB) and install it. Windows will ask permission to install the driver. VB-CABLE is donationware (www.vb-cable.com)." }
		},
		{
			"i.desk",
			new string[2] { "Ярлык на рабочем столе", "Desktop shortcut" }
		},
		{
			"i.auto",
			new string[2] { "Запускать вместе с Windows", "Start with Windows" }
		},
		{
			"i.go",
			new string[2] { "Установить", "Install" }
		},
		{
			"i.update",
			new string[2] { "Обновить", "Update" }
		},
		{
			"i.run",
			new string[2] { "Запустить", "Launch" }
		},
		{
			"i.close",
			new string[2] { "Закрыть", "Close" }
		},
		{
			"i.copy",
			new string[2] { "Копирую программу…", "Copying the program…" }
		},
		{
			"i.has",
			new string[2] { "VB-CABLE уже установлен.", "VB-CABLE is already installed." }
		},
		{
			"i.dl",
			new string[2] { "Скачиваю VB-CABLE с vb-audio.com…", "Downloading VB-CABLE from vb-audio.com…" }
		},
		{
			"i.sign",
			new string[2] { "Проверяю цифровую подпись…", "Checking the digital signature…" }
		},
		{
			"i.drv",
			new string[2] { "Устанавливаю драйвер — подтвердите в окне Windows…", "Installing the driver — confirm in the Windows window…" }
		},
		{
			"i.wait",
			new string[2] { "Жду появления устройства…", "Waiting for the device…" }
		},
		{
			"i.ok",
			new string[2] { "Готово! Equilo установлен.", "Done! Equilo is installed." }
		},
		{
			"i.reboot",
			new string[2] { "Готово. Чтобы VB-CABLE заработал, перезагрузите компьютер — программа запустится сама.", "Done. Restart the computer so VB-CABLE starts working — the program will start by itself." }
		},
		{
			"i.cancel",
			new string[2] { "Установка драйвера отменена. Её можно повторить из меню «Справка → Установить VB-CABLE».", "Driver installation was cancelled. You can repeat it from Help → Install VB-CABLE." }
		},
		{
			"i.neterr",
			new string[2] { "Не удалось скачать VB-CABLE: {0}\nСкачайте его вручную с www.vb-cable.com и запустите установку от имени администратора.", "Could not download VB-CABLE: {0}\nDownload it manually from www.vb-cable.com and run its setup as administrator." }
		},
		{
			"i.signerr",
			new string[2] { "Подпись скачанного файла не подтверждена — установка остановлена из соображений безопасности.", "The downloaded file's signature could not be verified — setup stopped for safety." }
		},
		{
			"i.err",
			new string[2] { "Ошибка: ", "Error: " }
		},
		{
			"i.old",
			new string[2] { "Нужна Windows 10 версии 2004 или новее.", "Windows 10 version 2004 or newer is required." }
		}
	};

	public static event EventHandler Changed;

	public static void Set(bool en)
	{
		En = en;
		if (Changed != null)
		{
			Changed(null, EventArgs.Empty);
		}
	}

	// Строка по ключу: [0] — русский, [1] — английский (зависит от L.En).
	public static string S(string key)
	{
		if (!T.TryGetValue(key, out var value))
		{
			return key;
		}
		return value[En ? 1 : 0];
	}

	public static string F(string key, params object[] a)
	{
		return string.Format(S(key), a);
	}
}
// Установка и удаление: копирование exe в %LocalAppData%\Programs\Equilo,
// ярлыки, реестр (Uninstall + автозапуск), установка VB-CABLE с проверкой
// цифровой подписи, самоудаление папки при uninstall.
public static class Setup
{
	// Итог установки VB-CABLE: Ok — установлено, Reboot — нужна перезагрузка,
	// Cancelled — пользователь отменил (UAC).
	public enum CableResult
	{
		Ok,
		Reboot,
		Cancelled
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	// Структура WINTRUST_FILE_INFO: путь к проверяемому файлу.
	private struct WinTrustFileInfo
	{
		public int cbStruct;

		public string path;

		public IntPtr hFile;

		public IntPtr guid;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	// Структура WINTRUST_DATA: параметры вызова WinVerifyTrust (проверка
	// цифровой подписи файла).
	private struct WinTrustData
	{
		public int cbStruct;

		public IntPtr policy;

		public IntPtr sip;

		public int ui;

		public int revoke;

		public int choice;

		public IntPtr file;

		public int action;

		public IntPtr state;

		public IntPtr url;

		public int prov;

		public int ctx;

		public IntPtr sig;
	}

	public const string Version = "1.3.0";

	private const string Key = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Equilo";

	private const string OldKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\RovnyZvuk";

	private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private static string IconFile;

	public static string Dir
	{
		get
		{
			string environmentVariable = Environment.GetEnvironmentVariable("RZ_ROOT");
			return environmentVariable ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs\\Equilo");
		}
	}

	private static string OldDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs\\RovnyZvuk");

	public static bool OldInstalled
	{
		get
		{
			if (!Test)
			{
				return File.Exists(Path.Combine(OldDir, "RovnyZvuk.exe"));
			}
			return false;
		}
	}

	public static string Exe => Path.Combine(Dir, "Equilo2.exe");

	public static string Self => Assembly.GetExecutingAssembly().Location;

	public static bool IsInstalledCopy => string.Equals(Path.GetFullPath(Self), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase);

	public static bool Installed => File.Exists(Exe);

	private static bool Test => Environment.GetEnvironmentVariable("RZ_ROOT") != null;

	private static string Desktop => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

	private static string Menu => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Equilo2.lnk");

	private static string DeskLink => Path.Combine(Test ? Dir : Desktop, "Equilo2.lnk");

	private static string OldMenu => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Ровный звук.lnk");

	private static string OldDeskLink => Path.Combine(Desktop, "Ровный звук.lnk");

	public static bool WantDesktop
	{
		get
		{
			if (!Installed && !OldInstalled)
			{
				return true;
			}
			if (!File.Exists(DeskLink))
			{
				if (!Test)
				{
					return File.Exists(OldDeskLink);
				}
				return false;
			}
			return true;
		}
	}

	public static bool WantAutostart
	{
		get
		{
			if (!Installed && !OldInstalled)
			{
				return true;
			}
			if (!Autostart)
			{
				return OldAutostart;
			}
			return true;
		}
	}

	private static bool OldAutostart
	{
		get
		{
			if (Test)
			{
				return false;
			}
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
			return registryKey != null && registryKey.GetValue("RovnyZvuk") != null;
		}
	}

	public static bool WinOk
	{
		get
		{
			try
			{
				using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion");
				return int.Parse((string)registryKey.GetValue("CurrentBuildNumber")) >= 19041;
			}
			catch
			{
				return true;
			}
		}
	}

	// Автозапуск вместе с Windows: значение «Equilo» в HKCU\...\Run, команда
	// «Equilo.exe --tray».
	public static bool Autostart
	{
		get
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
			return registryKey != null && registryKey.GetValue("Equilo2") != null;
		}
		set
		{
			if (Test)
			{
				return;
			}
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
			if (value)
			{
				registryKey.SetValue("Equilo2", "\"" + Exe + "\" --tray");
			}
			else
			{
				registryKey.DeleteValue("Equilo2", throwOnMissingValue: false);
			}
		}
	}

	private static string CableDir => Path.Combine(Dir, "cable");

	public static void QuitRunning()
	{
		string[] array = new string[2] { "Equilo.quit", "RovnyZvuk.quit" };
		foreach (string name in array)
		{
			try
			{
				using EventWaitHandle eventWaitHandle = EventWaitHandle.OpenExisting(name);
				eventWaitHandle.Set();
			}
			catch
			{
			}
		}
		for (int j = 0; j < 50; j++)
		{
			bool flag = false;
			string[] array2 = new string[3] { "Equilo2", "Equilo", "RovnyZvuk" };
			foreach (string processName in array2)
			{
				Process[] processesByName = Process.GetProcessesByName(processName);
				foreach (Process process in processesByName)
				{
					if (process.Id != Process.GetCurrentProcess().Id)
					{
						flag = true;
					}
				}
			}
			if (!flag)
			{
				break;
			}
			Thread.Sleep(100);
		}
	}

	// Установка: останавливает запущенные копии, копирует exe в
	// %LocalAppData%\Programs\Equilo, создаёт ярлыки, пишет запись Uninstall в реестре
	// и настраивает автозапуск.
	public static void CopyProgram(bool desk, bool auto)
	{
		QuitRunning();
		Directory.CreateDirectory(Dir);
		if (!IsInstalledCopy)
		{
			int num = 0;
			while (true)
			{
				try
				{
					File.Copy(Self, Exe, overwrite: true);
				}
				catch (IOException)
				{
					if (num > 30)
					{
						throw;
					}
					Thread.Sleep(200);
					goto IL_003f;
				}
				break;
				IL_003f:
				num++;
			}
		}
		WriteIcon();
		Link(Test ? Path.Combine(Dir, "menu.lnk") : Menu);
		if (desk)
		{
			Link(DeskLink);
		}
		else if (File.Exists(DeskLink))
		{
			File.Delete(DeskLink);
		}
		if (!Test)
		{
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Equilo");
			registryKey.SetValue("DisplayName", L.S("app"));
			registryKey.SetValue("DisplayVersion", "1.3.0");
			registryKey.SetValue("Publisher", L.S("app"));
			registryKey.SetValue("DisplayIcon", IconFile ?? Exe);
			registryKey.SetValue("InstallLocation", Dir);
			registryKey.SetValue("UninstallString", "\"" + Exe + "\" --uninstall");
			registryKey.SetValue("NoModify", 1);
			registryKey.SetValue("NoRepair", 1);
			registryKey.SetValue("EstimatedSize", 200);
		}
		Autostart = auto;
		RemoveOld();
	}

	private static void RemoveOld()
	{
		if (Test)
		{
			return;
		}
		string[] array = new string[2] { OldMenu, OldDeskLink };
		foreach (string path in array)
		{
			try
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			catch
			{
			}
		}
		try
		{
			Registry.CurrentUser.DeleteSubKeyTree("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\RovnyZvuk", throwOnMissingSubKey: false);
		}
		catch
		{
		}
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", writable: true);
			registryKey?.DeleteValue("RovnyZvuk", throwOnMissingValue: false);
		}
		catch
		{
		}
		if (!Directory.Exists(OldDir))
		{
			return;
		}
		string text = Path.Combine(OldDir, "cable");
		if (Directory.Exists(text) && !Directory.Exists(CableDir))
		{
			try
			{
				Directory.Move(text, CableDir);
			}
			catch
			{
			}
		}
		try
		{
			Directory.Delete(OldDir, recursive: true);
		}
		catch
		{
		}
	}

	private static void WriteIcon()
	{
		try
		{
			byte[] array;
			using (System.IO.Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
			{
				if (stream == null)
				{
					return;
				}
				array = new byte[stream.Length];
				// ИСПРАВЛЕНО (Астра, облачное ревью): читаем весь поток циклом —
				// один вызов Stream.Read может заполнить буфер не полностью.
				int filled = 0;
				while (filled < array.Length)
				{
					int read = stream.Read(array, filled, array.Length - filled);
					if (read <= 0)
					{
						break;
					}
					filled += read;
				}
			}
			string text;
			using (SHA1 sHA = SHA1.Create())
			{
				text = BitConverter.ToString(sHA.ComputeHash(array)).Replace("-", "").Substring(0, 8)
					.ToLowerInvariant();
			}
			string text2 = Path.Combine(Dir, "icon-" + text + ".ico");
			if (!File.Exists(text2))
			{
				File.WriteAllBytes(text2, array);
			}
			string[] files = Directory.GetFiles(Dir, "icon-*.ico");
			foreach (string text3 in files)
			{
				if (!string.Equals(text3, text2, StringComparison.OrdinalIgnoreCase))
				{
					try
					{
						File.Delete(text3);
					}
					catch
					{
					}
				}
			}
			IconFile = text2;
		}
		catch
		{
			IconFile = null;
		}
	}

	private static void Link(string file)
	{
		Type typeFromProgID = Type.GetTypeFromProgID("WScript.Shell");
		object obj = Activator.CreateInstance(typeFromProgID);
		object obj2 = typeFromProgID.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, obj, new object[1] { file });
		Type type = obj2.GetType();
		type.InvokeMember("TargetPath", BindingFlags.SetProperty, null, obj2, new object[1] { Exe });
		type.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, obj2, new object[1] { Dir });
		type.InvokeMember("Description", BindingFlags.SetProperty, null, obj2, new object[1] { L.S("app") });
		if (IconFile != null)
		{
			type.InvokeMember("IconLocation", BindingFlags.SetProperty, null, obj2, new object[1] { IconFile + ",0" });
		}
		type.InvokeMember("Save", BindingFlags.InvokeMethod, null, obj2, null);
		Marshal.ReleaseComObject(obj2);
		Marshal.ReleaseComObject(obj);
	}

	// Есть ли в системе виртуальное устройство вывода (VB-CABLE и подобное)?
	public static bool HasCable()
	{
		foreach (AudioDevice item in Audio.Outputs())
		{
			if (item.IsVirtual)
			{
				return true;
			}
		}
		return false;
	}

	// Установка VB-CABLE: скачивает драйвер-пак с vb-audio.com (строго TLS 1.2),
	// проверяет цифровую подпись установщика и запускает его с правами администратора;
	// ждёт появления устройства до ~15 секунд.
	public static CableResult InstallCable(Action<string> say)
	{
		ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
		say(L.S("i.dl"));
		string text = Path.Combine(Path.GetTempPath(), "Equilo-" + Guid.NewGuid().ToString("N").Substring(0, 8));
		Directory.CreateDirectory(text);
		string text2 = Path.Combine(text, "cable.zip");
		Exception ex = null;
		bool flag = false;
		using (WebClient webClient = new WebClient())
		{
			webClient.Headers[HttpRequestHeader.UserAgent] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) EvenSound/1.3.0";
			string[] array = CableUrls(webClient);
			foreach (string address in array)
			{
				try
				{
					webClient.DownloadFile(address, text2);
					if (new FileInfo(text2).Length > 100000)
					{
						flag = true;
						break;
					}
				}
				catch (Exception ex2)
				{
					ex = ex2;
				}
			}
		}
		if (!flag)
		{
			throw new Exception(L.F("i.neterr", (ex != null) ? ex.Message : "?"));
		}
		if (Directory.Exists(CableDir))
		{
			Directory.Delete(CableDir, recursive: true);
		}
		ZipFile.ExtractToDirectory(text2, CableDir);
		try
		{
			Directory.Delete(text, recursive: true);
		}
		catch
		{
		}
		string text3 = FindSetup(CableDir);
		if (text3 == null)
		{
			throw new Exception("VB-CABLE: setup not found");
		}
		say(L.S("i.sign"));
		if (!SignedByVbAudio(text3))
		{
			try
			{
				Directory.Delete(CableDir, recursive: true);
			}
			catch
			{
			}
			throw new Exception(L.S("i.signerr"));
		}
		say(L.S("i.drv"));
		if (!RunElevated(text3, "-i -h"))
		{
			return CableResult.Cancelled;
		}
		say(L.S("i.wait"));
		for (int j = 0; j < 30; j++)
		{
			if (HasCable())
			{
				return CableResult.Ok;
			}
			Thread.Sleep(500);
		}
		return CableResult.Reboot;
	}

	public static bool UninstallCable()
	{
		string text = (Directory.Exists(CableDir) ? FindSetup(CableDir) : null);
		if (text == null || !SignedByVbAudio(text))
		{
			return false;
		}
		return RunElevated(text, "-u -h");
	}

	private static string[] CableUrls(WebClient w)
	{
		List<string> list = new List<string>();
		try
		{
			string input = w.DownloadString("https://vb-audio.com/Cable/");
			int num = -1;
			string text = null;
			foreach (Match item in Regex.Matches(input, "https://download\\.vb-audio\\.com/Download_CABLE/VBCABLE_Driver_Pack(\\d+)\\.zip"))
			{
				int num2 = int.Parse(item.Groups[1].Value);
				if (num2 > num)
				{
					num = num2;
					text = item.Value;
				}
			}
			if (text != null)
			{
				list.Add(text);
			}
		}
		catch
		{
		}
		string[] array = new string[3] { "46", "45", "43" };
		foreach (string text2 in array)
		{
			list.Add("https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack" + text2 + ".zip");
		}
		return list.ToArray();
	}

	private static string FindSetup(string dir)
	{
		string text = (Environment.GetEnvironmentVariable("PROCESSOR_ARCHITEW6432") ?? Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE") ?? "").ToUpperInvariant();
		string text2;
		if (text == "ARM64")
		{
			text2 = "arm64";
		}
		else
		{
			text2 = (Environment.Is64BitOperatingSystem ? "x64" : "");
		}
		string text3 = null;
		string text4 = null;
		string[] files = Directory.GetFiles(dir, "*.exe", SearchOption.AllDirectories);
		foreach (string text5 in files)
		{
			string text6 = Path.GetFileNameWithoutExtension(text5).ToLowerInvariant();
			if (text6.Contains("setup"))
			{
				if (text2 != "" && text6.Contains(text2))
				{
					return text5;
				}
				if (!text6.Contains("x64") && !text6.Contains("arm64"))
				{
					text4 = text5;
				}
				text3 = text5;
			}
		}
		string text7;
		if (!(text2 == ""))
		{
			text7 = text4;
			if (text7 == null)
			{
				return text3;
			}
		}
		else
		{
			text7 = text4 ?? text3;
		}
		return text7;
	}

	private static bool RunElevated(string file, string args)
	{
		ProcessStartInfo processStartInfo = new ProcessStartInfo(file, args);
		processStartInfo.Verb = "runas";
		processStartInfo.UseShellExecute = true;
		processStartInfo.WorkingDirectory = Path.GetDirectoryName(file);
		try
		{
			using (Process process = Process.Start(processStartInfo))
			{
				process.WaitForExit(300000);
			}
			return true;
		}
		catch (Win32Exception ex)
		{
			if (ex.NativeErrorCode == 1223)
			{
				return false;
			}
			throw;
		}
	}

	[DllImport("wintrust.dll", CharSet = CharSet.Unicode)]
	private static extern int WinVerifyTrust(IntPtr hwnd, ref Guid action, ref WinTrustData data);

	// Проверка подписи файла: WinVerifyTrust (WINTRUST_ACTION_GENERIC_VERIFY_V2) +
	// subject сертификата должен содержать burel/vb-audio.
	public static bool SignedByVbAudio(string file)
	{
		WinTrustFileInfo structure = default;
		structure.cbStruct = Marshal.SizeOf(structure);
		structure.path = file;
		IntPtr intPtr = Marshal.AllocHGlobal(structure.cbStruct);
		Marshal.StructureToPtr(structure, intPtr, fDeleteOld: false);
		WinTrustData data = default;
		data.cbStruct = Marshal.SizeOf(data);
		data.ui = 2;
		data.choice = 1;
		data.file = intPtr;
		data.action = 1;
		data.prov = 16;
		Guid action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
		int num;
		try
		{
			// WinVerifyTrust (WINTRUST_ACTION_GENERIC_VERIFY_V2): проверка цифровой
			// подписи; ненулевой HRESULT = подпись недействительна.
			num = WinVerifyTrust(IntPtr.Zero, ref action, ref data);
			data.action = 2;
			WinVerifyTrust(IntPtr.Zero, ref action, ref data);
		}
		finally
		{
			Marshal.FreeHGlobal(intPtr);
		}
		if (num != 0)
		{
			return false;
		}
		try
		{
			string text = X509Certificate.CreateFromSignedFile(file).Subject.ToLowerInvariant();
			return text.Contains("burel") || text.Contains("vb-audio") || text.Contains("vb audio");
		}
		catch
		{
			return false;
		}
	}

	// Полное удаление: восстановление маршрута звука, удаление ярлыков, автозапуска и
	// записи Uninstall, затем самоудаление папки через cmd с задержкой (ping -n 3),
	// чтобы процесс успел завершиться.
	public static void Uninstall()
	{
		try
		{
			Route.Restore();
		}
		catch
		{
		}
		try
		{
			AudioDevice audioDevice = Audio.Default();
			if (audioDevice != null && audioDevice.IsVirtual)
			{
				foreach (AudioDevice item in Audio.Outputs())
				{
					if (!item.IsVirtual && !item.Skip)
					{
						Audio.SetDefault(item.Id);
						break;
					}
				}
			}
		}
		catch
		{
		}
		Autostart = false;
		string[] array = new string[2]
		{
			Test ? Path.Combine(Dir, "menu.lnk") : Menu,
			DeskLink
		};
		foreach (string path in array)
		{
			try
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			catch
			{
			}
		}
		if (!Test)
		{
			try
			{
				Registry.CurrentUser.DeleteSubKeyTree("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Equilo", throwOnMissingSubKey: false);
			}
			catch
			{
			}
		}
		try
		{
			Directory.Delete(Route.DataDir, recursive: true);
		}
		catch
		{
		}
		ProcessStartInfo processStartInfo = new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + Dir + "\"");
		processStartInfo.CreateNoWindow = true;
		processStartInfo.UseShellExecute = false;
		processStartInfo.WorkingDirectory = Path.GetTempPath();
		Process.Start(processStartInfo);
	}
}
// Тема интерфейса: палитры (светлая/тёмная — автоматически по AppsUseLightTheme
// из реестра), шрифты, масштаб DPI, иконка приложения.
internal static class Theme
{
	public static Color Back;

	public static Color Card;

	public static Color Line;

	public static Color Text;

	public static Color Dim;

	public static Color Accent;

	public static Color OnAccent;

	public static Color Speech;

	public static Color Impact;

	public static Color Music;

	public static Color Gray;

	public static Color MeterBg;

	public static Color Thumb;

	public static Color Warn;

	public static string Mode;

	public static bool Dark;

	public static float K;

	private static string family;

	public static Icon AppIcon;

	public static bool SystemDark
	{
		get
		{
			try
			{
				using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize");
				object obj = registryKey?.GetValue("AppsUseLightTheme");
				return obj is int && (int)obj == 0;
			}
			catch
			{
				return false;
			}
		}
	}

	public static event EventHandler Changed;

	static Theme()
	{
		Mode = "auto";
		K = 1f;
		Apply();
	}

	public static void Set(string mode)
	{
		Mode = mode;
		Apply();
	}

	public static void Apply()
	{
		if (Dark = Mode == "dark" || (Mode != "light" && SystemDark))
		{
			Back = Color.FromArgb(30, 30, 30);
			Card = Back;
			Line = Color.FromArgb(58, 58, 58);
			Text = Color.FromArgb(245, 245, 245);
			Dim = Color.FromArgb(168, 168, 168);
			Accent = Color.FromArgb(204, 255, 0);
			OnAccent = Color.FromArgb(17, 17, 17);
			Speech = (Impact = (Music = (Gray = Accent)));
			MeterBg = Color.FromArgb(58, 58, 58);
			Thumb = Color.White;
			Warn = Color.FromArgb(61, 74, 0);
		}
		else
		{
			Back = Color.White;
			Card = Back;
			Line = Color.FromArgb(217, 217, 217);
			Text = Color.FromArgb(17, 17, 17);
			Dim = Color.FromArgb(102, 102, 102);
			Accent = Color.FromArgb(204, 255, 0);
			OnAccent = Color.FromArgb(17, 17, 17);
			Speech = (Impact = (Music = (Gray = Color.FromArgb(184, 230, 0))));
			MeterBg = Color.FromArgb(230, 230, 230);
			Thumb = Color.FromArgb(17, 17, 17);
			Warn = Color.FromArgb(238, 255, 179);
		}
		if (Changed != null)
		{
			Changed(null, EventArgs.Empty);
		}
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);

	public static void TitleBar(Form f)
	{
		if (!f.IsHandleCreated)
		{
			return;
		}
		int v = (Dark ? 1 : 0);
		try
		{
			if (DwmSetWindowAttribute(f.Handle, 20, ref v, 4) != 0)
			{
				DwmSetWindowAttribute(f.Handle, 19, ref v, 4);
			}
		}
		catch
		{
		}
	}

	public static void Paint(Control root)
	{
		foreach (Control control in root.Controls)
		{
			string text = control.Tag as string;
			if (control is Slider || control is Pill)
			{
				control.Invalidate();
			}
			else if (control is Chip)
			{
				((Chip)control).Selected = ((Chip)control).Selected;
			}
			else if (control is Button)
			{
				Button button = (Button)control;
				if (text == "accent")
				{
					button.BackColor = Accent;
					button.ForeColor = OnAccent;
					button.FlatAppearance.BorderColor = Accent;
				}
				else if (text != "danger")
				{
					button.BackColor = Card;
					button.ForeColor = Text;
					button.FlatAppearance.BorderColor = Line;
				}
			}
			else if (control is ComboBox)
			{
				control.BackColor = Card;
				control.ForeColor = Text;
			}
			else if (control is MenuStrip)
			{
				control.BackColor = Back;
				PaintItems(((MenuStrip)control).Items);
			}
			else if (control is Label)
			{
				control.BackColor = Back;
				Color foreColor;
				if (text == "dim")
				{
					foreColor = Dim;
				}
				else if (text == "title")
				{
					foreColor = (Dark ? Accent : Text);
				}
				else
				{
					foreColor = Text;
				}
				control.ForeColor = foreColor;
			}
			else
			{
				control.BackColor = Back;
				control.ForeColor = Text;
			}
			if (!(control is Slider) && control.HasChildren)
			{
				Paint(control);
			}
		}
		root.BackColor = Back;
		root.ForeColor = Text;
		root.Invalidate(invalidateChildren: true);
	}

	public static void PaintItems(ToolStripItemCollection items)
	{
		foreach (ToolStripItem item in items)
		{
			item.ForeColor = Text;
			if (item is ToolStripMenuItem toolStripMenuItem)
			{
				toolStripMenuItem.DropDown.BackColor = Card;
				PaintItems(toolStripMenuItem.DropDownItems);
			}
		}
	}

	public static int S(int x)
	{
		return (int)Math.Round((float)x * K);
	}

	private static bool Has(string name)
	{
		FontFamily[] families = FontFamily.Families;
		foreach (FontFamily fontFamily in families)
		{
			if (fontFamily.Name == name)
			{
				return true;
			}
		}
		return false;
	}

	public static Font F(float pt, bool bold)
	{
		if (family == null)
		{
			family = (Has("Bahnschrift") ? "Bahnschrift" : "Segoe UI");
		}
		if (!(family == "Bahnschrift"))
		{
			return new Font(family, pt, bold ? FontStyle.Bold : FontStyle.Regular);
		}
		return new Font(bold ? "Bahnschrift SemiBold" : "Bahnschrift", pt);
	}

	public static Font Thin(float pt)
	{
		if (!Has("Bahnschrift Light"))
		{
			return new Font("Segoe UI Light", pt);
		}
		return new Font("Bahnschrift Light", pt);
	}

	public static Button Btn(Control parent, string t, int x, int y, int w, int h, float pt)
	{
		RoundButton roundButton = new RoundButton();
		roundButton.Text = t;
		roundButton.SetBounds(S(x), S(y), S(w), S(h));
		roundButton.FlatAppearance.BorderColor = Line;
		roundButton.BackColor = Card;
		roundButton.ForeColor = Text;
		roundButton.Font = F(pt, bold: false);
		roundButton.Cursor = Cursors.Hand;
		parent.Controls.Add(roundButton);
		return roundButton;
	}
}
// Палитра ProfessionalColorTable для тёмных меню: фоны, тексты, рамки, выделение.
internal class DarkColors : ProfessionalColorTable
{
	public override Color MenuStripGradientBegin => Theme.Back;

	public override Color MenuStripGradientEnd => Theme.Back;

	public override Color ToolStripDropDownBackground => Theme.Card;

	public override Color ImageMarginGradientBegin => Theme.Card;

	public override Color ImageMarginGradientMiddle => Theme.Card;

	public override Color ImageMarginGradientEnd => Theme.Card;

	public override Color MenuItemSelected => Theme.Line;

	public override Color MenuItemSelectedGradientBegin => Theme.Line;

	public override Color MenuItemSelectedGradientEnd => Theme.Line;

	public override Color MenuItemPressedGradientBegin => Theme.Card;

	public override Color MenuItemPressedGradientEnd => Theme.Card;

	public override Color MenuItemBorder => Theme.Line;

	public override Color MenuBorder => Theme.Line;

	public override Color SeparatorDark => Theme.Line;

	public override Color SeparatorLight => Theme.Card;

	public override Color CheckBackground => Theme.Line;

	public override Color CheckSelectedBackground => Theme.Line;

	public override Color CheckPressedBackground => Theme.Line;
}
// Рендерер тёмных ToolStrip: фон, текст, стрелки и галочки в тёмной палитре.
internal class DarkRenderer : ToolStripProfessionalRenderer
{
	public DarkRenderer()
		: base(new DarkColors())
	{
		RoundedEdges = false;
	}

	protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
	{
		e.TextColor = (e.Item.Enabled ? Theme.Text : Theme.Dim);
		base.OnRenderItemText(e);
	}

	protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
	{
		e.ArrowColor = Theme.Text;
		base.OnRenderArrow(e);
	}

	protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
	{
		Rectangle imageRectangle = e.ImageRectangle;
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using Pen pen = new Pen(Theme.Accent, 2f * Theme.K);
		e.Graphics.DrawLines(pen, new Point[3]
		{
			new Point(imageRectangle.Left + imageRectangle.Width / 5, imageRectangle.Top + imageRectangle.Height / 2),
			new Point(imageRectangle.Left + imageRectangle.Width * 2 / 5, imageRectangle.Bottom - imageRectangle.Height / 4),
			new Point(imageRectangle.Right - imageRectangle.Width / 6, imageRectangle.Top + imageRectangle.Height / 4)
		});
	}
}
// Кнопка со скруглёнными углами и подсветкой при наведении — база для всех
// кнопок интерфейса Equilo.
internal class RoundButton : Button
{
	public int Radius = 12;

	private bool hot;

	public RoundButton()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		FlatStyle = FlatStyle.Flat;
		Cursor = Cursors.Hand;
	}

	protected override void OnMouseEnter(EventArgs e)
	{
		hot = true;
		Invalidate();
		base.OnMouseEnter(e);
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		hot = false;
		Invalidate();
		base.OnMouseLeave(e);
	}

	protected override void OnGotFocus(EventArgs e)
	{
		Invalidate();
		base.OnGotFocus(e);
	}

	protected override void OnLostFocus(EventArgs e)
	{
		Invalidate();
		base.OnLostFocus(e);
	}

	private static Color Mix(Color a, Color b, float t)
	{
		return Color.FromArgb((int)((float)(int)a.R + (float)(b.R - a.R) * t), (int)((float)(int)a.G + (float)(b.G - a.G) * t), (int)((float)(int)a.B + (float)(b.B - a.B) * t));
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.Clear((Parent != null) ? Parent.BackColor : Theme.Back);
		Rectangle rectangle = new Rectangle(0, 0, Width - 1, Height - 1);
		int d = ((Radius < 0) ? (rectangle.Height / 2) : Math.Min(Theme.S(Radius), rectangle.Height / 2));
		Color color = BackColor;
		if (hot && Enabled)
		{
			color = Mix(color, Theme.Text, 0.08f);
		}
		using (GraphicsPath path = Slider.Round(rectangle, d))
		{
			using (Brush brush = new SolidBrush(color))
			{
				graphics.FillPath(brush, path);
			}
			Color color2 = ((Focused && ShowFocusCues) ? Theme.Text : FlatAppearance.BorderColor);
			if (color2 != color || Focused)
			{
				using Pen pen = new Pen(color2, (Focused && ShowFocusCues) ? 2f : 1f);
				graphics.DrawPath(pen, path);
			}
		}
		TextRenderer.DrawText(graphics, Text, Font, rectangle, Enabled ? ForeColor : Theme.Dim, TextFormatFlags.EndEllipsis | TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
	}
}
// «Таблетка»-индикатор состояния (речь/выстрел/музыка/тишина).
internal class Pill : Control
{
	public string Kind = "outline";

	public Pill()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Visible = false;
	}

	protected override void OnTextChanged(EventArgs e)
	{
		Visible = Text.Length > 0;
		using (Graphics dc = CreateGraphics())
		{
			Width = TextRenderer.MeasureText(dc, Text, Font).Width + Theme.S(22);
		}
		Invalidate();
		base.OnTextChanged(e);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.Clear(Theme.Back);
		Rectangle rectangle = new Rectangle(0, 0, Width - 1, Height - 1);
		Color color;
		if (Kind == "solid")
		{
			color = Theme.Text;
		}
		else
		{
			color = ((Kind == "accent") ? Theme.Accent : Theme.Back);
		}
		Color foreColor;
		if (Kind == "solid")
		{
			foreColor = Theme.Back;
		}
		else
		{
			foreColor = ((Kind == "accent") ? Theme.OnAccent : Theme.Text);
		}
		using (GraphicsPath path = Slider.Round(rectangle, rectangle.Height / 2))
		{
			using (Brush brush = new SolidBrush(color))
			{
				graphics.FillPath(brush, path);
			}
			if (Kind == "outline")
			{
				using Pen pen = new Pen(Theme.Text, 1f);
				graphics.DrawPath(pen, path);
			}
		}
		TextRenderer.DrawText(graphics, Text, Font, rectangle, foreColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
	}
}
// Кастомный ползунок с встроенным индикатором уровня (Meter) — рисуется вручную.
internal class Slider : Control
{
	public string Title;

	public string Hint;

	public Color Tint;

	public int Max = 200;

	public bool ShowMeter;

	private int val;

	private float meter = -90f;

	private Font f1 = Theme.F(10.5f, bold: true);

	private Font f2 = Theme.F(8.5f, bold: false);

	private bool drag;

	private int eff = -1;

	public int Effective
	{
		get
		{
			return eff;
		}
		set
		{
			int num = ((value == val) ? (-1) : value);
			if (num != eff)
			{
				eff = num;
				Invalidate();
			}
		}
	}

	public int Value
	{
		get
		{
			return val;
		}
		set
		{
			int num = Math.Max(0, Math.Min(Max, value));
			if (num != val)
			{
				val = num;
				AccessibleName = Title + " " + num + "%";
				Invalidate();
				if (Changed != null)
				{
					Changed(this, EventArgs.Empty);
				}
			}
		}
	}

	private Rectangle Track => new Rectangle(Theme.S(16), Theme.S(42), Width - Theme.S(32), Theme.S(6));

	public event EventHandler Changed;

	public Slider()
	{
		DoubleBuffered = true;
		SetStyle(ControlStyles.ResizeRedraw | ControlStyles.Selectable, value: true);
		TabStop = true;
		Cursor = Cursors.Hand;
		AccessibleRole = AccessibleRole.Slider;
	}

	public void Meter(float db)
	{
		float num = ((db > meter) ? db : Math.Max(db, meter - 2.5f));
		if (Math.Abs(num - meter) > 0.3f)
		{
			meter = num;
			Invalidate();
		}
	}

	private void FromX(int x)
	{
		int num = (int)Math.Round((double)(x - Track.X) * (double)Max / (double)Track.Width);
		if (Max == 200 && Math.Abs(num - 100) <= 2)
		{
			num = 100;
		}
		Value = num;
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		Focus();
		if (e.Button == MouseButtons.Left && e.Y > Theme.S(30))
		{
			drag = true;
			FromX(e.X);
		}
		base.OnMouseDown(e);
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		if (drag)
		{
			FromX(e.X);
		}
		base.OnMouseMove(e);
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		drag = false;
		base.OnMouseUp(e);
	}

	protected override void OnMouseDoubleClick(MouseEventArgs e)
	{
		drag = false;
		Value = 100;
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		Value += ((e.Delta > 0) ? 5 : (-5));
		if (e is HandledMouseEventArgs e2)
		{
			e2.Handled = true;
		}
	}

	protected override bool IsInputKey(Keys k)
	{
		if (k != Keys.Left && k != Keys.Right)
		{
			return base.IsInputKey(k);
		}
		return true;
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Left)
		{
			Value -= 5;
		}
		if (e.KeyCode == Keys.Right)
		{
			Value += 5;
		}
		base.OnKeyDown(e);
	}

	protected override void OnGotFocus(EventArgs e)
	{
		Invalidate();
		base.OnGotFocus(e);
	}

	protected override void OnLostFocus(EventArgs e)
	{
		Invalidate();
		base.OnLostFocus(e);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.Clear(Theme.Back);
		Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
		using (GraphicsPath path = Round(r, Theme.S(14)))
		{
			using (Brush brush = new SolidBrush(Theme.Card))
			{
				graphics.FillPath(brush, path);
			}
			Color color;
			if (Focused)
			{
				color = (Theme.Dark ? Theme.Accent : Theme.Text);
			}
			else
			{
				color = Theme.Line;
			}
			using Pen pen = new Pen(color, Focused ? 1.5f : 1f);
			graphics.DrawPath(pen, path);
		}
		TextRenderer.DrawText(graphics, Title, f1, new Point(Theme.S(14), Theme.S(9)), Theme.Text);
		int num = TextRenderer.MeasureText(graphics, Title, f1).Width;
		if (Hint != null)
		{
			TextRenderer.DrawText(graphics, Hint, f2, new Point(Theme.S(16) + num, Theme.S(12)), Theme.Dim);
		}
		string text = ((eff >= 0) ? (val + "% → " + eff + "%") : (val + "%"));
		Size size = TextRenderer.MeasureText(graphics, text, f1);
		Rectangle rectangle = new Rectangle(Width - Theme.S(16) - size.Width - Theme.S(10), Theme.S(7), size.Width + Theme.S(10), Theme.S(22));
		if (Theme.Dark)
		{
			TextRenderer.DrawText(graphics, text, f1, rectangle, Tint, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
		}
		else
		{
			using (GraphicsPath path2 = Round(rectangle, Theme.S(6)))
			{
				using Brush brush2 = new SolidBrush(Theme.Accent);
				graphics.FillPath(brush2, path2);
			}
			TextRenderer.DrawText(graphics, text, f1, rectangle, Theme.OnAccent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
		}
		Rectangle track = Track;
		using (GraphicsPath path3 = Round(track, track.Height / 2))
		{
			using Brush brush3 = new SolidBrush(Theme.MeterBg);
			graphics.FillPath(brush3, path3);
		}
		int num2 = track.X + (int)((double)track.Width * (double)val / (double)Max);
		if (eff >= 0)
		{
			int num3 = track.X + (int)((double)track.Width * (double)Math.Min(eff, Max) / (double)Max);
			int num4 = Math.Max(num2, num3);
			if (num4 - track.X >= track.Height)
			{
				using GraphicsPath path4 = Round(new Rectangle(track.X, track.Y, num4 - track.X, track.Height), track.Height / 2);
				using Brush brush4 = new SolidBrush(Color.FromArgb(Theme.Dark ? 70 : 90, Tint));
				graphics.FillPath(brush4, path4);
			}
			if (num3 - track.X >= track.Height)
			{
				using GraphicsPath path5 = Round(new Rectangle(track.X, track.Y, num3 - track.X, track.Height), track.Height / 2);
				using Brush brush5 = new SolidBrush(Tint);
				graphics.FillPath(brush5, path5);
			}
			int num5 = Theme.S(5);
			using Pen pen2 = new Pen(Tint, 2f);
			graphics.DrawEllipse(pen2, num3 - num5, track.Y + track.Height / 2 - num5, 2 * num5, 2 * num5);
		}
		else if (num2 - track.X >= track.Height)
		{
			using GraphicsPath path6 = Round(new Rectangle(track.X, track.Y, num2 - track.X, track.Height), track.Height / 2);
			using Brush brush6 = new SolidBrush(Tint);
			graphics.FillPath(brush6, path6);
		}
		if (Max == 200)
		{
			using Pen pen3 = new Pen(Theme.Dim, 1f);
			graphics.DrawLine(pen3, track.X + track.Width / 2, track.Y - Theme.S(4), track.X + track.Width / 2, track.Bottom + Theme.S(4));
		}
		int num6 = Theme.S(8);
		using (Brush brush7 = new SolidBrush(Theme.Thumb))
		{
			graphics.FillEllipse(brush7, num2 - num6, track.Y + track.Height / 2 - num6, 2 * num6, 2 * num6);
		}
		if (ShowMeter)
		{
			Rectangle rect = new Rectangle(track.X, Height - Theme.S(10), track.Width, Theme.S(3));
			using (Brush brush8 = new SolidBrush(Theme.MeterBg))
			{
				graphics.FillRectangle(brush8, rect);
			}
			float num7 = Math.Max(0f, Math.Min(1f, (meter + 60f) / 55f));
			using Brush brush9 = new SolidBrush(Color.FromArgb(Theme.Dark ? 170 : 255, Tint));
			graphics.FillRectangle(brush9, rect.X, rect.Y, (int)((float)rect.Width * num7), rect.Height);
		}
	}

	public static GraphicsPath Round(Rectangle r, int d)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		int num = d * 2;
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}
}
// Настройки key=value в settings.txt; понимает и старый формат RovnyZvuk
// (одна строка через «;»).
internal static class Prefs
{
	private static Dictionary<string, string> d = new Dictionary<string, string>();

	public static void Load()
	{
		try
		{
			if (!File.Exists(Route.SettingsFile))
			{
				return;
			}
			string text = File.ReadAllText(Route.SettingsFile);
			if (!text.Contains("="))
			{
				string[] array = text.Split(';');
				string[] array2 = new string[6] { "speech", "impact", "music", "level", "volume", "duck" };
				for (int i = 0; i < 6 && i < array.Length; i++)
				{
					d[array2[i]] = array[i];
				}
				return;
			}
			string[] array3 = text.Split('\n');
			foreach (string text2 in array3)
			{
				int num = text2.IndexOf('=');
				if (num > 0)
				{
					d[text2.Substring(0, num).Trim()] = text2.Substring(num + 1).Trim();
				}
			}
		}
		catch
		{
		}
	}

	public static void Save()
	{
		try
		{
			List<string> list = new List<string>();
			foreach (KeyValuePair<string, string> item in d)
			{
				list.Add(item.Key + "=" + item.Value);
			}
			File.WriteAllText(Route.SettingsFile, string.Join("\n", list.ToArray()));
		}
		catch
		{
		}
	}

	public static int Int(string k, int def)
	{
		if (!d.TryGetValue(k, out var value) || !int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return def;
		}
		return result;
	}

	public static string Str(string k)
	{
		if (!d.TryGetValue(k, out var value))
		{
			return null;
		}
		return value;
	}

	public static void Set(string k, object v)
	{
		d[k] = Convert.ToString(v, CultureInfo.InvariantCulture);
	}
}
// Пресет-режим обработки (movie/sport/games/news/custom): уровни Speech/
// Impact/Music/Level и флаги Duck/Fast.
internal class Mode
{
	public string Id;

	public bool Movie;

	public bool Fast;

	public int Speech;

	public int Impact;

	public int Music;

	public int Level;

	public bool Duck;

	public static readonly Mode[] All = new Mode[11]
	{
		new Mode("universal", movie: true, 100, 110, 110, 100, d: true, fast: false),
		new Mode("action", movie: true, 100, 85, 100, 100, d: true, fast: false),
		new Mode("comedy", movie: true, 115, 100, 95, 85, d: true, fast: false),
		new Mode("drama", movie: true, 105, 100, 110, 60, d: true, fast: false),
		new Mode("musical", movie: true, 100, 100, 120, 50, d: false, fast: false),
		new Mode("horror", movie: true, 105, 90, 100, 70, d: false, fast: false),
		new Mode("cartoon", movie: true, 110, 90, 100, 90, d: true, fast: false),
		new Mode("sport", movie: false, 115, 100, 90, 90, d: true, fast: false),
		new Mode("games", movie: false, 110, 85, 90, 70, d: false, fast: true),
		new Mode("news", movie: false, 120, 100, 70, 100, d: true, fast: false),
		new Mode("custom", movie: false, 100, 100, 100, 100, d: true, fast: false)
	};

	public Mode(string id, bool movie, int s, int e, int m, int l, bool d, bool fast)
	{
		Id = id;
		Movie = movie;
		Speech = s;
		Impact = e;
		Music = m;
		Level = l;
		Duck = d;
		Fast = fast;
	}

	public static Mode Get(string id)
	{
		Mode[] all = All;
		foreach (Mode mode in all)
		{
			if (mode.Id == id)
			{
				return mode;
			}
		}
		return All[0];
	}
}
// Чип-переключатель: небольшая кнопка выбора (режим, язык); подсвечивается
// акцентом при Selected.
internal class Chip : RoundButton
{
	public string Id;

	private bool sel;

	public bool Small;

	public bool Selected
	{
		get
		{
			return sel;
		}
		set
		{
			sel = value;
			BackColor = (value ? Theme.Accent : Theme.Back);
			ForeColor = (value ? Theme.OnAccent : Theme.Text);
			FlatAppearance.BorderColor = (value ? Theme.Accent : Theme.Text);
			Invalidate();
			Font = Theme.F(Small ? 8.5f : 9.5f, value);
		}
	}

	public Chip(string id)
	{
		Id = id;
		Radius = -1;
		AutoSize = true;
		AutoSizeMode = AutoSizeMode.GrowAndShrink;
		MinimumSize = new Size(0, Theme.S(30));
		Padding = new Padding(Theme.S(10), Theme.S(2), Theme.S(10), Theme.S(2));
		Margin = new Padding(0, 0, Theme.S(6), Theme.S(6));
		Cursor = Cursors.Hand;
		Selected = false;
	}
}
// Главное окно: ползунки Speech/Impact/Music/Level, выбор выходного устройства,
// ночной режим, включение/выключение обработки, трей-иконка, сохранение settings.txt.
internal class Main_ : Form
{
	private readonly Settings set = new Settings();

	private readonly Engine eng;

	private readonly ToolTip tip = new ToolTip();

	private Slider sS;

	private Slider sE;

	private Slider sM;

	private Slider sV;

	private Slider sP;

	private Button power;

	private Button compare;

	private CheckBox duck;

	private ComboBox outBox;

	private Pill status;

	private Pill now;

	private Label title;

	private Label hint;

	private Label outLabel;

	private Label foot;

	private List<Chip> chips = new List<Chip>();

	private List<Chip> themeChips = new List<Chip>();

	private ToolStripMenuItem mTheme;

	private Label modesLabel;

	private Label gMovie;

	private Label gOther;

	private CheckBox night;

	private ToolStripMenuItem tMode;

	private ToolStripMenuItem tNight;

	private string mode = "universal";

	private int[] custom = new int[5] { 100, 100, 100, 100, 1 };

	private MenuStrip menu;

	private ToolStripMenuItem mProg;

	private ToolStripMenuItem mPower;

	private ToolStripMenuItem mCmp;

	private ToolStripMenuItem mAuto;

	private ToolStripMenuItem mAutoOn;

	private ToolStripMenuItem mHide;

	private ToolStripMenuItem mExit;

	private ToolStripMenuItem mLang;

	private ToolStripMenuItem mRu;

	private ToolStripMenuItem mEn;

	private ToolStripMenuItem mHelp;

	private ToolStripMenuItem mHow;

	private ToolStripMenuItem mCable;

	private ToolStripMenuItem mUn;

	private ToolStripMenuItem mAbout;

	private NotifyIcon tray;

	private ContextMenuStrip trayMenu;

	private ToolStripMenuItem tOpen;

	private ToolStripMenuItem tPower;

	private ToolStripMenuItem tCmp;

	private ToolStripMenuItem tExit;

	private System.Windows.Forms.Timer fast = new System.Windows.Forms.Timer();

	private System.Windows.Forms.Timer slow = new System.Windows.Forms.Timer();

	private bool on;

	private bool filling;

	private bool quitting;

	private bool startHidden;

	private int fails;

	private DateTime lastFail = DateTime.MinValue;

	private float lastVol = -1f;

	private bool lastMute;

	private string errText;

	private EventWaitHandle evShow;

	private EventWaitHandle evQuit;

	private Process watch;

	private bool noSave;

	public static bool ShotOnly;

	private bool demo;

	public bool IsOn => on;

	public Main_(bool hidden)
	{
		startHidden = hidden;
		eng = new Engine(set);
		using (Graphics graphics = CreateGraphics())
		{
			Theme.K = graphics.DpiX / 96f;
		}
		BackColor = Theme.Back;
		ForeColor = Theme.Text;
		Font = Theme.F(9.5f, bold: false);
		AutoScaleMode = AutoScaleMode.None;
		FormBorderStyle = FormBorderStyle.FixedSingle;
		MaximizeBox = false;
		StartPosition = FormStartPosition.CenterScreen;
		DoubleBuffered = true;
		Icon = Theme.AppIcon;
		Build();
		LoadSettings();
		FillOutputs();
		Relabel();
		// ИСПРАВЛЕНО (Астра, облачное ревью): вместо анонимных лямбд — именованные
		// обработчики; в OnFormClosing они отписываются, иначе статические события
		// (Theme.Changed, L.Changed, SystemEvents.UserPreferenceChanged) удерживают
		// ссылку на форму и та утекает после закрытия.
		Theme.Changed += OnThemeChanged;
		SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
		L.Changed += OnLangChanged;
		fast.Interval = 50;
		fast.Tick += (object param0, EventArgs param1) =>
		{
			Fast();
		};
		slow.Interval = 1000;
		slow.Tick += (object param0, EventArgs param1) =>
		{
			Slow();
		};
		fast.Start();
		slow.Start();
		if (ShotOnly)
		{
			tray.Visible = false;
			return;
		}
		evShow = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, "Equilo.show");
		evQuit = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, "Equilo.quit");
		ThreadPool.RegisterWaitForSingleObject(evShow, (object param0, bool param1) =>
		{
			try
			{
				BeginInvoke(new Action(ShowWindow));
			}
			catch
			{
			}
		}, null, -1, executeOnlyOnce: false);
		ThreadPool.RegisterWaitForSingleObject(evQuit, (object param0, bool param1) =>
		{
			try
			{
				BeginInvoke(new Action(Quit));
			}
			catch
			{
			}
		}, null, -1, executeOnlyOnce: false);
	}

	protected override void SetVisibleCore(bool value)
	{
		if (startHidden && value)
		{
			startHidden = false;
			if (!IsHandleCreated)
			{
				CreateHandle();
			}
			value = false;
		}
		base.SetVisibleCore(value);
	}

	private Slider Sl(Color c, int y, int max, bool meter)
	{
		Slider slider = new Slider();
		slider.Tint = c;
		slider.Max = max;
		slider.ShowMeter = meter;
		slider.SetBounds(Theme.S(16), Theme.S(y), Theme.S(508), Theme.S(meter ? 66 : 60));
		slider.Changed += (object param0, EventArgs param1) =>
		{
			Apply();
		};
		Controls.Add(slider);
		return slider;
	}

	private Label Lb(int x, int y, int w, int h, Color c, float pt)
	{
		Label label = new Label();
		label.SetBounds(Theme.S(x), Theme.S(y), Theme.S(w), Theme.S(h));
		label.ForeColor = c;
		label.Tag = ((c == Theme.Dim) ? "dim" : "text");
		label.AutoEllipsis = true;
		label.Font = Theme.F(pt, bold: false);
		Controls.Add(label);
		return label;
	}

	private ToolStripMenuItem Mi(ToolStripMenuItem parent, EventHandler click)
	{
		ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem();
		toolStripMenuItem.ForeColor = Theme.Text;
		if (click != null)
		{
			toolStripMenuItem.Click += click;
		}
		parent?.DropDownItems.Add(toolStripMenuItem);
		return toolStripMenuItem;
	}

	private void Build()
	{
		ClientSize = new Size(Theme.S(540), Theme.S(788));
		menu = new MenuStrip();
		menu.Renderer = new DarkRenderer();
		menu.BackColor = Theme.Back;
		menu.ForeColor = Theme.Text;
		menu.Font = Theme.F(9.5f, bold: false);
		mProg = Mi(null, null);
		mLang = Mi(null, null);
		mHelp = Mi(null, null);
		mPower = Mi(mProg, (object param0, EventArgs param1) =>
		{
			if (on)
			{
				TurnOff();
			}
			else
			{
				TurnOn();
			}
		});
		mPower.ShortcutKeys = Keys.E | Keys.Control;
		mCmp = Mi(mProg, (object param0, EventArgs param1) =>
		{
			Compare();
		});
		mCmp.ShortcutKeys = Keys.R | Keys.Control;
		mProg.DropDownItems.Add(new ToolStripSeparator());
		mTheme = Mi(mProg, null);
		mTheme.DropDown.BackColor = Theme.Card;
		string[] array = new string[3] { "dark", "light", "auto" };
		foreach (string text in array)
		{
			string id = text;
			ToolStripMenuItem toolStripMenuItem = Mi(mTheme, (object param0, EventArgs param1) =>
			{
				SetTheme(id);
			});
			toolStripMenuItem.Tag = id;
		}
		mAuto = Mi(mProg, (object param0, EventArgs param1) =>
		{
			try
			{
				Setup.Autostart = !Setup.Autostart;
			}
			catch
			{
			}
			Relabel();
		});
		mAutoOn = Mi(mProg, (object param0, EventArgs param1) =>
		{
			Prefs.Set("autoon", Prefs.Int("autoon", 0) == 1 ? 0 : 1);
			Prefs.Save();
			Relabel();
		});
		mHide = Mi(mProg, (object param0, EventArgs param1) =>
		{
			HideToTray();
		});
		mProg.DropDownItems.Add(new ToolStripSeparator());
		mExit = Mi(mProg, (object param0, EventArgs param1) =>
		{
			Quit();
		});
		mExit.ShortcutKeys = Keys.Q | Keys.Control;
		mRu = Mi(mLang, (object param0, EventArgs param1) =>
		{
			L.Set(en: false);
		});
		mRu.Text = "Русский";
		mEn = Mi(mLang, (object param0, EventArgs param1) =>
		{
			L.Set(en: true);
		});
		mEn.Text = "English";
		mHow = Mi(mHelp, (object param0, EventArgs param1) =>
		{
			MessageBox.Show(this, L.S("howto"), L.S("m.howto"));
		});
		mHow.ShortcutKeys = Keys.F1;
		mCable = Mi(mHelp, (object param0, EventArgs param1) =>
		{
			AskCable();
		});
		mUn = Mi(mHelp, (object param0, EventArgs param1) =>
		{
			UninstallAsk();
		});
		mHelp.DropDownItems.Add(new ToolStripSeparator());
		mAbout = Mi(mHelp, (object param0, EventArgs param1) =>
		{
			MessageBox.Show(this, L.F("about", "1.3.0"), L.S("m.about"));
		});
		menu.Items.AddRange(new ToolStripItem[3] { mProg, mLang, mHelp });
		ToolStripMenuItem[] array2 = new ToolStripMenuItem[3] { mProg, mLang, mHelp };
		foreach (ToolStripMenuItem toolStripMenuItem2 in array2)
		{
			toolStripMenuItem2.DropDown.BackColor = Theme.Card;
		}
		Controls.Add(menu);
		MainMenuStrip = menu;
		title = Lb(14, 32, 226, 40, Theme.Accent, 20f);
		title.Font = Theme.Thin(21f);
		title.Tag = "title";
		title.ForeColor = (Theme.Dark ? Theme.Accent : Theme.Text);
		string[] array3 = new string[3] { "dark", "light", "auto" };
		int[] array4 = new int[3] { 76, 80, 112 };
		int num3 = 248;
		for (int num4 = 0; num4 < 3; num4++)
		{
			Chip chip = new Chip("th." + array3[num4]);
			string id2 = array3[num4];
			chip.AutoSize = false;
			chip.Margin = Padding.Empty;
			chip.Padding = Padding.Empty;
			chip.MinimumSize = Size.Empty;
			chip.Small = true;
			chip.SetBounds(Theme.S(num3), Theme.S(40), Theme.S(array4[num4]), Theme.S(26));
			chip.Font = Theme.F(8.5f, bold: false);
			chip.Click += (object param0, EventArgs param1) =>
			{
				SetTheme(id2);
			};
			themeChips.Add(chip);
			Controls.Add(chip);
			chip.BringToFront();
			num3 += array4[num4] + 4;
		}
		power = Theme.Btn(this, "", 16, 80, 190, 50, 14f);
		((RoundButton)power).Radius = 14;
		power.Font = Theme.F(14f, bold: true);
		power.Tag = "accent";
		power.Click += (object param0, EventArgs param1) =>
		{
			if (on)
			{
				TurnOff();
			}
			else
			{
				TurnOn();
			}
		};
		status = new Pill();
		status.Font = Theme.F(9.5f, bold: false);
		status.SetBounds(Theme.S(218), Theme.S(83), Theme.S(100), Theme.S(24));
		Controls.Add(status);
		now = new Pill();
		now.Kind = "accent";
		now.Font = Theme.F(9.5f, bold: false);
		now.SetBounds(Theme.S(218), Theme.S(83), Theme.S(100), Theme.S(24));
		Controls.Add(now);
		status.Resize += (object param0, EventArgs param1) =>
		{
			now.Left = status.Right + Theme.S(6);
		};
		hint = Lb(218, 110, 306, 20, Theme.Dim, 9f);
		modesLabel = Lb(18, 140, 200, 24, Theme.Text, 11f);
		modesLabel.Font = Theme.F(11f, bold: true);
		night = new CheckBox();
		night.SetBounds(Theme.S(300), Theme.S(140), Theme.S(224), Theme.S(24));
		night.CheckAlign = ContentAlignment.MiddleRight;
		night.TextAlign = ContentAlignment.MiddleRight;
		night.CheckedChanged += (object param0, EventArgs param1) =>
		{
			Apply();
		};
		Controls.Add(night);
		gMovie = Lb(18, 173, 62, 24, Theme.Dim, 9f);
		gOther = Lb(18, 245, 62, 24, Theme.Dim, 9f);
		FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
		FlowLayoutPanel flowLayoutPanel2 = new FlowLayoutPanel();
		flowLayoutPanel.SetBounds(Theme.S(80), Theme.S(168), Theme.S(448), Theme.S(72));
		flowLayoutPanel2.SetBounds(Theme.S(80), Theme.S(240), Theme.S(448), Theme.S(36));
		FlowLayoutPanel[] array5 = new FlowLayoutPanel[2] { flowLayoutPanel, flowLayoutPanel2 };
		foreach (FlowLayoutPanel flowLayoutPanel3 in array5)
		{
			flowLayoutPanel3.BackColor = Theme.Back;
			flowLayoutPanel3.Padding = Padding.Empty;
			flowLayoutPanel3.Margin = Padding.Empty;
			Controls.Add(flowLayoutPanel3);
		}
		Mode[] all = Mode.All;
		foreach (Mode mode in all)
		{
			Chip chip2 = new Chip(mode.Id);
			string id3 = mode.Id;
			chip2.Click += (object param0, EventArgs param1) =>
			{
				SetMode(id3);
			};
			chips.Add(chip2);
			(mode.Movie ? flowLayoutPanel : flowLayoutPanel2).Controls.Add(chip2);
		}
		sS = Sl(Theme.Speech, 280, 200, meter: true);
		sE = Sl(Theme.Impact, 350, 200, meter: true);
		sM = Sl(Theme.Music, 420, 200, meter: true);
		sP = Sl(Theme.Accent, 494, 100, meter: false);
		sV = Sl(Theme.Gray, 558, 200, meter: false);
		duck = new CheckBox();
		duck.SetBounds(Theme.S(18), Theme.S(624), Theme.S(500), Theme.S(26));
		duck.CheckedChanged += (object param0, EventArgs param1) =>
		{
			Apply();
		};
		Controls.Add(duck);
		compare = Theme.Btn(this, "", 16, 654, 508, 34, 10f);
		compare.Click += (object param0, EventArgs param1) =>
		{
			Compare();
		};
		outLabel = Lb(18, 694, 300, 20, Theme.Dim, 9f);
		outBox = new ComboBox();
		outBox.DropDownStyle = ComboBoxStyle.DropDownList;
		outBox.FlatStyle = FlatStyle.Flat;
		outBox.BackColor = Theme.Card;
		outBox.ForeColor = Theme.Text;
		outBox.SetBounds(Theme.S(16), Theme.S(714), Theme.S(508), Theme.S(28));
		outBox.SelectedIndexChanged += (object param0, EventArgs param1) =>
		{
			if (!filling && on)
			{
				Restart();
			}
		};
		outBox.DropDown += (object param0, EventArgs param1) =>
		{
			if (!filling)
			{
				FillOutputs();
			}
		};
		Controls.Add(outBox);
		foot = Lb(18, 748, 506, 38, Theme.Dim, 8.5f);
		trayMenu = new ContextMenuStrip();
		trayMenu.Renderer = new DarkRenderer();
		trayMenu.BackColor = Theme.Card;
		trayMenu.Font = Theme.F(9.5f, bold: false);
		tOpen = new ToolStripMenuItem("", null, (object param0, EventArgs param1) =>
		{
			ShowWindow();
		});
		tOpen.Font = Theme.F(9.5f, bold: true);
		tPower = new ToolStripMenuItem("", null, (object param0, EventArgs param1) =>
		{
			if (on)
			{
				TurnOff();
			}
			else
			{
				TurnOn();
			}
		});
		tCmp = new ToolStripMenuItem("", null, (object param0, EventArgs param1) =>
		{
			Compare();
		});
		tExit = new ToolStripMenuItem("", null, (object param0, EventArgs param1) =>
		{
			Quit();
		});
		tMode = new ToolStripMenuItem();
		tMode.DropDown.BackColor = Theme.Card;
		Mode[] all2 = Mode.All;
		foreach (Mode mode2 in all2)
		{
			string id4 = mode2.Id;
			ToolStripMenuItem toolStripMenuItem3 = new ToolStripMenuItem("", null, (object param0, EventArgs param1) =>
			{
				SetMode(id4);
			});
			toolStripMenuItem3.Tag = id4;
			toolStripMenuItem3.ForeColor = Theme.Text;
			tMode.DropDownItems.Add(toolStripMenuItem3);
			if (id4 == "cartoon")
			{
				tMode.DropDownItems.Add(new ToolStripSeparator());
			}
		}
		tNight = new ToolStripMenuItem("", null, (object param0, EventArgs param1) =>
		{
			night.Checked = !night.Checked;
		});
		trayMenu.Items.AddRange(new ToolStripItem[8]
		{
			tOpen,
			tPower,
			tCmp,
			new ToolStripSeparator(),
			tMode,
			tNight,
			new ToolStripSeparator(),
			tExit
		});
		foreach (ToolStripItem item in trayMenu.Items)
		{
			item.ForeColor = Theme.Text;
		}
		tray = new NotifyIcon();
		tray.Icon = new Icon(Theme.AppIcon, SystemInformation.SmallIconSize);
		tray.ContextMenuStrip = trayMenu;
		tray.Visible = true;
		tray.MouseClick += (object s, MouseEventArgs e) =>
		{
			if (e.Button == MouseButtons.Left)
			{
				if (Visible && WindowState != FormWindowState.Minimized)
				{
					HideToTray();
				}
				else
				{
					ShowWindow();
				}
			}
		};
	}

	private void Relabel()
	{
		Text = L.S("app");
		mProg.Text = L.S("m.prog");
		mLang.Text = L.S("m.lang");
		mHelp.Text = L.S("m.help");
		mCmp.Text = L.S(set.Bypass ? "cmp.back" : "cmp");
		mCmp.Enabled = on;
		mAuto.Text = L.S("m.autostart");
		bool flag = false;
		try
		{
			flag = Setup.Autostart;
		}
		catch
		{
		}
		mAuto.Checked = flag;
		mAuto.Enabled = Setup.IsInstalledCopy;
		mAutoOn.Text = L.S("m.autoon");
		mAutoOn.Checked = Prefs.Int("autoon", 0) == 1;
		mHide.Text = L.S("m.hide");
		mExit.Text = L.S("m.exit");
		mRu.Checked = !L.En;
		mEn.Checked = L.En;
		mHow.Text = L.S("m.howto");
		mCable.Text = L.S("m.cable");
		mUn.Text = L.S("m.uninstall");
		mUn.Enabled = Setup.IsInstalledCopy;
		mAbout.Text = L.S("m.about");
		foreach (Chip chip in chips)
		{
			chip.Text = L.S("mode." + chip.Id);
			tip.SetToolTip(chip, L.S("mode." + chip.Id + ".tip"));
		}
		modesLabel.Text = L.S("modes");
		gMovie.Text = L.S("g.movie");
		gOther.Text = L.S("g.other");
		night.Text = L.S("night");
		tip.SetToolTip(night, L.S("night.tip"));
		tMode.Text = L.S("modes");
		foreach (ToolStripItem dropDownItem in tMode.DropDownItems)
		{
			if (dropDownItem.Tag != null)
			{
				dropDownItem.Text = L.S("mode." + dropDownItem.Tag);
			}
		}
		tNight.Text = L.S("night");
		ShowMode();
		foreach (Chip themeChip in themeChips)
		{
			themeChip.Text = L.S(themeChip.Id);
			themeChip.Selected = themeChip.Id == "th." + Theme.Mode;
		}
		mTheme.Text = L.S("theme");
		foreach (ToolStripItem dropDownItem2 in mTheme.DropDownItems)
		{
			dropDownItem2.Text = L.S("th." + dropDownItem2.Tag);
			((ToolStripMenuItem)dropDownItem2).Checked = (string)dropDownItem2.Tag == Theme.Mode;
		}
		sS.Title = L.S("s.speech");
		sE.Title = L.S("s.impact");
		sM.Title = L.S("s.music");
		sP.Title = L.S("s.level");
		sP.Hint = L.S("s.level.hint");
		sV.Title = L.S("s.volume");
		Slider[] array = new Slider[5] { sS, sE, sM, sP, sV };
		foreach (Slider slider in array)
		{
			slider.Invalidate();
		}
		duck.Text = L.S("duck");
		outLabel.Text = L.S("out");
		foot.Text = L.S("foot");
		title.Text = L.S("title");
		tOpen.Text = L.S("m.open");
		tCmp.Text = L.S(set.Bypass ? "cmp.back" : "cmp");
		tCmp.Enabled = on;
		tExit.Text = L.S("m.exit");
		ShowState();
	}

	private void ShowState()
	{
		string text = L.S(on ? "off" : "on");
		power.Text = text;
		mPower.Text = text;
		tPower.Text = text;
		power.BackColor = Theme.Accent;
		power.ForeColor = Theme.OnAccent;
		power.FlatAppearance.BorderColor = Theme.Accent;
		power.Invalidate();
		status.Kind = ((on && !set.Bypass) ? "solid" : "outline");
		Pill pill = status;
		string key;
		if (on)
		{
			key = (set.Bypass ? "st.bypass" : "st.on");
		}
		else
		{
			key = "st.off";
		}
		pill.Text = L.S(key);
		status.Invalidate();
		Label label = hint;
		string text2;
		if (errText != null && !on)
		{
			text2 = L.S("st.err") + errText;
		}
		else
		{
			text2 = (on ? L.S("st.onhint") : L.S("st.hint"));
		}
		label.Text = text2;
		if (!on)
		{
			now.Text = "";
		}
		compare.Text = L.S(set.Bypass ? "cmp.back" : "cmp");
		compare.ForeColor = (on ? Theme.Text : Theme.Dim);
		compare.BackColor = (set.Bypass ? Theme.Warn : Theme.Card);
		compare.Invalidate();
		mCmp.Text = compare.Text;
		mCmp.Enabled = on;
		tCmp.Text = compare.Text;
		tCmp.Enabled = on;
		string text3 = L.S("app");
		string text4;
		if (on)
		{
			text4 = (set.Bypass ? L.S("st.bypass") : L.S("st.on"));
		}
		else
		{
			text4 = L.S("st.off");
		}
		string text5 = text3 + " — " + text4;
		tray.Text = ((text5.Length > 63) ? text5.Substring(0, 63) : text5);
	}

	private void Compare()
	{
		if (on)
		{
			set.Bypass = !set.Bypass;
			ShowState();
		}
	}

	private void SetTheme(string id)
	{
		Theme.Set(id);
		Prefs.Set("theme", id);
		Prefs.Save();
	}

	private void Repaint()
	{
		Theme.Paint(this);
		Theme.PaintItems(trayMenu.Items);
		trayMenu.BackColor = Theme.Card;
		sS.Tint = Theme.Speech;
		sE.Tint = Theme.Impact;
		sM.Tint = Theme.Music;
		sP.Tint = Theme.Accent;
		sV.Tint = Theme.Gray;
		Relabel();
		Theme.TitleBar(this);
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		Theme.TitleBar(this);
	}

	private void SetMode(string id)
	{
		Mode mode = Mode.Get(id);
		bool flag = eng.Fast;
		this.mode = mode.Id;
		filling = true;
		if (mode.Id == "custom")
		{
			sS.Value = custom[0];
			sE.Value = custom[1];
			sM.Value = custom[2];
			sP.Value = custom[3];
			duck.Checked = custom[4] == 1;
		}
		else
		{
			sS.Value = mode.Speech;
			sE.Value = mode.Impact;
			sM.Value = mode.Music;
			sP.Value = mode.Level;
			duck.Checked = mode.Duck;
		}
		set.Bypass = false;
		filling = false;
		Apply();
		ShowMode();
		ShowState();
		eng.Fast = mode.Fast;
		if (on && flag != mode.Fast)
		{
			Restart();
		}
	}

	private void ShowMode()
	{
		foreach (Chip chip in chips)
		{
			chip.Selected = chip.Id == mode;
		}
		foreach (ToolStripItem dropDownItem in tMode.DropDownItems)
		{
			if (dropDownItem is ToolStripMenuItem toolStripMenuItem)
			{
				toolStripMenuItem.Checked = (string)toolStripMenuItem.Tag == mode;
			}
		}
		tNight.Checked = night.Checked;
	}

	// Перенос настроек UI в процессор; в ночном режиме ослабляет выстрелы (×0.55)
	// и музыку (×0.7) и не даёт Strength опуститься ниже 100.
	private void Apply()
	{
		if (filling)
		{
			return;
		}
		Mode mode = Mode.Get(this.mode);
		if (this.mode != "custom" && (sS.Value != mode.Speech || sE.Value != mode.Impact || sM.Value != mode.Music || sP.Value != mode.Level || duck.Checked != mode.Duck))
		{
			this.mode = "custom";
			if (eng.Fast)
			{
				eng.Fast = false;
				if (on)
				{
					Restart();
				}
			}
		}
		if (this.mode == "custom")
		{
			custom = new int[5]
			{
				sS.Value,
				sE.Value,
				sM.Value,
				sP.Value,
				duck.Checked ? 1 : 0
			};
		}
		bool flag = night.Checked;
		set.Speech = sS.Value;
		set.Impact = (flag ? ((float)sE.Value * 0.55f) : ((float)sE.Value));
		set.Music = (flag ? ((float)sM.Value * 0.7f) : ((float)sM.Value));
		set.Strength = (flag ? Math.Max(sP.Value, 100) : sP.Value);
		set.Volume = sV.Value;
		set.Duck = duck.Checked;
		sE.Effective = (flag ? ((int)Math.Round((float)sE.Value * 0.55f)) : (-1));
		sM.Effective = (flag ? ((int)Math.Round((float)sM.Value * 0.7f)) : (-1));
		sP.Effective = (flag ? Math.Max(sP.Value, 100) : (-1));
		if (tMode != null)
		{
			ShowMode();
		}
	}

	// Загрузка настроек из settings.txt: ползунки, выход, режим, ночной режим;
	// значения по умолчанию соответствуют пресету «universal».
	private void LoadSettings()
	{
		filling = true;
		custom = new int[5]
		{
			Prefs.Int("speech", 100),
			Prefs.Int("impact", 110),
			Prefs.Int("music", 110),
			Prefs.Int("level", 100),
			Prefs.Int("duck", 1)
		};
		sV.Value = Prefs.Int("volume", 100);
		night.Checked = Prefs.Int("night", 0) == 1;
		string text = Prefs.Str("mode") ?? ((custom[0] == 100 && custom[1] == 110 && custom[2] == 110 && custom[3] == 100 && custom[4] == 1) ? "universal" : "custom");
		filling = false;
		SetMode(text);
	}

	// Сохранение текущих настроек в settings.txt.
	private void SaveSettings()
	{
		Prefs.Set("speech", custom[0]);
		Prefs.Set("impact", custom[1]);
		Prefs.Set("music", custom[2]);
		Prefs.Set("level", custom[3]);
		Prefs.Set("duck", custom[4]);
		Prefs.Set("volume", sV.Value);
		Prefs.Set("mode", mode);
		Prefs.Set("night", night.Checked ? 1 : 0);
		Prefs.Set("lang", L.En ? "en" : "ru");
		Prefs.Set("wason", on ? 1 : 0);
		if (outBox.SelectedItem is AudioDevice audioDevice)
		{
			Prefs.Set("out", audioDevice.Id);
		}
		Prefs.Save();
	}

	private AudioDevice Virt()
	{
		return Audio.PickVirtual();
	}

	private void FillOutputs()
	{
		filling = true;
		try
		{
			string text = ((outBox.SelectedItem is AudioDevice audioDevice) ? audioDevice.Id : Prefs.Str("out"));
			AudioDevice audioDevice2 = Audio.Default();
			outBox.Items.Clear();
			int num = -1;
			int num2 = -1;
			int num3 = -1;
			foreach (AudioDevice item in Audio.Outputs())
			{
				if (!item.IsVirtual)
				{
					int num4 = outBox.Items.Add(item);
					if (item.Id == text)
					{
						num = num4;
					}
					if (audioDevice2 != null && item.Id == audioDevice2.Id && !item.Skip)
					{
						num2 = num4;
					}
					if (num3 < 0 && !item.Skip)
					{
						num3 = num4;
					}
				}
			}
			if (num < 0)
			{
				if (num2 >= 0)
				{
					num = num2;
				}
				else
				{
					num = ((num3 >= 0) ? num3 : ((outBox.Items.Count <= 0) ? (-1) : 0));
				}
			}
			outBox.SelectedIndex = num;
		}
		catch
		{
		}
		filling = false;
	}

	private void Select(string id)
	{
		filling = true;
		for (int i = 0; i < outBox.Items.Count; i++)
		{
			if (((AudioDevice)outBox.Items[i]).Id == id)
			{
				outBox.SelectedIndex = i;
			}
		}
		filling = false;
	}

	public void TurnOn()
	{
		TurnOn(ask: true);
	}

	public void TurnOnQuiet()
	{
		TurnOn(ask: false);
	}

	// Включение обработки: выбор виртуального устройства, при необходимости установка
	// VB-CABLE, Route.Take (смена дефолта), запуск движка и процесса-наблюдателя.
	private void TurnOn(bool ask)
	{
		errText = null;
		try
		{
			FillOutputs();
			AudioDevice audioDevice = Virt();
			AudioDevice audioDevice2 = outBox.SelectedItem as AudioDevice;
			if (audioDevice == null)
			{
				if (ask)
				{
					AskCable();
				}
				return;
			}
			if (audioDevice2 == null)
			{
				if (ask)
				{
					MessageBox.Show(this, L.S("no.out"), L.S("app"));
				}
				return;
			}
			eng.Stop();
			Route.Take(audioDevice.Id, audioDevice2.Id);
			eng.Start(audioDevice.Id, audioDevice2.Id);
			on = true;
			lastVol = -1f;
			StartWatch();
		}
		catch (Exception ex)
		{
			TurnOff();
			if (ask)
			{
				MessageBox.Show(this, L.S("fail.on") + ex.Message, L.S("app"));
			}
		}
		finally
		{
			ShowState();
		}
	}

	// Выключение: остановка движка и возврат исходного маршрута звука.
	private void TurnOff()
	{
		on = false;
		eng.Stop();
		set.Bypass = false;
		try
		{
			Route.Restore();
		}
		catch
		{
		}
		ShowState();
	}

	private void Restart()
	{
		if (!(outBox.SelectedItem is AudioDevice audioDevice))
		{
			TurnOff();
			return;
		}
		try
		{
			eng.Stop();
			Route.Take(eng.InId, audioDevice.Id);
			eng.Start(eng.InId, audioDevice.Id);
			lastVol = -1f;
		}
		catch (Exception)
		{
			TurnOff();
		}
		ShowState();
	}

	private void AskCable()
	{
		if (Setup.HasCable())
		{
			MessageBox.Show(this, L.S("i.has"), L.S("app"));
		}
		else if (MessageBox.Show(this, L.S("need.cable"), L.S("app"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
		{
			ShowWindow();
			Installer installer = new Installer(onlyCable: true);
			installer.ShowDialog(this);
		}
	}

	// Запускает процесс-«наблюдатель» (--watch <pid>): если основной процесс умрёт,
	// наблюдатель вернёт исходное устройство по умолчанию.
	private void StartWatch()
	{
		if (watch == null || watch.HasExited)
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(Application.ExecutablePath, "--watch " + Process.GetCurrentProcess().Id);
			processStartInfo.UseShellExecute = false;
			processStartInfo.CreateNoWindow = true;
			watch = Process.Start(processStartInfo);
		}
	}

	// Быстрый таймер UI: обновляет индикаторы уровней и надпись состояния
	// (говорит/выстрел/музыка/тишина).
	private void Fast()
	{
		if (!Visible || demo)
		{
			return;
		}
		if (!on || eng.Proc == null)
		{
			sS.Meter(-90f);
			sE.Meter(-90f);
			sM.Meter(-90f);
			if (now.Text != "")
			{
				now.Text = "";
			}
			return;
		}
		Processor proc = eng.Proc;
		sS.Meter(proc.MeterS);
		sE.Meter(proc.MeterE);
		sM.Meter(proc.MeterM);
		string key;
		if (proc.MeterIn < -60f)
		{
			key = "now.silence";
		}
		else if (proc.ImpactProb > 0.4f)
		{
			key = "now.impact";
		}
		else
		{
			key = ((proc.SpeechProb > 0.5f) ? "now.speech" : "now.music");
		}
		string text = L.S(key);
		if (now.Text != text)
		{
			now.Text = text;
		}
	}

	// Медленный таймер: синхронизирует громкость/mute с входа на выход, следит за
	// сменой дефолтного устройства и перезапускает движок при ошибках.
	private void Slow()
	{
		if (!on)
		{
			return;
		}
		try
		{
			float volume = Audio.GetVolume(eng.InId);
			bool mute = Audio.GetMute(eng.InId);
			if (lastVol >= 0f && (Math.Abs(volume - lastVol) > 0.001f || mute != lastMute))
			{
				Audio.SetVolume(eng.OutId, volume);
				Audio.SetMute(eng.OutId, mute);
			}
			lastVol = volume;
			lastMute = mute;
			slow.Interval = 250;
			AudioDevice audioDevice = Audio.Default();
			if (audioDevice != null && audioDevice.Id != eng.InId && !audioDevice.IsVirtual && !audioDevice.Skip)
			{
				FillOutputs();
				Select(audioDevice.Id);
				Restart();
			}
			else if (eng.Error != null)
			{
				if ((DateTime.Now - lastFail).TotalSeconds > 20.0)
				{
					fails = 0;
				}
				lastFail = DateTime.Now;
				if (++fails > 4)
				{
					errText = eng.Error;
					TurnOff();
				}
				else
				{
					FillOutputs();
					Restart();
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private void ShowWindow()
	{
		Show();
		if (WindowState == FormWindowState.Minimized)
		{
			WindowState = FormWindowState.Normal;
		}
		Activate();
		BringToFront();
	}

	private void HideToTray()
	{
		Hide();
		if (Prefs.Int("trayhint", 0) == 0)
		{
			tray.ShowBalloonTip(5000, L.S("app"), L.S("tray.hint"), ToolTipIcon.Info);
			Prefs.Set("trayhint", 1);
			Prefs.Save();
		}
	}

	public void Quit()
	{
		quitting = true;
		Close();
	}

	private void UninstallAsk()
	{
		using Form form = new Form();
		form.Text = L.S("m.uninstall").TrimEnd('…');
		form.BackColor = Theme.Back;
		form.ForeColor = Theme.Text;
		form.Font = Theme.F(9.5f, bold: false);
		form.FormBorderStyle = FormBorderStyle.FixedDialog;
		bool maximizeBox = (form.MinimizeBox = false);
		form.MaximizeBox = maximizeBox;
		form.StartPosition = FormStartPosition.CenterParent;
		form.ClientSize = new Size(Theme.S(440), Theme.S(150));
		form.ShowInTaskbar = false;
		Label label = new Label();
		label.Text = L.S("un.ask");
		label.SetBounds(Theme.S(16), Theme.S(16), Theme.S(408), Theme.S(26));
		form.Controls.Add(label);
		CheckBox checkBox = new CheckBox();
		checkBox.Text = L.S("un.cable");
		checkBox.SetBounds(Theme.S(16), Theme.S(48), Theme.S(408), Theme.S(40));
		checkBox.Visible = Setup.HasCable();
		form.Controls.Add(checkBox);
		Button button = Theme.Btn(form, L.S("m.uninstall").TrimEnd('…'), 16, 100, 200, 34, 10f);
		button.DialogResult = DialogResult.OK;
		button.BackColor = Color.FromArgb(150, 60, 60);
		button.ForeColor = Color.White;
		button.Tag = "danger";
		Button button2 = Theme.Btn(form, L.S("i.close"), 224, 100, 200, 34, 10f);
		button2.DialogResult = DialogResult.Cancel;
		form.AcceptButton = button2;
		form.CancelButton = button2;
		if (form.ShowDialog(this) != DialogResult.OK)
		{
			return;
		}
		TurnOff();
		bool flag2 = false;
		if (checkBox.Checked)
		{
			try
			{
				flag2 = Setup.UninstallCable();
			}
			catch
			{
			}
		}
		Setup.Uninstall();
		MessageBox.Show(this, L.S(flag2 ? "un.reboot" : "un.done"), L.S("app"));
		quitting = true;
		noSave = true;
		Close();
	}

	protected override void OnFormClosing(FormClosingEventArgs e)
	{
		if (!quitting && (e.CloseReason == CloseReason.UserClosing || e.CloseReason == CloseReason.None))
		{
			e.Cancel = true;
			HideToTray();
			return;
		}
		if (!noSave)
		{
			SaveSettings();
		}
		TurnOff();
		tray.Visible = false;
		tray.Dispose();
		// ИСПРАВЛЕНО (Астра, облачное ревью): отписываемся от статических событий,
		// иначе они удерживают ссылку на форму и та не уничтожается (утечка памяти).
		Theme.Changed -= OnThemeChanged;
		SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
		L.Changed -= OnLangChanged;
		base.OnFormClosing(e);
	}

	// ИСПРАВЛЕНО (Астра, облачное ревью): именованные обработчики статических
	// событий формы — подписаны в конструкторе, отписаны в OnFormClosing.
	private void OnThemeChanged(object param0, EventArgs param1)
	{
		if (!IsDisposed)
		{
			Repaint();
		}
	}

	private void OnUserPreferenceChanged(object param0, UserPreferenceChangedEventArgs param1)
	{
		if (Theme.Mode == "auto" && Theme.Dark != Theme.SystemDark)
		{
			try
			{
				BeginInvoke(new Action(Theme.Apply));
			}
			catch
			{
			}
		}
	}

	private void OnLangChanged(object param0, EventArgs param1)
	{
		Relabel();
		Prefs.Set("lang", L.En ? "en" : "ru");
		Prefs.Save();
	}

	public void NightDemo()
	{
		night.Checked = true;
	}

	public void DemoOn()
	{
		demo = true;
		on = true;
		ShowState();
		now.Text = L.S("now.speech");
	}

	public void Shot(string file)
	{
		noSave = true;
		Show();
		Application.DoEvents();
		using Bitmap bitmap = new Bitmap(Width, Height);
		DrawToBitmap(bitmap, new Rectangle(0, 0, Width, Height));
		bitmap.Save(file);
	}
}
// Форма установки: копирование программы, ярлыки, автозапуск и (опционально)
// установка VB-CABLE с проверкой цифровой подписи.
internal class Installer : Form
{
	private readonly bool cableOnly;

	private Label text;

	private Label step;

	private CheckBox desk;

	private CheckBox auto;

	private Button go;

	private Button close;

	private Button lang;

	private bool done;

	private bool finished;

	public bool Done => finished;

	public Installer(bool onlyCable)
	{
		cableOnly = onlyCable;
		using (Graphics graphics = CreateGraphics())
		{
			Theme.K = graphics.DpiX / 96f;
		}
		BackColor = Theme.Back;
		ForeColor = Theme.Text;
		Font = Theme.F(9.5f, bold: false);
		AutoScaleMode = AutoScaleMode.None;
		Icon = Theme.AppIcon;
		FormBorderStyle = FormBorderStyle.FixedSingle;
		MaximizeBox = false;
		StartPosition = FormStartPosition.CenterScreen;
		ClientSize = new Size(Theme.S(520), Theme.S(cableOnly ? 200 : 430));
		Label label = new Label();
		label.Font = Theme.Thin(19f);
		label.ForeColor = (Theme.Dark ? Theme.Accent : Theme.Text);
		label.SetBounds(Theme.S(20), Theme.S(16), Theme.S(400), Theme.S(36));
		label.Tag = "h";
		Controls.Add(label);
		lang = Theme.Btn(this, "", 430, 18, 70, 30, 9f);
		lang.Click += (object param0, EventArgs param1) =>
		{
			L.Set(!L.En);
			Relabel();
		};
		text = new Label();
		text.SetBounds(Theme.S(20), Theme.S(60), Theme.S(480), Theme.S(220));
		text.ForeColor = Theme.Dim;
		Controls.Add(text);
		desk = new CheckBox();
		desk.SetBounds(Theme.S(20), Theme.S(286), Theme.S(480), Theme.S(26));
		desk.Checked = Setup.WantDesktop;
		Controls.Add(desk);
		auto = new CheckBox();
		auto.SetBounds(Theme.S(20), Theme.S(312), Theme.S(480), Theme.S(26));
		auto.Checked = Setup.WantAutostart;
		Controls.Add(auto);
		step = new Label();
		step.SetBounds(Theme.S(20), Theme.S(cableOnly ? 60 : 340), Theme.S(480), Theme.S(cableOnly ? 80 : 40));
		step.ForeColor = Theme.Text;
		Controls.Add(step);
		go = Theme.Btn(this, "", 20, cableOnly ? 146 : 380, 236, 38, 11f);
		go.BackColor = Theme.Accent;
		go.ForeColor = Theme.OnAccent;
		go.Tag = "accent";
		go.Font = Theme.F(11f, bold: true);
		close = Theme.Btn(this, "", 264, cableOnly ? 146 : 380, 236, 38, 11f);
		go.Click += (object param0, EventArgs param1) =>
		{
			if (done)
			{
				Launch();
				Close();
			}
			else
			{
				Run();
			}
		};
		close.Click += (object param0, EventArgs param1) =>
		{
			Close();
		};
		if (cableOnly)
		{
			text.Visible = (desk.Visible = (auto.Visible = (go.Visible = false)));
			lang.Visible = false;
			close.Enabled = false;
			Shown += (object param0, EventArgs param1) =>
			{
				Run();
			};
		}
		Relabel();
		HandleCreated += (object param0, EventArgs param1) =>
		{
			Theme.TitleBar(this);
		};
	}

	private void Relabel()
	{
		Text = L.S("i.title");
		foreach (Control control in Controls)
		{
			if ("h".Equals(control.Tag))
			{
				control.Text = (cableOnly ? "VB-CABLE" : L.S("title"));
			}
		}
		lang.Text = (L.En ? "Русский" : "English");
		text.Text = L.S("i.text");
		desk.Text = L.S("i.desk");
		auto.Text = L.S("i.auto");
		Button button = go;
		string key;
		if (done)
		{
			key = "i.run";
		}
		else
		{
			key = ((Setup.Installed || Setup.OldInstalled) ? "i.update" : "i.go");
		}
		button.Text = L.S(key);
		close.Text = L.S("i.close");
	}

	private void Lock(bool l)
	{
		CheckBox[] array = new CheckBox[2] { desk, auto };
		foreach (CheckBox checkBox in array)
		{
			checkBox.AutoCheck = !l;
			checkBox.Cursor = (l ? Cursors.Default : Cursors.Hand);
		}
	}

	private void Say(string s)
	{
		if (InvokeRequired)
		{
			BeginInvoke(new Action<string>(Say), s);
		}
		else
		{
			step.Text = s;
		}
	}

	private void Run()
	{
		go.Enabled = false;
		close.Enabled = false;
		lang.Enabled = false;
		Lock(l: true);
		bool d = desk.Checked;
		bool a = auto.Checked;
		Thread thread = new Thread(() =>
		{
			bool ok = true;
			string res;
			try
			{
				if (!Setup.WinOk)
				{
					throw new Exception(L.S("i.old"));
				}
				if (!cableOnly)
				{
					Say(L.S("i.copy"));
					Setup.CopyProgram(d, a);
					Prefs.Set("lang", L.En ? "en" : "ru");
					Prefs.Save();
				}
				if (Environment.GetEnvironmentVariable("RZ_NOCABLE") != null)
				{
					res = L.S("i.ok");
				}
				else if (Setup.HasCable())
				{
					res = (cableOnly ? L.S("i.has") : L.S("i.ok"));
				}
				else
				{
					Setup.CableResult cableResult = Setup.InstallCable(Say);
					res = cableResult switch
					{
						Setup.CableResult.Reboot => L.S("i.reboot"), 
						Setup.CableResult.Ok => L.S("i.ok"), 
						_ => L.S("i.cancel"), 
					};
					if (cableResult == Setup.CableResult.Ok && cableOnly)
					{
						res = "VB-CABLE ✓";
					}
				}
			}
			catch (Exception ex)
			{
				res = L.S("i.err") + ex.Message;
				ok = false;
			}
			BeginInvoke((Action)(() =>
			{
				step.Text = res;
				close.Enabled = true;
				lang.Enabled = true;
				finished = true;
				if (ok && !cableOnly)
				{
					done = true;
					go.Enabled = true;
					Relabel();
					go.Focus();
				}
				else if (!ok && !cableOnly)
				{
					go.Enabled = true;
					Lock(l: false);
				}
			}));
		});
		thread.IsBackground = true;
		thread.SetApartmentState(ApartmentState.STA);
		thread.Start();
	}

	private void Launch()
	{
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(Setup.Exe);
			processStartInfo.UseShellExecute = false;
			processStartInfo.WorkingDirectory = Setup.Dir;
			Process.Start(processStartInfo);
		}
		catch
		{
		}
	}

	public void Shot(string file)
	{
		Show();
		Application.DoEvents();
		using Bitmap bitmap = new Bitmap(Width, Height);
		DrawToBitmap(bitmap, new Rectangle(0, 0, Width, Height));
		bitmap.Save(file);
	}

	public void AutoRun()
	{
		Shown += (object param0, EventArgs param1) =>
		{
			Run();
		};
	}
}
// Точка входа: разбор аргументов (--watch, --quit, --uninstall, --tray и др.),
// инициализация темы/иконки и запуск окна или установщика.
internal static class Program
{
	[DllImport("user32.dll")]
	private static extern bool SetProcessDPIAware();

	private static bool Has(string[] a, string k)
	{
		return Array.IndexOf(a, k) >= 0;
	}

	private static string Arg(string[] a, string k)
	{
		int num = Array.IndexOf(a, k);
		if (num < 0 || num + 1 >= a.Length)
		{
			return null;
		}
		return a[num + 1];
	}

	[STAThread]
	// Точка входа: --watch (наблюдатель маршрута), --quit, --uninstall, --tray и др.;
	// затем инициализация и запуск окна или установщика.
	private static int Main(string[] a)
	{
		if (Has(a, "--watch"))
		{
			try
			{
				Process.GetProcessById(int.Parse(Arg(a, "--watch"))).WaitForExit();
			}
			catch
			{
			}
			Thread.Sleep(300);
			try
			{
				Route.Restore();
			}
			catch
			{
			}
			return 0;
		}
		if (Has(a, "--quit"))
		{
			Setup.QuitRunning();
			return 0;
		}
		SetProcessDPIAware();
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		try
		{
			using System.IO.Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico");
			Theme.AppIcon = new Icon(stream);
		}
		catch
		{
			try
			{
				Theme.AppIcon = Icon.ExtractAssociatedIcon(Setup.Self);
			}
			catch
			{
				Theme.AppIcon = SystemIcons.Application;
			}
		}
		Prefs.Load();
		Theme.Set(Prefs.Str("theme") ?? "auto");
		if (Arg(a, "--theme") != null)
		{
			Theme.Set(Arg(a, "--theme"));
		}
		string text = Arg(a, "--lang") ?? Prefs.Str("lang");
		if (text != null)
		{
			L.En = text == "en";
		}
		if (Has(a, "--uninstall"))
		{
			Setup.QuitRunning();
			if (Has(a, "--silent"))
			{
				Setup.Uninstall();
				return 0;
			}
		}
		if (!Setup.IsInstalledCopy && !Has(a, "--portable"))
		{
			Installer f = new Installer(onlyCable: false);
			if (Arg(a, "--shot-setup") != null)
			{
				f.Shot(Arg(a, "--shot-setup"));
				return 0;
			}
			if (Has(a, "--install-silent"))
			{
				f.AutoRun();
				f.Shown += (object param0, EventArgs param1) =>
				{
					System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
					timer.Interval = 300;
					timer.Tick += (object obj7, EventArgs e) =>
					{
						if (f.Done)
						{
							f.Close();
						}
					};
					timer.Start();
				};
			}
			Application.Run(f);
			return 0;
		}
		if (Arg(a, "--shot") != null)
		{
			Main_.ShotOnly = true;
			Main_ main_ = new Main_(hidden: false);
			if (Has(a, "--demo-on"))
			{
				main_.DemoOn();
			}
			if (Has(a, "--night"))
			{
				main_.NightDemo();
			}
			if (Arg(a, "--switch") != null)
			{
				main_.Show();
				Application.DoEvents();
				Theme.Set(Arg(a, "--switch"));
			}
			main_.Shot(Arg(a, "--shot"));
			main_.Quit();
			return 0;
		}
		bool createdNew;
		using (new Mutex(initiallyOwned: true, "Equilo.single", out createdNew))
		{
			if (!createdNew)
			{
				try
				{
					using EventWaitHandle eventWaitHandle = EventWaitHandle.OpenExisting("Equilo.show");
					eventWaitHandle.Set();
				}
				catch
				{
				}
				return 0;
			}
			GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency;
			try
			{
				Route.Restore();
			}
			catch
			{
			}
			bool flag = Has(a, "--tray");
			Main_ f2 = new Main_(flag);
			if (Has(a, "--uninstall"))
			{
				f2.Shown += (object param0, EventArgs param1) =>
				{
					f2.BeginInvoke((Action)(() =>
					{
						typeof(Main_).GetMethod("UninstallAsk", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(f2, null);
					}));
				};
			}
			if (Has(a, "--on") || Prefs.Int("autoon", 0) == 1)
			{
				if (flag)
				{
					// ИСПРАВЛЕНО (Астра): HandleCreated срабатывает ещё в конструкторе Main_
					// (CreateGraphics создаёт дескриптор окна), поэтому обработчик, навешанный
					// здесь после конструктора, никогда не вызывается — в режиме трея
					// тихое включение при старте не срабатывало. Дескриптор уже существует:
					// откладываем вызов через BeginInvoke — он выполнится, когда
					// Application.Run запустит цикл сообщений. Запасной вариант —
					// HandleCreated, если бы дескриптора не было.
					if (f2.IsHandleCreated)
					{
						f2.BeginInvoke(new Action(f2.TurnOnQuiet));
					}
					else
					{
						f2.HandleCreated += (object param0, EventArgs param1) =>
						{
							f2.BeginInvoke(new Action(f2.TurnOnQuiet));
						};
					}
				}
				else
				{
					f2.Shown += (object param0, EventArgs param1) =>
					{
						f2.TurnOn();
					};
				}
			}
			Application.Run(f2);
		}
		return 0;
	}
}
