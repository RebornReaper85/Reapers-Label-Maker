using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LabelMaker;
public sealed class CropSurface : FrameworkElement
{
    public BitmapSource Source{get;}
    public Rect Selection{get;private set;}=new(0,0,1,1);
    public event Action? Changed;Point start;Rect bounds;
    public CropSurface(BitmapSource source){Source=source;Cursor=Cursors.Cross;MinHeight=320;}
    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Renderer.Brush("#11171C"),null,new Rect(0,0,ActualWidth,ActualHeight));
        var scale=Math.Min(ActualWidth/Source.PixelWidth,ActualHeight/Source.PixelHeight);double w=Source.PixelWidth*scale,h=Source.PixelHeight*scale;
        bounds=new Rect((ActualWidth-w)/2,(ActualHeight-h)/2,w,h);dc.DrawImage(Source,bounds);
        var crop=new Rect(bounds.X+Selection.X*w,bounds.Y+Selection.Y*h,Selection.Width*w,Selection.Height*h);
        dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(150,0,0,0)),null,new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(bounds),new RectangleGeometry(crop)));
        dc.DrawRectangle(null,new Pen(Renderer.Brush("#96FF43"),2),crop);
    }
    Point Normal(Point p)=>new(Math.Clamp((p.X-bounds.X)/Math.Max(1,bounds.Width),0,1),Math.Clamp((p.Y-bounds.Y)/Math.Max(1,bounds.Height),0,1));
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e){start=Normal(e.GetPosition(this));CaptureMouse();e.Handled=true;}
    protected override void OnMouseMove(MouseEventArgs e){if(IsMouseCaptured)Update(Normal(e.GetPosition(this)));}
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){if(IsMouseCaptured){Update(Normal(e.GetPosition(this)));ReleaseMouseCapture();}}
    void Update(Point end){if(Math.Abs(end.X-start.X)<.002||Math.Abs(end.Y-start.Y)<.002)return;Set(new Rect(Math.Min(start.X,end.X),Math.Min(start.Y,end.Y),Math.Abs(end.X-start.X),Math.Abs(end.Y-start.Y)));}
    public void Set(Rect crop){Selection=crop;InvalidateVisual();Changed?.Invoke();}
    public BitmapSource Crop()
    {
        int x=Math.Clamp((int)Math.Round(Selection.X*Source.PixelWidth),0,Source.PixelWidth-1),y=Math.Clamp((int)Math.Round(Selection.Y*Source.PixelHeight),0,Source.PixelHeight-1);
        int w=Math.Clamp((int)Math.Round(Selection.Width*Source.PixelWidth),1,Source.PixelWidth-x),h=Math.Clamp((int)Math.Round(Selection.Height*Source.PixelHeight),1,Source.PixelHeight-y);
        var image=new CroppedBitmap(Source,new Int32Rect(x,y,w,h));image.Freeze();return image;
    }
}
public sealed class ArtworkImport : NeonWindow
{
    readonly CropSurface crop;readonly Image preview=new(){Height=250,Stretch=Stretch.Uniform};readonly TextBlock size=new(){TextWrapping=TextWrapping.Wrap};
    public byte[]? Result{get;private set;}
    public bool DetectedAtlas{get;}
    public static Rect AtlasBandArea(bool centre)=>centre?new Rect(592.0/1024,900.0/1024,424.0/1024,100.0/1024):new Rect(10.0/1024,960.0/1024,572.0/1024,56.0/1024);
    public ArtworkImport(byte[] bytes,bool banknote,string filename,bool band=false,bool bandCentre=false)
    {
        Title=(band?"Review band texture · ":"Review artwork · ")+filename;Width=1030;Height=720;MinWidth=880;MinHeight=640;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var source=Renderer.Decode(bytes);crop=new CropSurface(source);DetectedAtlas=(banknote||band)&&source.PixelWidth>=512&&Math.Abs(source.PixelWidth/(double)source.PixelHeight-1)<.03;
        var root=new Grid{Margin=new Thickness(22,8,22,22)};
        root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition());root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var title=new StackPanel();title.Children.Add(new TextBlock{Text=band?"Select the printed band pattern":"Review and crop your artwork",FontSize=25,FontWeight=FontWeights.Bold});title.Children.Add(new TextBlock{Text=band?(DetectedAtlas?"Standard square atlas detected. The band "+(bandCentre?"centre":"stripe")+" is selected automatically; confirm the preview below.":"Choose a standard square note atlas for automatic selection, or use the full image for a prepared band texture."):DetectedAtlas?"Square banknote atlas detected. The note front is selected; confirm it below.":"Choose the object you want on the label. Drag on the image to draw a crop.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,12)});root.Children.Add(title);
        var tools=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,10)};
        var full=new Button{Content="Full image"};full.Click+=(_,_)=>crop.Set(new Rect(0,0,1,1));tools.Children.Add(full);
        if(!band){var front=new Button{Content="Banknote front from atlas"};front.Click+=(_,_)=>crop.Set(new Rect(0,0,1,.428));tools.Children.Add(front);}
        else
        {
            var stripe=new Button{Content="Band stripe from atlas",IsEnabled=DetectedAtlas};stripe.Click+=(_,_)=>crop.Set(AtlasBandArea(false));tools.Children.Add(stripe);
            var middle=new Button{Content="Band centre from atlas",IsEnabled=DetectedAtlas};middle.Click+=(_,_)=>crop.Set(AtlasBandArea(true));tools.Children.Add(middle);
        }
        tools.Children.Add(new TextBlock{Text="Or drag to crop manually",Margin=new Thickness(14,0,0,0),FontSize=12});Grid.SetRow(tools,1);root.Children.Add(tools);
        var centre=new Grid();centre.ColumnDefinitions.Add(new ColumnDefinition());centre.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(250)});centre.Children.Add(crop);
        var result=new StackPanel{Margin=new Thickness(18,0,0,0)};result.Children.Add(new TextBlock{Text="Selected artwork",FontSize=18,FontWeight=FontWeights.SemiBold});result.Children.Add(preview);result.Children.Add(size);result.Children.Add(new TextBlock{Text="Transparent PNGs give the cleanest edges. Cropping does not remove a screenshot's background.",TextWrapping=TextWrapping.Wrap,FontSize=12,Margin=new Thickness(0,20,0,0),Foreground=Renderer.Brush("#B8C1B4")});Grid.SetColumn(result,1);centre.Children.Add(result);Grid.SetRow(centre,2);root.Children.Add(centre);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,18,0,0)};actions.Children.Add(new Button{Content="Cancel",IsCancel=true});var use=new Button{Content="Use selected artwork",IsDefault=true};use.Click+=(_,_)=>{Result=Renderer.Png(crop.Crop());DialogResult=true;};actions.Children.Add(use);Grid.SetRow(actions,3);root.Children.Add(actions);Content=root;
        crop.Changed+=Update;crop.Set(DetectedAtlas?(band?AtlasBandArea(bandCentre):new Rect(0,0,1,.428)):new Rect(0,0,1,1));
    }
    void Update(){var image=crop.Crop();preview.Source=image;size.Text=$"{image.PixelWidth} × {image.PixelHeight} pixels\nOnly this selection will be used on the label.";}
    public byte[] SelectedArtwork()=>Renderer.Png(crop.Crop());
    public void SelectArea(Rect area)=>crop.Set(area);
    public void Capture(string output)
    {
        try{ShowActivated=false;Opacity=0;Show();UpdateLayout();var image=crop.Crop();if(DetectedAtlas&&(image.PixelWidth!=1024||image.PixelHeight!=438))throw new Exception("Atlas front selection is incorrect.");MainWindow.Snapshot(this,Path.Combine(output,"Artwork-crop-preview.png"));crop.Set(new Rect(.25,.25,.5,.5));if(crop.Crop().PixelWidth!=512)throw new Exception("Manual crop failed.");}
        finally{Close();}
    }
}
