using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;

public class ComfortPreset {
    public string Name="";
    public ComfortProfile Profile=new ComfortProfile();
    public ComfortPreset() {}
    public ComfortPreset(string name,ComfortProfile profile) { Name=name; Profile=profile.Copy(); }
}

sealed class SideNavButton : Control {
    public bool Active; public int Glyph; bool hovering,pressed;
    public SideNavButton() {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor|ControlStyles.Selectable,true);
        TabStop=true; Cursor=Cursors.Hand; BackColor=Color.Transparent; ForeColor=Palette.Text; AccessibleRole=AccessibleRole.PushButton; Font=new Font("Microsoft YaHei UI",9);
    }
    protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Parent!=null?Parent.BackColor:Palette.Sidebar); }
    void DrawGlyph(Graphics g,float cx,float cy,Color ink) {
        using(var pen=new Pen(ink,1.6f)) using(var brush=new SolidBrush(ink)) {
            pen.StartCap=LineCap.Round; pen.EndCap=LineCap.Round;
            if(Glyph==0 || Glyph==6) {
                g.DrawEllipse(pen,cx-4.5f,cy-4.5f,9,9);
                if(Glyph==0) g.FillEllipse(brush,cx-2.5f,cy-2.5f,5,5);
                for(int i=0;i<8;i++) { double a=i*Math.PI/4; g.DrawLine(pen,cx+(float)Math.Cos(a)*8f,cy+(float)Math.Sin(a)*8f,cx+(float)Math.Cos(a)*10.5f,cy+(float)Math.Sin(a)*10.5f); }
            } else if(Glyph==1) {
                g.DrawEllipse(pen,cx-8,cy-8,16,16); g.DrawLine(pen,cx,cy,cx,cy-5); g.DrawLine(pen,cx,cy,cx+4,cy+2);
            } else if(Glyph==2) {
                for(int i=-1;i<=1;i++) { g.FillEllipse(brush,cx-8,cy+i*5-1.5f,3,3); g.DrawLine(pen,cx-2,cy+i*5,cx+8,cy+i*5); }
            } else if(Glyph==3) {
                g.DrawLines(pen,new PointF[]{new PointF(cx-7,cy-4),new PointF(cx-5,cy+4),new PointF(cx+4,cy+4),new PointF(cx+6,cy-4)});
                g.DrawLine(pen,cx-8,cy-5,cx+7,cy-5);
                g.DrawArc(pen,cx+5,cy-3,6,8,-90,180);
            } else if(Glyph==4) {
                g.DrawEllipse(pen,cx-5,cy-5,10,10); g.DrawEllipse(pen,cx-1.8f,cy-1.8f,3.6f,3.6f);
                for(int i=0;i<8;i++) { double a=i*Math.PI/4; g.DrawLine(pen,cx+(float)Math.Cos(a)*7f,cy+(float)Math.Sin(a)*7f,cx+(float)Math.Cos(a)*9.5f,cy+(float)Math.Sin(a)*9.5f); }
            } else if(Glyph==5) {
                g.DrawEllipse(pen,cx-8,cy-8,16,16); g.FillEllipse(brush,cx-1.2f,cy-5.2f,2.4f,2.4f); g.DrawLine(pen,cx,cy-1.5f,cx,cy+4.5f);
            } else if(Glyph==7) {
                g.FillEllipse(brush,cx-8,cy-8,17,17);
                using(var bg=new SolidBrush(Parent!=null?Parent.BackColor:Palette.Sidebar)) g.FillEllipse(bg,cx-1,cy-10,15,15);
            }
        }
    }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        Color fill=Active?Palette.Selected:(hovering?Palette.Hover:Parent.BackColor);
        if(pressed) fill=Active?Palette.SelectedPress:Palette.Pressed;
        using(var path=Palette.Round(new RectangleF(0,0,Width-1,Height-1),12)) using(var brush=new SolidBrush(fill)) e.Graphics.FillPath(brush,path);
        if(Active) using(var brush=new SolidBrush(Palette.Gold)) using(var path=Palette.Round(new RectangleF(2,12,3,Height-25),1.5f)) e.Graphics.FillPath(brush,path);
        Color ink=!Enabled?Palette.Muted:(Active?Palette.Gold:(hovering?Palette.Text:Palette.Muted));
        DrawGlyph(e.Graphics,Width/2f,20f,ink);
        TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(0,34,Width,20),ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        if(Focused && ShowFocusCues) using(var path=Palette.Round(new RectangleF(3,3,Width-7,Height-7),10)) using(var pen=new Pen(Palette.Gold,1)) e.Graphics.DrawPath(pen,path);
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovering=true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovering=false; pressed=false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if(e.Button==MouseButtons.Left) { Focus(); pressed=true; Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed=false; Invalidate(); }
    protected override void OnClick(EventArgs e) { base.OnClick(e); }
    protected override void OnKeyUp(KeyEventArgs e) { base.OnKeyUp(e); if(Enabled && (e.KeyCode==Keys.Space || e.KeyCode==Keys.Enter)) { OnClick(EventArgs.Empty); e.Handled=true; } }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
}

