using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

static class LifecycleReview {
    static void Assert(bool value,string message) { if(!value) throw new Exception(message); }
    static object Field(object o,string name) { return o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o); }
    [STAThread] static void Main() {
        string temp=Path.Combine(Path.GetTempPath(),"WeiguangTests-"+Guid.NewGuid()); Directory.CreateDirectory(temp);
        try {
            ComfortSettings.FilePath=Path.Combine(temp,"comfort-settings.xml"); Display.DataDirectory=temp;
            var settings=new ComfortSettings { TrayHintShown=true,RestReminderEnabled=true,RestMinutes=35,StartWithWindows=false,PerceptualBrightness=true }; settings.Eye.Brightness=43; settings.Save(); settings.Night.Brightness=17; settings.Save();
            Assert(ComfortSettings.Load().Eye.Brightness==43 && ComfortSettings.Load().Night.Brightness==17,"Preset persistence failed");
            Assert(ComfortSettings.Load().RestReminderEnabled && ComfortSettings.Load().RestMinutes==35 && ComfortSettings.Load().PerceptualBrightness,"Reminder and preference persistence failed");
            File.WriteAllText(ComfortSettings.FilePath,"<ComfortSettings><broken");
            Assert(ComfortSettings.Load().Eye.Brightness==43,"Backup settings fallback failed");
            settings.Eye.Brightness=1; settings.Eye.Validate(); Assert(settings.Eye.Brightness==ComfortProfile.MinBrightness,"Minimum brightness floor failed");
            var d=new Display { Identity="test-monitor" };
            d.Baseline=new ScreenSnapshot { Identity=d.Identity,Brightness=80,Gains=new uint[]{100,100,87},KeepApplied=true,Applied=new ComfortProfile { Brightness=23,Warmth=4000,Blue=12 } };
            var write=typeof(Display).GetMethod("WriteBaseline",BindingFlags.Instance|BindingFlags.NonPublic); write.Invoke(d,null);
            var next=new Display { Identity=d.Identity }; Assert(next.LoadBaseline(),"Saved screen missing after restart");
            Assert(next.Baseline.KeepApplied && next.Baseline.Applied.Brightness==23 && next.Baseline.Brightness==80,"Applied values or original baseline lost");
            next.Baseline.KeepApplied=false; write.Invoke(next,null);
            var crashed=new Display { Identity=d.Identity }; crashed.LoadBaseline(); Assert(!crashed.Baseline.KeepApplied,"Unfinished write should require recovery");
            string file=Directory.GetFiles(Path.Combine(temp,"recovery"))[0];
            File.WriteAllText(file,File.ReadAllText(file).Replace("<Identity>test-monitor</Identity>","<Identity>other-monitor</Identity>"));
            bool rejected=false; try { new Display { Identity=d.Identity }.LoadBaseline(); } catch { rejected=true; } Assert(rejected,"Mismatched monitor recovery was accepted");
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            using(var form=new BrightnessWindow()) {
                var args=new FormClosingEventArgs(CloseReason.UserClosing,false);
                typeof(Form).GetMethod("OnFormClosing",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(form,new object[]{args});
                Assert(args.Cancel && !(bool)Field(form,"allowClose"),"X should keep the process alive");
                var menu=((NotifyIcon)Field(form,"tray")).ContextMenuStrip;
                bool keep=false,restore=false; foreach(ToolStripItem item in menu.Items) { keep|=item.Text=="保持设置并退出"; restore|=item.Text=="恢复所有屏幕并退出"; }
                Assert(keep && restore,"Explicit exit choices missing");
                ((Task)typeof(BrightnessWindow).GetMethod("RequestExit",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(form,new object[]{false})).GetAwaiter().GetResult();
                Assert((bool)Field(form,"allowClose"),"Keep-and-exit should allow process termination");
                ((NotifyIcon)Field(form,"tray")).Dispose();
            }
            Console.WriteLine("PASS: preset round-trip; retained display state after restart; original baseline retained; unfinished transaction recovery; monitor identity validation; X-to-tray; explicit keep-and-exit. No hardware writes.");
        } finally { Directory.Delete(temp,true); }
    }
}
