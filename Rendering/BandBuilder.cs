namespace LabelMaker;
public static class BandBuilder
{
    public static bool Supports(string style)=>style is "Bundled" or "Wrapped" or "Wrapped cash";
    public static void ResetBands(Note note)
    {
        note.Band=note.Template=="Wrapped cash"?"#AEB4B8":"#E0BC43";
        note.BandBase=note.Template=="Wrapped cash"?"#FFFFFF":"#F3E7C8";
        note.BandTexture=[];note.BandBaseTexture=[];
        note.BandTextureRotation=note.BandBaseTextureRotation=90;
    }
    public static void AttachDefault(Note note)
    {
        if(note.Template=="Wrapped cash")return;
        if(note.BuilderSource.Length>0||!Supports(note.Template)||!note.SourceName.StartsWith("Included CL artwork")||note.ArtworkCurrency!="USD")return;
        note.BuilderSource=Renderer.Png(Renderer.Template("Art_Loose.png"));note.BuilderStyle=note.Template is "Bundled" or "Bundled cash"?"Bundled":"Wrapped";ResetBands(note);
    }
    public static void Rebuild(Note note)
    {
        if(note.Template=="Wrapped cash")
        {
            note.Artwork=Renderer.Png(CashBlockRenderer.GenericWrapped(note));note.BuilderSource=[];note.BuilderStyle="GenericWrapped";note.FinishedArtwork=true;note.Layout="Front image";return;
        }
        if(note.BuilderSource.Length==0||note.BuilderStyle is not ("Bundled" or "Wrapped"))throw new InvalidOperationException("Build the cash artwork from a note once to enable editable bands.");
        var source=new Note{Artwork=note.BuilderSource,Layout="Front image",Band=note.Band,BandBase=note.BandBase,BandTexture=note.BandTexture,BandBaseTexture=note.BandBaseTexture,BandTextureRotation=note.BandTextureRotation,BandBaseTextureRotation=note.BandBaseTextureRotation};
        source.BlockArtwork=note.BlockArtwork;
        note.Artwork=Renderer.Png(Renderer.Art(source,note.BuilderStyle));note.FinishedArtwork=true;note.Layout="Front image";
    }
}
