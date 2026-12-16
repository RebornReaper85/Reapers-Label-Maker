namespace LabelMaker;

public sealed record NativeCoin(string Code,string Key,string Amount)
{
    public string Display=>Code+" · "+(Key==""?"All denominations":Amount);

    static readonly NativeCoin[] Coins=[
        new("USD","C10","10¢"),new("USD","C25","25¢"),new("USD","C50","50¢"),new("USD","1","$1"),
        new("GBP","C20","20p"),new("GBP","C50","50p"),new("GBP","1","£1"),new("GBP","2","£2"),
        new("EUR","C20","20¢"),new("EUR","C50","50¢"),new("EUR","1","€1"),new("EUR","2","€2"),
        new("JPY","10","¥10"),new("JPY","50","¥50"),new("JPY","100","¥100"),new("JPY","500","¥500")
    ];
    static readonly NativeCoin[] Groups=Coins.Select(c=>c.Code).Distinct().Select(code=>new NativeCoin(code,"","")).ToArray();

    public static NativeCoin[] Options(string template)=>template switch
    {
        "Coin" or "Coin rolls" or "Wrapped coin block"=>Coins,
        "Generic coin rolls"=>Groups,
        _=>[]
    };

    public static NativeCoin? Match(Note note)
    {
        var code=note.Currency=="YEN"?"JPY":note.Currency;
        return Options(note.Template).FirstOrDefault(c=>c.Code==code&&(c.Key==""||c.Amount==note.Amount));
    }

    public bool HasPaperChoice(string template)=>Code=="GBP" && template is "Coin rolls" or "Generic coin rolls" or "Wrapped coin block";
    public const string OriginalPaper=" · Original GBP paper";

    public void Apply(Note note,bool correctedPaper=true)
    {
        var asset=note.Template switch
        {
            "Coin"=>"Face_",
            "Coin rolls"=>"Roll_",
            "Wrapped coin block"=>"Block_",
            "Generic coin rolls"=>"Rolls_",
            _=>throw new ArgumentException("Select a coin template.")
        };
        bool paper=HasPaperChoice(note.Template);
        if(paper&&correctedPaper)asset="Corrected_"+asset;
        note.Artwork=Renderer.Png(Renderer.Template(asset+Code+(Key==""?"":"_"+Key)+".png"));
        note.Currency=note.ArtworkCurrency=Code;
        note.Amount=Amount;
        note.Layout="Front image";
        note.FinishedArtwork=true;
        note.SourceName="Native coins · "+Display+(paper?(correctedPaper?" · Corrected GBP paper":OriginalPaper):"");
    }
}
