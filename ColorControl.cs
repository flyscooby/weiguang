using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;

static partial class Native {
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct MonitorInfo { public int Size; public int L,T,R,B,WL,WT,WR,WB; public uint Flags; [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string Device; }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct DisplayDevice { public int Size; [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string Name; [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string Description; public uint Flags; [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string ID; [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string Key; }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr h,ref MonitorInfo info);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool EnumDisplayDevices(string device,uint index,ref DisplayDevice result,uint flags);
    [DllImport("dxva2.dll")] public static extern bool GetMonitorContrast(IntPtr h,out uint min,out uint value,out uint max);
    [DllImport("dxva2.dll")] public static extern bool SetMonitorContrast(IntPtr h,uint value);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left,Top,Right,Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct LastInputInfo { public uint Size; public uint Time; }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out Rect rect);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInputInfo info);
    public static int IdleSeconds() {
        try {
            var info=new LastInputInfo { Size=(uint)Marshal.SizeOf(typeof(LastInputInfo)) };
            if(!GetLastInputInfo(ref info)) return 0;
            uint elapsed=unchecked((uint)Environment.TickCount-info.Time);
            return (int)Math.Min(Int32.MaxValue,elapsed/1000);
        } catch { return 0; }
    }
    public static bool IsForegroundFullscreen(IntPtr ownHandle) {
        try {
            IntPtr hwnd=GetForegroundWindow();
            if(hwnd==IntPtr.Zero || hwnd==ownHandle || !IsWindowVisible(hwnd)) return false;
            uint pid; GetWindowThreadProcessId(hwnd,out pid);
            if(pid==(uint)System.Diagnostics.Process.GetCurrentProcess().Id) return false;
            Rect rect; if(!GetWindowRect(hwnd,out rect)) return false;
            var screen=System.Windows.Forms.Screen.FromHandle(hwnd).Bounds;
            return rect.Left<=screen.Left+2 && rect.Top<=screen.Top+2 && rect.Right>=screen.Right-2 && rect.Bottom>=screen.Bottom-2;
        } catch { return false; }
    }
    public static string DisplayIdentity(IntPtr h) {
        var info=new MonitorInfo { Size=Marshal.SizeOf(typeof(MonitorInfo)) };
        if(!GetMonitorInfo(h,ref info)) throw new Exception("无法识别显示器，已停止修改。");
        var device=new DisplayDevice { Size=Marshal.SizeOf(typeof(DisplayDevice)) };
        if(EnumDisplayDevices(info.Device,0,ref device,1) && !String.IsNullOrWhiteSpace(device.ID)) return device.ID;
        return info.Device;
    }
    public static string MonitorLabel(IntPtr h,string fallback,string friendly) {
        string name=String.IsNullOrWhiteSpace(friendly)?fallback:friendly;
        try {
            var info=new MonitorInfo { Size=Marshal.SizeOf(typeof(MonitorInfo)) };
            if(GetMonitorInfo(h,ref info)) {
                int width=info.R-info.L,height=info.B-info.T;
                if(width>0 && height>0) name+=" · "+width+"×"+height;
                if((info.Flags&1)!=0) name+=" · 主屏";
            }
        } catch {}
        return name;
    }
    public static void ApplyWindowChrome(IntPtr h,bool dark) {
        try { int mode=dark?1:0; DwmSetWindowAttribute(h,20,ref mode,4); int rounded=2; DwmSetWindowAttribute(h,33,ref rounded,4); } catch {}
    }
    public static void ApplyDarkChrome(IntPtr h) { ApplyWindowChrome(h,true); }
}

public class ScreenSnapshot {
    public string Identity;
    public uint Brightness;
    public uint[] Gains;
    public bool HasContrast,HasPreset;
    public uint Contrast,Preset;
    public bool KeepApplied;
    public ComfortProfile Applied;
    public DateTime PauseUntilUtc,ManualUntilUtc;
}
public class ComfortProfile {
    public const int MinBrightness=5;
    public int Brightness=50, Warmth=5000, Blue=10, Contrast=-1;
    public ComfortProfile Copy() { return (ComfortProfile)MemberwiseClone(); }
    public void Validate() { Brightness=Math.Max(MinBrightness,Math.Min(100,Brightness)); Warmth=Math.Max(3500,Math.Min(6500,Warmth)); Blue=Math.Max(0,Math.Min(40,Blue)); Contrast=Math.Max(-1,Math.Min(100,Contrast)); }
}
public class ComfortSettings {
    public bool TrayHintShown,RestReminderEnabled;
    public bool ScheduleEnabled,ResumeOnWake=true,SuspendInFullscreen=true,RestGentleMode=true;
    public bool StartWithWindows,PerceptualBrightness,LightTheme;
    public int RestMinutes=20,RestBreakSeconds=20,RestSnoozeMinutes=5,RestTodayReminded,RestTodayCompleted,RestTodaySnoozed;
    public string RestStatDate="";
    public int ScheduleMode;
    public string DayPreset="护眼",NightPreset="夜间";
    public double Latitude=39.9,Longitude=116.4;
    public List<ComfortPreset> Presets=new List<ComfortPreset>();
    public int WindowX=int.MinValue,WindowY=int.MinValue,WindowWidth=900,WindowHeight=752;
    public int DayStart=480,NightStart=1260,TransitionMinutes=30;
    public ComfortProfile Eye=new ComfortProfile();
    public ComfortProfile Night=new ComfortProfile { Brightness=20,Warmth=3800,Blue=20 };
    public static string FilePath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"comfort-settings.xml");
    static void Normalize(ComfortSettings s) {
        s.RestMinutes=Math.Max(5,Math.Min(120,s.RestMinutes));
        s.RestBreakSeconds=Math.Max(5,Math.Min(120,s.RestBreakSeconds));
        s.RestSnoozeMinutes=Math.Max(1,Math.Min(30,s.RestSnoozeMinutes));
        s.RestTodayReminded=Math.Max(0,s.RestTodayReminded); s.RestTodayCompleted=Math.Max(0,s.RestTodayCompleted); s.RestTodaySnoozed=Math.Max(0,s.RestTodaySnoozed);
        if(s.RestStatDate==null) s.RestStatDate="";
        s.ScheduleMode=s.ScheduleMode==1?1:0;
        if(String.IsNullOrWhiteSpace(s.DayPreset)) s.DayPreset="护眼"; if(String.IsNullOrWhiteSpace(s.NightPreset)) s.NightPreset="夜间";
        if(Double.IsNaN(s.Latitude) || Double.IsInfinity(s.Latitude)) s.Latitude=39.9; s.Latitude=Math.Max(-90,Math.Min(90,s.Latitude));
        if(Double.IsNaN(s.Longitude) || Double.IsInfinity(s.Longitude)) s.Longitude=116.4; s.Longitude=Math.Max(-180,Math.Min(180,s.Longitude));
        if(s.Presets==null) s.Presets=new List<ComfortPreset>();
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for(int i=s.Presets.Count-1;i>=0;i--) {
            var p=s.Presets[i];
            if(p==null || String.IsNullOrWhiteSpace(p.Name) || p.Profile==null) { s.Presets.RemoveAt(i); continue; }
            p.Name=p.Name.Trim();
            if(p.Name.Length>20) p.Name=p.Name.Substring(0,20);
            if(!names.Add(p.Name)) { s.Presets.RemoveAt(i); continue; }
            p.Profile.Validate();
        }
        if(s.WindowWidth<680 || s.WindowWidth>4000) s.WindowWidth=900;
        if(s.WindowHeight<480 || s.WindowHeight>3000) s.WindowHeight=752;
    }
    static ComfortSettings Read(string path) {
        using(var f=File.OpenRead(path)) {
            var s=(ComfortSettings)new XmlSerializer(typeof(ComfortSettings)).Deserialize(f);
            if(s==null || s.Eye==null || s.Night==null) throw new InvalidDataException("配置内容不完整。");
            s.Eye.Validate(); s.Night.Validate(); SchedulePlan.Validate(s); Normalize(s); return s;
        }
    }
    public static ComfortSettings Load() {
        try { return Read(FilePath); }
        catch { try { return Read(FilePath+".bak"); } catch { return new ComfortSettings(); } }
    }
    public void Save() {
        using(var f=File.Create(FilePath+".tmp")) new XmlSerializer(typeof(ComfortSettings)).Serialize(f,this);
        if(File.Exists(FilePath)) {
            try { File.Copy(FilePath,FilePath+".bak",true); } catch {}
            File.Replace(FilePath+".tmp",FilePath,null);
        } else File.Move(FilePath+".tmp",FilePath);
    }
}
static class Storage {
    public static string BaseDirectory=AppDomain.CurrentDomain.BaseDirectory;
    public static bool UsingFallback;
    static bool CanWrite(string dir) {
        try { string probe=Path.Combine(dir,".weiguang-"+Guid.NewGuid().ToString("N")+".tmp"); using(File.Create(probe)) {} File.Delete(probe); return true; } catch { return false; }
    }
    static void Migrate(string from,string to) {
        try {
            string source=Path.Combine(from,"comfort-settings.xml"),target=Path.Combine(to,"comfort-settings.xml");
            if(!File.Exists(target) && File.Exists(source)) File.Copy(source,target);
        } catch {}
        try {
            string source=Path.Combine(from,"recovery"),target=Path.Combine(to,"recovery");
            if(Directory.Exists(source)) {
                Directory.CreateDirectory(target);
                foreach(var file in Directory.GetFiles(source,"*.xml")) { string copy=Path.Combine(target,Path.GetFileName(file)); if(!File.Exists(copy)) { try { File.Copy(file,copy); } catch {} } }
            }
        } catch {}
    }
    public static void Initialize() {
        string exeDir=AppDomain.CurrentDomain.BaseDirectory,target=exeDir;
        if(!CanWrite(target)) {
            target=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Weiguang");
            try { Directory.CreateDirectory(target); } catch {}
            UsingFallback=true; Migrate(exeDir,target);
        }
        BaseDirectory=target; ComfortSettings.FilePath=Path.Combine(target,"comfort-settings.xml"); Display.DataDirectory=target;
    }
}

sealed partial class Display {
    internal static string DataDirectory=AppDomain.CurrentDomain.BaseDirectory;
    public static bool PerceptualBrightness;
    const double BrightnessGamma=1.8;
    public string Identity;
    public bool HasRgb,HasContrast;
    public uint[] Gains=new uint[3], GainMin=new uint[3],GainMax=new uint[3];
    public uint ContrastMin,ContrastMax,ContrastValue;
    public int Warmth=6500,Blue;
    public bool NeedsRecovery;
    public ScreenSnapshot Baseline;
    public bool HasChanges { get { return Baseline!=null; } }
    public bool HasAppliedProfile { get { return Baseline!=null && Baseline.Applied!=null; } }
    public int ContrastPercent { get { return ContrastMax>ContrastMin?(int)Math.Round(100.0*(ContrastValue-ContrastMin)/(ContrastMax-ContrastMin)):0; } }
    uint LastTargetRaw;
    public int Percent {
        get {
            if(Max<=Min) return 0;
            double raw=Math.Max(0,Math.Min(1,(Current-Min)/(double)(Max-Min)));
            double value=PerceptualBrightness?Math.Pow(raw,1.0/BrightnessGamma):raw;
            return (int)Math.Round(100*value);
        }
    }
    string RecoveryPath {
        get { using(var hash=SHA256.Create()) { string key=BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(Identity))).Replace("-",""); return Path.Combine(DataDirectory,"recovery",key+".xml"); } }
    }
    public void InitializeColor() {
        HasRgb=WmiPath==null;
        if(HasRgb) for(int i=0;i<3;i++) { if(!Native.GetMonitorRedGreenOrBlueGain(Handle,i,out GainMin[i],out Gains[i],out GainMax[i]) || GainMax[i]<=GainMin[i] || Gains[i]<GainMin[i] || Gains[i]>GainMax[i]) HasRgb=false; }
        HasContrast=WmiPath==null && Native.GetMonitorContrast(Handle,out ContrastMin,out ContrastValue,out ContrastMax) && ContrastMax>ContrastMin;
        if(LoadBaseline()) {
            if(!Baseline.KeepApplied) RestoreOriginal();
            else if(Baseline.Applied!=null) { Baseline.Applied.Validate(); Warmth=Baseline.PauseUntilUtc>DateTime.MinValue?6500:Baseline.Applied.Warmth; Blue=Baseline.PauseUntilUtc>DateTime.MinValue?0:Baseline.Applied.Blue; Mode=Baseline.PauseUntilUtc>DateTime.MinValue?"暂停":"已保存"; }
        }
    }
    internal bool LoadBaseline() {
        if(File.Exists(RecoveryPath)) {
            using(var f=File.OpenRead(RecoveryPath)) Baseline=(ScreenSnapshot)new XmlSerializer(typeof(ScreenSnapshot)).Deserialize(f);
            if(Baseline.Identity!=Identity) { Baseline=null; throw new Exception("恢复记录与显示器不匹配。"); }
            return true;
        }
        return false;
    }
    public ScreenSnapshot Capture() {
        Read(); var s=new ScreenSnapshot { Identity=Identity,Brightness=Current,HasContrast=HasContrast };
        if(HasRgb) { s.Gains=new uint[3]; for(int i=0;i<3;i++) { uint lo,hi; if(!Native.GetMonitorRedGreenOrBlueGain(Handle,i,out lo,out s.Gains[i],out hi)) throw new Exception("读取颜色失败，未应用新设置。"); } Gains=(uint[])s.Gains.Clone(); }
        if(HasContrast) { uint lo,hi; if(!Native.GetMonitorContrast(Handle,out lo,out s.Contrast,out hi)) throw new Exception("读取对比度失败。"); ContrastValue=s.Contrast; }
        if(WmiPath==null) { uint type,max; s.HasPreset=Native.GetVCPFeatureAndVCPFeatureReply(Handle,0x14,out type,out s.Preset,out max) && s.Preset>0 && s.Preset<=255; }
        return s;
    }
    void SaveBaseline(ScreenSnapshot s) {
        Directory.CreateDirectory(Path.GetDirectoryName(RecoveryPath));
        using(var f=File.Create(RecoveryPath+".tmp")) new XmlSerializer(typeof(ScreenSnapshot)).Serialize(f,s);
        if(File.Exists(RecoveryPath)) throw new Exception("存在未恢复的屏幕记录，请先恢复原始设置。");
        File.Move(RecoveryPath+".tmp",RecoveryPath); Baseline=s;
    }
    void WriteBaseline() {
        Directory.CreateDirectory(Path.GetDirectoryName(RecoveryPath));
        using(var f=File.Create(RecoveryPath+".tmp")) new XmlSerializer(typeof(ScreenSnapshot)).Serialize(f,Baseline);
        if(File.Exists(RecoveryPath)) File.Replace(RecoveryPath+".tmp",RecoveryPath,null);
        else File.Move(RecoveryPath+".tmp",RecoveryPath);
    }
    static double[] KelvinRgb(int kelvin) {
        double t=kelvin/100.0,r,g,b;
        r=t<=66?255:329.698727446*Math.Pow(t-60,-0.1332047592);
        g=t<=66?99.4708025861*Math.Log(t)-161.1195681661:288.1221695283*Math.Pow(t-60,-0.0755148492);
        b=t>=66?255:(t<=19?0:138.5177312231*Math.Log(t-10)-305.0447927307);
        return new[]{Math.Max(0,Math.Min(255,r))/255.0,Math.Max(0,Math.Min(255,g))/255.0,Math.Max(0,Math.Min(255,b))/255.0};
    }
    public static double[] ColorFactors(int kelvin,int blue) {
        kelvin=Math.Max(3500,Math.Min(6500,kelvin)); blue=Math.Max(0,Math.Min(40,blue));
        // Approximate black-body white point relative to the monitor's 6500 K baseline.
        var reference=KelvinRgb(6500); var target=KelvinRgb(kelvin);
        double r=Math.Min(1,target[0]/reference[0]),g=Math.Min(1,target[1]/reference[1]),b=Math.Min(1,target[2]/reference[2]);
        return new[]{r,g,b*(1-blue/100.0)};
    }
    public void ApplyComfort(ComfortProfile profile,DateTime? manualUntil=null) {
        profile=profile.Copy(); profile.Validate();
        if(!HasRgb && (profile.Warmth<6500 || profile.Blue>0)) throw new Exception("此屏幕不支持 RGB 调节，未应用该颜色模式。");
        var before=Capture(); bool newBaseline=Baseline==null;
        if(newBaseline) SaveBaseline(before);
        bool wasKept=Baseline.KeepApplied; var previousProfile=Baseline.Applied;
        DateTime previousPause=Baseline.PauseUntilUtc,previousManual=Baseline.ManualUntilUtc;
        try {
            // Mark the transaction unfinished before any hardware write.
            Baseline.KeepApplied=false; WriteBaseline();
            Set(profile.Brightness);
            if(HasRgb) {
                var f=ColorFactors(profile.Warmth,profile.Blue); var expected=new uint[3];
                for(int i=0;i<3;i++) expected[i]=GainMin[i]+(uint)Math.Round((Baseline.Gains[i]-GainMin[i])*f[i]);
                SetGains(expected);
            }
            if(HasContrast) {
                uint contrast=profile.Contrast<0?Baseline.Contrast:ContrastMin+(uint)Math.Round((ContrastMax-ContrastMin)*profile.Contrast/100.0);
                if(ContrastValue!=contrast && !Native.SetMonitorContrast(Handle,contrast)) throw new Exception("对比度调节失败。");
                uint lo,hi; if(!Native.GetMonitorContrast(Handle,out lo,out ContrastValue,out hi) || ContrastValue!=contrast) throw new Exception("显示器未确认对比度。");
            }
            Read(); uint tolerance=(uint)Math.Max(1,(Max-Min)/100); if(Math.Abs((long)Current-(long)LastTargetRaw)>tolerance) throw new Exception("显示器未确认目标亮度。");
            Baseline.Applied=profile.Copy(); Baseline.KeepApplied=true; Baseline.PauseUntilUtc=DateTime.MinValue; if(manualUntil.HasValue) Baseline.ManualUntilUtc=manualUntil.Value; WriteBaseline();
            Warmth=profile.Warmth; Blue=profile.Blue; NeedsRecovery=false;
        } catch(Exception failure) {
            try { RestoreSnapshot(before); if(newBaseline) { File.Delete(RecoveryPath); Baseline=null; } else { Baseline.KeepApplied=wasKept; Baseline.Applied=previousProfile; Baseline.PauseUntilUtc=previousPause; Baseline.ManualUntilUtc=previousManual; WriteBaseline(); } }
            catch(Exception rollback) { throw new Exception("设置未完成，恢复也未完成。请点击恢复原始设置。"+failure.Message+" / "+rollback.Message); }
            throw new Exception("设置未完成，已回退。"+failure.Message);
        }
    }
    void SetGains(uint[] values) {
        if(values==null || values.Length!=3 || !HasRgb) throw new Exception("缺少有效的颜色恢复数据。");
        for(int i=0;i<3;i++) {
            if(values[i]<GainMin[i] || values[i]>GainMax[i]) throw new Exception("颜色参数超出显示器范围。");
            uint lo,now,hi;
            if(!Native.GetMonitorRedGreenOrBlueGain(Handle,i,out lo,out now,out hi)) throw new Exception("颜色读取失败。");
            if(now!=values[i] && !Native.SetMonitorRedGreenOrBlueGain(Handle,i,values[i])) throw new Exception("颜色写入失败。");
        }
        for(int i=0;i<3;i++) { uint lo,hi; if(!Native.GetMonitorRedGreenOrBlueGain(Handle,i,out lo,out Gains[i],out hi) || Gains[i]!=values[i]) throw new Exception("显示器未确认 RGB 颜色值。"); }
    }
    public void RestoreSnapshot(ScreenSnapshot s) {
        if(s.Identity!=Identity || s.Brightness<Min || s.Brightness>Max) throw new Exception("恢复记录无效。");
        if(s.Gains!=null) SetGains(s.Gains);
        if(s.HasPreset) {
            uint type,current,max;
            if(!Native.GetVCPFeatureAndVCPFeatureReply(Handle,0x14,out type,out current,out max)) throw new Exception("无法确认色彩预设。");
            if(current!=s.Preset) {
                if(!Native.SetVCPFeature(Handle,0x14,s.Preset)) throw new Exception("恢复色彩预设失败。");
                if(!Native.GetVCPFeatureAndVCPFeatureReply(Handle,0x14,out type,out current,out max) || current!=s.Preset) throw new Exception("色彩预设恢复未确认。");
            }
        }
        if(s.HasContrast) {
            if(!HasContrast || s.Contrast<ContrastMin || s.Contrast>ContrastMax || !Native.SetMonitorContrast(Handle,s.Contrast)) throw new Exception("恢复对比度失败。");
            uint lo,hi; if(!Native.GetMonitorContrast(Handle,out lo,out ContrastValue,out hi) || ContrastValue!=s.Contrast) throw new Exception("对比度恢复未确认。");
        }
        SetRaw(s.Brightness); Read(); if(Current!=s.Brightness) throw new Exception("亮度恢复未确认。");
        if(s.Gains!=null) for(int i=0;i<3;i++) { uint lo,hi; if(!Native.GetMonitorRedGreenOrBlueGain(Handle,i,out lo,out Gains[i],out hi) || Gains[i]!=s.Gains[i]) throw new Exception("原始颜色恢复未确认。"); }
    }
    public void RestoreOriginal() {
        if(Baseline==null) return; Baseline.KeepApplied=false; WriteBaseline(); RestoreSnapshot(Baseline); File.Delete(RecoveryPath); Baseline=null; Warmth=6500; Blue=0; Mode="原始"; NeedsRecovery=false;
    }
    public void PauseComfort(DateTime untilUtc) {
        if(Baseline==null || Baseline.Applied==null) throw new Exception("请先应用一组设置，再使用临时暂停。");
        var before=Capture(); var previous=Baseline.PauseUntilUtc;
        try { Baseline.KeepApplied=false; WriteBaseline(); RestoreSnapshot(Baseline); Baseline.PauseUntilUtc=untilUtc; Baseline.KeepApplied=true; WriteBaseline(); Warmth=6500; Blue=0; Mode="暂停"; }
        catch { try { RestoreSnapshot(before); Baseline.PauseUntilUtc=previous; Baseline.KeepApplied=true; WriteBaseline(); } catch {} throw; }
    }
    public void RestorePausedScreen() { if(Baseline!=null) { RestoreSnapshot(Baseline); Warmth=6500; Blue=0; Mode="暂停"; } }
    public void HoldManual(DateTime untilUtc) { if(Baseline!=null) { Baseline.ManualUntilUtc=untilUtc; WriteBaseline(); } }
}
