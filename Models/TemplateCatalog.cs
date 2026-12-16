using System.Windows.Media.Imaging;

namespace LabelMaker;
public sealed record LabelTemplate(string Key,string Name,string Category,string Description,string Asset,string Footer,
    double ArtWidth,double ArtHeight,double ArtTop,string Currency="USD",string Amount="",bool Banknote=false)
{
    public BitmapSource Thumbnail=>NativeCoin.Options(Key).Length>0||Key is "Bundled" or "Bundled cash" or "Wrapped" or "Wrapped cash"?Renderer.Label(TemplateCatalog.Create(Key),Key,size:256):Renderer.Template("Reference_"+Asset+".png");
    public bool HasFooter=>Footer is "Amount" or "Text";
}
public static class TemplateCatalog
{
    public static readonly LabelTemplate[] All=[
        new("Loose","Single banknote","Cash","Note front with a denomination.","Loose","Amount",318,136,180,Amount:"$100",Banknote:true),
        new("Cash fan","Banknote fan","Cash","Mixed denominations of one currency.","CashFan","None",330,226,188),
        new("Bundled","Bundled banknotes","Cash","A banknote bundle with a denomination.","Bundled","Amount",330,145,170,Amount:"$100",Banknote:true),
        new("Wrapped","Cash block — denomination","Cash","One denomination as a loose block or a block wrapped in fine stretch film.","Wrapped","Amount",300,190,170,Amount:"$100",Banknote:true),
        new("Bundled cash","Generic bundled cash","Cash","Fanned bundles or a rectangular block using one currency's denominations.","BundledCash","Text",330,205,173,Amount:"Mixed Bundles"),
        new("Wrapped cash","Generic wrapped cash","Cash","Clear film over a mixed cash block or opaque wrapping with editable bands.","WrappedCash","Text",330,205,173,Amount:"Wrapped"),
        new("Mixed loose cash","Loose cash pile","Cash","A pile using your currency's artwork.","CashPile","None",330,226,188,Currency:"MIXED"),
        new("Counterfeit","Counterfeit cash","Cash","Your artwork with the official red stamp.","Counterfeit","Stamp",330,225,190),
        new("Coin","Single coin","Coins","Coin artwork with a denomination.","Coin","Amount",168,145,164,Amount:"$1"),
        new("Coin rolls","Coin rolls — denomination","Coins","Roll artwork with a denomination.","CoinRolls","Amount",300,190,170,Amount:"$1"),
        new("Generic coin rolls","Generic coin rolls","Coins","Currency-wide rolls without an amount.","GenericRolls","None",268,245,164),
        new("Wrapped coin block","Wrapped coin block","Coins","Wrapped coins with a denomination.","CoinBlock","Amount",300,190,170,Amount:"$1"),
        new("Mixed coins","Mixed-denomination coins","Coins","A coin group with Mixed text.","MixedCoins","Text",315,192,173,Amount:"Mixed"),
        new("Wrapped coins","Generic wrapped coins","Coins","Currency-wide block with Wrapped text.","WrappedCoins","Text",315,192,173,Amount:"Wrapped"),
        new("Loose coin pile","Loose coin pile","Coins","Supply a pile of your currency's coins.","CoinPile","None",330,226,188,Currency:"MIXED"),
        new("Marked","Marked label","Marked","Mark artwork with MARKED text.","Marked","Text",224,182,184,Currency:"POLICE",Amount:"MARKED")
    ];
    public static LabelTemplate Get(string key)=>All.FirstOrDefault(t=>t.Key==key)??throw new ArgumentException("Unknown label template: "+key);
    public static Note Create(string key)
    {
        var t=Get(key);
        var artworkAsset=key=="Bundled"?"BundledCash":t.Asset;
        var note=new Note{Template=key,Currency=t.Currency,Amount=t.Amount,FinishedArtwork=true,
            Background=t.Category=="Marked"?"#30343C":t.Currency=="MIXED"?"#383B46":"#245842",SourceName="Included CL artwork · "+t.Currency,ArtworkCurrency=t.Currency};
        if(NativeCoin.Match(note) is { } coin)coin.Apply(note);
        else note.Artwork=Renderer.Png(Renderer.Template("Art_"+artworkAsset+".png"));
        BandBuilder.AttachDefault(note);
        if(key=="Bundled cash")
        {
            note.Artwork=CashTemplates.SampleBundleBlock();
            note.BundleLayout="Block";
        }
        if(key=="Wrapped")BandBuilder.Rebuild(note);
        if(key=="Wrapped cash"){BandBuilder.ResetBands(note);BandBuilder.Rebuild(note);}
        return note;
    }
}
