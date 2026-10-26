using System;
using System.IO;
using System.Xml.Serialization;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;
static class AutomationReview {
    static void Assert(bool value,string message) { if(!value) throw new Exception(message); }
    static DateTime At(int hour,int minute) { return new DateTime(2026,10,26,hour,minute,0); }
    [STAThread] static void Main() {
        var s=new ComfortSettings(); SchedulePlan.Validate(s);
        Assert(SchedulePlan.At(s,At(12,0)).Brightness==s.Eye.Brightness,"Day profile");
        Assert(SchedulePlan.At(s,At(0,30)).Brightness==s.Night.Brightness,"Midnight profile");
        Assert(SchedulePlan.At(s,At(21,0)).Brightness==s.Eye.Brightness,"Night transition must start at previous profile");
        Assert(SchedulePlan.At(s,At(21,15)).Brightness==35,"Night transition midpoint");
        Assert(SchedulePlan.At(s,At(21,30)).Brightness==20,"Night transition endpoint");
        Assert(SchedulePlan.At(s,At(8,15)).Brightness==35,"Morning transition midpoint");
        Assert(SchedulePlan.NextBoundary(s,At(22,0))==At(8,0).AddDays(1),"Next boundary across midnight");
        Assert(SchedulePlan.NextBoundary(s,At(8,0))==At(21,0),"Boundary must be strictly in future");
        for(int minute=0;minute<1440;minute++) { var p=SchedulePlan.At(s,At(0,0).AddMinutes(minute)); Assert(p.Brightness>=20 && p.Brightness<=50 && p.Warmth>=3800 && p.Warmth<=5000,"Transition out of bounds"); }
        s.DayStart=1320; s.NightStart=360; s.TransitionMinutes=30; Assert(SchedulePlan.At(s,At(0,30)).Brightness==50,"Custom day window across midnight");
        s.DayStart=0; s.NightStart=1430; s.TransitionMinutes=120; SchedulePlan.Validate(s); Assert(s.TransitionMinutes==10,"Gradient should fit shorter window");
        s.TransitionMinutes=0; Assert(SchedulePlan.At(s,At(23,50)).Brightness==20,"Zero-minute immediate switch");
        s.DayStart=s.NightStart=800; SchedulePlan.Validate(s); Assert(s.DayStart!=s.NightStart,"Invalid persisted time fallback");
        var snapshot=new ScreenSnapshot { Identity="screen",KeepApplied=true,Applied=new ComfortProfile(),PauseUntilUtc=DateTime.UtcNow.AddMinutes(10),ManualUntilUtc=DateTime.UtcNow.AddHours(1) };
        var serializer=new XmlSerializer(typeof(ScreenSnapshot)); using(var stream=new MemoryStream()) { serializer.Serialize(stream,snapshot); stream.Position=0; var copy=(ScreenSnapshot)serializer.Deserialize(stream); Assert(copy.PauseUntilUtc==snapshot.PauseUntilUtc && copy.ManualUntilUtc==snapshot.ManualUntilUtc && copy.KeepApplied,"Pause and manual override persistence"); }
        using(var stream=new MemoryStream(System.Text.Encoding.UTF8.GetBytes("<ScreenSnapshot><Identity>old</Identity><KeepApplied>true</KeepApplied></ScreenSnapshot>"))) { var legacy=(ScreenSnapshot)serializer.Deserialize(stream); Assert(legacy.PauseUntilUtc==DateTime.MinValue && legacy.ManualUntilUtc==DateTime.MinValue,"Legacy record compatibility"); }
        using(var form=new BrightnessWindow()) {
            var handle=form.Handle; var type=typeof(BrightnessWindow); var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var config=(ComfortSettings)type.GetField("settings",flags).GetValue(form); config.ResumeOnWake=true;
            type.GetMethod("OnPowerChanged",flags).Invoke(form,new object[]{null,new PowerModeChangedEventArgs(PowerModes.Resume)}); Application.DoEvents();
            Assert((int)type.GetField("recoveryAttempts",flags).GetValue(form)==3,"Resume event did not queue bounded retries");
            config.ResumeOnWake=false; type.GetField("recoveryAttempts",flags).SetValue(form,0);
            type.GetMethod("OnDisplayChanged",flags).Invoke(form,new object[]{null,EventArgs.Empty}); Application.DoEvents();
            Assert((int)type.GetField("recoveryAttempts",flags).GetValue(form)==0,"Disabled recovery should ignore display changes");
            ((NotifyIcon)type.GetField("tray",flags).GetValue(form)).Dispose();
        }
        Console.WriteLine("PASS: day/night transitions, midnight windows, zero-duration switch, all 1440 daily minutes bounded, next-boundary manual override, invalid settings fallback, pause persistence and legacy compatibility.");
    }
}
