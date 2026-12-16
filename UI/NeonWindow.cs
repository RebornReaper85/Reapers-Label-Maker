using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Data;

namespace LabelMaker;

/// <summary>Shared dark window shell, including the custom colour dialog.</summary>
public class NeonWindow : Window
{
    Border? frame,glow;
    const string Green = "#96FF43";
    public NeonWindow()
    {
        WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
        Icon=System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Assets/Branding/LabelMaker.ico"));
        Foreground=Renderer.Brush("#F6EBD4");FontFamily=new FontFamily("Segoe UI");FontSize=14;
        if(this is not WikiHelp)
        {
            InputBindings.Add(new KeyBinding(ApplicationCommands.Help,Key.F1,ModifierKeys.None));
            CommandBindings.Add(new CommandBinding(ApplicationCommands.Help,(_,e)=>{e.Handled=true;OpenHelp();}));
        }
        SourceInitialized+=(_,_)=>HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(WindowMessage);
        StateChanged+=(_,_)=>{if(frame!=null)frame.CornerRadius=new CornerRadius(WindowState==WindowState.Maximized?0:18);if(glow!=null)glow.CornerRadius=frame?.CornerRadius??new CornerRadius(18);};
    }
    void OpenHelp()=>new WikiHelp(this){Owner=this}.ShowDialog();
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var body=Content as UIElement;Content=null;
        var layout=new Grid();layout.RowDefinitions.Add(new RowDefinition{Height=new GridLength(35)});layout.RowDefinitions.Add(new RowDefinition());
        var titlebar=new DockPanel{Margin=new Thickness(16,4,8,0),Background=Brushes.Transparent};
        var controls=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(controls,Dock.Right);titlebar.Children.Add(controls);
        Button Control(string caption,string tooltip,Action action)
        {
            var button=new Button{Content=caption,ToolTip=tooltip,Width=32,Height=25,Padding=new Thickness(0),Margin=new Thickness(2,0,2,0),Background=Brushes.Transparent,BorderBrush=Brushes.Transparent,Foreground=Renderer.Brush(Green)};
            button.Click+=(_,_)=>action();controls.Children.Add(button);return button;
        }
        if(this is not WikiHelp)
            Control("Help · F1","Open the Label Maker user guide (F1)",OpenHelp).Width=82;
        if(ResizeMode!=ResizeMode.NoResize)
        {
            Control("—","Minimise",()=>WindowState=WindowState.Minimized);
            Control("□","Maximise / restore",ToggleMaximise);
        }
        Control("✕","Close",Close);
        var title=new TextBlock{FontSize=11,Foreground=Renderer.Brush("#A3B49C"),VerticalAlignment=VerticalAlignment.Center};
        title.SetBinding(TextBlock.TextProperty,new Binding(nameof(Title)){Source=this});titlebar.Children.Add(title);
        titlebar.MouseLeftButtonDown+=(_,args)=>{
            for(var node=args.OriginalSource as DependencyObject;node!=null;node=VisualTreeHelper.GetParent(node))if(node is Button)return;
            if(args.ClickCount==2&&ResizeMode!=ResizeMode.NoResize)ToggleMaximise();else if(args.ButtonState==MouseButtonState.Pressed)DragMove();
        };
        layout.Children.Add(titlebar);
        if(body!=null){Grid.SetRow(body,1);layout.Children.Add(body);}
        frame=new Border{Background=Renderer.Brush("#1D2329"),BorderBrush=Renderer.Brush(Green),BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(18),Child=layout,Margin=new Thickness(8)};
        // Keep the effect off the content so text and preview pixels remain crisp.
        glow=new Border{BorderBrush=Renderer.Brush(Green),BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(18),Margin=new Thickness(8),IsHitTestVisible=false,
            Effect=new DropShadowEffect{Color=Renderer.Colour(Green),BlurRadius=12,ShadowDepth=0,Opacity=.28}};
        var shell=new Grid();shell.Children.Add(glow);shell.Children.Add(frame);Content=shell;
    }
    void ToggleMaximise()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
    IntPtr WindowMessage(IntPtr hwnd,int message,IntPtr wParam,IntPtr lParam,ref bool handled)
    {
        if(message==0x0024) // Respect the current monitor's taskbar when maximising.
        {
            var monitor=MonitorFromWindow(hwnd,2);var info=new MonitorInfo{Size=Marshal.SizeOf<MonitorInfo>()};
            if(GetMonitorInfo(monitor,ref info))
            {
                var limits=Marshal.PtrToStructure<MinMaxInfo>(lParam);
                limits.MaxPosition=new NativePoint{X=info.Work.Left-info.Monitor.Left,Y=info.Work.Top-info.Monitor.Top};
                limits.MaxSize=new NativePoint{X=info.Work.Right-info.Work.Left,Y=info.Work.Bottom-info.Work.Top};
                var scale=VisualTreeHelper.GetDpi(this);
                limits.MinTrackSize=new NativePoint{X=(int)(MinWidth*scale.DpiScaleX),Y=(int)(MinHeight*scale.DpiScaleY)};
                Marshal.StructureToPtr(limits,lParam,false);handled=true;
            }
        }
        if(message==0x0084&&ResizeMode!=ResizeMode.NoResize&&WindowState!=WindowState.Maximized)
        {
            long packed=lParam.ToInt64();var point=PointFromScreen(new Point((short)(packed&0xffff),(short)((packed>>16)&0xffff)));
            bool left=point.X<15,right=point.X>ActualWidth-15,top=point.Y<15,bottom=point.Y>ActualHeight-15;
            int hit=left&&top?13:right&&top?14:left&&bottom?16:right&&bottom?17:left?10:right?11:top?12:bottom?15:0;
            if(hit!=0){handled=true;return new IntPtr(hit);}
        }
        return IntPtr.Zero;
    }
    [StructLayout(LayoutKind.Sequential)] struct NativePoint{public int X,Y;}
    [StructLayout(LayoutKind.Sequential)] struct NativeRect{public int Left,Top,Right,Bottom;}
    [StructLayout(LayoutKind.Sequential)] struct MinMaxInfo{public NativePoint Reserved,MaxSize,MaxPosition,MinTrackSize,MaxTrackSize;}
    [StructLayout(LayoutKind.Sequential)] struct MonitorInfo{public int Size;public NativeRect Monitor,Work;public uint Flags;}
    [DllImport("user32.dll")]static extern IntPtr MonitorFromWindow(IntPtr hwnd,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Auto)]static extern bool GetMonitorInfo(IntPtr monitor,ref MonitorInfo info);
}
