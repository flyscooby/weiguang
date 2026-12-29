using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

static class SchedulePlan {
    public static void Validate(ComfortSettings s) {
        s.DayStart=Math.Max(0,Math.Min(1439,s.DayStart)); s.NightStart=Math.Max(0,Math.Min(1439,s.NightStart));
        if(s.DayStart==s.NightStart) { s.DayStart=480; s.NightStart=1260; }
        int span=(s.NightStart-s.DayStart+1440)%1440;
        s.TransitionMinutes=Math.Max(0,Math.Min(Math.Min(span,1440-span),Math.Min(120,s.TransitionMinutes)));
        s.ScheduleMode=s.ScheduleMode==1?1:0;
        if(String.IsNullOrWhiteSpace(s.DayPreset)) s.DayPreset="护眼"; if(String.IsNullOrWhiteSpace(s.NightPreset)) s.NightPreset="夜间";
        s.Latitude=Math.Max(-90,Math.Min(90,Double.IsNaN(s.Latitude)?39.9:s.Latitude));
        s.Longitude=Math.Max(-180,Math.Min(180,Double.IsNaN(s.Longitude)?116.4:s.Longitude));
    }
    static double Norm(double value,double max) { value%=max; if(value<0) value+=max; return value; }
    static double SinDeg(double x) { return Math.Sin(x*Math.PI/180.0); }
    static double TanDeg(double x) { return Math.Tan(x*Math.PI/180.0); }
    static double AtanDeg(double x) { return Math.Atan(x)*180.0/Math.PI; }
    static int SunEvent(int dayOfYear,double lngHour,double latitude,bool sunrise,DateTime date) {
        double t=dayOfYear+(sunrise?(6-lngHour)/24.0:(18-lngHour)/24.0);
        double m=0.9856*t-3.289;
        double l=Norm(m+1.916*SinDeg(m)+0.020*SinDeg(2*m)+282.634,360);
        double ra=Norm(AtanDeg(0.91764*TanDeg(l)),360);
        ra+=(Math.Floor(l/90)*90)-(Math.Floor(ra/90)*90); ra/=15;
        double sinDec=0.39782*SinDeg(l),cosDec=Math.Cos(Math.Asin(sinDec));
        double cosH=(Math.Cos(90.833*Math.PI/180.0)-(sinDec*SinDeg(latitude)))/(cosDec*Math.Cos(latitude*Math.PI/180.0));
        if(cosH>1 || cosH<-1) return -1;
        double h=sunrise?(360-Math.Acos(cosH)*180.0/Math.PI)/15.0:(Math.Acos(cosH)*180.0/Math.PI)/15.0;
        double localT=h+ra-0.06571*t-6.622;
        double ut=Norm(localT-lngHour,24);
        double offset=TimeZoneInfo.Local.GetUtcOffset(date.Date.AddHours(12)).TotalHours;
        double local=Norm(ut+offset,24);
        return ((int)Math.Round(local*60))%1440;
    }
    public static bool SunTimes(DateTime date,double latitude,double longitude,out int sunriseMinutes,out int sunsetMinutes) {
        sunriseMinutes=360; sunsetMinutes=1080;
        try {
            int n=date.DayOfYear; double lngHour=longitude/15.0;
            int sunrise=SunEvent(n,lngHour,latitude,true,date),sunset=SunEvent(n,lngHour,latitude,false,date);
            if(sunrise<0 || sunset<0 || sunrise==sunset) return false;
            sunriseMinutes=sunrise; sunsetMinutes=sunset; return true;
        } catch { return false; }
    }
    public static void Times(ComfortSettings s,DateTime date,out int dayStart,out int nightStart) {
        if(s.ScheduleMode==1 && SunTimes(date.Date,s.Latitude,s.Longitude,out dayStart,out nightStart)) return;
        dayStart=s.DayStart; nightStart=s.NightStart;
        if(dayStart==nightStart) { dayStart=480; nightStart=1260; }
    }
    public static DateTime NextBoundary(ComfortSettings s,DateTime now) {
        if(s.ScheduleMode==0) {
            DateTime day=now.Date.AddMinutes(s.DayStart),night=now.Date.AddMinutes(s.NightStart);
            if(day<=now) day=day.AddDays(1); if(night<=now) night=night.AddDays(1); return day<night?day:night;
        }
        DateTime best=DateTime.MaxValue;
        for(int add=0;add<=2;add++) {
            DateTime date=now.Date.AddDays(add); int dayStart,nightStart; Times(s,date,out dayStart,out nightStart);
            foreach(int minute in new int[]{dayStart,nightStart}) { var candidate=date.AddMinutes(minute); if(candidate>now && candidate<best) best=candidate; }
        }
        return best==DateTime.MaxValue?now.AddHours(1):best;
    }
    static ComfortProfile Resolve(ComfortSettings s,string name,ComfortProfile fallback) {
        if(String.IsNullOrWhiteSpace(name) || name=="护眼") return s.Eye;
        if(name=="夜间") return s.Night;
        if(s.Presets!=null) foreach(var preset in s.Presets) if(String.Equals(preset.Name,name,StringComparison.OrdinalIgnoreCase)) return preset.Profile;
        return fallback;
    }
    public static ComfortProfile DayProfile(ComfortSettings s) { return Resolve(s,s.DayPreset,s.Eye); }
    public static ComfortProfile NightProfile(ComfortSettings s) { return Resolve(s,s.NightPreset,s.Night); }
    public static ComfortProfile At(ComfortSettings s,DateTime now) {
        int dayStart,nightStart; Times(s,now,out dayStart,out nightStart);
        double minute=now.TimeOfDay.TotalMinutes;
        double sinceDay=(minute-dayStart+1440)%1440,sinceNight=(minute-nightStart+1440)%1440;
        var dayProfile=DayProfile(s); var nightProfile=NightProfile(s);
        bool daytime=sinceDay<sinceNight; var from=daytime?nightProfile:dayProfile; var to=daytime?dayProfile:nightProfile;
        double t=s.TransitionMinutes==0?1:Math.Min(1,(daytime?sinceDay:sinceNight)/s.TransitionMinutes);
        return new ComfortProfile {
            Brightness=(int)Math.Round(from.Brightness+(to.Brightness-from.Brightness)*t),
            Warmth=100*(int)Math.Round((from.Warmth+(to.Warmth-from.Warmth)*t)/100.0),
            Blue=(int)Math.Round(from.Blue+(to.Blue-from.Blue)*t),
            Contrast=from.Contrast<0 || to.Contrast<0?-1:(int)Math.Round(from.Contrast+(to.Contrast-from.Contrast)*t)
        };
    }
    public static bool Same(ComfortProfile a,ComfortProfile b) { return a!=null && b!=null && a.Brightness==b.Brightness && a.Warmth==b.Warmth && a.Blue==b.Blue && a.Contrast==b.Contrast; }
}