sealed class TimelineBar : Control {
    public int DayStart=480,NightStart=1260,TransitionMinutes=30;
    public bool SunMode;
    public TimelineBar() { SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true); BackColor=Palette.Card; Height=54; }
    static Color Blend(Color a,Color b,double t) {
        t=Math.Max(0,Math.Min(1,t));
        return Color.FromArgb((int)Math.Round(a.A+(b.A-a.A)*t),(int)Math.Round(a.R+(b.R-a.R)*t),(int)Math.Round(a.G+(b.G-a.G)*t),(int)Math.Round(a.B+(b.B-a.B)*t));
    }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(var bg=new SolidBrush(Palette.Input)) using(var path=Palette.Round(new RectangleF(0,0,Width-1,Height-1),12)) e.Graphics.FillPath(bg,path);
        try { using(var font=new Font("Microsoft YaHei UI",8)) {
            TextRenderer.DrawText(e.Graphics,"0:00",font,new Rectangle(12,2,40,18),Palette.Muted,TextFormatFlags.Left);
            TextRenderer.DrawText(e.Graphics,"12:00",font,new Rectangle(Width/2-24,2,48,18),Palette.Muted,TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(e.Graphics,"24:00",font,new Rectangle(Width-52,2,40,18),Palette.Muted,TextFormatFlags.Right);
            if(SunMode) TextRenderer.DrawText(e.Graphics,"日出 / 日落",font,new Rectangle(Width-148,2,88,18),Palette.Gold,TextFormatFlags.Right);
        } } catch {}
        int x0=12,x1=Width-12,y=22,h=16; int width=Math.Max(1,x1-x0);
        Color day=Palette.DayTint,night=Palette.NightTint;
        using(var clip=Palette.Round(new RectangleF(x0,y,width,h),8)) {
            var state=e.Graphics.Save(); e.Graphics.SetClip(clip);
            int steps=Math.Min(360,Math.Max(60,width));
            for(int i=0;i<steps;i++) {
                double minute=(i+0.5)/steps*1440.0;
                double sinceDay=(minute-DayStart+1440)%1440,sinceNight=(minute-NightStart+1440)%1440;
                bool daytime=sinceDay<sinceNight;
                double progress=Math.Max(1,TransitionMinutes)==0?1:Math.Min(1,(daytime?sinceDay:sinceNight)/Math.Max(1,TransitionMinutes));
                Color c=daytime?Blend(night,day,progress):Blend(day,night,progress);
                using(var brush=new SolidBrush(c)) e.Graphics.FillRectangle(brush,x0+(int)(width*i/(double)steps),y,Math.Max(1,width/steps+1),h);
            }
            e.Graphics.Restore(state);
        }
        using(var pen=new Pen(Palette.Gold,2)) { float x=x0+width*DayStart/1440f; e.Graphics.DrawLine(pen,x,y-3,x,y+h+3); }
        using(var pen=new Pen(Palette.WarmEnd,2)) { float x=x0+width*NightStart/1440f; e.Graphics.DrawLine(pen,x,y-3,x,y+h+3); }
        double now=DateTime.Now.TimeOfDay.TotalMinutes; float nx=x0+width*(float)(now/1440.0);
        using(var pen=new Pen(Palette.Text,1.6f)) e.Graphics.DrawLine(pen,nx,y-5,nx,y+h+5);
        using(var brush=new SolidBrush(Palette.Text)) e.Graphics.FillEllipse(brush,nx-3,y+h+1,6,6);
    }
}

sealed class ChoiceField : Control {
    public readonly List<string> Items=new List<string>();
    int selected=-1; bool hovering;
    public event EventHandler SelectedIndexChanged;
    public int SelectedIndex { get { return selected; } set { int next=value>=0 && value<Items.Count?value:-1; if(selected==next) { Invalidate(); return; } selected=next; Invalidate(); if(SelectedIndexChanged!=null) SelectedIndexChanged(this,EventArgs.Empty); } }
    public string SelectedItem { get { return selected>=0 && selected<Items.Count?Items[selected]:null; } }
    public ChoiceField() {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable|ControlStyles.SupportsTransparentBackColor,true);
        TabStop=true; Cursor=Cursors.Hand; BackColor=Color.Transparent; Font=new Font("Microsoft YaHei UI",10); AccessibleRole=AccessibleRole.ComboBox;
    }
    protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Parent is Card?Palette.Card:(Parent!=null?Parent.BackColor:Palette.Card)); }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=Palette.Round(new RectangleF(1,1,Width-3,Height-3),9)) using(var brush=new SolidBrush(Palette.Input)) using(var pen=new Pen(Enabled && (hovering||Focused)?Palette.Gold:Palette.Border,1)) { e.Graphics.FillPath(brush,path); e.Graphics.DrawPath(pen,path); }
        string text=SelectedItem??"请选择";
        TextRenderer.DrawText(e.Graphics,text,Font,new Rectangle(12,0,Width-44,Height),Enabled?Palette.Text:Palette.Muted,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        using(var pen=new Pen(Enabled?Palette.Muted:Palette.Border,1.6f)) { int x=Width-20,y=Height/2; e.Graphics.DrawLines(pen,new Point[]{new Point(x-4,y-2),new Point(x,y+2),new Point(x+4,y-2)}); }
    }
    void OpenMenu() {
        if(!Enabled || Items.Count==0) return;
        var menu=new ContextMenuStrip { BackColor=Palette.Card,ForeColor=Palette.Text,Font=Font,ShowImageMargin=false,ShowCheckMargin=true,Renderer=new ToolStripProfessionalRenderer(new DarkMenuColors()) };
        for(int i=0;i<Items.Count;i++) { int index=i; var item=new ToolStripMenuItem(Items[i]) { Checked=i==selected,AutoSize=false,Width=Math.Max(220,Width-8),Height=34 }; item.Click+=delegate { SelectedIndex=index; }; menu.Items.Add(item); }
        menu.Closed+=delegate { menu.Dispose(); Invalidate(); }; menu.Show(this,new Point(0,Height+4));
    }
    protected override void OnClick(EventArgs e) { base.OnClick(e); Focus(); OpenMenu(); }
    protected override bool IsInputKey(Keys keyData) { return keyData==Keys.Up || keyData==Keys.Down || base.IsInputKey(keyData); }
    protected override void OnKeyDown(KeyEventArgs e) {
        if(e.KeyCode==Keys.Space || e.KeyCode==Keys.Enter || e.KeyCode==Keys.F4 || (e.Alt && e.KeyCode==Keys.Down)) { OpenMenu(); e.Handled=true; e.SuppressKeyPress=true; }
        else if(e.KeyCode==Keys.Up || e.KeyCode==Keys.Down) { if(Items.Count>0) SelectedIndex=Math.Max(0,Math.Min(Items.Count-1,(selected<0?0:selected)+(e.KeyCode==Keys.Up?-1:1))); e.Handled=true; }
        base.OnKeyDown(e);
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovering=true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovering=false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
}

