using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LabelMaker;

public sealed class ColourField : FrameworkElement
{
    public double Hue {get;set;}
    public double Saturation {get;set;}
    public double Value {get;set;}
    public event Action? Changed;
    public ColourField(){Cursor=Cursors.Cross;MinHeight=240;}
    protected override void OnRender(DrawingContext dc)
    {
        var rect=new Rect(0,0,ActualWidth,ActualHeight);
        dc.DrawRectangle(new SolidColorBrush(ColourPicker.FromHsv(Hue,1,1)),null,rect);
        dc.DrawRectangle(new LinearGradientBrush(Colors.White,Colors.Transparent,new Point(0,0),new Point(1,0)),null,rect);
        dc.DrawRectangle(new LinearGradientBrush(Colors.Transparent,Colors.Black,new Point(0,0),new Point(0,1)),null,rect);
        var point=new Point(Saturation*ActualWidth,(1-Value)*ActualHeight);
        dc.DrawEllipse(null,new Pen(Brushes.Black,4),point,6,6);dc.DrawEllipse(null,new Pen(Brushes.White,2),point,6,6);
    }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e){CaptureMouse();Select(e.GetPosition(this));e.Handled=true;}
    protected override void OnMouseMove(MouseEventArgs e){if(IsMouseCaptured)Select(e.GetPosition(this));}
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){if(IsMouseCaptured){Select(e.GetPosition(this));ReleaseMouseCapture();}}
    void Select(Point point){SetPosition(point.X/Math.Max(1,ActualWidth),1-point.Y/Math.Max(1,ActualHeight));}
    public void SetPosition(double saturation,double value){Saturation=Math.Clamp(saturation,0,1);Value=Math.Clamp(value,0,1);InvalidateVisual();Changed?.Invoke();}
}
public sealed class HueField : FrameworkElement
{
    public double Hue {get;set;}
    public event Action? Changed;
    public HueField(){Width=28;Cursor=Cursors.Cross;}
    protected override void OnRender(DrawingContext dc)
    {
        var gradient=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1)};
        for(int i=0;i<=6;i++)gradient.GradientStops.Add(new GradientStop(ColourPicker.FromHsv(i*60,1,1),i/6.0));
        dc.DrawRectangle(gradient,null,new Rect(0,0,ActualWidth,ActualHeight));
        var y=Hue/360*ActualHeight;dc.DrawRectangle(null,new Pen(Brushes.Black,4),new Rect(0,y-3,ActualWidth,6));dc.DrawRectangle(null,new Pen(Brushes.White,2),new Rect(0,y-3,ActualWidth,6));
    }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e){CaptureMouse();Select(e.GetPosition(this));e.Handled=true;}
    protected override void OnMouseMove(MouseEventArgs e){if(IsMouseCaptured)Select(e.GetPosition(this));}
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){if(IsMouseCaptured){Select(e.GetPosition(this));ReleaseMouseCapture();}}
    void Select(Point point)=>SetHue(Math.Clamp(point.Y/Math.Max(1,ActualHeight),0,1)*360);
    public void SetHue(double hue){Hue=Math.Clamp(hue,0,360);InvalidateVisual();Changed?.Invoke();}
}
public sealed class ColourPicker : NeonWindow
{
    readonly ColourField field=new();readonly HueField hue=new();
    readonly TextBox hex=new(){MaxLength=7};readonly Border sample=new(){Height=42,CornerRadius=new CornerRadius(5)};
    readonly TextBlock validation=new(){FontSize=12,Foreground=Renderer.Brush("#A3B49C"),Text="Click or drag to choose a colour."};
    readonly Button apply=new(){Content="Apply colour",IsDefault=true};bool updating;
    public string SelectedHex{get;private set;}="#245842";
    public ColourPicker(string initial)
    {
        Title="Colour picker";Width=470;Height=550;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var panel=new StackPanel{Margin=new Thickness(22,10,22,20)};
        panel.Children.Add(new TextBlock{Text="Choose a colour",FontSize=24,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,5)});
        panel.Children.Add(new TextBlock{Text="Colour field",FontSize=12,Margin=new Thickness(0,4,0,8)});
        var fields=new Grid{Height=245,Margin=new Thickness(0,0,0,16)};
        fields.ColumnDefinitions.Add(new ColumnDefinition());fields.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(14)});fields.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(28)});
        fields.Children.Add(field);Grid.SetColumn(hue,2);fields.Children.Add(hue);panel.Children.Add(fields);
        var row=new Grid();row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(82)});row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(14)});row.ColumnDefinitions.Add(new ColumnDefinition());
        row.Children.Add(sample);var hexPanel=new StackPanel();hexPanel.Children.Add(new TextBlock{Text="Hex colour"});hexPanel.Children.Add(hex);Grid.SetColumn(hexPanel,2);row.Children.Add(hexPanel);panel.Children.Add(row);
        panel.Children.Add(validation);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,14,0,0)};
        buttons.Children.Add(new Button{Content="Cancel",IsCancel=true});buttons.Children.Add(apply);panel.Children.Add(buttons);Content=panel;
        field.Changed+=FromFields;
        hue.Changed+=()=>{field.Hue=hue.Hue;field.InvalidateVisual();FromFields();};
        hex.TextChanged+=(_,_)=>FromHex();
        apply.Click+=(_,_)=>{try{Renderer.Colour(hex.Text);SelectedHex=hex.Text.ToUpperInvariant();DialogResult=true;}catch(ArgumentException){}};
        hex.Text=initial;FromHex();
    }
    void FromFields()
    {
        if(updating)return;var colour=FromHsv(hue.Hue,field.Saturation,field.Value);
        updating=true;hex.Text=ToHex(colour);updating=false;SetPreview(colour);
    }
    void FromHex()
    {
        if(updating)return;
        try
        {
            var colour=Renderer.Colour(hex.Text);var hsv=ToHsv(colour);updating=true;
            if(hsv.Saturation>0)hue.Hue=hsv.Hue;
            field.Hue=hue.Hue;field.Saturation=hsv.Saturation;field.Value=hsv.Value;field.InvalidateVisual();hue.InvalidateVisual();
            updating=false;SetPreview(colour);
        }
        catch(ArgumentException){apply.IsEnabled=false;validation.Text="Enter a six-digit hex colour, such as #245842.";updating=false;}
    }
    void SetPreview(Color colour){sample.Background=new SolidColorBrush(colour);SelectedHex=ToHex(colour);apply.IsEnabled=true;validation.Text="Click or drag to choose a colour.";}
    public static string ToHex(Color c)=>$"#{c.R:X2}{c.G:X2}{c.B:X2}";
    public static Color FromHsv(double h,double s,double v)
    {
        h=((h%360)+360)%360;s=Math.Clamp(s,0,1);v=Math.Clamp(v,0,1);
        var chroma=v*s;var x=chroma*(1-Math.Abs(h/60%2-1));var m=v-chroma;
        var (r,g,b)=h<60?(chroma,x,0.0):h<120?(x,chroma,0.0):h<180?(0.0,chroma,x):h<240?(0.0,x,chroma):h<300?(x,0.0,chroma):(chroma,0.0,x);
        return Color.FromRgb((byte)Math.Round((r+m)*255),(byte)Math.Round((g+m)*255),(byte)Math.Round((b+m)*255));
    }
    public static (double Hue,double Saturation,double Value) ToHsv(Color colour)
    {
        double r=colour.R/255.0,g=colour.G/255.0,b=colour.B/255.0,max=Math.Max(r,Math.Max(g,b)),min=Math.Min(r,Math.Min(g,b)),d=max-min;
        double h=d==0?0:max==r?60*((g-b)/d%6):max==g?60*((b-r)/d+2):60*((r-g)/d+4);
        return ((h+360)%360,max==0?0:d/max,max);
    }
    public void CaptureSmokeTest(string output)
    {
        ShowActivated=false;Opacity=0;Show();UpdateLayout();
        try
        {
            hue.SetHue(120);field.SetPosition(1,1);
            if(SelectedHex!="#00FF00"||hex.Text!="#00FF00")throw new Exception("Visual picker does not select green.");
            hex.Text="#245842";if(SelectedHex!="#245842")throw new Exception("Hex input does not update the visual picker.");
            hex.Text="#bad";if(apply.IsEnabled)throw new Exception("Invalid hex colour can be applied.");hex.Text="#245842";UpdateLayout();
            var content=(FrameworkElement)Content;var image=Renderer.Canvas((int)content.ActualWidth,(int)content.ActualHeight,dc=>dc.DrawRectangle(new VisualBrush(content),null,new Rect(0,0,content.ActualWidth,content.ActualHeight)));
            File.WriteAllBytes(Path.Combine(output,"Label-Maker-colour-picker.png"),Renderer.Png(image));
        }
        finally{Close();}
    }
}