sealed partial class BrightnessWindow {
    readonly System.Windows.Forms.Timer automationTimer=new System.Windows.Forms.Timer();
    readonly Label automationStatus=new Label();
    readonly LinkLabel automationAction=new LinkLabel();
    readonly HashSet<string> heldScreens=new HashSet<string>();
    readonly Dictionary<string,DateTime> retryAfter=new Dictionary<string,DateTime>();
    ToolStripMenuItem plusItem,minusItem,eyeItem,nightItem,reapplyItem,syncAllItem,restoreItem,pause10Item,pause60Item,endPauseItem,resumeItem;
    int recoveryAttempts; bool recoveryIncomplete;
    DateTime recoveryDue;
    bool automationStopped,modalOpen;

    void InitializeAutomation(ContextMenuStrip menu) {
        ClientSize=new Size(900+SidebarWidth,704); var footer=restReminder.Parent; footer.Height=104;
        status.Top=652; foreach(Control c in Controls) if(c is LinkLabel) c.Top=657;
        ButtonAt(footer,"定时与恢复",280,18,176,40,delegate { ConfigureAutomation(); });
        automationStatus.SetBounds(20,66,610,24); automationStatus.Font=new Font("Microsoft YaHei UI",9); automationStatus.ForeColor=Palette.Gold; automationStatus.BackColor=Palette.Card; footer.Controls.Add(automationStatus);
        automationAction.AutoSize=true; automationAction.LinkColor=Palette.Gold; automationAction.ActiveLinkColor=Palette.Text; automationAction.VisitedLinkColor=Palette.Gold; automationAction.BackColor=Palette.Card; automationAction.Font=new Font("Microsoft YaHei UI",9); automationAction.Location=new Point(640,66); automationAction.Visible=false; automationAction.LinkClicked+=async delegate { await EndPauseOrResume(); }; footer.Controls.Add(automationAction);
        menu.Items.Add(new ToolStripSeparator());
        pause10Item=new ToolStripMenuItem("暂停当前屏幕 10 分钟"); pause10Item.Click+=async delegate { await PauseCurrent(10); }; menu.Items.Add(pause10Item);
        pause60Item=new ToolStripMenuItem("暂停当前屏幕 1 小时"); pause60Item.Click+=async delegate { await PauseCurrent(60); }; menu.Items.Add(pause60Item);
        endPauseItem=new ToolStripMenuItem("立即结束当前屏幕暂停"); endPauseItem.Click+=async delegate { await ReapplySaved(); }; menu.Items.Add(endPauseItem);
        resumeItem=new ToolStripMenuItem("当前屏幕恢复定时调节"); resumeItem.Click+=async delegate { await ResumeAutomatic(); }; menu.Items.Add(resumeItem);
        var configureItem=new ToolStripMenuItem("定时与恢复设置…"); configureItem.Click+=delegate { ConfigureAutomation(); }; menu.Items.Add(configureItem);
        menu.Opening+=delegate { UpdateMenuState(); };
        automationTimer.Interval=5000; automationTimer.Tick+=async delegate { await AutomationTick(DateTime.Now,DateTime.UtcNow); };
        Shown+=delegate { automationTimer.Start(); UpdateAutomationStatus(); };
        SystemEvents.PowerModeChanged+=OnPowerChanged; SystemEvents.DisplaySettingsChanged+=OnDisplayChanged;
        UpdateAutomationStatus();
    }
    void UpdateMenuState() {
        var d=CurrentDisplay; bool ready=!busy && !loading && !closing && d!=null && !d.NeedsRecovery;
        bool hasApplied=d!=null && d.Baseline!=null && d.Baseline.Applied!=null;
        bool paused=hasApplied && d.Baseline.PauseUntilUtc>DateTime.UtcNow;
        if(plusItem!=null) plusItem.Enabled=ready;
        if(minusItem!=null) minusItem.Enabled=ready;
        if(eyeItem!=null) { eyeItem.Enabled=ready && d.HasRgb; eyeItem.Checked=d!=null && d.Mode=="护眼"; }
        if(nightItem!=null) { nightItem.Enabled=ready && d.HasRgb; nightItem.Checked=d!=null && d.Mode=="夜间"; }
        if(reapplyItem!=null) reapplyItem.Enabled=ready && hasApplied;
        if(syncAllItem!=null) syncAllItem.Enabled=ready && displays.Count>1;
        if(restoreItem!=null) restoreItem.Enabled=ready && d!=null && (d.HasChanges || d.NeedsRecovery);
        if(pause10Item!=null) pause10Item.Enabled=ready && hasApplied && !paused;
        if(pause60Item!=null) pause60Item.Enabled=ready && hasApplied && !paused;
        if(endPauseItem!=null) endPauseItem.Enabled=ready && paused;
        if(resumeItem!=null) resumeItem.Enabled=ready && settings.ScheduleEnabled && !paused;
        UpdatePresetMenu();
    }
    void StopAutomation() {
        if(automationStopped) return; automationStopped=true; automationTimer.Dispose();
        SystemEvents.PowerModeChanged-=OnPowerChanged; SystemEvents.DisplaySettingsChanged-=OnDisplayChanged;
    }
    protected override void Dispose(bool disposing) { if(disposing) StopAutomation(); base.Dispose(disposing); }
    void OnPowerChanged(object sender,PowerModeChangedEventArgs e) { if(e.Mode==PowerModes.Resume) QueueHardwareRecovery(); }
    void OnDisplayChanged(object sender,EventArgs e) { QueueHardwareRecovery(); }
    void QueueHardwareRecovery() {
        if(IsDisposed || !IsHandleCreated || automationStopped) return;
        try { BeginInvoke((MethodInvoker)delegate { if(!closing && settings.ResumeOnWake) { recoveryAttempts=3; recoveryDue=DateTime.UtcNow.AddSeconds(3); } }); } catch(InvalidOperationException) {}
    }
    async Task EndPauseOrResume() {
        var d=CurrentDisplay; if(d==null || busy || loading || closing) return;
        if(d.Baseline!=null && d.Baseline.PauseUntilUtc>DateTime.UtcNow) { await ReapplySaved(); return; }
        await ResumeAutomatic();
    }
    async Task AutomationTick(DateTime localNow,DateTime utcNow) {
        if(busy || loading || closing || modalOpen || debounce.Enabled || AnySliderDragging() || IsDisposed) return;
        if(recoveryAttempts>0 && utcNow>=recoveryDue) {
            recoveryAttempts--; recoveryIncomplete=false; await Scan(true);
            if(!recoveryIncomplete && displays.Count>0) recoveryAttempts=0;
            else if(recoveryAttempts==0) SetStatus("自动恢复暂未完成，请重新检测屏幕，或在更多操作中重新应用已保存设置。",true);
            recoveryDue=DateTime.UtcNow.AddSeconds(10);
        }
        if(busy || loading || closing || modalOpen || AnySliderDragging() || IsDisposed) return;
        if(settings.SuspendInFullscreen && Native.IsForegroundFullscreen(Handle)) { UpdateAutomationStatus(); return; }
        foreach(var d in displays) {
            if(heldScreens.Contains(d.Identity)) continue;
            var saved=d.Baseline;
            if(saved!=null && saved.PauseUntilUtc>utcNow) continue;
            DateTime retry; if(retryAfter.TryGetValue(d.Identity,out retry) && retry>utcNow) continue;
            bool resume=saved!=null && saved.PauseUntilUtc>DateTime.MinValue;
            bool scheduled=settings.ScheduleEnabled && (saved==null || saved.ManualUntilUtc<=utcNow);
            if(!resume && !scheduled) continue;
            var target=scheduled?SchedulePlan.At(settings,localNow):saved.Applied;
            if(target==null) continue; target=target.Copy(); if(!d.HasRgb) { target.Warmth=6500; target.Blue=0; }
            if(!resume && saved!=null && SchedulePlan.Same(saved.Applied,target)) { d.Mode="定时"; continue; }
            busy=true; SetEnabled(false);
            try {
                await Task.Run(()=>d.ApplyComfort(target,scheduled?DateTime.MinValue:saved.ManualUntilUtc));
                d.Mode=scheduled?"定时":"已保存"; retryAfter.Remove(d.Identity);
                if(resume) SetStatus("临时暂停已结束，已恢复调节。",false);
            } catch(Exception ex) { retryAfter[d.Identity]=DateTime.UtcNow.AddMinutes(1); SetStatus("自动调节暂未完成，稍后重试："+ex.Message,true); }
            finally { busy=false; if(!IsDisposed) { SetEnabled(true); if(d==CurrentDisplay) RefreshValues(); } }
            if(closing || IsDisposed) return;
        }
        UpdateAutomationStatus();
    }
    async Task PauseCurrent(int minutes) {
        if(busy || loading || closing || CurrentDisplay==null) return;
        if((debounce.Enabled || AnySliderDragging()) && !await ApplyMode("自定义",ReadProfile())) return;
        var d=CurrentDisplay; busy=true; SetEnabled(false);
        try { await Task.Run(()=>d.PauseComfort(DateTime.UtcNow.AddMinutes(minutes))); heldScreens.Remove(d.Identity); retryAfter.Remove(d.Identity); RefreshValues(); SetStatus("已临时恢复原始显示；到期恢复调节，定时开启时按当前时段恢复。完全退出后将在下次打开时处理。",false); }
        catch(Exception ex) { ReportError("暂停未完成："+ex.Message); ShowPanel(); }
        finally { busy=false; SetEnabled(true); UpdateAutomationStatus(); }
    }
    async Task ResumeAutomatic() {
        if(busy || loading || closing || CurrentDisplay==null) return;
        if(!settings.ScheduleEnabled) { SetStatus("请先在定时与恢复设置中开启定时调节。",false); ShowPanel(); return; }
        var d=CurrentDisplay; if(d.Baseline!=null && d.Baseline.PauseUntilUtc>DateTime.UtcNow) { SetStatus("请先结束当前屏幕的临时暂停。",false); ShowPanel(); return; }
        try { d.HoldManual(DateTime.MinValue); heldScreens.Remove(d.Identity); retryAfter.Remove(d.Identity); }
        catch(Exception ex) { SetStatus("保存失败："+ex.Message,true); return; }
        await AutomationTick(DateTime.Now,DateTime.UtcNow);
    }
    void UpdateAutomationStatus() {
        var d=CurrentDisplay; var saved=d==null?null:d.Baseline; DateTime now=DateTime.UtcNow;
        string text; bool canAction=false; string actionText="";
        if(saved!=null && saved.PauseUntilUtc>now) text="当前屏幕已暂停 · "+Math.Ceiling((saved.PauseUntilUtc-now).TotalMinutes)+" 分钟后恢复";
        else if(d!=null && heldScreens.Contains(d.Identity) && settings.ScheduleEnabled) text="当前屏幕保持原始显示 · 定时调节已暂缓";
        else if(settings.ScheduleEnabled && settings.SuspendInFullscreen && IsHandleCreated && Native.IsForegroundFullscreen(Handle)) text="全屏应用运行中 · 自动调节暂缓";
        else if(settings.ScheduleEnabled && saved!=null && saved.ManualUntilUtc>now) text="当前屏幕为手动设置 · 定时暂缓至 "+saved.ManualUntilUtc.ToLocalTime().ToString("HH:mm");
        else if(settings.ScheduleEnabled) text="定时调节中 · "+TimeLabel(settings.DayStart)+" 护眼 / "+TimeLabel(settings.NightStart)+" 夜间 · 渐变 "+settings.TransitionMinutes+" 分钟";
        else text="手动调节 · 定时功能未开启";
        text+=" · 唤醒自动恢复"+(settings.ResumeOnWake?"已开启":"已关闭");
        if(saved!=null && saved.PauseUntilUtc>now) { canAction=true; actionText="立即恢复"; }
        else if(d!=null && heldScreens.Contains(d.Identity) && settings.ScheduleEnabled) { canAction=true; actionText="恢复定时"; }
        else if(settings.ScheduleEnabled && saved!=null && saved.ManualUntilUtc>now) { canAction=true; actionText="恢复定时"; }
        automationStatus.Text=text;
        automationAction.Visible=canAction && d!=null && !busy && !loading;
        if(automationAction.Visible) { automationAction.Text=actionText; automationAction.Location=new Point(640,66); }
    }
    static string TimeLabel(int minutes) { return (minutes/60).ToString("00")+":"+(minutes%60).ToString("00"); }
    void ConfigureAutomation() {
        if(busy || loading || closing) return;
        if(!Visible) ShowPanel();
        modalOpen=true;
        try {
            using(var dialog=new AutomationDialog(settings)) {
                if(dialog.ShowDialog(this)!=DialogResult.OK) return;
                var previous=ComfortSettings.Load();
                settings.ScheduleEnabled=dialog.ScheduleEnabled; settings.ResumeOnWake=dialog.ResumeOnWake;
                settings.DayStart=dialog.DayStart; settings.NightStart=dialog.NightStart; settings.TransitionMinutes=dialog.Transition;
                settings.ScheduleMode=dialog.ScheduleMode; settings.Latitude=dialog.Latitude; settings.Longitude=dialog.Longitude;
                settings.DayPreset=dialog.DayTarget; settings.NightPreset=dialog.NightTarget;
                SchedulePlan.Validate(settings);
                try { settings.Save(); heldScreens.Clear(); retryAfter.Clear(); SetStatus("定时与恢复设置已保存。定时调节使用保存的护眼／夜间组合，作用于所有已连接屏幕。",false); }
                catch(Exception ex) { settings=previous; SetStatus("保存失败："+ex.Message,true); }
            }
        } finally { modalOpen=false; }
        UpdateAutomationStatus();
    }
    void ConfigurePreferences() {
        if(busy || loading || closing) return;
        if(!Visible) ShowPanel();
        modalOpen=true;
        try {
            using(var dialog=new PreferencesDialog(settings)) {
                if(dialog.ShowDialog(this)!=DialogResult.OK) return;
                var previous=ComfortSettings.Load();
                settings.StartWithWindows=dialog.StartWithWindows; settings.PerceptualBrightness=dialog.PerceptualBrightness; settings.RestMinutes=dialog.RestMinutes; settings.SuspendInFullscreen=dialog.SuspendInFullscreen;
                try { settings.Save(); } catch(Exception ex) { settings=previous; SetStatus("偏好设置保存失败："+ex.Message,true); return; }
                string error=StartupManager.Apply(settings.StartWithWindows);
                if(error!=null) {
                    settings.StartWithWindows=previous.StartWithWindows;
                    try { settings.Save(); } catch {}
                    SetStatus("开机启动设置失败："+error,true);
                }
                Display.PerceptualBrightness=settings.PerceptualBrightness;
                restTimer.Stop(); restTimer.Interval=settings.RestMinutes*60*1000; restReminder.Text="每 "+settings.RestMinutes+" 分钟提醒休息"; if(restReminder.Checked) restTimer.Start();
                RefreshValues();
                if(error==null) SetStatus("偏好设置已保存。亮度感知曲线与新提醒间隔将在下次调节/提醒时生效。",false);
            }
        } finally { modalOpen=false; }
        UpdateAutomationStatus();
    }
    async Task SyncToAll() {
        if(busy || loading || closing || CurrentDisplay==null || displays.Count<2) return;
        debounce.Stop();
        var baseProfile=ReadProfile(); busy=true; SetEnabled(false); SetStatus("正在将当前设置应用到所有屏幕…",false);
        var appliedIds=new List<string>(); var failures=new List<string>();
        try {
            await Task.Run(()=>{
                foreach(var d in displays) {
                    try {
                        if(d.NeedsRecovery) { failures.Add(d.Name+"：存在待完成的恢复，请先恢复原始设置"); continue; }
                        var profile=baseProfile.Copy();
                        if(!d.HasRgb) { profile.Warmth=6500; profile.Blue=0; }
                        if(!d.HasContrast) profile.Contrast=-1;
                        DateTime manualUntil=settings.ScheduleEnabled?SchedulePlan.NextBoundary(settings,DateTime.Now).ToUniversalTime():DateTime.MinValue;
                        d.ApplyComfort(profile,manualUntil); d.Mode="自定义"; appliedIds.Add(d.Identity);
                    } catch(Exception ex) { failures.Add(d.Name+"："+ex.Message); }
                }
            });
            foreach(var id in appliedIds) { heldScreens.Remove(id); retryAfter.Remove(id); }
            RefreshValues();
            if(failures.Count==0) SetStatus("已将当前设置应用到全部 "+appliedIds.Count+" 块屏幕。",false);
            else SetStatus("已应用到 "+appliedIds.Count+" 块屏幕，以下失败："+String.Join("；",failures.ToArray()),true);
        } catch(Exception ex) { ReportError("同步未完成："+ex.Message); }
        finally { busy=false; SetEnabled(true); UpdateAutomationStatus(); }
    }
    string BuildDiagnostics() {
        var sb=new StringBuilder();
        sb.AppendLine("微光 v2.2 诊断信息");
        sb.AppendLine("系统："+Environment.OSVersion.VersionString+" / .NET "+Environment.Version);
        sb.AppendLine("程序目录："+AppDomain.CurrentDomain.BaseDirectory);
        sb.AppendLine("数据目录："+Storage.BaseDirectory+(Storage.UsingFallback?"（程序目录不可写，已回退 LocalAppData）":""));
        sb.AppendLine("设置：定时="+(settings.ScheduleEnabled?"开":"关")+"；节律模式="+(settings.ScheduleMode==1?"日出日落":"固定时间")+"；目标="+settings.DayPreset+"/"+settings.NightPreset+"；渐变="+settings.TransitionMinutes+" 分钟；全屏暂缓="+(settings.SuspendInFullscreen?"开":"关")+"；唤醒恢复="+(settings.ResumeOnWake?"开":"关"));
        sb.AppendLine("休息教练：提醒="+(restReminder.Checked?"开":"关")+"；方式="+(settings.RestGentleMode?"温和提示卡":"全屏浮层")+"；间隔="+settings.RestMinutes+" 分钟；单次="+settings.RestBreakSeconds+" 秒；稍后="+settings.RestSnoozeMinutes+" 分钟；今日提醒="+settings.RestTodayReminded+" 稍后="+settings.RestTodaySnoozed+" 完成="+settings.RestTodayCompleted);
        sb.AppendLine("偏好：感知亮度曲线="+(settings.PerceptualBrightness?"开":"关")+"；开机启动="+(settings.StartWithWindows?"开":"关")+"；自定义预设="+(settings.Presets==null?0:settings.Presets.Count));
        sb.AppendLine("已检测屏幕数："+displays.Count);
        foreach(var d in displays) {
            sb.AppendLine("- "+d.Name);
            sb.AppendLine("  亮度="+d.Percent+"%（原始 "+d.Current+"，范围 "+d.Min+".."+d.Max+"）；RGB="+(d.HasRgb?"支持":"不支持")+"；对比度="+(d.HasContrast?"支持":"不支持")+"；模式="+d.Mode+"；已保存调节="+(d.HasChanges?"是":"否")+(d.NeedsRecovery?"；待恢复=是":""));
            if(d.Baseline!=null && d.Baseline.Applied!=null) { var a=d.Baseline.Applied; sb.AppendLine("  保存组合：亮度 "+a.Brightness+"% · "+a.Warmth+" K · 蓝色额外衰减 "+a.Blue+"% · 对比度 "+(a.Contrast<0?"保留原值":a.Contrast+"%")); }
        }
        return sb.ToString();
    }
    void CopyDiagnostics() {
        try { Clipboard.SetText(BuildDiagnostics()); if(!Visible) ShowPanel(); SetStatus("诊断信息已复制到剪贴板，可直接粘贴给协助排查的人。",false); }
        catch(Exception ex) { ReportError("复制诊断信息失败："+ex.Message); }
    }
    void ShowAbout() {
        if(!Visible) ShowPanel();
        modalOpen=true;
        try { using(var dialog=new InfoDialog("关于微光","微光 v2.2 · 日夜双主题\n\n屏幕亮度、色温、RGB 增益与对比度硬件调节；多套自定义预设；日出日落/固定时段自动节律；全屏休息教练与今日统计；原始参数安全恢复。\n\n新版本采用黑体色温查表近似，色温与蓝光衰减仍为参考值，不是光谱实测或医学指标。\n\n无需安装、无需联网；所有设置与恢复记录只保存在本机。","关闭")) dialog.ShowDialog(this); }
        finally { modalOpen=false; }
    }
}