sealed class InputDialog : Form {
    readonly TextBox box=new TextBox();
    public string Value { get { return box.Text.Trim(); } }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.ApplyWindowChrome(Handle,!Palette.Light); }
    protected override void OnKeyDown(KeyEventArgs e) { if(e.KeyCode==Keys.Escape) { DialogResult=DialogResult.Cancel; e.Handled=true; } base.OnKeyDown(e); }
    public InputDialog(string title,string prompt,string initial) {
        Text=title; ClientSize=new Size(420,190); FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false; ShowInTaskbar=false; StartPosition=FormStartPosition.CenterParent; BackColor=Palette.Card; ForeColor=Palette.Text; Font=new Font("Microsoft YaHei UI",10); AutoScaleMode=AutoScaleMode.Dpi; KeyPreview=true;
        var label=new Label { Text=prompt,Location=new Point(24,18),Size=new Size(372,24),ForeColor=Palette.Text,BackColor=Palette.Card }; Controls.Add(label);
        box.Text=initial; box.Location=new Point(24,52); box.Size=new Size(372,30); box.BackColor=Palette.Input; box.ForeColor=Palette.Text; box.BorderStyle=BorderStyle.FixedSingle; box.Font=new Font("Microsoft YaHei UI",10); box.MaxLength=20; Controls.Add(box);
        var cancel=new SoftButton { Text="取消",Location=new Point(204,132),Size=new Size(88,34),Font=Font }; cancel.Click+=delegate { DialogResult=DialogResult.Cancel; }; Controls.Add(cancel);
        var ok=new SoftButton { Text="确定",Location=new Point(300,132),Size=new Size(88,34),Font=Font }; Controls.Add(ok);
        ok.Click+=delegate { if(box.Text.Trim().Length>0) DialogResult=DialogResult.OK; };
        Shown+=delegate { box.Focus(); box.SelectAll(); };
    }
}

