using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LabelMaker;
public static class CashTemplates
{
    static double Denomination(Note note)=>double.TryParse(Regex.Replace(note.Amount,@"[^0-9.]",""),NumberStyles.Number,CultureInfo.InvariantCulture,out var value)?value:0;
    public static List<Note> BundleSources(Project project,string currency)=>project.Notes
        .Where(n=>n.Currency==currency&&n.Artwork.Length>0&&n.Template is "Bundled" or "Loose" or "Denomination")
        .GroupBy(Denomination).Select(g=>g.OrderByDescending(n=>n.Template=="Bundled").First()).OrderBy(Denomination).ToList();
    public static List<Note> BlockSources(Project project,string currency)
    {
        var sources=BundleSources(project,currency);
        return sources.Select(n=>
        {
            if(n.Template!="Bundled"||n.BuilderSource.Length>0)return n;
            var front=project.Notes.FirstOrDefault(other=>other.Currency==currency&&Denomination(other)==Denomination(n)&&other.Template is "Loose" or "Denomination");
            if(front==null)throw new InvalidOperationException("Add the original note front for "+n.Display+" before building its mixed block.");
            var copy=front.Duplicate();copy.Band=n.Band;copy.BandBase=n.BandBase;copy.BandTexture=n.BandTexture;copy.BandBaseTexture=n.BandBaseTexture;copy.BandTextureRotation=n.BandTextureRotation;copy.BandBaseTextureRotation=n.BandBaseTextureRotation;return copy;
        }).ToList();
    }
    public static byte[] MixedBlock(Project project,string currency,bool wrapped)=>Renderer.Png(CashBlockRenderer.Render(BlockSources(project,currency),wrapped));
    public static byte[] BundleBlock(Project project,string currency)
    {
        return MixedBlock(project,currency,false);
    }
    public static byte[] BundleFan(Project project, string currency)
    {
        var bundles = BundleSources(project, currency).TakeLast(3).ToList();
        if (bundles.Count == 0)
            throw new InvalidOperationException("Add banknotes or denomination bundles for " + currency + " before building its bundle fan.");

        var image = Renderer.Canvas(660, 440, dc =>
        {
            for (int index = 0; index < bundles.Count; index++)
            {
                var bundle = bundles[index];
                BitmapSource artwork;
                if (bundle.Template == "Bundled" && bundle.FinishedArtwork)
                {
                    artwork = Renderer.Front(bundle);
                }
                else
                {
                    var source = bundle.Duplicate();
                    source.FinishedArtwork = false;
                    artwork = Renderer.Art(source, "Bundled");
                }

                double scale = Math.Min(470.0 / artwork.PixelWidth, 195.0 / artwork.PixelHeight);
                var frame = new Rect(0, 0, artwork.PixelWidth * scale, artwork.PixelHeight * scale);
                var rotation = new RotateTransform(-11 + 11 * index);
                var bounds = rotation.TransformBounds(frame);
                dc.PushTransform(new TranslateTransform(20 + 48 * index - bounds.X, 15 + 70 * index - bounds.Y));
                dc.PushTransform(rotation);
                dc.DrawImage(artwork, frame);
                dc.Pop();
                dc.Pop();
            }
        });
        return Trim(image);
    }
    public static byte[] SampleBundleBlock(bool wrapped=false)
    {
        var samples=new Project();
        foreach(var value in new[]{20,50,100})samples.Notes.Add(new Note{Template="Loose",Currency="USD",Amount="$"+value,Artwork=Renderer.Png(Renderer.Template("Sample_USD_"+value+".png")),Band=value switch{20=>"#1E819E",50=>"#9E431E",_=>"#D3B819"},BandBase="#F6EDBC"});
        return MixedBlock(samples,"USD",wrapped);
    }
    public static Note Create(Project project,string template,string currency)
    {
        if(!Project.SpecialStyles.Contains(template))throw new ArgumentException("Unknown cash template.");
        if(template=="Wrapped cash"){var generic=TemplateCatalog.Create(template);generic.Currency=currency;return generic;}
        var source=project.Notes.FirstOrDefault(n=>n.Template=="Denomination"&&n.Currency==currency);
        return new Note{Template=template,Currency=currency,SourceCurrency=currency,Amount=template=="Wrapped cash"?"Wrapped":"",Layout="Front image",
            Background=currency=="MIXED"?"#383B46":source?.Background??"#245842",
            SourceName=template=="Counterfeit"?"Currency fan from imported notes":template=="Wrapped cash"?"Mixed wrapped block from currency notes":"Denomination pile from "+currency+" notes",
            Artwork=template=="Counterfeit"?Fan(project,currency):template=="Mixed loose cash"?Pile(project,currency):MixedBlock(project,currency,true)};
    }
    public static byte[] Pile(Project project,string currency)
    {
        var notes=PileSources(project,currency);var images=notes.Select(Renderer.Front).ToList();
        var seed=System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("CL.CurrencyPile.1:"+currency));
        var random=new Random(BitConverter.ToInt32(seed,0));
        // Fixed mound geometry; only the selected currency's original fronts are used.
        var placements=new List<(double X,double Y,double W,double Angle,int Note)>();
        for(int i=0;i<190;i++)
        {
            double y=55+random.NextDouble()*475;
            double halfWidth=335*Math.Sqrt(Math.Max(0,1-Math.Pow((y-325)/285,2)));
            double x=450+(random.NextDouble()*2-1)*halfWidth;
            placements.Add((x,y,95+random.NextDouble()*60,random.NextDouble()*160-80,i%images.Count));
        }
        var image=Renderer.Canvas(900,640,dc=>{
            foreach(var bill in placements.OrderBy(p=>p.Y))
            {
                var art=images[bill.Note];double w=bill.W,h=w*art.PixelHeight/art.PixelWidth*.82;
                dc.PushTransform(new TranslateTransform(bill.X,bill.Y));dc.PushTransform(new RotateTransform(bill.Angle));
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(95,4,10,6)),null,new Rect(-w/2+3,-h/2+5,w,h));
                dc.DrawImage(art,new Rect(-w/2,-h/2,w,h));
                dc.DrawRectangle(null,new Pen(new SolidColorBrush(Color.FromArgb(110,246,235,212)),1.1),new Rect(-w/2,-h/2,w,h));
                dc.Pop();dc.Pop();
            }
        });
        return Trim(image);
    }
    public static List<Note> PileSources(Project project,string currency)
    {
        var notes=project.Notes.Where(n=>(n.Template is "Denomination" or "Loose")&&n.Artwork.Length>0&&n.Currency==currency).ToList();
        if(notes.Count==0)throw new InvalidOperationException("Import denomination artwork for "+currency+" before making its loose-cash pile. A currency pile uses only that currency's notes.");
        return notes;
    }
    public static byte[] Fan(Project project,string currency)
    {
        var sources=project.Notes.Where(n=>(n.Template is "Denomination" or "Loose")&&n.Artwork.Length>0&&(currency=="MIXED"||n.Currency==currency));
        static double Value(Note n)=>double.TryParse(Regex.Replace(n.Amount,@"[^0-9.]",""),NumberStyles.Number,CultureInfo.InvariantCulture,out var value)?value:0;
        var notes=(currency=="MIXED"?sources.GroupBy(n=>n.Currency).Select(g=>g.OrderBy(Value).Last()).Take(4):sources.OrderBy(Value).TakeLast(3)).ToList();
        if(notes.Count==0)throw new InvalidOperationException("Import note artwork for "+currency+" before making its counterfeit label.");
        var images=notes.Select(Renderer.Front).ToList();
        var image=Renderer.Canvas(currency=="MIXED"?610:600,currency=="MIXED"?450:410,dc=>{
            for(int i=0;i<images.Count;i++)
            {
                var art=images[i];double scale=Math.Min(440.0/art.PixelWidth,185.0/art.PixelHeight),w=art.PixelWidth*scale,h=art.PixelHeight*scale;
                var rotated=new RotateTransform(currency=="MIXED"?-(10-i*6):-(11-11*i));
                var bounds=rotated.TransformBounds(new Rect(0,0,w,h));
                dc.PushTransform(new TranslateTransform(20+45*i-bounds.X,15+65*i-bounds.Y));dc.PushTransform(rotated);
                dc.DrawImage(art,new Rect(0,0,w,h));dc.Pop();dc.Pop();
            }
        });
        return Trim(image);
    }
    static byte[] Trim(System.Windows.Media.Imaging.BitmapSource image)
    {
        // Trim transparent margins exactly as the existing fan templates do.
        var converted=new System.Windows.Media.Imaging.FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);var pixels=new byte[image.PixelWidth*image.PixelHeight*4];converted.CopyPixels(pixels,image.PixelWidth*4,0);
        int left=image.PixelWidth,top=image.PixelHeight,right=0,bottom=0;
        for(int y=0;y<image.PixelHeight;y++)for(int x=0;x<image.PixelWidth;x++)if(pixels[(y*image.PixelWidth+x)*4+3]>0){left=Math.Min(left,x);top=Math.Min(top,y);right=Math.Max(right,x);bottom=Math.Max(bottom,y);}
        return Renderer.Png(new System.Windows.Media.Imaging.CroppedBitmap(image,new Int32Rect(left,top,right-left+1,bottom-top+1)));
    }
}