static class StartupManager {
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    public static string Apply(bool enable) {
        try {
            using(var key=Registry.CurrentUser.OpenSubKey(RunKey,true)) {
                if(key==null) return "无法打开当前用户启动项。";
                if(enable) key.SetValue("Weiguang","\""+Application.ExecutablePath+"\" --tray");
                else if(key.GetValue("Weiguang")!=null) key.DeleteValue("Weiguang",false);
            }
            return null;
        } catch(Exception ex) { return ex.Message; }
    }
}

sealed class AutomationDialog : Form {
    readonly ToggleSwitch schedule=new ToggleSwitch(),sunsetMode=new ToggleSwitch(),resume=new ToggleSwitch();
    readonly PercentInput dayHour=new PercentInput(),dayMinute=new PercentInput(),nightHour=new PercentInput(),nightMinute=new PercentInput(),transition=new PercentInput();
    readonly ChoiceField dayPicker=new ChoiceField(),nightPicker=new ChoiceField();
    readonly TextBox latitude=new TextBox(),longitude=new TextBox();
    readonly Label sunPreview=new Label(),error=new Label();
    readonly TimelineBar timeline=new TimelineBar();
    double latValue=39.9,lonValue=116.4;
    public bool ScheduleEnabled { get { return schedule.Checked; } }
    public int ScheduleMode { get { return sunsetMode.Checked?1:0; } }
    public bool ResumeOnWake { get { return resume.Checked; } }
    public int DayStart { get { return (int)dayHour.Value*60+(int)dayMinute.Value; } }
    public int NightStart { get { return (int)nightHour.Value*60+(int)nightMinute.Value; } }
    public int Transition { get { return (int)transition.Value; } }
    public double Latitude { get { return latValue; } }
    public double Longitude { get { return lonValue; } }
    string TargetOf(ChoiceField picker,string fallback) {
        string value=picker.SelectedItem; if(String.IsNullOrEmpty(value)) return fallback;
        if(value=="护眼（内置）") return "护眼"; if(value=="夜间（内置）") return "夜间"; return value;
    }
    public string DayTarget { get { return TargetOf(dayPicker,"护眼"); } }
    public string NightTarget { get { return TargetOf(nightPicker,"夜间"); } }
    void FillPresetChoices(ChoiceField field,string selectedName,ComfortSettings settings) {
        field.Items.Clear(); field.Items.Add("护眼（内置）"); field.Items.Add("夜间（内置）");
        if(settings.Presets!=null) foreach(var p in settings.Presets) field.Items.Add(p.Name);
        int idx=0;
        if(selectedName=="夜间") idx=1;
        else if(!String.IsNullOrEmpty(selectedName) && selectedName!="护眼") { int found=field.Items.IndexOf(selectedName); if(found>=0) idx=found; }
        field.SelectedIndex=idx;
    }
    Label TextAt(Control parent,string text,int x,int y,int w,int h,Color color,float size) {
        var label=new Label { Text=text,Location=new Point(x,y),Size=new Size(w,h),ForeColor=color,BackColor=Palette.Card,Font=new Font("Microsoft YaHei UI",size) };
        parent.Controls.Add(label); return label;
    }
    PercentInput TimeField(int x,int y,int value,int max) {
        var field=new PercentInput { Minimum=0,Maximum=max,Increment=1,Format="00",Unit="",Value=value,Location=new Point(x,y),Size=new Size(64,36),BackColor=Palette.Card,ForeColor=Palette.Text };
        field.FieldName=max==23?"小时":"分钟"; field.ValueChanged+=delegate { UpdateTimeline(); }; Controls.Add(field); return field;
    }
    string FormatMinute(int total) { total=((total%1440)+1440)%1440; return (total/60).ToString("00")+":"+(total%60).ToString("00"); }
    bool TryReadCoordinates(out double lat,out double lon) {
        lat=latValue; lon=lonValue;
        if(!Double.TryParse(latitude.Text.Trim(),NumberStyles.Float,CultureInfo.InvariantCulture,out lat)) return false;
        if(!Double.TryParse(longitude.Text.Trim(),NumberStyles.Float,CultureInfo.InvariantCulture,out lon)) return false;
        return lat>=-90 && lat<=90 && lon>=-180 && lon<=180;
    }
    void UpdateTimeline() {
        int dayStart=DayStart,nightStart=NightStart; string preview="固定时间";
        double lat,lon;
        if(sunsetMode.Checked) {
            if(!TryReadCoordinates(out lat,out lon)) preview="经纬度格式或范围无效";
            else if(SchedulePlan.SunTimes(DateTime.Today,lat,lon,out dayStart,out nightStart)) preview="今日日出 "+FormatMinute(dayStart)+" · 日落 "+FormatMinute(nightStart);
            else preview="当地今日无日出日落，回退固定时间";
        }
        timeline.DayStart=dayStart; timeline.NightStart=nightStart; timeline.TransitionMinutes=Transition; timeline.SunMode=sunsetMode.Checked; timeline.Invalidate();
        sunPreview.Text=preview;
    }
    void UpdateModeUi() {
        bool fixedTime=!sunsetMode.Checked;
        dayHour.Enabled=dayMinute.Enabled=nightHour.Enabled=nightMinute.Enabled=fixedTime;
        latitude.Enabled=longitude.Enabled=!fixedTime; latitude.BackColor=longitude.BackColor=fixedTime?Palette.Card:Palette.Input;
        UpdateTimeline();
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.ApplyWindowChrome(Handle,!Palette.Light); }
    protected override void OnKeyDown(KeyEventArgs e) { if(e.KeyCode==Keys.Escape) { DialogResult=DialogResult.Cancel; e.Handled=true; } base.OnKeyDown(e); }
    public AutomationDialog(ComfortSettings settings) {
        Text="微光 · 自动节律"; ClientSize=new Size(540,654); Font=new Font("Microsoft YaHei UI",10); BackColor=Palette.Card; ForeColor=Palette.Text; FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=MinimizeBox=false; StartPosition=FormStartPosition.CenterParent; AutoScaleMode=AutoScaleMode.Dpi; KeyPreview=true;
        latValue=settings.Latitude; lonValue=settings.Longitude;
        schedule.Text="开启自动节律（所有已连接屏幕）"; schedule.Location=new Point(24,16); schedule.Size=new Size(492,34); schedule.Checked=settings.ScheduleEnabled; Controls.Add(schedule);
        TextAt(this,"护眼时段开始",24,58,220,22,Palette.Text,10); TextAt(this,"夜间时段开始",276,58,220,22,Palette.Text,10);
        dayHour=TimeField(24,84,settings.DayStart/60,23); dayMinute=TimeField(114,84,settings.DayStart%60,59); TextAt(this,":",94,84,16,36,Palette.Muted,10);
        nightHour=TimeField(276,84,settings.NightStart/60,23); nightMinute=TimeField(366,84,settings.NightStart%60,59); TextAt(this,":",346,84,16,36,Palette.Muted,10);
        TextAt(this,"渐变时长（0 为立即切换）",24,132,360,22,Palette.Text,10);
        transition=new PercentInput { Minimum=0,Maximum=120,Increment=1,Unit="分钟",Value=settings.TransitionMinutes,Location=new Point(24,158),Size=new Size(128,36),BackColor=Palette.Card,ForeColor=Palette.Text };
        transition.FieldName="渐变时长（分钟）"; transition.ValueChanged+=delegate { UpdateTimeline(); }; Controls.Add(transition);
        sunsetMode.Text="按经纬度自动计算日出/日落（护眼从日出开始，夜间从日落开始）"; sunsetMode.Location=new Point(24,206); sunsetMode.Size=new Size(492,34); sunsetMode.Checked=settings.ScheduleMode==1; sunsetMode.CheckedChanged+=delegate { UpdateModeUi(); }; Controls.Add(sunsetMode);
        TextAt(this,"纬度（-90 ~ 90）",24,248,150,22,Palette.Muted,9); TextAt(this,"经度（-180 ~ 180）",170,248,150,22,Palette.Muted,9);
        latitude.Text=settings.Latitude.ToString("0.####",CultureInfo.InvariantCulture); latitude.Location=new Point(24,272); latitude.Size=new Size(112,30); latitude.BorderStyle=BorderStyle.FixedSingle; latitude.Font=new Font("Microsoft YaHei UI",10); Controls.Add(latitude);
        longitude.Text=settings.Longitude.ToString("0.####",CultureInfo.InvariantCulture); longitude.Location=new Point(170,272); longitude.Size=new Size(112,30); longitude.BorderStyle=BorderStyle.FixedSingle; longitude.Font=new Font("Microsoft YaHei UI",10); Controls.Add(longitude);
        latitude.TextChanged+=delegate { UpdateTimeline(); }; longitude.TextChanged+=delegate { UpdateTimeline(); };
        sunPreview.Location=new Point(310,272); sunPreview.Size=new Size(210,34); sunPreview.ForeColor=Palette.Gold; sunPreview.BackColor=Palette.Card; sunPreview.Font=new Font("Microsoft YaHei UI",9); sunPreview.TextAlign=ContentAlignment.MiddleLeft; Controls.Add(sunPreview);
        TextAt(this,"护眼时段使用预设",24,316,220,22,Palette.Muted,9); TextAt(this,"夜间时段使用预设",276,316,220,22,Palette.Muted,9);
        dayPicker.Location=new Point(24,340); dayPicker.Size=new Size(220,34); FillPresetChoices(dayPicker,settings.DayPreset,settings); Controls.Add(dayPicker);
        nightPicker.Location=new Point(276,340); nightPicker.Size=new Size(220,34); FillPresetChoices(nightPicker,settings.NightPreset,settings); Controls.Add(nightPicker);
        resume.Text="唤醒、重新连接屏幕后恢复已保存设置"; resume.Location=new Point(24,390); resume.Size=new Size(492,34); resume.Checked=settings.ResumeOnWake; Controls.Add(resume);
        TextAt(this,"手动调节优先，定时暂缓到下一个时段。\r\n自动切换、到期恢复和休息教练需要微光在后台运行；全屏应用可在偏好设置中自动暂缓。",24,430,492,38,Palette.Muted,9);
        timeline.Location=new Point(24,476); timeline.Size=new Size(492,54); Controls.Add(timeline);
        error.Location=new Point(24,538); error.Size=new Size(492,24); error.ForeColor=Palette.Danger; error.BackColor=Palette.Card; error.Font=new Font("Microsoft YaHei UI",9); Controls.Add(error);
        var cancel=new SoftButton { Text="取消",Location=new Point(316,590),Size=new Size(98,36),Font=Font }; cancel.Click+=delegate { DialogResult=DialogResult.Cancel; }; Controls.Add(cancel);
        var save=new SoftButton { Text="保存",Location=new Point(424,590),Size=new Size(98,36),Font=Font }; Controls.Add(save);
        save.Click+=delegate {
            error.Text="";
            if(sunsetMode.Checked) {
                double lat,lon; if(!TryReadCoordinates(out lat,out lon)) { error.Text="请输入有效经纬度：纬度 -90 ~ 90，经度 -180 ~ 180。"; return; }
                latValue=lat; lonValue=lon;
            } else {
                int dayStart=DayStart,nightStart=NightStart;
                if(dayStart==nightStart) { error.Text="护眼和夜间的开始时间不能相同。"; return; }
                int span=(nightStart-dayStart+1440)%1440;
                if(Transition>Math.Min(span,1440-span)) { error.Text="渐变时长不能超过较短的时段长度。"; return; }
            }
            DialogResult=DialogResult.OK;
        };
        UpdateModeUi();
    }
}