sealed class PresetDialog : Form {
    sealed class Item {
        public string Name,ModeName; public bool BuiltIn; public ComfortProfile Profile;
        public override string ToString() { return Name; }
    }
    readonly ComfortSettings settings; readonly ComfortProfile current;
    readonly ListBox list=new ListBox(); readonly Label summary=new Label(),error=new Label();
    public string SelectedName; public ComfortProfile SelectedProfile;
    Item Selected { get { return list.SelectedItem as Item; } }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.ApplyWindowChrome(Handle,!Palette.Light); }
    protected override void OnKeyDown(KeyEventArgs e) { if(e.KeyCode==Keys.Escape) { DialogResult=DialogResult.Cancel; e.Handled=true; } base.OnKeyDown(e); }
    void SetError(string text) { error.Text=text; }
    string SummaryOf(ComfortProfile p) {
        return "亮度 "+p.Brightness+"% · "+p.Warmth+" K · 蓝色额外衰减 "+p.Blue+"% · 对比度 "+(p.Contrast<0?"保留原值":p.Contrast+"%");
    }
    void UpdateSummary() {
        var item=Selected;
        summary.Text=item==null?"请选择一个预设。":SummaryOf(item.Profile);
        bool custom=item!=null && !item.BuiltIn;
        SetError("");
    }
    void Reload(string selectName) {
        list.Items.Clear();
        list.Items.Add(new Item { Name="护眼（内置）",ModeName="护眼",BuiltIn=true,Profile=settings.Eye.Copy() });
        list.Items.Add(new Item { Name="夜间（内置）",ModeName="夜间",BuiltIn=true,Profile=settings.Night.Copy() });
        if(settings.Presets!=null) foreach(var p in settings.Presets) list.Items.Add(new Item { Name=p.Name,ModeName=p.Name,BuiltIn=false,Profile=p.Profile.Copy() });
        int index=0;
        for(int i=0;i<list.Items.Count;i++) { if(String.Equals(((Item)list.Items[i]).Name,selectName,StringComparison.OrdinalIgnoreCase)) { index=i; break; } }
        if(list.Items.Count>0) list.SelectedIndex=index;
        UpdateSummary();
    }
    bool SaveSettings() { try { settings.Save(); return true; } catch(Exception ex) { SetError("保存失败："+ex.Message); return false; } }
    string AskName(string title,string prompt,string initial) {
        using(var dialog=new InputDialog(title,prompt,initial)) { return dialog.ShowDialog(this)==DialogResult.OK?dialog.Value:null; }
    }
    bool NameExists(string name,Item except) {
        foreach(Item item in list.Items) {
            if(item==except) continue;
            string plain=item.Name.Replace("（内置）","");
            if(String.Equals(plain,name,StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }
    PercentInput field(int x,int y,int min,int max,int value,string unit,string name) {
        var f=new PercentInput { Minimum=min,Maximum=max,Increment=1,Unit=unit,Value=value,Location=new Point(x,y),Size=new Size(128,34),BackColor=Palette.Card,ForeColor=Palette.Text };
        f.FieldName=name; Controls.Add(f); return f;
    }
    Label TextAt(string text,int x,int y,int w,int h,Color color,float size) {
        var l=new Label { Text=text,Location=new Point(x,y),Size=new Size(w,h),ForeColor=color,BackColor=Palette.Card,Font=new Font("Microsoft YaHei UI",size) }; Controls.Add(l); return l;
    }
    public PresetDialog(ComfortSettings settings,ComfortProfile current) {
        this.settings=settings; this.current=current.Copy();
        Text="微光 · 预设中心"; ClientSize=new Size(540,512); FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false; ShowInTaskbar=false; StartPosition=FormStartPosition.CenterParent; BackColor=Palette.Card; ForeColor=Palette.Text; Font=new Font("Microsoft YaHei UI",10); AutoScaleMode=AutoScaleMode.Dpi; KeyPreview=true;
        TextAt("我的预设（双击即可应用）",24,18,300,22,Palette.Muted,9);
        list.Location=new Point(24,46); list.Size=new Size(492,252); list.DrawMode=DrawMode.OwnerDrawFixed; list.ItemHeight=46; list.IntegralHeight=false; list.BorderStyle=BorderStyle.None; list.BackColor=Palette.Card; list.ForeColor=Palette.Text; list.Font=new Font("Microsoft YaHei UI",10);
        list.DrawItem+=delegate(object sender,DrawItemEventArgs e) {
            if(e.Index<0) return;
            var item=(Item)list.Items[e.Index]; bool sel=(e.State&DrawItemState.Selected)!=0;
            using(var b=new SolidBrush(sel?Palette.Selected:Palette.Card)) e.Graphics.FillRectangle(b,e.Bounds);
            if(sel) using(var b=new SolidBrush(Palette.Gold)) e.Graphics.FillRectangle(b,e.Bounds.X,e.Bounds.Y+10,3,e.Bounds.Height-20);
            using(var small=new Font("Microsoft YaHei UI",8.5f)) {
                TextRenderer.DrawText(e.Graphics,item.Name,list.Font,new Rectangle(e.Bounds.X+16,e.Bounds.Y+5,e.Bounds.Width-24,22),sel?Palette.Gold:Palette.Text,TextFormatFlags.Left|TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(e.Graphics,SummaryOf(item.Profile),small,new Rectangle(e.Bounds.X+16,e.Bounds.Y+24,e.Bounds.Width-24,18),Palette.Muted,TextFormatFlags.Left|TextFormatFlags.EndEllipsis);
            }
        };
        list.SelectedIndexChanged+=delegate { UpdateSummary(); };
        list.DoubleClick+=delegate { ApplySelection(); };
        Controls.Add(list);
        summary.Location=new Point(24,306); summary.Size=new Size(492,24); summary.ForeColor=Palette.Text; summary.BackColor=Palette.Card; summary.Font=new Font("Microsoft YaHei UI",9); Controls.Add(summary);
        error.Location=new Point(24,334); error.Size=new Size(492,22); error.ForeColor=Palette.Danger; error.BackColor=Palette.Card; error.Font=new Font("Microsoft YaHei UI",9); Controls.Add(error);
        var create=new SoftButton { Text="将当前参数存为新预设",Location=new Point(24,366),Size=new Size(204,36),Font=Font }; create.Click+=delegate {
            string name=AskName("新建预设","给当前这套参数起个名字（最多 20 字）：","自定义预设"); if(String.IsNullOrWhiteSpace(name)) return;
            if(NameExists(name,null)) { SetError("已存在同名预设，请换一个名字。"); return; }
            if(settings.Presets==null) settings.Presets=new List<ComfortPreset>();
            settings.Presets.Add(new ComfortPreset(name,current)); if(SaveSettings()) Reload(name);
        }; Controls.Add(create);
        var rename=new SoftButton { Text="重命名",Location=new Point(240,366),Size=new Size(108,36),Font=Font }; rename.Click+=delegate {
            var item=Selected; if(item==null || item.BuiltIn) { SetError("内置预设不能重命名。"); return; }
            string name=AskName("重命名预设","输入新的预设名称：",item.Name); if(String.IsNullOrWhiteSpace(name) || name==item.Name) return;
            if(NameExists(name,item)) { SetError("已存在同名预设，请换一个名字。"); return; }
            var target=settings.Presets.Find(p=>String.Equals(p.Name,item.Name,StringComparison.OrdinalIgnoreCase)); if(target==null) return;
            target.Name=name; if(SaveSettings()) Reload(name);
        }; Controls.Add(rename);
        var remove=new SoftButton { Text="删除",Location=new Point(360,366),Size=new Size(108,36),Font=Font }; remove.Click+=delegate {
            var item=Selected; if(item==null || item.BuiltIn) { SetError("内置预设不能删除。"); return; }
            using(var confirm=new ConfirmDialog("删除预设","确定删除预设“"+item.Name+"”吗？这不会改变当前屏幕显示。","删除")) { if(confirm.ShowDialog(this)!=DialogResult.OK) return; }
            var target=settings.Presets.Find(p=>String.Equals(p.Name,item.Name,StringComparison.OrdinalIgnoreCase)); if(target!=null) settings.Presets.Remove(target);
            if(SaveSettings()) Reload("护眼（内置）");
        }; Controls.Add(remove);
        var cancel=new SoftButton { Text="关闭",Location=new Point(308,444),Size=new Size(96,36),Font=Font }; cancel.Click+=delegate { DialogResult=DialogResult.Cancel; }; Controls.Add(cancel);
        var apply=new SoftButton { Text="应用所选",Location=new Point(416,444),Size=new Size(100,36),Font=Font }; apply.Click+=delegate { ApplySelection(); }; Controls.Add(apply);
        Reload("护眼（内置）");
    }
    void ApplySelection() {
        var item=Selected; if(item==null) { SetError("请先选择一个预设。"); return; }
        SelectedName=item.ModeName; SelectedProfile=item.Profile.Copy(); DialogResult=DialogResult.OK;
    }
}

sealed class RestCenterDialog : Form {
    readonly PercentInput interval,breakSeconds,snooze;
    readonly ToggleSwitch gentle=new ToggleSwitch();
    public int RestMinutes { get { return (int)interval.Value; } }
    public int BreakSeconds { get { return (int)breakSeconds.Value; } }
    public int SnoozeMinutes { get { return (int)snooze.Value; } }
    public bool GentleMode { get { return gentle.Checked; } }
    Label TextAt(string text,int x,int y,int w,int h,Color color,float size) {
        var l=new Label { Text=text,Location=new Point(x,y),Size=new Size(w,h),ForeColor=color,BackColor=Palette.Card,Font=new Font("Microsoft YaHei UI",size) }; Controls.Add(l); return l;
    }
    PercentInput field(int x,int y,int min,int max,int value,string unit,string name) {
        var f=new PercentInput { Minimum=min,Maximum=max,Increment=1,Unit=unit,Value=value,Location=new Point(x,y),Size=new Size(136,36),BackColor=Palette.Card,ForeColor=Palette.Text };
        f.FieldName=name; Controls.Add(f); return f;
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.ApplyWindowChrome(Handle,!Palette.Light); }
    protected override void OnKeyDown(KeyEventArgs e) { if(e.KeyCode==Keys.Escape) { DialogResult=DialogResult.Cancel; e.Handled=true; } base.OnKeyDown(e); }
    public RestCenterDialog(ComfortSettings settings) {
        Text="微光 · 休息教练"; ClientSize=new Size(540,388); FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false; ShowInTaskbar=false; StartPosition=FormStartPosition.CenterParent; BackColor=Palette.Card; ForeColor=Palette.Text; Font=new Font("Microsoft YaHei UI",10); AutoScaleMode=AutoScaleMode.Dpi; KeyPreview=true;
        TextAt("今日休息统计（"+(String.IsNullOrEmpty(settings.RestStatDate)?"今天":settings.RestStatDate)+"）",24,18,260,24,Palette.Gold,10);
        TextAt("已提醒 "+settings.RestTodayReminded+" 次 · 稍后 "+settings.RestTodaySnoozed+" 次 · 已完成 "+settings.RestTodayCompleted+" 次",24,46,492,24,Palette.Muted,9);
        TextAt("提醒间隔（5–120 分钟）",24,88,150,22,Palette.Text,9); TextAt("休息时长（5–120 秒）",190,88,150,22,Palette.Text,9); TextAt("稍后提醒（1–30 分钟）",356,88,150,22,Palette.Text,9);
        interval=field(24,114,5,120,settings.RestMinutes,"分钟","休息提醒间隔（分钟）");
        breakSeconds=field(190,114,5,120,settings.RestBreakSeconds,"秒","单次休息时长（秒）");
        snooze=field(356,114,1,30,settings.RestSnoozeMinutes,"分钟","稍后提醒间隔（分钟）");
        gentle.Text="温和提醒：先在右下角显示不抢焦点的提示卡，不直接全屏"; gentle.Location=new Point(24,170); gentle.Size=new Size(492,34); gentle.Checked=settings.RestGentleMode; Controls.Add(gentle);
        TextAt("关闭温和提醒后，到点会直接进入全屏倒计时浮层。两种模式都可稍后提醒、跳过或提前结束；离开电脑超过 2 分钟自动跳过。",24,212,492,40,Palette.Muted,9);
        var cancel=new SoftButton { Text="取消",Location=new Point(316,332),Size=new Size(98,36),Font=Font }; cancel.Click+=delegate { DialogResult=DialogResult.Cancel; }; Controls.Add(cancel);
        var save=new SoftButton { Text="保存",Location=new Point(424,332),Size=new Size(98,36),Font=Font }; save.Click+=delegate { DialogResult=DialogResult.OK; }; Controls.Add(save);
    }
}

sealed class OverlayButton : Control {
    bool hovering,pressed;
    public OverlayButton() {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable|ControlStyles.SupportsTransparentBackColor,true);
        TabStop=true; Cursor=Cursors.Hand; BackColor=Color.Transparent; Font=new Font("Microsoft YaHei UI",10);
    }
    protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Color.FromArgb(8,11,16)); }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        Color fill=pressed?Color.FromArgb(42,54,70):(hovering?Color.FromArgb(35,46,61):Color.FromArgb(24,33,46));
        using(var path=Palette.Round(new RectangleF(1,1,Width-3,Height-3),9)) using(var brush=new SolidBrush(fill)) using(var pen=new Pen(hovering?Color.FromArgb(232,194,122):Color.FromArgb(50,64,82),1)) { e.Graphics.FillPath(brush,path); e.Graphics.DrawPath(pen,path); }
        TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,Color.FromArgb(237,242,247),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovering=true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovering=false; pressed=false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if(e.Button==MouseButtons.Left) { Focus(); pressed=true; Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed=false; Invalidate(); }
    protected override void OnKeyUp(KeyEventArgs e) { base.OnKeyUp(e); if(e.KeyCode==Keys.Space || e.KeyCode==Keys.Enter) { OnClick(EventArgs.Empty); e.Handled=true; } }
}

