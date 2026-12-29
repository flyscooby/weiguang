using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

static partial class Native {
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    public struct Physical { public IntPtr Handle; [MarshalAs(UnmanagedType.ByValTStr, SizeConst=128)] public string Name; }
    public delegate bool EnumProc(IntPtr monitor, IntPtr dc, IntPtr rect, IntPtr data);
    [DllImport("user32.dll")] public static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, EnumProc callback, IntPtr data);
    [DllImport("dxva2.dll", SetLastError=true)] public static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr monitor, out uint count);
    [DllImport("dxva2.dll", CharSet=CharSet.Unicode, SetLastError=true)] public static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr monitor, uint count, [Out] Physical[] monitors);
    [DllImport("dxva2.dll")] public static extern bool DestroyPhysicalMonitor(IntPtr handle);
    [DllImport("dxva2.dll", SetLastError=true)] public static extern bool GetMonitorBrightness(IntPtr handle, out uint min, out uint value, out uint max);
    [DllImport("dxva2.dll", SetLastError=true)] public static extern bool SetMonitorBrightness(IntPtr handle, uint value);
    [DllImport("dxva2.dll", SetLastError=true)] public static extern bool GetMonitorCapabilities(IntPtr handle, out uint caps, out uint temperatures);
    [DllImport("dxva2.dll", SetLastError=true)] public static extern bool GetMonitorColorTemperature(IntPtr handle, out uint temperature);
    [DllImport("dxva2.dll", SetLastError=true)] public static extern bool GetMonitorRedGreenOrBlueGain(IntPtr handle, int channel, out uint min, out uint value, out uint max);
    [DllImport("dxva2.dll", SetLastError=true)] public static extern bool SetMonitorRedGreenOrBlueGain(IntPtr handle, int channel, uint value);
    [DllImport("dxva2.dll", SetLastError=true)] public static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr handle, byte code, out uint type, out uint value, out uint max);
    [DllImport("dxva2.dll", SetLastError=true)] public static extern bool SetVCPFeature(IntPtr handle, byte code, uint value);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string className,string title);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr handle,int command);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr handle);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr handle,uint message,IntPtr wParam,IntPtr lParam);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Point point);
    public const uint OpenPanelMessage=0x8001;
}

static class MonitorNames {
    public static string Key(string id) {
        if(String.IsNullOrEmpty(id)) return "";
        string s=id.Replace('#','\\').TrimStart('\\');
        if(s.StartsWith("?\\",StringComparison.Ordinal)) s=s.Substring(2);
        string[] parts=s.Split(new char[]{'\\'},StringSplitOptions.RemoveEmptyEntries);
        return parts.Length>=2?(parts[0]+"\\"+parts[1]).ToUpperInvariant():"";
    }
    static string Decode(object raw) {
        var arr=raw as Array; if(arr==null) return "";
        var text=new StringBuilder();
        foreach(var value in arr) { int code=Convert.ToInt32(value); if(code<=0) break; text.Append((char)code); }
        return text.ToString().Trim();
    }
    public static Dictionary<string,string> Load() {
        var names=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        try {
            using(var search=new ManagementObjectSearcher("root\\WMI","SELECT InstanceName,UserFriendlyName FROM WmiMonitorID"))
            using(var rows=search.Get()) {
                foreach(ManagementObject row in rows) using(row) {
                    string key=Key(Convert.ToString(row["InstanceName"]));
                    string name=Decode(row["UserFriendlyName"]);
                    if(key.Length>0 && name.Length>0) names[key]=name;
                }
            }
        } catch {}
        return names;
    }
}