sealed class ConfirmDialog : Form {
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.ApplyWindowChrome(Handle,!Palette.Light); }
    protected override void OnKeyDown(KeyEventArgs e) { if(e.KeyCode==Keys.Escape) { DialogResult=DialogResult.Cancel; e.Handled=true; } base.OnKeyDown(e); }
    public ConfirmDialog(string title,string message,string confirmText) {
        Text=title; ClientSize=new Size(440,206); FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false; ShowInTaskbar=false; StartPosition=FormStartPosition.CenterParent; BackColor=Palette.Card; ForeColor=Palette.Text; Font=new Font("Microsoft YaHei UI",10); AutoScaleMode=AutoScaleMode.Dpi; KeyPreview=true;
        var label=new Label { Text=message,Location=new Point(26,24),Size=new Size(388,86),ForeColor=Palette.Text,BackColor=Palette.Card }; Controls.Add(label);
        var cancel=new SoftButton { Text="取消",Location=new Point(216,146),Size=new Size(96,36),Font=Font }; cancel.Click+=delegate { DialogResult=DialogResult.Cancel; }; Controls.Add(cancel);
        var confirm=new SoftButton { Text=confirmText,Location=new Point(322,146),Size=new Size(96,36),Font=Font }; confirm.Click+=delegate { DialogResult=DialogResult.OK; }; Controls.Add(confirm);
    }
}

