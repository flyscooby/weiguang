using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

static class Palette {
    public static bool Light;
    public static Color Background { get { return Light?Color.FromArgb(243,246,249):Color.FromArgb(10,14,20); } }
    public static Color Card { get { return Light?Color.FromArgb(255,255,255):Color.FromArgb(17,24,33); } }
    public static Color Border { get { return Light?Color.FromArgb(220,227,235):Color.FromArgb(36,48,62); } }
    public static Color Text { get { return Light?Color.FromArgb(24,33,46):Color.FromArgb(237,242,247); } }
    public static Color Muted { get { return Light?Color.FromArgb(103,117,133):Color.FromArgb(139,154,170); } }
    public static Color Gold { get { return Light?Color.FromArgb(166,121,45):Color.FromArgb(232,194,122); } }
    public static Color Danger { get { return Light?Color.FromArgb(196,71,64):Color.FromArgb(255,138,128); } }
    public static Color Sidebar { get { return Light?Color.FromArgb(233,238,244):Color.FromArgb(12,17,24); } }
    public static Color Input { get { return Light?Color.FromArgb(246,248,251):Color.FromArgb(21,29,40); } }
    public static Color Hover { get { return Light?Color.FromArgb(240,244,248):Color.FromArgb(24,34,46); } }
    public static Color Pressed { get { return Light?Color.FromArgb(227,234,242):Color.FromArgb(32,45,60); } }
    public static Color Selected { get { return Light?Color.FromArgb(250,243,229):Color.FromArgb(44,38,28); } }
    public static Color SelectedHover { get { return Light?Color.FromArgb(246,235,214):Color.FromArgb(54,45,31); } }
    public static Color SelectedPress { get { return Light?Color.FromArgb(240,225,197):Color.FromArgb(63,52,36); } }
    public static Color WarmEnd { get { return Light?Color.FromArgb(150,186,228):Color.FromArgb(176,210,248); } }
    public static Color DayTint { get { return Light?Color.FromArgb(218,174,98):Color.FromArgb(232,194,122); } }
    public static Color NightTint { get { return Light?Color.FromArgb(156,180,214):Color.FromArgb(48,68,108); } }
    public struct Snapshot {
        public Color Background,Card,Border,Text,Muted,Gold,Danger,Sidebar,Input,Hover,Pressed,Selected,SelectedHover,SelectedPress;
    }
    public static Snapshot Capture() { return new Snapshot { Background=Background,Card=Card,Border=Border,Text=Text,Muted=Muted,Gold=Gold,Danger=Danger,Sidebar=Sidebar,Input=Input,Hover=Hover,Pressed=Pressed,Selected=Selected,SelectedHover=SelectedHover,SelectedPress=SelectedPress }; }
    public static Color MapBack(Color c,Snapshot s) {
        if(c==s.Background) return Background; if(c==s.Card) return Card; if(c==s.Border) return Border; if(c==s.Sidebar) return Sidebar; if(c==s.Input) return Input;
        if(c==s.Hover) return Hover; if(c==s.Pressed) return Pressed; if(c==s.Selected) return Selected; if(c==s.SelectedHover) return SelectedHover; if(c==s.SelectedPress) return SelectedPress;
        return c;
    }
    public static Color MapFore(Color c,Snapshot s) {
        if(c==s.Text) return Text; if(c==s.Muted) return Muted; if(c==s.Gold) return Gold; if(c==s.Danger) return Danger; if(c==s.Background) return Background; return c;
    }
    public static GraphicsPath Round(RectangleF r,float radius) { var p=new GraphicsPath(); float d=radius*2; p.AddArc(r.X,r.Y,d,d,180,90); p.AddArc(r.Right-d,r.Y,d,d,270,90); p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90); p.AddArc(r.X,r.Bottom-d,d,d,90,90); p.CloseFigure(); return p; }
}
class Card : Panel {
    public Card() { DoubleBuffered=true; BackColor=Palette.Background; }
    protected override void OnPaint(PaintEventArgs e) { e.Graphics.SmoothingMode=SmoothingMode.AntiAlias; using(var path=Palette.Round(new RectangleF(0,0,Width-1,Height-1),16)) using(var brush=new SolidBrush(Palette.Card)) using(var pen=new Pen(Palette.Border,1)) { e.Graphics.FillPath(brush,path); e.Graphics.DrawPath(pen,path); } }
}
class SoftButton : Control {
    public bool Selected; public string Subtitle; public int IconKind;
    bool hovering,pressed;
    public SoftButton() { SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.SupportsTransparentBackColor|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true); TabStop=true; AccessibleRole=AccessibleRole.PushButton; Cursor=Cursors.Hand; BackColor=Color.Transparent; ForeColor=Palette.Text; }
    protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Parent is Card?Palette.Card:(Parent!=null?Parent.BackColor:Palette.Background)); }
    void DrawIcon(Graphics g,float ox,float oy,Color ink,Color fill) {
        using(var pen=new Pen(ink,1.7f)) using(var brush=new SolidBrush(ink)) {
            if(IconKind==1) {
                g.FillEllipse(brush,ox+5,oy+5,12,12);
                for(int i=0;i<8;i++) { double angle=i*Math.PI/4; g.DrawLine(pen,ox+11+(float)Math.Cos(angle)*8.5f,oy+11+(float)Math.Sin(angle)*8.5f,ox+11+(float)Math.Cos(angle)*11f,oy+11+(float)Math.Sin(angle)*11f); }
            } else if(IconKind==2) {
                g.FillEllipse(brush,ox+2,oy+2,17,17);
                using(var bg=new SolidBrush(fill)) g.FillEllipse(bg,ox+8,oy+1,15,15);
            } else if(IconKind==3) {
                g.DrawArc(pen,ox+3,oy+3,16,16,45,270);
                g.DrawLines(pen,new PointF[]{new PointF(ox+12.2f,oy+5.2f),new PointF(ox+16.6f,oy+5.3f),new PointF(ox+16.7f,oy+9.5f)});
            }
        }
    }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        Color fill=Selected?Palette.Selected:Palette.Card;
        if(hovering && Enabled) fill=Selected?Palette.SelectedHover:Palette.Hover;
        if(pressed && Enabled) fill=Selected?Palette.SelectedPress:Palette.Pressed;
        using(var path=Palette.Round(new RectangleF(1,1,Width-3,Height-3),11)) using(var brush=new SolidBrush(fill)) using(var pen=new Pen(Selected?Palette.Gold:Palette.Border,Selected?1.4f:1)) { e.Graphics.FillPath(brush,path); e.Graphics.DrawPath(pen,path); }
        Color ink=!Enabled?Palette.Muted:Selected?Palette.Gold:Palette.Text;
        if(Subtitle==null) {
            if(IconKind!=0) { DrawIcon(e.Graphics,16,Height/2-11,ink,fill); TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(46,0,Width-60,Height),ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter); }
            else TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        } else {
            if(IconKind!=0) { DrawIcon(e.Graphics,18,17,ink,fill); TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(48,13,Width-66,30),ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter); }
            else TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(18,13,Width-36,30),ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
            using(var small=new Font(Font.FontFamily,9)) TextRenderer.DrawText(e.Graphics,Subtitle,small,new Rectangle(18,48,Width-36,24),Palette.Muted,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
        }
        if(Focused && ShowFocusCues) using(var focus=Palette.Round(new RectangleF(4,4,Width-9,Height-9),9)) using(var pen=new Pen(Palette.Gold,1)) e.Graphics.DrawPath(pen,focus);
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovering=true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovering=false; pressed=false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if(e.Button==MouseButtons.Left) Focus(); pressed=e.Button==MouseButtons.Left; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed=false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); pressed=false; Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); pressed=false; Invalidate(); }
    protected override void OnKeyDown(KeyEventArgs e) { if(e.KeyCode==Keys.Space || e.KeyCode==Keys.Enter) { pressed=true; Invalidate(); e.Handled=true; e.SuppressKeyPress=true; } base.OnKeyDown(e); }
    protected override void OnKeyUp(KeyEventArgs e) { if(pressed && (e.KeyCode==Keys.Space || e.KeyCode==Keys.Enter)) { pressed=false; Invalidate(); if(Enabled) OnClick(EventArgs.Empty); e.Handled=true; } base.OnKeyUp(e); }
}
class DisplayPicker : Control {
    public readonly List<object> Items=new List<object>();
    int selected=-1; bool hovering;
    public event EventHandler SelectedIndexChanged;
    public int SelectedIndex { get { return selected; } set { int next=value>=0 && value<Items.Count?value:-1; if(selected==next) { Invalidate(); return; } selected=next; Invalidate(); if(SelectedIndexChanged!=null) SelectedIndexChanged(this,EventArgs.Empty); } }
    public DisplayPicker() { SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true); TabStop=true; Cursor=Cursors.Hand; AccessibleName="选择显示器"; AccessibleRole=AccessibleRole.ComboBox; }
    protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Palette.Background); }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=Palette.Round(new RectangleF(1,1,Width-3,Height-3),10)) using(var brush=new SolidBrush(Palette.Card)) using(var pen=new Pen(Enabled && (hovering || (Focused && ShowFocusCues))?Palette.Gold:Palette.Border)) { e.Graphics.FillPath(brush,path); e.Graphics.DrawPath(pen,path); }
        string text=selected>=0 && selected<Items.Count?Items[selected].ToString():"选择显示器";
        TextRenderer.DrawText(e.Graphics,text,Font,new Rectangle(14,0,Width-54,Height),Enabled?Palette.Text:Palette.Muted,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
        using(var pen=new Pen(Palette.Muted,1.6f)) { int x=Width-24,y=Height/2; e.Graphics.DrawLines(pen,new Point[]{new Point(x-4,y-2),new Point(x,y+2),new Point(x+4,y-2)}); }
    }
    void OpenMenu() {
        if(!Enabled || Items.Count==0) return;
        var menu=new ContextMenuStrip { BackColor=Palette.Card,ForeColor=Palette.Text,Font=Font,ShowImageMargin=false,ShowCheckMargin=true,Renderer=new ToolStripProfessionalRenderer(new DarkMenuColors()) };
        for(int i=0;i<Items.Count;i++) { int index=i; var item=new ToolStripMenuItem(Items[i].ToString()) { Checked=i==selected,AutoSize=false,Width=Math.Max(250,Width-8),Height=38 }; item.Click+=delegate { SelectedIndex=index; }; menu.Items.Add(item); }
        menu.Closed+=delegate { menu.Dispose(); Invalidate(); }; menu.Show(this,new Point(0,Height+4));
    }
    protected override void OnClick(EventArgs e) { base.OnClick(e); Focus(); OpenMenu(); }
    protected override bool IsInputKey(Keys keyData) { return keyData==Keys.Up || keyData==Keys.Down || base.IsInputKey(keyData); }
    protected override void OnKeyDown(KeyEventArgs e) { if(e.KeyCode==Keys.Space || e.KeyCode==Keys.Enter || e.KeyCode==Keys.F4 || (e.Alt && e.KeyCode==Keys.Down)) { OpenMenu(); e.Handled=true; e.SuppressKeyPress=true; } else if(e.KeyCode==Keys.Up || e.KeyCode==Keys.Down) { SelectedIndex=Math.Max(0,Math.Min(Items.Count-1,selected+(e.KeyCode==Keys.Up?-1:1))); e.Handled=true; } base.OnKeyDown(e); }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovering=true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovering=false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
}
class DarkMenuColors : ProfessionalColorTable {
    public override Color ToolStripDropDownBackground { get { return Palette.Card; } }
    public override Color ImageMarginGradientBegin { get { return Palette.Card; } }
    public override Color ImageMarginGradientMiddle { get { return Palette.Card; } }
    public override Color ImageMarginGradientEnd { get { return Palette.Card; } }
    public override Color MenuItemSelected { get { return Palette.Hover; } }
    public override Color MenuItemBorder { get { return Palette.Border; } }
    public override Color MenuBorder { get { return Palette.Border; } }
    public override Color CheckBackground { get { return Palette.Card; } }
    public override Color CheckSelectedBackground { get { return Palette.Border; } }
}
class PercentInput : UserControl {
    readonly TextBox editor=new TextBox(); decimal current;
    public decimal Minimum=0,Maximum=100,Increment=1;
    public string Unit="%",Format="0";
    public event EventHandler ValueChanged;
    public string FieldName { set { editor.AccessibleName=value; } }
    public decimal Value { get { decimal parsed; return Decimal.TryParse(editor.Text,out parsed)?Math.Max(Minimum,Math.Min(Maximum,parsed)):current; } set { current=Math.Max(Minimum,Math.Min(Maximum,value)); editor.Text=current.ToString(Format); } }
    public PercentInput() {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true); BackColor=Palette.Card; TabStop=false;
        editor.BorderStyle=BorderStyle.None; editor.BackColor=Palette.Card; editor.ForeColor=Palette.Text; editor.TextAlign=HorizontalAlignment.Right; editor.MaxLength=3; editor.AccessibleName="数值输入"; Controls.Add(editor); Value=0;
        editor.TextChanged+=delegate { if(ValueChanged!=null) ValueChanged(this,EventArgs.Empty); };
        editor.KeyPress+=delegate(object sender,KeyPressEventArgs e) { if(!Char.IsControl(e.KeyChar) && !Char.IsDigit(e.KeyChar)) e.Handled=true; };
        editor.KeyDown+=delegate(object sender,KeyEventArgs e) { if(e.KeyCode==Keys.Up || e.KeyCode==Keys.Down) { Value+=e.KeyCode==Keys.Up?Increment:-Increment; e.SuppressKeyPress=true; } if(e.KeyCode==Keys.Enter) Value=Value; OnKeyDown(e); };
        editor.Enter+=delegate { Invalidate(); }; editor.Leave+=delegate { Value=Value; Invalidate(); };
    }
    protected override void OnLayout(LayoutEventArgs e) {
        base.OnLayout(e); editor.Font=Font;
        int pad=String.IsNullOrEmpty(Unit)?12:(Unit=="%"?22:42);
        editor.SetBounds(8,Math.Max(1,(Height-editor.PreferredHeight)/2),Math.Max(1,Width-8-pad),editor.PreferredHeight);
    }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=Palette.Round(new RectangleF(1,1,Width-3,Height-3),10)) using(var pen=new Pen(ContainsFocus?Palette.Gold:Palette.Border)) e.Graphics.DrawPath(pen,path);
        if(!String.IsNullOrEmpty(Unit)) {
            if(Unit=="%") TextRenderer.DrawText(e.Graphics,Unit,Font,new Rectangle(Width-24,0,18,Height),Palette.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);
            else TextRenderer.DrawText(e.Graphics,Unit,Font,new Rectangle(Width-42,0,40,Height),Palette.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.Right);
        }
    }
}
class SmoothSlider : Control {
    public int Minimum=0,Maximum=100,Step=1; public bool Warm;
    int value; bool dragging;
    public event EventHandler ValueChanged,DragCompleted;
    public bool IsDragging { get { return dragging; } }
    public int Value { get { return value; } set { int next=Math.Max(Minimum,Math.Min(Maximum,value)); if(this.value==next) return; this.value=next; Invalidate(); if(ValueChanged!=null) ValueChanged(this,EventArgs.Empty); } }
    public SmoothSlider() { DoubleBuffered=true; Height=34; TabStop=true; Cursor=Cursors.Hand; BackColor=Palette.Card; AccessibleRole=AccessibleRole.Slider; }
    void MoveValue(int x) { double t=Math.Max(0,Math.Min(1,(x-12.0)/(Width-24))); Value=Minimum+(int)Math.Round(t*(Maximum-Minimum)/Step)*Step; }
    void EndDrag(bool notify) { if(!dragging) return; dragging=false; Capture=false; Invalidate(); if(notify && DragCompleted!=null) DragCompleted(this,EventArgs.Empty); }
    public void WheelBy(int delta) { if(!Enabled || delta==0) return; int steps=delta/120; if(steps==0) steps=delta>0?1:-1; Value+=steps*Step; }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if(e.Button==MouseButtons.Left && Enabled) { Focus(); Capture=true; dragging=true; MoveValue(e.X); } }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if(dragging) MoveValue(e.X); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if(e.Button==MouseButtons.Left) EndDrag(true); }
    protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if(dragging && !Capture) EndDrag(true); }
    protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); if(Enabled && ClientRectangle.Contains(PointToClient(Cursor.Position))) WheelBy(e.Delta); }
    protected override bool IsInputKey(Keys keyData) { return keyData==Keys.Left || keyData==Keys.Right || keyData==Keys.Up || keyData==Keys.Down || keyData==Keys.Home || keyData==Keys.End || keyData==Keys.PageUp || keyData==Keys.PageDown || base.IsInputKey(keyData); }
    protected override void OnKeyDown(KeyEventArgs e) {
        if(e.KeyCode==Keys.Left || e.KeyCode==Keys.Down) Value-=Step;
        else if(e.KeyCode==Keys.Right || e.KeyCode==Keys.Up) Value+=Step;
        else if(e.KeyCode==Keys.PageDown) Value-=Step*5;
        else if(e.KeyCode==Keys.PageUp) Value+=Step*5;
        else if(e.KeyCode==Keys.Home) Value=Minimum;
        else if(e.KeyCode==Keys.End) Value=Maximum;
        else { base.OnKeyDown(e); return; }
        e.Handled=true;
    }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias; int cy=Height/2; float x=12+(Width-24)*(Value-Minimum)/(float)(Maximum-Minimum);
        using(var pen=new Pen(Palette.Border,6)) { pen.StartCap=pen.EndCap=LineCap.Round; e.Graphics.DrawLine(pen,12,cy,Width-12,cy); }
        if(Warm) { using(var gradient=new LinearGradientBrush(new Point(12,cy),new Point(Width-12,cy),Palette.Gold,Palette.WarmEnd)) using(var pen=new Pen(gradient,6)) e.Graphics.DrawLine(pen,12,cy,Width-12,cy); }
        else using(var pen=new Pen(Enabled?Palette.Gold:Palette.Muted,6)) { pen.StartCap=pen.EndCap=LineCap.Round; e.Graphics.DrawLine(pen,12,cy,x,cy); }
        using(var brush=new SolidBrush(Enabled?Palette.Text:Palette.Muted)) e.Graphics.FillEllipse(brush,x-8,cy-8,16,16);
        if(Focused) using(var pen=new Pen(Palette.Gold)) e.Graphics.DrawEllipse(pen,x-11,cy-11,22,22);
    }
}
class ToggleSwitch : Control {
    bool checkedState,hovering;
    public event EventHandler CheckedChanged;
    public bool Checked { get { return checkedState; } set { if(checkedState==value) return; checkedState=value; Invalidate(); if(CheckedChanged!=null) CheckedChanged(this,EventArgs.Empty); } }
    public ToggleSwitch() {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor|ControlStyles.Selectable,true);
        BackColor=Color.Transparent; ForeColor=Palette.Text; Cursor=Cursors.Hand; TabStop=true; AccessibleRole=AccessibleRole.CheckButton; Font=new Font("Microsoft YaHei UI",10);
    }
    protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Parent is Card?Palette.Card:(Parent!=null?Parent.BackColor:Palette.Background)); }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        int w=38,h=22,y=(Height-h)/2;
        Color track=Checked?Palette.Gold:(hovering?Palette.Hover:Palette.Input);
        using(var path=Palette.Round(new RectangleF(1,y,w,h),h/2f)) using(var brush=new SolidBrush(track)) using(var pen=new Pen(Checked?Palette.Gold:Palette.Border,1)) { e.Graphics.FillPath(brush,path); e.Graphics.DrawPath(pen,path); }
        float knobX=Checked?1+w-h/2f-1:1+h/2f;
        using(var knob=new SolidBrush(Checked?Palette.Card:Palette.Muted)) e.Graphics.FillEllipse(knob,knobX-7,y+4,14,14);
        Color ink=!Enabled?Palette.Muted:Palette.Text;
        TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(w+10,0,Width-w-10,Height),ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
        if(Focused && ShowFocusCues) using(var focus=Palette.Round(new RectangleF(0,1,Width-1,Height-2),8)) using(var pen=new Pen(Palette.Gold,1)) e.Graphics.DrawPath(pen,focus);
    }
    protected override void OnClick(EventArgs e) { base.OnClick(e); if(Enabled) { Focus(); Checked=!Checked; } }
    protected override void OnKeyUp(KeyEventArgs e) { base.OnKeyUp(e); if(Enabled && (e.KeyCode==Keys.Space || e.KeyCode==Keys.Enter)) { Checked=!Checked; e.Handled=true; } }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovering=true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovering=false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
}