sealed partial class Display : IDisposable {
    public string Name, WmiPath;
    public IntPtr Handle;
    public uint Min, Max, Current;
    public bool Vcp;
    public string Mode="手动";
    public override string ToString() { return Name; }
    public void Read() {
        if (WmiPath != null) {
            using (var search = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM WmiMonitorBrightness"))
            using (var rows = search.Get()) {
                foreach (ManagementObject row in rows) using(row) {
                    if ((string)row["InstanceName"] == WmiPath) { Current=Convert.ToUInt32(row["CurrentBrightness"]); return; }
                }
            }
            throw new Exception("屏幕已断开，请重新检测。");
        }
        uint a,b,c,t;
        bool ok = Vcp ? Native.GetVCPFeatureAndVCPFeatureReply(Handle, 0x10, out t, out b, out c) : Native.GetMonitorBrightness(Handle, out a, out b, out c);
        if (!ok) throw new Exception("无法读取显示器亮度，请检查连接与 DDC/CI 设置。");
        Current=b;
    }
    public void SetRaw(uint value) {
        if (WmiPath != null) {
            using(var search = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM WmiMonitorBrightnessMethods"))
            using(var rows=search.Get()) {
                foreach(ManagementObject row in rows) using(row) {
                    if((string)row["InstanceName"] != WmiPath) continue;
                    row.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, (byte)value }); return;
                }
            }
            throw new Exception("屏幕已断开，请重新检测。");
        }
        bool ok=Vcp ? Native.SetVCPFeature(Handle, 0x10, value) : Native.SetMonitorBrightness(Handle, value);
        if(!ok) throw new Exception("显示器未接受亮度设置。请开启显示器菜单中的 DDC/CI；部分 HDR 或预设模式可能限制调节。");
    }
    public void Set(int percent) {
        percent=Math.Max(ComfortProfile.MinBrightness,Math.Min(100,percent));
        double value=percent/100.0; if(Display.PerceptualBrightness) value=Math.Pow(value,1.8);
        uint raw=Min+(uint)Math.Round((Max-Min)*value);
        if(percent>0 && raw<=Min && Max>Min) raw=Min+1;
        LastTargetRaw=raw;
        SetRaw(raw); System.Threading.Thread.Sleep(100); Read();
    }
    bool disposed;
    public void Dispose() { if(!disposed && WmiPath==null) Native.DestroyPhysicalMonitor(Handle); disposed=true; }
    public static List<Display> Find(out string notes) {
        var found=new List<Display>(); var messages=new List<string>(); var names=MonitorNames.Load();
        Native.EnumDisplayMonitors(IntPtr.Zero,IntPtr.Zero,delegate(IntPtr monitor,IntPtr dc,IntPtr rect,IntPtr data) {
            uint count;
            if(!Native.GetNumberOfPhysicalMonitorsFromHMONITOR(monitor,out count) || count==0) return true;
            var physical=new Native.Physical[count];
            if(!Native.GetPhysicalMonitorsFromHMONITOR(monitor,count,physical)) return true;
            int physicalIndex=0;
            foreach(var p in physical) {
                uint min,value,max,type; bool vcp=false;
                string identity=Native.DisplayIdentity(monitor)+"/"+physicalIndex;
                string friendly=null; names.TryGetValue(MonitorNames.Key(identity),out friendly);
                string label=Native.MonitorLabel(monitor,p.Name,friendly);
                bool ok=Native.GetMonitorBrightness(p.Handle,out min,out value,out max);
                if(!ok) { min=0; vcp=true; ok=Native.GetVCPFeatureAndVCPFeatureReply(p.Handle,0x10,out type,out value,out max); }
                if(ok && max>min && value>=min && value<=max) found.Add(new Display { Name=label, Identity=identity, Handle=p.Handle,Min=min,Max=max,Current=value,Vcp=vcp });
                else { Native.DestroyPhysicalMonitor(p.Handle); messages.Add(label+"：未提供可用的亮度控制。"); }
                physicalIndex++;
            }
            return true;
        },IntPtr.Zero);
        try {
            using(var search=new ManagementObjectSearcher("root\\WMI","SELECT * FROM WmiMonitorBrightness WHERE Active = TRUE"))
            using(var rows=search.Get()) foreach(ManagementObject row in rows) using(row) {
                found.Add(new Display { Name="内置屏幕", Identity=(string)row["InstanceName"], WmiPath=(string)row["InstanceName"], Min=0, Max=100, Current=Convert.ToUInt32(row["CurrentBrightness"]) });
            }
        } catch(ManagementException) {} catch(UnauthorizedAccessException) { messages.Add("无法访问内置屏幕亮度接口。"); }
        notes=String.Join("\r\n",messages.ToArray()); return found;
    }
}

sealed class WheelRouter : IMessageFilter {
    public bool PreFilterMessage(ref Message m) {
        if(m.Msg!=0x020A) return false;
        long state=m.WParam.ToInt64(), position=m.LParam.ToInt64();
        int delta=(short)((state>>16)&0xFFFF);
        var point=new Point((short)(position&0xFFFF),(short)((position>>16)&0xFFFF));
        IntPtr handle=Native.WindowFromPoint(point);
        Control control=handle==IntPtr.Zero?null:Control.FromChildHandle(handle);
        while(control!=null && !(control is SmoothSlider)) control=control.Parent;
        var slider=control as SmoothSlider;
        if(slider==null || !slider.Enabled) return false;
        slider.WheelBy(delta); return true;
    }
}

static class Program {
    [STAThread] static void Main(string[] args) {
        Native.SetProcessDPIAware();
        Storage.Initialize();
        if(args.Length>=2 && args[0]=="--probe") {
            var report=new StringBuilder(); List<Display> monitors=null;
            try {
                string notes; monitors=Display.Find(out notes); report.AppendLine("Supported displays: "+monitors.Count); report.AppendLine(notes);
                foreach(var d in monitors) {
                    report.AppendLine(d.Name+" | brightness="+d.Percent+"% | raw="+d.Current+" | range="+d.Min+".."+d.Max+" | mode="+(d.WmiPath!=null?"WMI":d.Vcp?"VCP":"DDC"));
                    uint caps,temps,temp; if(d.WmiPath==null) { report.AppendLine("Capabilities: "+Native.GetMonitorCapabilities(d.Handle,out caps,out temps)+" flags="+caps+" temperatures="+temps); report.AppendLine("Color temperature: "+Native.GetMonitorColorTemperature(d.Handle,out temp)+" value="+temp); }
                    if(d.WmiPath==null) for(int channel=0;channel<3;channel++) { uint lo,gain,hi; report.AppendLine("RGB "+channel+": "+Native.GetMonitorRedGreenOrBlueGain(d.Handle,channel,out lo,out gain,out hi)+" "+lo+"/"+gain+"/"+hi); }
                    if(args.Length>2 && args[2]=="--verify") { uint before=d.Current; d.SetRaw(before); System.Threading.Thread.Sleep(150); d.Read(); report.AppendLine("Same-value write/read: "+(d.Current==before?"PASS":"MISMATCH")+" ("+d.Current+")"); }
                }
            } catch(Exception ex) { report.AppendLine("ERROR: "+ex); }
            finally { if(monitors!=null) foreach(var d in monitors) d.Dispose(); }
            File.WriteAllText(args[1],report.ToString(),Encoding.UTF8); return;
        }
        bool first;
        using(var singleton=new System.Threading.Mutex(true,"Local\\ScreenComfortControl",out first)) {
            if(!first) { IntPtr window=Native.FindWindow(null,"微光 · 屏幕舒适控制"); if(window!=IntPtr.Zero) Native.PostMessage(window,Native.OpenPanelMessage,IntPtr.Zero,IntPtr.Zero); return; }
            try { Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.AddMessageFilter(new WheelRouter()); Application.Run(new BrightnessWindow()); }
            finally { singleton.ReleaseMutex(); }
        }
    }
}