sealed class BreakOverlay : Form {
    readonly int totalSeconds; int remaining; Rectangle overlayBounds;
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    readonly Label count=new Label();
    public BreakOverlay(int seconds) {
        totalSeconds=Math.Max(5,Math.Min(120,seconds)); remaining=totalSeconds;
        FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.Manual;
        Rectangle vs=SystemInformation.VirtualScreen,ps=Screen.PrimaryScreen.Bounds; overlayBounds=vs; Bounds=vs;
        TopMost=true; ShowInTaskbar=false; BackColor=Color.FromArgb(8,11,16); KeyPreview=true; Font=new Font("Microsoft YaHei UI",10); DoubleBuffered=true;
        int cx=(ps.Left-vs.Left)+ps.Width/2,cy=(ps.Top-vs.Top)+ps.Height/2;
        var dark=Color.FromArgb(8,11,16); var gold=Color.FromArgb(232,194,122); var text=Color.FromArgb(237,242,247); var muted=Color.FromArgb(139,154,170);
        Controls.Add(new Label { Text="微光 · 休息教练",Location=new Point(cx-160,cy-186),Size=new Size(320,28),TextAlign=ContentAlignment.MiddleCenter,ForeColor=gold,BackColor=dark,Font=new Font("Microsoft YaHei UI",12,FontStyle.Bold) });
        Controls.Add(new Label { Text="看约 6 米外 20 秒",Location=new Point(cx-360,cy-144),Size=new Size(720,64),TextAlign=ContentAlignment.MiddleCenter,ForeColor=text,BackColor=dark,Font=new Font("Microsoft YaHei UI",30,FontStyle.Bold) });
        count.Location=new Point(cx-120,cy-74); count.Size=new Size(240,110); count.TextAlign=ContentAlignment.MiddleCenter; count.ForeColor=gold; count.BackColor=dark; count.Font=new Font("Microsoft YaHei UI",54,FontStyle.Bold); count.Text=remaining+" 秒"; Controls.Add(count);
        Controls.Add(new Label { Text="眨眨眼，转转肩颈，让眼睛从屏幕上离开一会儿。",Location=new Point(cx-360,cy+46),Size=new Size(720,32),TextAlign=ContentAlignment.MiddleCenter,ForeColor=muted,BackColor=dark,Font=new Font("Microsoft YaHei UI",12) });
        var snooze=new OverlayButton { Text="稍后提醒",Location=new Point(cx-232,cy+106),Size=new Size(142,40) }; snooze.Click+=delegate { DialogResult=DialogResult.Retry; }; Controls.Add(snooze);
        var skip=new OverlayButton { Text="跳过本次",Location=new Point(cx-71,cy+106),Size=new Size(142,40) }; skip.Click+=delegate { DialogResult=DialogResult.Ignore; }; Controls.Add(skip);
        var done=new OverlayButton { Text="已经休息好了",Location=new Point(cx+90,cy+106),Size=new Size(148,40) }; done.Click+=delegate { DialogResult=DialogResult.OK; }; Controls.Add(done);
        timer.Interval=1000; timer.Tick+=delegate { remaining--; count.Text=Math.Max(0,remaining)+" 秒"; if(remaining<=0) { timer.Stop(); DialogResult=DialogResult.OK; } };
        Shown+=delegate { Activate(); timer.Start(); };
        FormClosed+=delegate { timer.Stop(); timer.Dispose(); };
    }
    protected override void OnKeyDown(KeyEventArgs e) { if(e.KeyCode==Keys.Escape) { DialogResult=DialogResult.Ignore; e.Handled=true; return; } base.OnKeyDown(e); }
    public int TotalSeconds { get { return totalSeconds; } }
}

