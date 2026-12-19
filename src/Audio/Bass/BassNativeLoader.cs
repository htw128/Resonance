using System.Runtime.InteropServices;
using ManagedBass;

namespace OCES.Resonance.Audio;

public class BassNativeLoader
{
    /// <summary>环境变量：显式指定原生库所在目录，优先级最高。</summary>
    public const string NativeDirectoryEnvironmentVariable = "BASS_NATIVE_DIRECTORY";

    static readonly Lock Gate = new();
    static bool _probed;
    static bool _loaded;
    static Version? _bassVersion;
    static AudioUnavailableReason? _error;
    static string? _bassPath;

    /// <summary>实际加载到的 libbass 文件路径，供日志使用。</summary>
    public static string? BassPath
    {
        get { return _bassPath; }
    }

    public static bool TryLoad(out AudioUnavailableReason? error, out Version? bassVersion)
    {
        lock (Gate)
        {
            if (!_probed)
            {
                _probed = true;
                _loaded = Probe(out _error, out _bassPath, out _bassVersion);
            }
            
            error = _error;
            bassVersion = _bassVersion;
            return _loaded;
        }
    }

    //public static string? FindPlugin(string bassName) => FindFile(NativePluginFilName(bassName));

    static IEnumerable<string> CandidateDirectories()
    {
        // 1) 环境变量覆盖
        string? custom = Environment.GetEnvironmentVariable(NativeDirectoryEnvironmentVariable);
        if (!string.IsNullOrEmpty(custom))
        {
            yield return custom;
        }
        
        // 2) 输出目录下的 native/
        yield return Path.Combine(AppContext.BaseDirectory, "native");
        
        // 不加开发期兜底。这样输出有问题随时发现随时调整，而不是打包放到别的电脑上了以后才发现有问题 
    }
    
    static bool Probe(out AudioUnavailableReason? error, out string? bassPath, out Version? bassVersion)
    {
        error = null;
        bassPath = null;
        bassVersion = null;

        string fileName = NativeFileName();
        if (fileName.Length == 0)
        {
            error = new AudioUnavailableReason(AudioUnavailableKind.PlatformNotSupported,
                RuntimeInformation.RuntimeIdentifier);
            return false;
        }

        List<string> searched = [];
        string? file = null;
        foreach (string dir in CandidateDirectories())
        {
            string candidate = Path.Combine(dir, fileName);
            searched.Add(candidate);
            if (File.Exists(candidate))
            {
                file = candidate; break;
            }
        }

        if (file is null)
        {
            // Detail 只放技术细节（搜索过的路径），文案由 UI 层本地化
            error = new AudioUnavailableReason(AudioUnavailableKind.NativeLibraryNotFound,
                string.Join(Environment.NewLine, searched.Select(p => "  " + p)));
            return false;
        }

        try
        {
            NativeLibrary.SetDllImportResolver(typeof(Bass).Assembly,
                (name, _, _) => name == "bass" ? NativeLibrary.Load(file) : IntPtr.Zero);
        }
        catch (InvalidOperationException)
        {
            
        }
        
        try
        {
            bassVersion = Bass.Version;
        }
        catch (Exception exception) when (exception is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            // Gatekeeper/隔离属性等平台提示由 UI 层按 Kind 追加，这里只放原始异常信息
            error = new AudioUnavailableReason(AudioUnavailableKind.NativeLibraryLoadFailed, exception.Message);
            return false;
        }

        bassPath = file;
        return  true;
    }

    static string NativeFileName()
    {
        if (OperatingSystem.IsWindows()) return "bass.dll";
        if (OperatingSystem.IsMacOS())   return "libbass.dylib";
        if (OperatingSystem.IsLinux())   return "libbass.so";

        return "";
    }
}