sealed partial class BrightnessWindow : Form {
    readonly DisplayPicker screens=new DisplayPicker(); readonly SoftButton refresh=new SoftButton();
    readonly Label number=new Label(),warmNumber=new Label(),blueNumber=new Label(),contrastNumber=new Label(),status=new Label(),deviceInfo=new Label();
    readonly SmoothSlider slider=new SmoothSlider(),warmSlider=new SmoothSlider(),blueSlider=new SmoothSlider(),contrastSlider=new SmoothSlider();
    readonly PercentInput exact=new PercentInput(); readonly ToggleSwitch restReminder=new ToggleSwitch();
    readonly NotifyIcon tray=new NotifyIcon(); readonly System.Windows.Forms.Timer debounce=new System.Windows.Forms.Timer(),restTimer=new System.Windows.Forms.Timer();
    readonly List<Control> actions=new List<Control>(); readonly SoftButton eyeButton=new SoftButton(),nightButton=new SoftButton(),restoreButton=new SoftButton();
    readonly ToolTip tips=new ToolTip(); readonly bool startHidden=Array.IndexOf(Environment.GetCommandLineArgs(),"--tray")>=0;
    ComfortSettings settings=ComfortSettings.Load(); List<Display> displays=new List<Display>(); bool busy,loading,syncing,closing,allowClose,contrastManual; int lastScreenIndex=-1;
    Label LabelAt(Control parent,string text,int x,int y,int w,int h,float size,Color color,bool bold=false) {
        var label=new Label { Text=text,Location=new Point(x,y),Size=new Size(w,h),Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color,BackColor=parent is Card?Palette.Card:Palette.Background }; parent.Controls.Add(label); return label;
    }
    void PlaceLabel(Label label,Control parent,int x,int y,int w,int h,float size) { label.Location=new Point(x,y); label.Size=new Size(w,h); label.ForeColor=Palette.Text; label.BackColor=Palette.Card; label.Font=new Font("Segoe UI",size,FontStyle.Bold); parent.Controls.Add(label); }
    SoftButton ButtonAt(Control parent,string text,int x,int y,int w,int h,EventHandler click) { var b=new SoftButton { Text=text,Location=new Point(x,y),Size=new Size(w,h),Font=Font }; b.Click+=click; parent.Controls.Add(b); actions.Add(b); return b; }
    void SetStatus(string text,bool error=false) { status.ForeColor=error?Palette.Danger:Palette.Muted; status.Text=text; }
    void ReportError(string message) { SetStatus(message,true); if(!Visible) ShowPanel(); }
    bool AnySliderDragging() { return slider.IsDragging || warmSlider.IsDragging || blueSlider.IsDragging || contrastSlider.IsDragging; }
    void SetRestReminder(bool on) { if(restReminder.Checked!=on) restReminder.Checked=on; }
    bool Confirm(string title,string message,string confirmText) {
        if(!Visible) ShowPanel();
        modalOpen=true;
        try { using(var dialog=new ConfirmDialog(title,message,confirmText)) return dialog.ShowDialog(this)==DialogResult.OK; }
        finally { modalOpen=false; }
    }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.ApplyWindowChrome(Handle,!Palette.Light); }
    protected override void OnShown(EventArgs e) { FitToWorkArea(); base.OnShown(e); }
    void FitToWorkArea() {
        var work=Screen.FromControl(this).WorkingArea; int chromeW=Width-ClientSize.Width,chromeH=Height-ClientSize.Height;
        int width=Math.Min(ClientSize.Width,Math.Max(640,work.Width-chromeW)),height=Math.Min(ClientSize.Height,Math.Max(460,work.Height-chromeH));
        if(ClientSize.Width!=width || ClientSize.Height!=height) ClientSize=new Size(width,height);
        int x=Math.Max(work.Left,Math.Min(Location.X,work.Right-Width)),y=Math.Max(work.Top,Math.Min(Location.Y,work.Bottom-Height));
        Location=new Point(x,y);
    }
    void SaveWindowPlacement() {
        if(!IsHandleCreated || WindowState==FormWindowState.Minimized) return;
        try { settings.WindowX=Location.X; settings.WindowY=Location.Y; settings.WindowWidth=ClientSize.Width; settings.WindowHeight=ClientSize.Height; settings.Save(); } catch {}
    }
    public BrightnessWindow() {
        Palette.Light=settings.LightTheme;
        Text="微光 · 屏幕舒适控制"; FormBorderStyle=FormBorderStyle.Sizable; MaximizeBox=false; AutoScroll=true; MinimumSize=new Size(680,480); ClientSize=new Size(900+SidebarWidth,704); StartPosition=FormStartPosition.CenterScreen; Font=new Font("Microsoft YaHei UI",10); AutoScaleMode=AutoScaleMode.Dpi; BackColor=Palette.Background; ForeColor=Palette.Text; DoubleBuffered=true;
        Display.PerceptualBrightness=settings.PerceptualBrightness;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        KeyPreview=true;
        KeyDown+=async delegate(object sender,KeyEventArgs e) {
            if(e.Control && e.KeyCode==Keys.Q) { e.SuppressKeyPress=true; await RequestExit(e.Shift); }
            else if(e.Control && (e.KeyCode==Keys.Up || e.KeyCode==Keys.Down)) { e.SuppressKeyPress=true; await AdjustBrightness(e.KeyCode==Keys.Up?1:-1); }
        };
        var logo=new PictureBox { Image=Icon.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom,Location=new Point(30,28),Size=new Size(48,48) }; Controls.Add(logo);
        LabelAt(this,"微光",94,21,180,38,23,Palette.Text,true); LabelAt(this,"关闭到托盘 · 设置自动记住 · 退出也能保留",96,62,530,24,10,Palette.Muted);
        screens.Location=new Point(30,101); screens.Size=new Size(648,38); screens.BackColor=Palette.Card; screens.ForeColor=Palette.Text; Controls.Add(screens);
        refresh.Text="重新检测"; refresh.Location=new Point(698,101); refresh.Size=new Size(172,38); Controls.Add(refresh); refresh.Click+=async delegate { await Scan(); };
        SetupMode(eyeButton,"护眼模式",null,30,150); eyeButton.IconKind=1; eyeButton.Size=new Size(150,44); eyeButton.Font=new Font(Font.FontFamily,10,FontStyle.Bold);
        SetupMode(nightButton,"夜间模式",null,190,150); nightButton.IconKind=2; nightButton.Size=new Size(150,44); nightButton.Font=new Font(Font.FontFamily,10,FontStyle.Bold);
        SetupMode(restoreButton,"恢复原始",null,720,150); restoreButton.IconKind=3; restoreButton.Size=new Size(150,44); restoreButton.Font=new Font(Font.FontFamily,10,FontStyle.Bold);
        var presetsButton=new SoftButton { Text="预设 ▸",Location=new Point(350,150),Size=new Size(110,44),Font=new Font(Font.FontFamily,10) }; presetsButton.Click+=async delegate { await OpenPresetManager(); }; Controls.Add(presetsButton); actions.Add(presetsButton);
        eyeButton.Click+=async delegate { await ApplyMode("护眼",settings.Eye); }; nightButton.Click+=async delegate { await ApplyMode("夜间",settings.Night); }; restoreButton.Click+=async delegate { await RestoreCurrent(); };
        var light=new Card { Location=new Point(30,214),Size=new Size(405,306) }; var color=new Card { Location=new Point(453,214),Size=new Size(417,306) }; Controls.Add(light); Controls.Add(color);
        LabelAt(light,"屏幕亮度",22,18,200,26,11,Palette.Muted); PlaceLabel(number,light,22,53,350,66,38); number.Text="—";
        slider.Minimum=ComfortProfile.MinBrightness; slider.Location=new Point(14,129); slider.Size=new Size(377,36); slider.AccessibleName="屏幕亮度"; light.Controls.Add(slider);
        ButtonAt(light,"−1%",22,181,78,38,delegate { slider.Value--; }); ButtonAt(light,"+1%",108,181,78,38,delegate { slider.Value++; });
        exact.Minimum=ComfortProfile.MinBrightness; exact.Maximum=100; exact.Increment=1; exact.FieldName="亮度百分比，5 至 100"; exact.AccessibleName="亮度百分比"; exact.Location=new Point(198,181); exact.Size=new Size(84,38); exact.BackColor=Palette.Card; exact.ForeColor=Palette.Text; light.Controls.Add(exact); actions.Add(exact);
        ButtonAt(light,"应用",294,181,89,38,delegate { slider.Value=(int)exact.Value; if(!syncing) QueueChange(); });
        exact.KeyDown+=delegate(object sender,KeyEventArgs e) { if(e.KeyCode==Keys.Enter) { slider.Value=(int)exact.Value; QueueChange(); e.SuppressKeyPress=true; } };
        LabelAt(light,"对比度",22,242,82,24,9,Palette.Muted); PlaceLabel(contrastNumber,light,321,238,62,26,11);
        contrastSlider.Location=new Point(98,236); contrastSlider.Size=new Size(216,32); contrastSlider.AccessibleName="对比度"; light.Controls.Add(contrastSlider);
        LabelAt(light,"最低 5% · 默认保留原对比度，拖动后才修改",22,275,362,20,9,Palette.Muted);
        LabelAt(color,"暖色参考",22,18,200,26,11,Palette.Muted); PlaceLabel(warmNumber,color,22,53,365,57,28);
        warmSlider.Minimum=3500; warmSlider.Maximum=6500; warmSlider.Step=100; warmSlider.Warm=true; warmSlider.AccessibleName="暖色参考色温"; warmSlider.Location=new Point(14,115); warmSlider.Size=new Size(389,34); color.Controls.Add(warmSlider);
        LabelAt(color,"更暖 3500 K",22,152,165,23,9,Palette.Gold); LabelAt(color,"原色基准 6500 K",246,152,150,23,9,Palette.Muted);
        LabelAt(color,"蓝色通道额外衰减（叠加）",22,201,268,25,11,Palette.Muted); PlaceLabel(blueNumber,color,308,195,82,31,17);
        blueSlider.Minimum=0; blueSlider.Maximum=40; blueSlider.AccessibleName="蓝色通道额外衰减"; blueSlider.Location=new Point(14,233); blueSlider.Size=new Size(389,34); color.Controls.Add(blueSlider);
        LabelAt(color,"参考色温非实测；衰减比例不是光谱蓝光量。",22,275,380,20,9,Palette.Muted);
        var footer=new Card { Location=new Point(30,536),Size=new Size(840,104) }; Controls.Add(footer);
        restReminder.Text="每 "+settings.RestMinutes+" 分钟提醒休息"; restReminder.AccessibleName="定时休息提醒开关"; restReminder.Location=new Point(20,21); restReminder.Size=new Size(250,30); footer.Controls.Add(restReminder);
        ButtonAt(footer,"保存为护眼",475,18,160,40,delegate { SaveProfile(false); }); ButtonAt(footer,"保存为夜间",652,18,166,40,delegate { SaveProfile(true); });
        status.Location=new Point(30,652); status.Size=new Size(690,44); status.Font=new Font(Font.FontFamily,9); status.ForeColor=Palette.Muted; status.Text="正在连接显示器…"; Controls.Add(status);
        var help=new LinkLabel { Text="依据与说明",Location=new Point(754,657),Size=new Size(116,26),LinkColor=Palette.Gold,ActiveLinkColor=Palette.Text,VisitedLinkColor=Palette.Gold }; Controls.Add(help); help.LinkClicked+=delegate { try { System.Diagnostics.Process.Start(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"模式说明与研究依据.html")); } catch(Exception ex) { SetStatus(ex.Message,true); } };
        slider.ValueChanged+=delegate { if(!syncing) { number.Text=slider.Value+"%"; exact.Value=slider.Value; QueueChange(); } };
        warmSlider.ValueChanged+=delegate { if(!syncing) { warmNumber.Text=warmSlider.Value+" K"; QueueChange(); } };
        blueSlider.ValueChanged+=delegate { if(!syncing) { blueNumber.Text=blueSlider.Value+"%"; QueueChange(); } };
        contrastSlider.ValueChanged+=delegate { if(!syncing) { contrastManual=true; contrastNumber.Text=contrastSlider.Value+"%"; QueueChange(); } };
        EventHandler dragDone=delegate { QueueChange(); };
        slider.DragCompleted+=dragDone; warmSlider.DragCompleted+=dragDone; blueSlider.DragCompleted+=dragDone; contrastSlider.DragCompleted+=dragDone;
        debounce.Interval=450;
        debounce.Tick+=async delegate { debounce.Stop(); if(AnySliderDragging()) return; await ApplyMode("自定义",ReadProfile()); };
        restTimer.Interval=settings.RestMinutes*60*1000;
        restReminder.Checked=settings.RestReminderEnabled;
        restReminder.CheckedChanged+=delegate { restTimer.Stop(); settings.RestReminderEnabled=restReminder.Checked; if(restReminder.Checked) restTimer.Start(); try { settings.Save(); } catch(Exception ex) { SetStatus("保存提醒设置失败："+ex.Message,true); } };
        restTimer.Tick+=delegate { HandleRestTimer(); };
        if(restReminder.Checked) restTimer.Start();
        screens.SelectedIndexChanged+=async delegate {
            if(loading || syncing) return;
            if(debounce.Enabled || AnySliderDragging()) {
                debounce.Stop(); int oldIndex=lastScreenIndex;
                if(oldIndex>=0 && oldIndex<displays.Count && oldIndex!=screens.SelectedIndex) await ApplyTo(displays[oldIndex],"自定义",ReadProfile());
            }
            lastScreenIndex=screens.SelectedIndex; RefreshValues();
        };
        var menu=new ContextMenuStrip { BackColor=Palette.Card,ForeColor=Palette.Text,Renderer=new ToolStripProfessionalRenderer(new DarkMenuColors()) };
        menu.Items.Add("打开微光",null,delegate { ShowPanel(); });
        menu.Items.Add(new ToolStripSeparator());
        plusItem=new ToolStripMenuItem("亮度 +5%（当前屏幕）"); plusItem.Click+=async delegate { await AdjustBrightness(5); }; menu.Items.Add(plusItem);
        minusItem=new ToolStripMenuItem("亮度 −5%（当前屏幕）"); minusItem.Click+=async delegate { await AdjustBrightness(-5); }; menu.Items.Add(minusItem);
        menu.Items.Add(new ToolStripSeparator());
        eyeItem=new ToolStripMenuItem("护眼模式"); eyeItem.Click+=async delegate { await ApplyMode("护眼",settings.Eye); }; menu.Items.Add(eyeItem);
        nightItem=new ToolStripMenuItem("夜间模式"); nightItem.Click+=async delegate { await ApplyMode("夜间",settings.Night); }; menu.Items.Add(nightItem);
        presetsMenu=new ToolStripMenuItem("预设"); menu.Items.Add(presetsMenu);
        reapplyItem=new ToolStripMenuItem("重新应用已保存设置"); reapplyItem.Click+=async delegate { await ReapplySaved(); }; menu.Items.Add(reapplyItem);
        syncAllItem=new ToolStripMenuItem("将当前设置应用到所有屏幕"); syncAllItem.Click+=async delegate { await SyncToAll(); }; menu.Items.Add(syncAllItem);
        restoreItem=new ToolStripMenuItem("恢复当前屏幕原始设置"); restoreItem.Click+=async delegate { await RestoreCurrent(); }; menu.Items.Add(restoreItem);
        InitializeAutomation(menu);
        menu.Items.Add(new ToolStripSeparator());
        var prefItem=new ToolStripMenuItem("偏好设置…"); prefItem.Click+=delegate { ConfigurePreferences(); }; menu.Items.Add(prefItem);
        var diagItem=new ToolStripMenuItem("复制诊断信息"); diagItem.Click+=delegate { CopyDiagnostics(); }; menu.Items.Add(diagItem);
        var aboutItem=new ToolStripMenuItem("关于微光"); aboutItem.Click+=delegate { ShowAbout(); }; menu.Items.Add(aboutItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("保持设置并退出",null,async delegate { await RequestExit(false); });
        menu.Items.Add("恢复所有屏幕并退出",null,async delegate { await RequestExit(true); });
        var more=new SoftButton { Text="更多操作 ▾",Location=new Point(710,31),Size=new Size(160,38),Font=Font }; Controls.Add(more);
        more.Click+=delegate { UpdateMenuState(); menu.Show(more,new Point(0,more.Height+4)); };
        tray.Icon=Icon; tray.Text="微光 · 屏幕亮度与暖色"; tray.ContextMenuStrip=menu; tray.MouseClick+=delegate(object s,MouseEventArgs e) { if(e.Button==MouseButtons.Left) ShowPanel(); }; tray.Visible=true;
        Resize+=delegate { if(WindowState==FormWindowState.Minimized) Hide(); };
        Shown+=async delegate { await Scan(); if(recoveryIncomplete && settings.ResumeOnWake) QueueHardwareRecovery(); };
        FormClosing+=delegate(object sender,FormClosingEventArgs e) {
            if(allowClose) { SaveWindowPlacement(); return; }
            if(e.CloseReason==CloseReason.WindowsShutDown || e.CloseReason==CloseReason.TaskManagerClosing) return;
            SaveWindowPlacement();
            e.Cancel=true; Hide();
            if(!settings.TrayHintShown) { settings.TrayHintShown=true; try { settings.Save(); } catch {} tray.ShowBalloonTip(5000,"微光仍在后台运行","双击托盘图标打开。右键可选择保持设置并退出，或恢复原始设置并退出。",ToolTipIcon.Info); }
        };
        FormClosed+=delegate { StopAutomation(); debounce.Dispose(); restTimer.Dispose(); tray.Dispose(); tips.Dispose(); if(!busy && !loading) foreach(var d in displays) d.Dispose(); };
        if(settings.WindowHeight>=480) {
            int savedWidth=settings.WindowWidth; if(savedWidth==1024) savedWidth=900+SidebarWidth;
            int savedHeight=settings.WindowHeight; if(savedHeight==752) savedHeight=704;
            ClientSize=new Size(Math.Max(900+SidebarWidth,savedWidth),savedHeight);
            if(settings.WindowX!=int.MinValue && settings.WindowY!=int.MinValue) { StartPosition=FormStartPosition.Manual; Location=new Point(settings.WindowX,settings.WindowY); }
        }
        tips.SetToolTip(slider,"最低亮度限制为 5%，避免把屏幕调得过暗；可按 Home/End 快速到两端。");
        tips.SetToolTip(warmSlider,"以显示器 RGB 增益模拟暖色；6500 K 为原始颜色参考。");
        tips.SetToolTip(blueSlider,"在暖色色温基础上进一步降低蓝色通道增益；数值为通道衰减比例，不代表光谱蓝光量。");
        tips.SetToolTip(contrastSlider,"默认保留显示器原始对比度，拖动后才会写入并保存。");
        tips.SetToolTip(restReminder,"按设定间隔进入休息教练；开关和间隔会自动记住。");
        tips.SetToolTip(exact,"输入 5–100 的整数后按回车或点击“应用”。");
        tips.SetToolTip(restoreButton,"还原此屏幕的原始亮度、颜色与对比度（会先确认）。");
        tips.SetToolTip(eyeButton,"应用已保存的护眼组合，并开启休息提醒。");
        tips.SetToolTip(nightButton,"应用已保存的夜间组合，并开启休息提醒。");
        tips.SetToolTip(presetsButton,"打开预设中心：应用、保存、重命名或删除自定义预设。");
        BuildSidebar();
        SetEnabled(false);
        if(startHidden) Shown+=delegate { BeginInvoke((MethodInvoker)delegate { Hide(); }); };
    }
    void SetupMode(SoftButton b,string title,string subtitle,int x,int y) { b.Text=title; b.Subtitle=subtitle; b.Location=new Point(x,y); b.Size=new Size(268,88); b.Font=new Font(Font.FontFamily,13,FontStyle.Bold); b.AccessibleName=title; b.AccessibleDescription=subtitle; Controls.Add(b); actions.Add(b); }
    Display CurrentDisplay { get { return screens.SelectedIndex<0 || screens.SelectedIndex>=displays.Count?null:displays[screens.SelectedIndex]; } }
    protected override void WndProc(ref Message message) {
        if(message.Msg==Native.OpenPanelMessage) { ShowPanel(); return; }
        base.WndProc(ref message);
    }
    void ShowPanel() { if(!Visible) Show(); if(WindowState!=FormWindowState.Normal) WindowState=FormWindowState.Normal; BringToFront(); Activate(); }
    async Task AdjustBrightness(int amount) {
        if(busy || loading || closing || CurrentDisplay==null) return;
        var profile=(debounce.Enabled || AnySliderDragging())?ReadProfile():CurrentProfile(); profile.Brightness=Math.Max(ComfortProfile.MinBrightness,Math.Min(100,profile.Brightness+amount));
        await ApplyMode("自定义",profile);
    }
    ComfortProfile CurrentProfile() { var d=CurrentDisplay; return new ComfortProfile { Brightness=d.Percent,Warmth=d.Warmth,Blue=d.Blue,Contrast=d.HasContrast && contrastManual?d.ContrastPercent:-1 }; }
    async Task ReapplySaved() {
        var d=CurrentDisplay; if(d==null || busy || loading || closing) return;
        if(d.Baseline==null || d.Baseline.Applied==null) { SetStatus("此屏幕尚未保存调节设置。",false); ShowPanel(); return; }
        await ApplyMode("已保存",d.Baseline.Applied);
    }
    async Task RequestExit(bool restore) {
        if(busy || loading || closing) { SetStatus("正在与显示器通信，请稍后退出。",false); ShowPanel(); return; }
        if(restore && displays.Count>0 && !Confirm("恢复所有屏幕并退出","将恢复所有已连接屏幕的原始亮度、颜色与对比度，然后退出微光。","恢复并退出")) return;
        if(!restore && debounce.Enabled) { debounce.Stop(); if(!await ApplyMode("自定义",ReadProfile())) { ShowPanel(); return; } }
        closing=true; debounce.Stop(); SetEnabled(false);
        try {
            if(restore) await Task.Run(()=>{ foreach(var d in displays) d.RestoreOriginal(); });
            allowClose=true; Close();
        } catch(Exception ex) { closing=false; SetEnabled(true); ReportError("恢复未完成，已保留记录："+ex.Message); }
    }
    void SetEnabled(bool enabled) {
        var d=CurrentDisplay; bool ready=enabled && d!=null && !d.NeedsRecovery; screens.Enabled=enabled; refresh.Enabled=enabled;
        foreach(var a in actions) a.Enabled=ready;
        restoreButton.Enabled=enabled && d!=null && (d.HasChanges || d.NeedsRecovery);
        slider.Enabled=ready; warmSlider.Enabled=blueSlider.Enabled=ready && d.HasRgb; contrastSlider.Enabled=ready && d.HasContrast;
        eyeButton.Enabled=nightButton.Enabled=ready && d.HasRgb;
    }
    void RefreshValues() {
        var d=CurrentDisplay; if(d==null) return; syncing=true;
        contrastManual=d.Mode!="暂停" && d.Baseline!=null && d.Baseline.Applied!=null && d.Baseline.Applied.Contrast>=0;
        slider.Value=d.Percent; exact.Value=slider.Value; number.Text=slider.Value+"%";
        warmSlider.Value=d.Warmth; warmNumber.Text=d.HasRgb?d.Warmth+" K":"暂不支持"; blueSlider.Value=d.Blue; blueNumber.Text=d.HasRgb?d.Blue+"%":"—";
        int contrastValue=contrastManual && d.HasContrast?d.Baseline.Applied.Contrast:d.ContrastPercent;
        contrastSlider.Value=contrastValue; contrastNumber.Text=d.HasContrast?contrastValue+"%":"—";
        eyeButton.Selected=d.Mode=="护眼"; nightButton.Selected=d.Mode=="夜间"; restoreButton.Selected=false;
        restoreButton.AccessibleDescription=(d.HasChanges || d.NeedsRecovery)?"还原亮度、颜色与对比度":"当前已是原始显示";
        eyeButton.Invalidate(); nightButton.Invalidate(); restoreButton.Invalidate(); syncing=false;
        tray.Text="微光 · "+d.Percent+"% · "+(d.HasRgb?d.Warmth+" K":"亮度调节"); UpdateAutomationStatus();
    }
    ComfortProfile ReadProfile() { return new ComfortProfile { Brightness=slider.Value,Warmth=warmSlider.Value,Blue=blueSlider.Value,Contrast=CurrentDisplay!=null && CurrentDisplay.HasContrast && contrastManual?contrastSlider.Value:-1 }; }
    void QueueChange() { if(busy || loading || syncing) return; debounce.Stop(); debounce.Start(); }
    void SaveProfile(bool night) {
        var p=ReadProfile(); if(night) settings.Night=p; else settings.Eye=p;
        try { settings.Save(); SetStatus("已记住"+(night?"夜间":"护眼")+"组合："+p.Brightness+"% · "+p.Warmth+" K · 蓝色额外衰减 "+p.Blue+"%。",false); } catch(Exception ex) { SetStatus("保存失败："+ex.Message,true); }
    }
    async Task<bool> ApplyTo(Display d,string name,ComfortProfile profile) {
        if(busy || loading || closing || d==null) return false; debounce.Stop(); busy=true; SetEnabled(false); SetStatus("正在应用"+name+"：亮度、暖色与蓝色通道…",false);
        try {
            DateTime manualUntil=settings.ScheduleEnabled?SchedulePlan.NextBoundary(settings,DateTime.Now).ToUniversalTime():DateTime.MinValue;
            await Task.Run(()=>d.ApplyComfort(profile,manualUntil)); heldScreens.Remove(d.Identity); retryAfter.Remove(d.Identity); d.Mode=name;
            if(name=="护眼" || name=="夜间") SetRestReminder(true);
            if(d==CurrentDisplay) RefreshValues(); else UpdateAutomationStatus();
            string detail=d.HasRgb?(d.Percent+"% · 暖色参考 "+d.Warmth+" K · 蓝色额外衰减 "+d.Blue+"%"):(d.Percent+"%");
            string hint=(settings.ScheduleEnabled || restReminder.Checked)?"点击 X 留在托盘；定时与休息提醒需要后台运行。":"点击 X 留在托盘；选择保持设置并退出后，无需后台运行。";
            SetStatus(name+"已生效并保存 · "+detail+"\r\n"+hint,false);
            return true;
        } catch(Exception ex) { if(d==CurrentDisplay) RefreshValues(); ReportError(ex.Message); return false; }
        finally { busy=false; SetEnabled(true); UpdateAutomationStatus(); }
    }
    Task<bool> ApplyMode(string name,ComfortProfile profile) { return ApplyTo(CurrentDisplay,name,profile); }
    async Task RestoreCurrent() {
        var d=CurrentDisplay; if(d==null || busy || loading || closing) return;
        if(d.Baseline==null && !d.NeedsRecovery) { SetStatus("当前屏幕已是原始显示，无需恢复。",false); return; }
        if(!Confirm("恢复原始设置","将把当前屏幕的亮度、颜色和对比度还原为初始值，并删除已保存的调节状态。","恢复原始")) return;
        debounce.Stop(); busy=true; SetEnabled(false);
        try { await Task.Run(()=>d.RestoreOriginal()); heldScreens.Add(d.Identity); RefreshValues(); SetStatus("已恢复原始亮度、RGB 颜色和对比度；本次运行中暂停该屏幕的定时调节。",false); }
        catch(Exception ex) { ReportError("恢复未完成："+ex.Message); }
        finally { busy=false; SetEnabled(true); UpdateAutomationStatus(); }
    }
    async Task Scan(bool reapply=false) {
        if(busy || loading) return; loading=true; debounce.Stop(); SetEnabled(false); SetStatus("正在检测亮度与颜色控制能力…",false); recoveryIncomplete=false;
        try {
            string previous=CurrentDisplay==null?null:CurrentDisplay.Identity;
            foreach(var d in displays) d.Dispose(); displays.Clear(); screens.Items.Clear(); screens.SelectedIndex=-1; lastScreenIndex=-1;
            string notes=""; displays=await Task.Run(()=>Display.Find(out notes));
            await Task.Run(()=>{
                var valid=new List<Display>();
                foreach(var d in displays) {
                    try { d.InitializeColor(); valid.Add(d); }
                    catch(Exception ex) {
                        notes+="\r\n"+d.Name+"："+ex.Message; recoveryIncomplete=true;
                        if(d.Baseline!=null) { d.NeedsRecovery=true; valid.Add(d); } else d.Dispose();
                    }
                }
                displays=valid;
            });
            if(reapply && settings.ResumeOnWake) await Task.Run(()=>{
                foreach(var d in displays) {
                    try {
                        if(d.NeedsRecovery) { d.RestoreOriginal(); continue; }
                        if(d.Baseline!=null && d.Baseline.Applied!=null) {
                            if(d.Baseline.PauseUntilUtc>DateTime.UtcNow) d.RestorePausedScreen();
                            else { var target=settings.ScheduleEnabled && d.Baseline.ManualUntilUtc<=DateTime.UtcNow?SchedulePlan.At(settings,DateTime.Now):d.Baseline.Applied.Copy(); if(!d.HasRgb) { target.Warmth=6500; target.Blue=0; } d.ApplyComfort(target); }
                        }
                    } catch(Exception ex) { notes+="\r\n"+d.Name+"：恢复待重试，"+ex.Message; recoveryIncomplete=true; }
                }
            });
            foreach(var d in displays) screens.Items.Add(d);
            if(displays.Count>0) {
                int selected=displays.FindIndex(d=>d.Identity==previous);
                screens.SelectedIndex=selected<0?0:selected; lastScreenIndex=screens.SelectedIndex; RefreshValues();
                if(CurrentDisplay.NeedsRecovery) SetStatus("检测到未完成的恢复，请点击“恢复原始设置”重试。",true);
                else if(CurrentDisplay.HasChanges) SetStatus("已保留上次调节与原始恢复记录。点击 X 到托盘；可保持效果完全退出。",false);
                else if(CurrentDisplay.HasRgb) SetStatus("显示器已连接 · 支持真实硬件亮度与 RGB 调节。选择模式即可一键应用。",false);
                else SetStatus("显示器支持亮度，未提供 RGB 接口；颜色模式不可用。",false);
            } else SetStatus("未找到可调节的屏幕，请检查 DDC/CI 或显示器连接。",true);
            if(!String.IsNullOrWhiteSpace(notes)) SetStatus(status.Text+"\r\n"+notes.Trim(),status.ForeColor==Palette.Danger);
        } catch(Exception ex) { recoveryIncomplete=true; ReportError("检测未完成："+ex.Message); }
        finally { loading=false; SetEnabled(true); UpdateAutomationStatus(); }
    }
}



