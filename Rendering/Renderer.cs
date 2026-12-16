using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LabelMaker;
public static class Renderer
{
    public static readonly string[] Presets = ["#245842","#234C7B","#276571","#87342F","#9B6A20","#593879"];
    static readonly Dictionary<string,BitmapSource> Templates = new();
    public static Color Colour(string text)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(text??"",@"^#[0-9a-fA-F]{6}$")) throw new ArgumentException("Enter a colour as #RRGGBB, for example #245842.");
        return (Color)ColorConverter.ConvertFromString(text!);
    }
    public static SolidColorBrush Brush(string value) => new(Colour(value));
    public static BitmapSource Decode(byte[] bytes)
    {
        if (bytes.Length>32*1024*1024) throw new InvalidDataException("Choose an image smaller than 32 MB.");
        using var stream = new MemoryStream(bytes);
        var decoder = BitmapDecoder.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        if (frame.PixelWidth>8192 || frame.PixelHeight>8192 || (long)frame.PixelWidth*frame.PixelHeight>20000000) throw new InvalidDataException("Choose artwork up to 8192 px per side and 20 megapixels.");
        var image = new FormatConvertedBitmap(frame,PixelFormats.Bgra32,null,0); image.Freeze(); return image;
    }
    public static BitmapSource Template(string name)
    {
        if (Templates.TryGetValue(name,out var cached)) return cached;
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(assembly.GetManifestResourceNames().Single(n=>n.EndsWith(".Templates."+name,StringComparison.Ordinal)))!;
        using var bytes = new MemoryStream(); stream.CopyTo(bytes);
        return Templates[name] = Decode(bytes.ToArray());
    }
    public static byte[] Png(BitmapSource image)
    {
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(image));
        using var stream = new MemoryStream(); encoder.Save(stream); return stream.ToArray();
    }
    public static BitmapSource Canvas(int width,int height,Action<DrawingContext> draw)
    {
        var visual = new DrawingVisual();RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);using(var dc=visual.RenderOpen()) draw(dc);
        var image = new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);image.Render(visual);image.Freeze();return image;
    }
    public static BitmapSource Resize(BitmapSource source,int width,int height) => Canvas(width,height,dc=>dc.DrawImage(source,new Rect(0,0,width,height)));
    public static BitmapSource Front(Note n)
    {
        var image=Decode(n.Artwork);
        if (n.Layout=="Game atlas") { var crop=new CroppedBitmap(image,new Int32Rect(0,0,image.PixelWidth,(int)Math.Round(image.PixelHeight*.428)));crop.Freeze();return crop; }
        return image;
    }
    static StreamGeometry Shape(Point[] points)
    {
        var g=new StreamGeometry();using(var c=g.Open()){c.BeginFigure(points[0],true,true);c.PolyLineTo(points.Skip(1).ToArray(),true,false);}g.Freeze();return g;
    }
    static Point[] Stripe(Point[] q,double lo,double hi)
    {
        static Point Between(Point a,Point b,double t)=>new(a.X+(b.X-a.X)*t,a.Y+(b.Y-a.Y)*t);
        return [Between(q[0],q[1],lo),Between(q[0],q[1],hi),Between(q[3],q[2],hi),Between(q[3],q[2],lo)];
    }
    public static BitmapSource TextureOrientation(byte[] data,int rotation)
    {
        var image=Decode(data);if(rotation%360==0)return image;
        var turned=new TransformedBitmap(image,new RotateTransform(rotation%360));turned.Freeze();return turned;
    }
    static void Bands(DrawingContext dc,IEnumerable<Point[]> quads,Note n,int width,int height)
    {
        var stripe=n.BandTexture.Length>0?TextureOrientation(n.BandTexture,n.BandTextureRotation):null;
        var centre=n.BandBaseTexture.Length>0?TextureOrientation(n.BandBaseTexture,n.BandBaseTextureRotation):null;
        void Paint(Point[] quad,string colour,BitmapSource? texture)
        {
            dc.DrawGeometry(Brush(colour),null,Shape(quad));
            if(texture!=null){dc.PushClip(Shape(quad));dc.DrawImage(Warp(texture,width,height,quad),new Rect(0,0,width,height));dc.Pop();}
        }
        foreach(var q in quads)
        {
            Paint(q,n.Band,stripe);Paint(Stripe(q,.34,.66),n.BandBase,centre);
            if(stripe==null&&centre==null)
                foreach(var (lo,hi) in new[]{(.30,.315),(.685,.70)})dc.DrawGeometry(Brush("#F5EDDA"),null,Shape(Stripe(q,lo,hi)));
        }
    }
    public static BitmapSource Art(Note n,string style)
    {
        if(n.FinishedArtwork)return Front(n);
        if(Project.SpecialStyles.Contains(style))return Decode(n.Artwork);
        var front=Front(n);if(style=="Loose")return front;
        if(style=="Bundled")
        {
            // The same substantial, nearly front-facing stack as the generic bundle.
            // Build clean paper edges rather than retaining USD pixels from a baked image.
            const int width=945,height=378;
            Point[] q=[new(72,6),new(900,3),new(936,309),new(3,312)];
            Point[] pages=[q[3],q[2],new(927,369),new(15,369)];
            var face=Warp(front,width,height,q);
            var bandtop=Stripe(q,.42,.58);var bandfront=Stripe(pages,.42,.58);
            return Canvas(width,height,dc=>{
                dc.DrawGeometry(Brush("#C4C2B1"),null,Shape(pages));
                for(int row=0;row<19;row++)
                {
                    double t=(row+.5)/19,shade=.5+.5*Math.Sin(row*2.1);
                    var left=new Point(pages[0].X+(pages[3].X-pages[0].X)*t,pages[0].Y+(pages[3].Y-pages[0].Y)*t);
                    var right=new Point(pages[1].X+(pages[2].X-pages[1].X)*t,pages[1].Y+(pages[2].Y-pages[1].Y)*t);
                    dc.DrawLine(new Pen(new SolidColorBrush(Color.FromRgb((byte)(161+shade*32),(byte)(160+shade*31),(byte)(143+shade*27))),1.2),left,right);
                }
                dc.DrawImage(face,new Rect(0,0,width,height));
                Bands(dc,[bandtop,bandfront],n,width,height);
                dc.PushClip(Shape(pages));
                dc.DrawRectangle(new LinearGradientBrush(Color.FromArgb(12,255,255,255),Color.FromArgb(45,0,0,0),90),null,new Rect(0,309,width,63));dc.Pop();
            });
        }
        if(style!="Wrapped")throw new ArgumentException("Unknown template.");
        return CashBlockRenderer.Render([n],n.BlockArtwork=="Wrapped");
    }

    static byte[] Pixels(BitmapSource source)
    {
        var converted=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
        var bytes=new byte[source.PixelWidth*source.PixelHeight*4];converted.CopyPixels(bytes,source.PixelWidth*4,0);return bytes;
    }
    static BitmapSource FromPixels(byte[] bytes,int w,int h)
    {var image=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,bytes,w*4);image.Freeze();return image;}
    static BitmapSource Warp(BitmapSource image,int w,int h,Point[] q)
    {
        Point[] uv=[new(0,0),new(image.PixelWidth,0),new(image.PixelWidth,image.PixelHeight),new(0,image.PixelHeight)];
        var a=new double[8,9];
        for(int i=0;i<4;i++)
        {
            double x=q[i].X,y=q[i].Y,u=uv[i].X,v=uv[i].Y;
            double[] row=[x,y,1,0,0,0,-u*x,-u*y,u],row2=[0,0,0,x,y,1,-v*x,-v*y,v];
            for(int k=0;k<9;k++){a[i*2,k]=row[k];a[i*2+1,k]=row2[k];}
        }
        for(int col=0;col<8;col++)
        {
            int pivot=col;for(int r=col+1;r<8;r++)if(Math.Abs(a[r,col])>Math.Abs(a[pivot,col]))pivot=r;
            for(int k=col;k<9;k++)(a[col,k],a[pivot,k])=(a[pivot,k],a[col,k]);
            var d=a[col,col];for(int k=col;k<9;k++)a[col,k]/=d;
            for(int r=0;r<8;r++){if(r==col)continue;var factor=a[r,col];for(int k=col;k<9;k++)a[r,k]-=factor*a[col,k];}
        }
        var c=Enumerable.Range(0,8).Select(i=>a[i,8]).ToArray();var src=Pixels(image);var dest=new byte[w*h*4];
        int x0=Math.Max(0,(int)Math.Floor(q.Min(p=>p.X))),x1=Math.Min(w-1,(int)Math.Ceiling(q.Max(p=>p.X)));
        int y0=Math.Max(0,(int)Math.Floor(q.Min(p=>p.Y))),y1=Math.Min(h-1,(int)Math.Ceiling(q.Max(p=>p.Y)));
        for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
        {
            double denom=c[6]*x+c[7]*y+1,u=(c[0]*x+c[1]*y+c[2])/denom,v=(c[3]*x+c[4]*y+c[5])/denom;
            if(u<0||v<0||u>=image.PixelWidth||v>=image.PixelHeight)continue;
            int sx=(int)u,sy=(int)v,nx=Math.Min(sx+1,image.PixelWidth-1),ny=Math.Min(sy+1,image.PixelHeight-1);double fx=u-sx,fy=v-sy;
            for(int k=0;k<4;k++)dest[(y*w+x)*4+k]=(byte)(src[(sy*image.PixelWidth+sx)*4+k]*(1-fx)*(1-fy)+src[(sy*image.PixelWidth+nx)*4+k]*fx*(1-fy)+src[(ny*image.PixelWidth+sx)*4+k]*(1-fx)*fy+src[(ny*image.PixelWidth+nx)*4+k]*fx*fy);
        }
        return FromPixels(dest,w,h);
    }
    static void Text(DrawingContext dc,string value,double y,double size,double stroke,double maxWidth)
    {
        var face=new Typeface(new FontFamily("Arial"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
        FormattedText text;
        do{text=new FormattedText(value,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,face,size,Brush("#FFF8E9"),1);size--;}while(text.Width>maxWidth&&size>6);
        var shape=text.BuildGeometry(new Point());var b=shape.Bounds;
        dc.PushTransform(new TranslateTransform(256-b.X-b.Width/2,y-b.Y-b.Height/2));
        dc.DrawGeometry(null,new Pen(Brush("#101318"),stroke*2){LineJoin=PenLineJoin.Round},shape);
        dc.DrawGeometry(Brush("#FFF8E9"),null,shape);dc.Pop();
    }
    public static BitmapSource Label(Note n,string style,BitmapSource? art=null,int size=512)
    {
        if(n.IsCustom)return CustomLabelRenderer.Render(n.Custom!,art??(n.Artwork.Length>0?Decode(n.Artwork):null),size);
        Colour(n.Background);Colour(n.Band);Colour(n.BandBase);
        art??=Art(n,style);
        if(style is "Bundled cash" or "Wrapped" or "Wrapped cash")art=CashBlockRenderer.WithShadow(art);
        var image=Canvas(512,512,dc=>{
            dc.DrawRoundedRectangle(Brush("#101318"),new Pen(Brush("#F6EBD4"),10),new Rect(29,57,453,397),37,37);
            dc.DrawRoundedRectangle(Brush(n.Background),null,new Rect(40,68,431,375),30,30);
            dc.DrawLine(new Pen(Brush("#F6EBD4"),5),new Point(65,159),new Point(447,159));Text(dc,n.Currency,115,58,2,380);
            var template=TemplateCatalog.Get(style);
            double bw=template.ArtWidth,bh=template.ArtHeight,top=template.ArtTop;
            double scale=Math.Min(bw/art.PixelWidth,bh/art.PixelHeight),w=art.PixelWidth*scale,h=art.PixelHeight*scale;
            dc.DrawImage(art,new Rect((512-w)/2,top+(bh-h)/2,w,h));
            if(style=="Counterfeit")
            {
                var stamp=Template("counterfeit-rubber-stamp.png");dc.DrawImage(stamp,new Rect((512-stamp.PixelWidth)/2.0,326-stamp.PixelHeight/2.0,stamp.PixelWidth,stamp.PixelHeight));
            }
            else if(template.Footer=="Text")Text(dc,string.IsNullOrWhiteSpace(n.Amount)?template.Amount:n.Amount,400,39,1,370);
            else if(template.Footer=="Amount")Text(dc,n.Amount,style=="Wrapped"||style=="Wrapped coin block"?397:375,style=="Wrapped"||style=="Wrapped coin block"?82:92,3,370);
        });return size==512?image:Resize(image,size,size);
    }
    public static BitmapSource Icon(IEnumerable<BitmapSource> labels)
    {
        var list=labels.Take(3).ToList();
        return Canvas(256,256,dc=>{for(int i=0;i<list.Count;i++){dc.PushTransform(new RotateTransform((i-1)*12,128,128));dc.DrawImage(list[i],new Rect(20+i*10,15+i*12,200,200));dc.Pop();}});
    }
}