sealed class RestToast : Form {
    public bool StartHandled,SnoozeHandled;
    public event EventHandler StartRequested,SnoozeRequested;
    readonly int breakSeconds,snoozeMinutes,secondsVisible=8; int remaining=8;
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    Rectangle startRect,snoozeRect; bool hoverStart,hoverSnooze;
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { var cp=base.CreateParams; cp.ExStyle|=0x08000000|0x00000080; return cp; } }
    static readonly Color ToastBg=Color.FromArgb(17,24,33),ToastGold=Color.FromArgb(232,194,122),ToastText=Color.FromArgb(237,242,247),ToastMuted=Color.FromArgb(139,154,170),ToastBorder=Color.FromArgb(48,62,80);
    public RestToast(int breakSeconds,int snoozeMinutes) {
        this.breakSeconds=Math.Max(5,Math.Min(120,breakSeconds)); this.snoozeMinutes=Math.Max(1,Math.Min(30,snoozeMinutes));
        FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true; StartPosition=FormStartPosition.Manual; Size=new Size(372,124); BackColor=ToastBg; Font=new Font("Microsoft YaHei UI",10); DoubleBuffered=true;
        using(var regionPath=Palette.Round(new RectangleF(0,0,Width,Height),14)) Region=new Region(regionPath);
        var work=Screen.PrimaryScreen.WorkingArea; Location=new Point(work.Right-Width-16,work.Bottom-Height-16);
        startRect=new Rectangle(Width-236,Height-44,104,30); snoozeRect=new Rectangle(Width-124,Height-44,108,30);
        timer.Interval=1000; timer.Tick+=delegate { remaining--; if(remaining<=0) { timer.Stop(); Close(); } else Invalidate(); };
        Shown+=delegate { timer.Start(); };
        FormClosed+=delegate { timer.Stop(); timer.Dispose(); };
        MouseMove+=delegate(object s,MouseEventArgs e) { bool hs=startRect.Contains(e.Location),hn=snoozeRect.Contains(e.Location); if(hs!=hoverStart || hn!=hoverSnooze) { hoverStart=hs; hoverSnooze=hn; Cursor=(hs||hn)?Cursors.Hand:Cursors.Default; Invalidate(); } };
        MouseLeave+=delegate { hoverStart=hoverSnooze=false; Cursor=Cursors.Default; Invalidate(); };
        MouseClick+=delegate(object s,MouseEventArgs e) {
            if(e.Button!=MouseButtons.Left) return;
            if(startRect.Contains(e.Location)) { StartHandled=true; timer.Stop(); if(StartRequested!=null) StartRequested(this,EventArgs.Empty); }
            else if(snoozeRect.Contains(e.Location)) { SnoozeHandled=true; timer.Stop(); if(SnoozeRequested!=null) SnoozeRequested(this,EventArgs.Empty); }
        };
    }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=Palette.Round(new RectangleF(0,0,Width-1,Height-1),14)) using(var brush=new SolidBrush(ToastBg)) using(var pen=new Pen(ToastBorder,1)) { e.Graphics.FillPath(brush,path); e.Graphics.DrawPath(pen,path); }
        using(var bar=new SolidBrush(ToastGold)) using(var path=Palette.Round(new RectangleF(0,16,4,Height-32),2)) e.Graphics.FillPath(bar,path);
        using(var f1=new Font("Microsoft YaHei UI",11,FontStyle.Bold)) using(var f2=new Font("Microsoft YaHei UI",9)) {
            TextRenderer.DrawText(e.Graphics,"休息一下",f1,new Rectangle(22,14,220,24),ToastGold,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(e.Graphics,"看约 6 米外 20 秒，眨眨眼，放松肩颈。",Font,new Rectangle(22,40,Width-40,24),ToastText,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(e.Graphics,remaining+" 秒后收起",f2,new Rectangle(22,96,110,18),ToastMuted,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
            DrawToastButton(e.Graphics,startRect,"开始休息",hoverStart);
            DrawToastButton(e.Graphics,snoozeRect,"稍后 "+snoozeMinutes+" 分",hoverSnooze);
        }
    }
    void DrawToastButton(Graphics g,Rectangle rect,string label,bool hover) {
        using(var path=Palette.Round(new RectangleF(rect.X,rect.Y,rect.Width,rect.Height),8)) using(var brush=new SolidBrush(hover?Color.FromArgb(40,52,68):Color.FromArgb(24,33,46))) using(var pen=new Pen(hover?ToastGold:ToastBorder,1)) { g.FillPath(brush,path); g.DrawPath(pen,path); }
        using(var f=new Font("Microsoft YaHei UI",9)) TextRenderer.DrawText(g,label,f,rect,hover?ToastText:Color.FromArgb(210,219,229),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
    }
    public int BreakSeconds { get { return breakSeconds; } }
}

sealed partial class BrightnessWindow {
    public const int SidebarWidth=84;
    ToolStripMenuItem presetsMenu;
    SideNavButton themeButton;
    void BuildSidebar() {
        var sidebar=new Panel { Location=new Point(0,0), Size=new Size(SidebarWidth,ClientSize.Height), BackColor=Palette.Sidebar, Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left };
        Controls.Add(sidebar);
        var all=new List<Control>(); foreach(Control c in Controls) if(c!=sidebar) all.Add(c);
        foreach(var c in all) c.Location=new Point(c.Location.X+SidebarWidth,c.Location.Y);
        var brand=new Label { Text="微光", Location=new Point(0,20), Size=new Size(SidebarWidth-1,24), Font=new Font("Microsoft YaHei UI",11,FontStyle.Bold), ForeColor=Palette.Gold, BackColor=Palette.Sidebar, TextAlign=ContentAlignment.MiddleCenter };
        sidebar.Controls.Add(brand);
        sidebar.Controls.Add(new Label { Text="2.2", Location=new Point(0,42), Size=new Size(SidebarWidth-1,16), Font=new Font("Microsoft YaHei UI",8), ForeColor=Palette.Muted, BackColor=Palette.Sidebar, TextAlign=ContentAlignment.MiddleCenter });
        string[] titles={"调节","节律","预设","休息","设置","关于"};
        EventHandler[] actions={
            delegate { Activate(); },
            delegate { ConfigureAutomation(); },
            async delegate { await OpenPresetManager(); },
            delegate { ConfigureRest(); },
            delegate { ConfigurePreferences(); },
            delegate { ShowAbout(); }
        };
        for(int i=0;i<titles.Length;i++) {
            var button=new SideNavButton { Text=titles[i],Glyph=i,Active=i==0,Location=new Point(8,74+i*66),Size=new Size(SidebarWidth-16,60) };
            if(i>0) button.Click+=actions[i];
            sidebar.Controls.Add(button);
        }
        themeButton=new SideNavButton { Text=Palette.Light?"深色":"浅色",Glyph=Palette.Light?7:6,Location=new Point(8,ClientSize.Height-112),Size=new Size(SidebarWidth-16,60),Anchor=AnchorStyles.Bottom|AnchorStyles.Left };
        themeButton.Click+=delegate { ToggleTheme(); };
        sidebar.Controls.Add(themeButton);
        sidebar.Controls.Add(new Label { Text="安全便携", Location=new Point(0,ClientSize.Height-36), Size=new Size(SidebarWidth-1,16), Font=new Font("Microsoft YaHei UI",8), ForeColor=Palette.Muted, BackColor=Palette.Sidebar, TextAlign=ContentAlignment.MiddleCenter, Anchor=AnchorStyles.Bottom|AnchorStyles.Left });
        sidebar.Controls.Add(new Panel { Location=new Point(SidebarWidth-1,0), Size=new Size(1,ClientSize.Height), BackColor=Palette.Border, Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Right });
        sidebar.BringToFront();
    }
    void ToggleTheme() {
        var old=Palette.Capture();
        Palette.Light=!Palette.Light;
        settings.LightTheme=Palette.Light;
        try { settings.Save(); } catch {}
        ApplyThemeColors(this,old);
        if(themeButton!=null) { themeButton.Text=Palette.Light?"深色":"浅色"; themeButton.Glyph=Palette.Light?7:6; }
        if(IsHandleCreated) Native.ApplyWindowChrome(Handle,!Palette.Light);
        Refresh();
        SetStatus(Palette.Light?"已切换到浅色外观。":"已切换到深色外观。",false);
    }
    void ApplyThemeColors(Control root,Palette.Snapshot old) {
        if(root.BackColor.A==255) root.BackColor=Palette.MapBack(root.BackColor,old);
        if(root.ForeColor.A==255) root.ForeColor=Palette.MapFore(root.ForeColor,old);
        var link=root as LinkLabel;
        if(link!=null) { link.LinkColor=Palette.Gold; link.ActiveLinkColor=Palette.Text; link.VisitedLinkColor=Palette.Gold; }
        foreach(Control child in root.Controls) ApplyThemeColors(child,old);
        root.Invalidate();
    }
    void UpdatePresetMenu() {
        if(presetsMenu==null) return;
        var old=new List<ToolStripItem>(); foreach(ToolStripItem item in presetsMenu.DropDownItems) old.Add(item);
        presetsMenu.DropDownItems.Clear(); foreach(var item in old) item.Dispose();
        AddPresetItem("护眼（内置）","护眼",settings.Eye);
        AddPresetItem("夜间（内置）","夜间",settings.Night);
        if(settings.Presets!=null && settings.Presets.Count>0) {
            presetsMenu.DropDownItems.Add(new ToolStripSeparator());
            foreach(var p in settings.Presets) AddPresetItem(p.Name,p.Name,p.Profile);
        }
        presetsMenu.DropDownItems.Add(new ToolStripSeparator());
        var manage=new ToolStripMenuItem("管理预设…"); manage.Click+=async delegate { await OpenPresetManager(); }; presetsMenu.DropDownItems.Add(manage);
    }
    void AddPresetItem(string text,string modeName,ComfortProfile profile) {
        var copy=profile.Copy(); var d=CurrentDisplay;
        var item=new ToolStripMenuItem(text);
        bool supports=d!=null && (d.HasRgb || (copy.Warmth>=6500 && copy.Blue==0));
        item.Enabled=!busy && !loading && !closing && d!=null && !d.NeedsRecovery && supports;
        item.Checked=d!=null && d.Mode==modeName;
        item.Click+=async delegate { await ApplyMode(modeName,copy.Copy()); };
        presetsMenu.DropDownItems.Add(item);
    }
    async Task OpenPresetManager() {
        if(busy || loading || closing || CurrentDisplay==null) return;
        if(!Visible) ShowPanel();
        string selectedName=null; ComfortProfile selectedProfile=null;
        modalOpen=true;
        try {
            using(var dialog=new PresetDialog(settings,ReadProfile())) {
                if(dialog.ShowDialog(this)!=DialogResult.OK) return;
                selectedName=dialog.SelectedName; selectedProfile=dialog.SelectedProfile;
            }
        } finally { modalOpen=false; }
        if(selectedName!=null && selectedProfile!=null) await ApplyMode(selectedName,selectedProfile);
    }
    void EnsureRestDate() {
        string today=DateTime.Today.ToString("yyyy-MM-dd");
        if(settings.RestStatDate!=today) { settings.RestStatDate=today; settings.RestTodayReminded=0; settings.RestTodayCompleted=0; settings.RestTodaySnoozed=0; }
    }
    void SaveRestQuiet() { try { settings.Save(); } catch {} }
    void ScheduleRestTimer(int seconds) {
        restTimer.Interval=Math.Max(5,seconds)*1000;
        if(restReminder.Checked && !restTimer.Enabled) restTimer.Start();
    }
    void HandleRestTimer() {
        restTimer.Stop();
        if(!restReminder.Checked) return;
        if(modalOpen || busy || loading || closing || Native.IdleSeconds()>=120 || Native.IsForegroundFullscreen(Handle)) { ScheduleRestTimer(settings.RestMinutes*60); return; }
        EnsureRestDate(); settings.RestTodayReminded++; SaveRestQuiet();
        if(settings.RestGentleMode) ShowRestToast(); else RunBreakSession();
    }
    RestToast restToast;
    void ShowRestToast() {
        if(restToast!=null && !restToast.IsDisposed) restToast.Close();
        var toast=new RestToast(settings.RestBreakSeconds,settings.RestSnoozeMinutes); restToast=toast;
        toast.StartRequested+=delegate { toast.Close(); RunBreakSession(); };
        toast.SnoozeRequested+=delegate { toast.Close(); settings.RestTodaySnoozed++; SaveRestQuiet(); ScheduleRestTimer(Math.Max(1,settings.RestSnoozeMinutes)*60); };
        toast.Closed+=delegate { if(restToast==toast) restToast=null; if(!toast.StartHandled && !toast.SnoozeHandled) ScheduleRestTimer(settings.RestMinutes*60); };
        toast.Show();
    }
    void RunBreakSession() {
        if(!restReminder.Checked) { ScheduleRestTimer(settings.RestMinutes*60); return; }
        modalOpen=true;
        DialogResult result;
        try { using(var overlay=new BreakOverlay(settings.RestBreakSeconds)) result=Visible?overlay.ShowDialog(this):overlay.ShowDialog(); }
        finally { modalOpen=false; }
        if(result==DialogResult.OK) { settings.RestTodayCompleted++; SaveRestQuiet(); }
        else if(result==DialogResult.Retry) { settings.RestTodaySnoozed++; SaveRestQuiet(); ScheduleRestTimer(Math.Max(1,settings.RestSnoozeMinutes)*60); UpdateAutomationStatus(); return; }
        ScheduleRestTimer(settings.RestMinutes*60);
        UpdateAutomationStatus();
    }
    void ConfigureRest() {
        if(busy || loading || closing) return;
        if(!Visible) ShowPanel();
        EnsureRestDate();
        modalOpen=true;
        try {
            using(var dialog=new RestCenterDialog(settings)) {
                if(dialog.ShowDialog(this)!=DialogResult.OK) return;
                settings.RestMinutes=dialog.RestMinutes; settings.RestBreakSeconds=dialog.BreakSeconds; settings.RestSnoozeMinutes=dialog.SnoozeMinutes; settings.RestGentleMode=dialog.GentleMode;
                try { settings.Save(); } catch(Exception ex) { SetStatus("休息教练设置保存失败："+ex.Message,true); return; }
                restTimer.Stop(); restTimer.Interval=settings.RestMinutes*60*1000;
                restReminder.Text="每 "+settings.RestMinutes+" 分钟提醒休息"; restReminder.AccessibleName="定时休息提醒开关（每 "+settings.RestMinutes+" 分钟）";
                if(restReminder.Checked) restTimer.Start();
                SetStatus("休息教练设置已保存。",false);
            }
        } finally { modalOpen=false; }
        UpdateAutomationStatus();
    }
}