sealed class InfoDialog : Form {
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.ApplyWindowChrome(Handle,!Palette.Light); }
    protected override void OnKeyDown(KeyEventArgs e) { if(e.KeyCode==Keys.Escape) { DialogResult=DialogResult.Cancel; e.Handled=true; } base.OnKeyDown(e); }
    public InfoDialog(string title,string message,string closeText) {
        Text=title; ClientSize=new Size(480,260); FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false; ShowInTaskbar=false; StartPosition=FormStartPosition.CenterParent; BackColor=Palette.Card; ForeColor=Palette.Text; Font=new Font("Microsoft YaHei UI",10); AutoScaleMode=AutoScaleMode.Dpi; KeyPreview=true;
        var label=new Label { Text=message,Location=new Point(26,22),Size=new Size(428,170),ForeColor=Palette.Text,BackColor=Palette.Card }; Controls.Add(label);
        var close=new SoftButton { Text=closeText,Location=new Point(358,202),Size=new Size(96,36),Font=Font }; close.Click+=delegate { DialogResult=DialogResult.OK; }; Controls.Add(close);
    }
}

sealed class PreferencesDialog : Form {
    readonly ToggleSwitch startWithWindows=new ToggleSwitch(),perceptual=new ToggleSwitch(),fullscreen=new ToggleSwitch();
    readonly PercentInput restMinutes=new PercentInput();
    public bool StartWithWindows { get { return startWithWindows.Checked; } }
    public bool PerceptualBrightness { get { return perceptual.Checked; } }
    public bool SuspendInFullscreen { get { return fullscreen.Checked; } }
    public int RestMinutes { get { return (int)restMinutes.Value; } }
    Label TextAt(Control parent,string text,int x,int y,int w,int h,Color color,float size) {
        var label=new Label { Text=text,Location=new Point(x,y),Size=new Size(w,h),ForeColor=color,BackColor=Palette.Card,Font=new Font("Microsoft YaHei UI",size) };
        parent.Controls.Add(label); return label;
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.ApplyWindowChrome(Handle,!Palette.Light); }
    protected override void OnKeyDown(KeyEventArgs e) { if(e.KeyCode==Keys.Escape) { DialogResult=DialogResult.Cancel; e.Handled=true; } base.OnKeyDown(e); }
    public PreferencesDialog(ComfortSettings settings) {
        Text="微光 · 偏好设置"; ClientSize=new Size(520,464); Font=new Font("Microsoft YaHei UI",10); BackColor=Palette.Card; ForeColor=Palette.Text; FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=MinimizeBox=false; StartPosition=FormStartPosition.CenterParent; AutoScaleMode=AutoScaleMode.Dpi; KeyPreview=true;
        startWithWindows.Text="开机启动并最小化到托盘（可选）"; startWithWindows.Location=new Point(24,18); startWithWindows.Size=new Size(468,34); startWithWindows.Checked=settings.StartWithWindows; Controls.Add(startWithWindows);
        perceptual.Text="启用亮度感知曲线（低亮度更平滑，50% 会明显更暗）"; perceptual.Location=new Point(24,60); perceptual.Size=new Size(468,34); perceptual.Checked=settings.PerceptualBrightness; Controls.Add(perceptual);
        TextAt(this,"开启感知曲线后，下次调节或应用模式时生效；最低亮度固定保护为 5%。",24,100,470,22,Palette.Muted,9);
        TextAt(this,"休息提醒间隔（5–120 分钟）",24,138,360,22,Palette.Text,10);
        restMinutes.Minimum=5; restMinutes.Maximum=120; restMinutes.Increment=5; restMinutes.Unit="分钟"; restMinutes.Value=settings.RestMinutes; restMinutes.Location=new Point(24,164); restMinutes.Size=new Size(132,36); restMinutes.FieldName="休息提醒间隔（分钟）"; restMinutes.BackColor=Palette.Card; restMinutes.ForeColor=Palette.Text; Controls.Add(restMinutes);
        fullscreen.Text="全屏应用运行时暂缓自动节律（游戏/视频不被打断）"; fullscreen.Location=new Point(24,216); fullscreen.Size=new Size(468,34); fullscreen.Checked=settings.SuspendInFullscreen; Controls.Add(fullscreen);
        TextAt(this,"全屏检测只识别覆盖整块屏幕的前台窗口；退出全屏后自动恢复节律。",24,256,470,22,Palette.Muted,9);
        TextAt(this,"设置保存在本机配置中；开机启动写入当前用户启动项，可随时关闭。",24,286,470,22,Palette.Muted,9);
        var cancel=new SoftButton { Text="取消",Location=new Point(292,400),Size=new Size(98,36),Font=Font }; cancel.Click+=delegate { DialogResult=DialogResult.Cancel; }; Controls.Add(cancel);
        var save=new SoftButton { Text="保存",Location=new Point(400,400),Size=new Size(98,36),Font=Font }; save.Click+=delegate { DialogResult=DialogResult.OK; }; Controls.Add(save);
    }
}
