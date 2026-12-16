using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LabelMaker;

// Offline native mesh projection. Runtime rendering substitutes the project's own
// note fronts and per-bundle bands; Blender and image generation are not required.
public static class CashBlockRenderer
{
    static readonly Lazy<(int Width,int Height,byte[] Pixels)> Projection=new(()=>
    {
        var assembly=Assembly.GetExecutingAssembly();
        using var input=assembly.GetManifestResourceStream(assembly.GetManifestResourceNames().Single(n=>n.EndsWith(".CashBlockProjection.bin.gz")))!;
        using var gzip=new GZipStream(input,CompressionMode.Decompress);using var reader=new BinaryReader(gzip);
        int w=reader.ReadInt32(),h=reader.ReadInt32();var bytes=reader.ReadBytes(checked(w*h*9));
        if(bytes.Length!=w*h*9)throw new InvalidDataException("Incomplete cash block projection.");
        return(w,h,bytes);
    });
    sealed class Texture
    {
        public int Width,Height;public byte[] Pixels;
        readonly List<(int Width,int Height,byte[] Pixels)> levels=[];
        public Texture(BitmapSource image)
        {
            var converted=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);Width=image.PixelWidth;Height=image.PixelHeight;
            Pixels=new byte[Width*Height*4];converted.CopyPixels(Pixels,Width*4,0);
            levels.Add((Width,Height,Pixels));
            BitmapSource current=converted;
            while(current.PixelWidth>4&&current.PixelHeight>4)
            {
                current=Renderer.Resize(current,Math.Max(1,current.PixelWidth/2),Math.Max(1,current.PixelHeight/2));
                var mip=new FormatConvertedBitmap(current,PixelFormats.Bgra32,null,0);var bytes=new byte[mip.PixelWidth*mip.PixelHeight*4];mip.CopyPixels(bytes,mip.PixelWidth*4,0);levels.Add((mip.PixelWidth,mip.PixelHeight,bytes));
            }
        }
        public void Sample(double u,double v,Span<double> color,double footprint=1)
        {
            double lod=Math.Clamp(Math.Log2(Math.Max(1,footprint)),0,levels.Count-1);int first=(int)lod,second=Math.Min(first+1,levels.Count-1);
            SampleLevel(first,u,v,color);
            if(second!=first)
            {
                Span<double> other=stackalloc double[3];SampleLevel(second,u,v,other);double blend=lod-first;for(int c=0;c<3;c++)color[c]=color[c]*(1-blend)+other[c]*blend;
            }
        }
        void SampleLevel(int level,double u,double v,Span<double> color)
        {
            var(w,h,p)=levels[level];double x=Math.Clamp(u,0,1)*(w-1),y=Math.Clamp(v,0,1)*(h-1);
            int ix=(int)x,iy=(int)y,nx=Math.Min(ix+1,w-1),ny=Math.Min(iy+1,h-1);double fx=x-ix,fy=y-iy;
            for(int c=0;c<3;c++)color[c]=p[(iy*w+ix)*4+c]*(1-fx)*(1-fy)+p[(iy*w+nx)*4+c]*fx*(1-fy)+p[(ny*w+ix)*4+c]*(1-fx)*fy+p[(ny*w+nx)*4+c]*fx*fy;
        }
    }
    sealed class Source
    {
        public Texture Front;public bool Atlas;public Color Stripe,Centre;public Texture? StripeTexture,CentreTexture;
        public Source(Note n)
        {
            Atlas=n.BuilderSource.Length==0&&n.Layout=="Game atlas";
            Front=new Texture(Renderer.Decode(n.BuilderSource.Length>0?n.BuilderSource:n.Artwork));
            Stripe=Renderer.Colour(n.Band);Centre=Renderer.Colour(n.BandBase);
            if(n.BandTexture.Length>0)StripeTexture=new Texture(Renderer.TextureOrientation(n.BandTexture,n.BandTextureRotation));
            if(n.BandBaseTexture.Length>0)CentreTexture=new Texture(Renderer.TextureOrientation(n.BandBaseTexture,n.BandBaseTextureRotation));
        }
    }
    static readonly Lazy<Texture> Paper=new(()=>new Texture(Renderer.Template("CashBlockPaperAtlas.png")));
    static readonly Lazy<Int32Rect> BlockBounds=new(()=>
    {
        var (w,h,map)=Projection.Value;
        int left=w,top=h,right=0,bottom=0;
        for(int i=0;i<w*h;i++)
        {
            if(map[i*9+8]==0||map[i*9+4]==0)continue;
            int x=i%w,y=i/w;
            left=Math.Min(left,x);right=Math.Max(right,x);top=Math.Min(top,y);bottom=Math.Max(bottom,y);
        }
        return new Int32Rect(left,top,right-left+1,bottom-top+1);
    });
    public static BitmapSource WrapExisting(Note source)
    {
        if(source.Template!="Bundled cash"||source.BundleLayout!="Block")
            throw new InvalidOperationException("Choose a rectangular mixed block.");
        var block=Renderer.Decode(source.Artwork);
        var bounds=BlockBounds.Value;
        if(block.PixelWidth!=bounds.Width||block.PixelHeight!=bounds.Height)
            throw new InvalidOperationException("This image does not fit the wrapping. Choose the currency’s denominations to build a matching block.");
        var (w,h,_)=Projection.Value;
        return Renderer.Canvas(bounds.Width,bounds.Height,dc=>
        {
            dc.DrawImage(block,new Rect(0,0,bounds.Width,bounds.Height));
            dc.DrawImage(Renderer.Template("MixedBlockFilm.png"),new Rect(-bounds.X,-bounds.Y,w,h));
        });
    }
    public static BitmapSource GenericWrapped(Note bands)
    {
        var source=bands.Duplicate();source.BuilderSource=[];source.Artwork=Renderer.Png(Renderer.Canvas(2,2,dc=>dc.DrawRectangle(Brushes.White,null,new Rect(0,0,2,2))));source.Layout="Front image";
        return Render([source],true,generic:true);
    }
    public static BitmapSource Render(IReadOnlyList<Note> notes,bool wrapped,bool generic=false)
    {
        if(notes.Count==0)throw new InvalidOperationException("Add note fronts for this currency before building its cash block.");
        var sources=notes.Select(n=>new Source(n)).ToArray();var(w,h,map)=Projection.Value;var pixels=new byte[w*h*4];
        Span<double> color=stackalloc double[3],paper=stackalloc double[3],stripe=stackalloc double[3],centre=stackalloc double[3];
        for(int i=0;i<w*h;i++)
        {
            int at=i*9,alpha=map[at+8],group=map[at+4]-1;if(alpha==0||group<0)continue;
            double u=(map[at]|map[at+1]<<8)/65535.0*1.5-.5,v=(map[at+2]|map[at+3]<<8)/65535.0;
            int layer=group/6,cell=group%6;var source=sources[(cell+layer*3)%sources.Length];
            double du=0,dv=0;
            for(int neighbour=0;neighbour<2;neighbour++)
            {
                int next=neighbour==0?(i%w<w-1?at+9:at):(i/w<h-1?at+w*9:at);
                if(map[next+4]!=map[at+4])continue;
                double nu=(map[next]|map[next+1]<<8)/65535.0*1.5-.5,nv=(map[next+2]|map[next+3]<<8)/65535.0;
                if((nu<0)!=(u<0)||Math.Abs(nu-u)>.03||Math.Abs(nv-v)>.03)continue;
                du=Math.Max(du,Math.Abs(nu-u));dv=Math.Max(dv,Math.Abs(nv-v));
            }
            double footprint=Math.Max(1,Math.Sqrt(Math.Pow(du*source.Front.Width,2)+Math.Pow(dv*source.Front.Height/(source.Atlas?1:.428),2)));
            if(u<0)
            {
                Paper.Value.Sample(u+1,v,paper,Math.Max(1,Math.Sqrt(du*du+dv*dv)*Paper.Value.Width));double mask=Math.Clamp((paper[0]+paper[1]+paper[2])/765,0,1);
                stripe[0]=source.Stripe.B;stripe[1]=source.Stripe.G;stripe[2]=source.Stripe.R;
                centre[0]=source.Centre.B;centre[1]=source.Centre.G;centre[2]=source.Centre.R;
                double across=Math.Clamp((v-.869)/.113,0,1),along=Math.Clamp(-u/.4,0,1);
                source.StripeTexture?.Sample(across,along,stripe);source.CentreTexture?.Sample(across,along,centre);
                for(int c=0;c<3;c++)color[c]=centre[c]*(1-mask)+stripe[c]*mask;
            }
            else if(generic)
            {
                // Opaque neutral wrapping: no banknote printing or denomination
                // is visible, while the individual bundle forms remain shaded.
                double grain=((i*1103515245L+12345)&255)/255.0-0.5;
                if(v<.86){color[0]=218+grain*3;color[1]=220+grain*3;color[2]=220+grain*3;}
                else
                {
                    Paper.Value.Sample(u,v,paper);
                    for(int c=0;c<3;c++)color[c]=paper[c]*.28+220*.72+grain*3;
                }
            }
            else if(v<.86)
            {
                if(source.Atlas)source.Front.Sample(u,v,color,footprint);
                else source.Front.Sample(u,Math.Clamp(v<.435?v/.428:(v-.435)/.422,0,1),color,footprint);
            }
            else Paper.Value.Sample(u,v,color,Math.Max(1,Math.Sqrt(du*du+dv*dv)*Paper.Value.Width));
            for(int c=0;c<3;c++)pixels[i*4+c]=(byte)Math.Clamp(color[c]*map[at+5+(2-c)]/128.0,0,255);
            pixels[i*4+3]=(byte)alpha;
        }
        var block=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4);block.Freeze();
        var composed=Renderer.Canvas(w,h,dc=>
        {
            dc.DrawImage(block,new Rect(0,0,w,h));
            if(wrapped)dc.DrawImage(Renderer.Template("MixedBlockFilm.png"),new Rect(0,0,w,h));
        });
        var crop=new CroppedBitmap(composed,BlockBounds.Value);crop.Freeze();return crop;
    }
    public static BitmapSource WithShadow(BitmapSource image)
    {
        const int margin=40;
        var control=new System.Windows.Controls.Image{Source=image,Width=image.PixelWidth,Height=image.PixelHeight,Stretch=Stretch.Fill,Effect=new System.Windows.Media.Effects.DropShadowEffect{Color=Colors.Black,Opacity=.48,BlurRadius=24,ShadowDepth=17,Direction=310}};
        var canvas=new System.Windows.Controls.Canvas{Width=image.PixelWidth+margin*2,Height=image.PixelHeight+margin*2};canvas.Children.Add(control);
        System.Windows.Controls.Canvas.SetLeft(control,margin);System.Windows.Controls.Canvas.SetTop(control,margin);
        canvas.Measure(new Size(canvas.Width,canvas.Height));canvas.Arrange(new Rect(0,0,canvas.Width,canvas.Height));canvas.UpdateLayout();
        var result=new RenderTargetBitmap((int)canvas.Width,(int)canvas.Height,96,96,PixelFormats.Pbgra32);result.Render(canvas);result.Freeze();return result;
    }
}
