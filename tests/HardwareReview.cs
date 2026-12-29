using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
static class HardwareReview {
    static void Assert(bool value,string message) { if(!value) throw new Exception(message); }
    static bool Same(ScreenSnapshot a,ScreenSnapshot b) { return a.Brightness==b.Brightness && a.HasContrast==b.HasContrast && (!a.HasContrast || a.Contrast==b.Contrast) && ((a.Gains==null && b.Gains==null) || (a.Gains!=null && b.Gains!=null && a.Gains.SequenceEqual(b.Gains))); }
    static void Main() {
        Display.DataDirectory=Path.Combine(Environment.CurrentDirectory,"test-results","hardware-"+Guid.NewGuid());
        List<Display> displays=null; Display d=null; ScreenSnapshot before=null;
        try {
            string notes; displays=Display.Find(out notes); Assert(displays.Count>0,"No supported display"); d=displays[0]; d.InitializeColor(); before=d.Capture();
            var profile=new ComfortProfile { Brightness=Math.Max(ComfortProfile.MinBrightness,d.Percent>0?d.Percent-1:1),Warmth=6500,Blue=0,Contrast=-1 };
            var manual=DateTime.UtcNow.AddHours(1); d.ApplyComfort(profile,manual); var applied=d.Capture();
            d.PauseComfort(DateTime.UtcNow.AddMinutes(10)); Assert(Same(d.Capture(),before),"Pause did not restore original hardware state");
            Assert(d.Baseline.Applied.Brightness==profile.Brightness && d.Baseline.PauseUntilUtc>DateTime.UtcNow,"Pause lost resume target");
            d.Baseline=null; d.InitializeColor(); Assert(d.Mode=="暂停" && d.Baseline.Applied.Brightness==profile.Brightness && d.Baseline.ManualUntilUtc==manual,"Pause did not survive state reload");
            d.ApplyComfort(d.Baseline.Applied); Assert(Same(d.Capture(),applied) && d.Baseline.PauseUntilUtc==DateTime.MinValue,"Resume did not reapply target and clear pause");
            d.RestoreOriginal(); Assert(Same(d.Capture(),before),"Original hardware state did not restore");
            Console.WriteLine("PASS: real hardware apply, pause-to-original, pause reload, resume-to-saved, original restore. Initial hardware values restored.");
        } finally { try { if(d!=null && before!=null) d.RestoreSnapshot(before); } finally { if(displays!=null) foreach(var display in displays) display.Dispose(); } }
    }
}
