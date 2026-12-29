using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
class ButtonReview : SoftButton {
    public void Key(Keys key) { OnKeyDown(new KeyEventArgs(key)); OnKeyUp(new KeyEventArgs(key)); }
}
class SliderReview : SmoothSlider {
    public void Down(int x) { OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,x,10,0)); }
    public void Move(int x) { OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,x,10,0)); }
    public void Up(int x) { OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,x,10,0)); }
    public void CancelCapture() { OnMouseCaptureChanged(EventArgs.Empty); }
    public void Key(Keys key) { OnKeyDown(new KeyEventArgs(key)); }
}
class ToggleReview : ToggleSwitch {
    public void Key(Keys key) { OnKeyUp(new KeyEventArgs(key)); }
}
static class UIReview {
    static object Field(object o,string n) { return o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o); }
    static void Assert(bool value,string text) { if(!value) throw new Exception(text); }
    static void EnableAll(Control c) { c.Enabled=true; var handle=c.Handle; foreach(Control child in c.Controls) EnableAll(child); }
    [STAThread] static void Main(string[] args) {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        using(var button=new ButtonReview()) { int calls=0; button.Click+=delegate { calls++; }; button.Key(Keys.Space); button.Key(Keys.Enter); Assert(calls==2,"Keyboard activation failed"); button.Enabled=false; button.Key(Keys.Space); Assert(calls==2,"Disabled button activated"); }
        using(var input=new PercentInput()) {
            input.Value=80; Assert(input.Value==80,"Value readback"); input.Value=120; Assert(input.Value==100,"Upper bound"); input.Value=-1; Assert(input.Value==0,"Lower bound");
            input.Value=80; ((TextBox)input.Controls[0]).Text="abc"; Assert(input.Value==80,"Invalid text fallback"); ((TextBox)input.Controls[0]).Text="999"; Assert(input.Value==100,"Pasted input clamp");
            input.Format="00"; input.Value=8; Assert(((TextBox)input.Controls[0]).Text=="08","Zero-padded format failed");
            input.Format="0"; input.Unit="分钟"; input.Maximum=120; input.Value=90; Assert(input.Value==90,"Unit input round-trip failed");
        }
        using(var slider=new SliderReview()) {
            slider.Minimum=0; slider.Maximum=100; slider.Width=200; slider.Height=34; int completed=0; slider.DragCompleted+=delegate { completed++; };
            slider.Down(100); Assert(slider.IsDragging,"Drag did not start"); slider.Move(150); int moved=slider.Value; Assert(moved>50,"Drag did not move value");
            slider.CancelCapture(); Assert(!slider.IsDragging && completed==1,"Capture loss should finish drag once");
            slider.Move(20); Assert(slider.Value==moved,"Hover after capture loss must not change value");
            slider.Up(20); Assert(completed==1,"Duplicate drag completion");
            slider.WheelBy(120); Assert(slider.Value==Math.Min(100,moved+1),"Wheel up failed"); slider.WheelBy(-120); Assert(slider.Value==moved,"Wheel down failed");
            slider.Key(Keys.Home); Assert(slider.Value==0,"Home key failed"); slider.Key(Keys.End); Assert(slider.Value==100,"End key failed");
        }
        using(var toggle=new ToggleReview()) {
            toggle.Text="切换"; int changed=0; toggle.CheckedChanged+=delegate { changed++; };
            toggle.Key(Keys.Space); Assert(toggle.Checked && changed==1,"Toggle keyboard on failed");
            toggle.Key(Keys.Space); Assert(!toggle.Checked && changed==2,"Toggle keyboard off failed");
        }
        Display.PerceptualBrightness=false; var probe=new Display { Min=0,Max=100,Current=50 }; Assert(probe.Percent==50,"Linear brightness mapping failed");
        Display.PerceptualBrightness=true; Assert(probe.Percent==68,"Perceptual brightness mapping failed"); probe.Current=29; Assert(Math.Abs(probe.Percent-50)<=1,"Perceptual curve round-trip failed"); Display.PerceptualBrightness=false;
        using(var form=new BrightnessWindow()) {
            form.GetType().GetField("syncing",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(form,true);
            var picker=(DisplayPicker)Field(form,"screens"); picker.Items.Add("DELL U2720Q · 3840×2160 · 主屏"); typeof(DisplayPicker).GetField("selected",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(picker,0);
            ((SmoothSlider)Field(form,"slider")).Value=80; ((PercentInput)Field(form,"exact")).Value=80; ((Label)Field(form,"number")).Text="80%";
            ((SmoothSlider)Field(form,"warmSlider")).Value=6500; ((Label)Field(form,"warmNumber")).Text="6500 K";
            ((SmoothSlider)Field(form,"contrastSlider")).Value=80; ((Label)Field(form,"contrastNumber")).Text="80%";
            ((Label)Field(form,"blueNumber")).Text="0%";
            var restore=(SoftButton)Field(form,"restoreButton"); restore.Selected=false; restore.Subtitle=null;
            ((Label)Field(form,"status")).Text="界面预览 · 显示器名称与数值仅用于展示。";
            EnableAll(form); form.CreateControl();
            using(var bitmap=new Bitmap(form.Width,form.Height)) { form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size)); bitmap.Save(args[0]); }
            var mode=(SoftButton)Field(form,"eyeButton"); using(var bitmap=new Bitmap(mode.Width,mode.Height)) { mode.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size)); Assert(bitmap.GetPixel(0,0).ToArgb()==Palette.Background.ToArgb(),"Button corner background mismatch"); }
            ((NotifyIcon)Field(form,"tray")).Dispose();
        }
        Console.WriteLine("PASS: keyboard activation, disabled state, numeric bounds, padded time input, slider drag/capture/wheel, toggle switch, button corner rendering; preview rendered without display writes.");
    }
}
