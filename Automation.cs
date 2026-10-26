using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

static class SchedulePlan {
    public static void Validate(ComfortSettings s) {
        s.DayStart=Math.Max(0,Math.Min(1439,s.DayStart)); s.NightStart=Math.Max(0,Math.Min(1439,s.NightStart));
        if(s.DayStart==s.NightStart) { s.DayStart=480; s.NightStart=1260; }
        int span=(s.NightStart-s.DayStart+1440)%1440;
        s.TransitionMinutes=Math.Max(0,Math.Min(Math.Min(span,1440-span),Math.Min(120,s.TransitionMinutes)));
    }
    public static DateTime NextBoundary(ComfortSettings s,DateTime now) {
        DateTime day=now.Date.AddMinutes(s.DayStart),night=now.Date.AddMinutes(s.NightStart);
        if(day<=now) day=day.AddDays(1); if(night<=now) night=night.AddDays(1); return day<night?day:night;
    }
    public static ComfortProfile At(ComfortSettings s,DateTime now) {
        double minute=now.TimeOfDay.TotalMinutes;
        double sinceDay=(minute-s.DayStart+1440)%1440,sinceNight=(minute-s.NightStart+1440)%1440;
        bool daytime=sinceDay<sinceNight; var from=daytime?s.Night:s.Eye; var to=daytime?s.Eye:s.Night;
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
    readonly HashSet<string> heldScreens=new HashSet<string>();
    readonly Dictionary<string,DateTime> retryAfter=new Dictionary<string,DateTime>();
    int recoveryAttempts; bool recoveryIncomplete;
    DateTime recoveryDue;
    bool automationStopped;

    void InitializeAutomation(ContextMenuStrip menu) {
        ClientSize=new Size(900,782); var footer=restReminder.Parent; footer.Height=118;
        status.Top=717; foreach(Control c in Controls) if(c is LinkLabel) c.Top=722;
        ButtonAt(footer,"定时与恢复",280,19,176,40,delegate { ConfigureAutomation(); });
        automationStatus.SetBounds(20,70,800,37); automationStatus.Font=new Font(Font.FontFamily,9); automationStatus.ForeColor=Palette.Gold; automationStatus.BackColor=Palette.Card; footer.Controls.Add(automationStatus);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("暂停当前屏幕 10 分钟",null,async delegate { await PauseCurrent(10); });
        menu.Items.Add("暂停当前屏幕 1 小时",null,async delegate { await PauseCurrent(60); });
        menu.Items.Add("立即结束当前屏幕暂停",null,async delegate { await ReapplySaved(); });
        menu.Items.Add("当前屏幕恢复定时调节",null,async delegate { await ResumeAutomatic(); });
        menu.Items.Add("定时与恢复设置…",null,delegate { ConfigureAutomation(); });
        automationTimer.Interval=5000; automationTimer.Tick+=async delegate { await AutomationTick(DateTime.Now,DateTime.UtcNow); };
        Shown+=delegate { automationTimer.Start(); UpdateAutomationStatus(); };
        SystemEvents.PowerModeChanged+=OnPowerChanged; SystemEvents.DisplaySettingsChanged+=OnDisplayChanged;
        UpdateAutomationStatus();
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
    async Task AutomationTick(DateTime localNow,DateTime utcNow) {
        if(busy || loading || closing || debounce.Enabled || IsDisposed) return;
        if(recoveryAttempts>0 && utcNow>=recoveryDue) {
            recoveryAttempts--; recoveryIncomplete=false; await Scan(true);
            if(!recoveryIncomplete && displays.Count>0) recoveryAttempts=0;
            else if(recoveryAttempts==0) status.Text="自动恢复暂未完成，请重新检测屏幕，或在更多操作中重新应用已保存设置。";
            recoveryDue=DateTime.UtcNow.AddSeconds(10);
        }
        if(busy || loading || closing || IsDisposed) return;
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
            try { await Task.Run(()=>d.ApplyComfort(target,scheduled?DateTime.MinValue:saved.ManualUntilUtc)); d.Mode=scheduled?"定时":"已保存"; retryAfter.Remove(d.Identity); status.Text=resume?"临时暂停已结束，已恢复调节。":"已按当前定时时段更新亮度和颜色。"; }
            catch(Exception ex) { retryAfter[d.Identity]=DateTime.UtcNow.AddMinutes(1); status.Text="自动调节暂未完成，稍后重试："+ex.Message; }
            finally { busy=false; if(!IsDisposed) { SetEnabled(true); RefreshValues(); } }
            if(closing || IsDisposed) return;
        }
        UpdateAutomationStatus();
    }
    async Task PauseCurrent(int minutes) {
        if(busy || loading || closing || CurrentDisplay==null) return;
        if(debounce.Enabled && !await ApplyMode("自定义",ReadProfile())) return;
        var d=CurrentDisplay; busy=true; SetEnabled(false);
        try { await Task.Run(()=>d.PauseComfort(DateTime.UtcNow.AddMinutes(minutes))); heldScreens.Remove(d.Identity); retryAfter.Remove(d.Identity); RefreshValues(); status.Text="已临时恢复原始显示；到期恢复调节，定时开启时按当前时段恢复。完全退出后将在下次打开时处理。"; }
        catch(Exception ex) { status.Text="暂停未完成："+ex.Message; ShowPanel(); }
        finally { busy=false; SetEnabled(true); UpdateAutomationStatus(); }
    }
    async Task ResumeAutomatic() {
        if(busy || loading || closing || CurrentDisplay==null) return;
        if(!settings.ScheduleEnabled) { status.Text="请先在定时与恢复设置中开启定时调节。"; ShowPanel(); return; }
        var d=CurrentDisplay; if(d.Baseline!=null && d.Baseline.PauseUntilUtc>DateTime.UtcNow) { status.Text="请先结束当前屏幕的临时暂停。"; ShowPanel(); return; }
        try { d.HoldManual(DateTime.MinValue); heldScreens.Remove(d.Identity); retryAfter.Remove(d.Identity); }
        catch(Exception ex) { status.Text="保存失败："+ex.Message; return; }
        await AutomationTick(DateTime.Now,DateTime.UtcNow);
    }
    void UpdateAutomationStatus() {
        var d=CurrentDisplay; var saved=d==null?null:d.Baseline; DateTime now=DateTime.UtcNow;
        string text;
        if(saved!=null && saved.PauseUntilUtc>now) text="当前屏幕已暂停 · "+Math.Ceiling((saved.PauseUntilUtc-now).TotalMinutes)+" 分钟后恢复";
        else if(d!=null && heldScreens.Contains(d.Identity)) text="当前屏幕保持原始显示 · 可在更多操作中恢复定时调节";
        else if(settings.ScheduleEnabled && saved!=null && saved.ManualUntilUtc>now) text="当前屏幕为手动设置 · 定时调节暂缓至 "+saved.ManualUntilUtc.ToLocalTime().ToString("HH:mm");
        else if(settings.ScheduleEnabled) text="定时调节中 · "+TimeLabel(settings.DayStart)+" 护眼 / "+TimeLabel(settings.NightStart)+" 夜间 · 渐变 "+settings.TransitionMinutes+" 分钟";
        else text="手动调节 · 定时功能未开启";
        automationStatus.Text=text+"\r\n"+(settings.ResumeOnWake?"后台运行时，唤醒或重新连接屏幕后自动恢复设置。":"唤醒和重新连接后的自动恢复已关闭。");
    }
    static string TimeLabel(int minutes) { return (minutes/60).ToString("00")+":"+(minutes%60).ToString("00"); }
    void ConfigureAutomation() {
        if(busy || loading || closing) return;
        using(var dialog=new AutomationDialog(settings)) {
            if(dialog.ShowDialog(this)!=DialogResult.OK) return;
            var previous=ComfortSettings.Load();
            settings.ScheduleEnabled=dialog.ScheduleEnabled; settings.ResumeOnWake=dialog.ResumeOnWake;
            settings.DayStart=dialog.DayStart; settings.NightStart=dialog.NightStart; settings.TransitionMinutes=dialog.Transition;
            SchedulePlan.Validate(settings);
            try { settings.Save(); heldScreens.Clear(); retryAfter.Clear(); status.Text="定时与恢复设置已保存。定时调节使用保存的护眼／夜间组合，作用于所有已连接屏幕。"; }
            catch(Exception ex) { settings=previous; status.Text="保存失败："+ex.Message; }
        }
        UpdateAutomationStatus();
    }
}

sealed class AutomationDialog : Form {
    readonly CheckBox schedule=new CheckBox(),resume=new CheckBox();
    readonly DateTimePicker day=new DateTimePicker(),night=new DateTimePicker(); readonly NumericUpDown transition=new NumericUpDown();
    public bool ScheduleEnabled { get { return schedule.Checked; } } public bool ResumeOnWake { get { return resume.Checked; } }
    public int DayStart { get { return day.Value.Hour*60+day.Value.Minute; } } public int NightStart { get { return night.Value.Hour*60+night.Value.Minute; } }
    public int Transition { get { return (int)transition.Value; } }
    void TextAt(string text,int y) { Controls.Add(new Label { Text=text,Location=new Point(24,y),Size=new Size(460,28),ForeColor=Palette.Text }); }
    public AutomationDialog(ComfortSettings settings) {
        Text="微光 · 定时与恢复"; ClientSize=new Size(520,390); Font=new Font("Microsoft YaHei UI",10); BackColor=Palette.Card; ForeColor=Palette.Text; FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=MinimizeBox=false; StartPosition=FormStartPosition.CenterParent; AutoScaleMode=AutoScaleMode.Dpi;
        schedule.Text="开启定时渐变（所有已连接屏幕）"; schedule.SetBounds(24,20,470,30); schedule.Checked=settings.ScheduleEnabled; Controls.Add(schedule);
        TextAt("护眼时段开始",65); Controls.Add(new Label { Text="夜间时段开始",Location=new Point(270,65),Size=new Size(220,28),ForeColor=Palette.Text });
        day.Format=night.Format=DateTimePickerFormat.Custom; day.CustomFormat=night.CustomFormat="HH:mm"; day.ShowUpDown=night.ShowUpDown=true;
        day.Value=DateTime.Today.AddMinutes(settings.DayStart); night.Value=DateTime.Today.AddMinutes(settings.NightStart);
        day.SetBounds(24,95,185,30); night.SetBounds(270,95,185,30); Controls.Add(day); Controls.Add(night);
        TextAt("渐变时长（分钟，0 为立即切换）",140); transition.Minimum=0; transition.Maximum=120; transition.Value=settings.TransitionMinutes; transition.SetBounds(24,173,185,30); Controls.Add(transition);
        resume.Text="唤醒、重新连接屏幕后恢复已保存设置"; resume.SetBounds(24,224,470,30); resume.Checked=settings.ResumeOnWake; Controls.Add(resume);
        Controls.Add(new Label { Text="手动调节优先，定时暂缓到下一个时段。\r\n自动切换和到期恢复需要微光在后台运行。",Location=new Point(24,266),Size=new Size(470,48),ForeColor=Palette.Muted });
        var save=new Button { Text="保存",Location=new Point(280,335),Size=new Size(98,34) }; var cancel=new Button { Text="取消",Location=new Point(392,335),Size=new Size(98,34),DialogResult=DialogResult.Cancel };
        save.Click+=delegate { if(DayStart==NightStart) { MessageBox.Show(this,"护眼和夜间的开始时间不能相同。","时间设置"); return; } int span=(NightStart-DayStart+1440)%1440; if(Transition>Math.Min(span,1440-span)) { MessageBox.Show(this,"渐变时长不能超过较短的时段长度。","时间设置"); return; } DialogResult=DialogResult.OK; };
        Controls.Add(save); Controls.Add(cancel); AcceptButton=save; CancelButton=cancel;
    }
}
