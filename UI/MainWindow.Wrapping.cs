using System.Windows;

namespace LabelMaker;

public partial class MainWindow
{
    sealed record WrapSource(string Title, string Currency, Note? Block)
    {
        public override string ToString()=>Title;
    }

    void LoadWrapChoices(Note note, List<string> currencies)
    {
        var choices = project.Notes.Select((n,i)=>(n,i))
            .Where(x=>x.n.Template=="Bundled cash" && x.n.BundleLayout=="Block" && x.n.Artwork.Length>0)
            .Select(x=>new WrapSource($"{x.n.Currency} · {x.n.Amount} (label {x.i+1})",x.n.Currency,x.n))
            .Concat(currencies.Select(code=>new WrapSource(code+" · Denominations",code,null)))
            .ToList();
        WrapChoice.ItemsSource=choices;
        WrapChoice.SelectedItem=choices.FirstOrDefault(c=>c.Currency==note.Currency &&
            note.BuilderStyle=="MixedFilm" && c.Block?.Id==note.WrapSourceId)
            ??choices.FirstOrDefault(c=>c.Currency==note.Currency)??choices.FirstOrDefault();
        ClearWrapButton.IsEnabled=choices.Count>0;
    }

    void ChangeBlockFinish(object sender, RoutedEventArgs e)
    {
        if(Current is not {Template:"Wrapped",BuilderSource.Length:>0} note)return;
        try
        {
            var draft=note.Duplicate();
            draft.BlockArtwork=sender==FineBlockButton?"Wrapped":"Native";
            draft.BuilderStyle="Wrapped";
            BandBuilder.Rebuild(draft);
            note.Artwork=draft.Artwork;
            note.BlockArtwork=draft.BlockArtwork;
            note.BuilderStyle=draft.BuilderStyle;
            note.FinishedArtwork=true;
            note.Layout="Front image";
            note.SourceName=(note.BlockArtwork=="Wrapped"?"Fine stretch film":"Loose block")+" · "+note.Currency;
            MarkDirty();LoadLabel();
        }
        catch(Exception ex){Error(ex);}
    }

    void ApplyClearWrap(object sender, RoutedEventArgs e)
    {
        if(Current is not {Template:"Wrapped cash"} note || WrapChoice.SelectedItem is not WrapSource choice)return;
        try
        {
            var code=choice.Currency;
            var block=choice.Block;
            var sources=block==null?NativeNoteLibrary.WithFallback(project,code):project;
            var artwork=block==null?CashTemplates.MixedBlock(sources,code,true)
                :Renderer.Png(CashBlockRenderer.WrapExisting(block));
            if(note.Currency!=code)
                note.Background=block?.Background??CashTemplates.BundleSources(sources,code).First().Background;
            note.Currency=note.SourceCurrency=note.ArtworkCurrency=code;
            note.Artwork=artwork;
            note.BuilderStyle="MixedFilm";
            note.WrapSourceId=block?.Id;
            note.BuilderSource=[];
            note.FinishedArtwork=true;
            note.Layout="Front image";
            note.SourceName="Fine stretch film · "+code+" · "+(block?.Amount??"Denominations");
            MarkDirty();LoadLabel();RefreshLists();
        }
        catch(Exception ex){Error(ex);}
    }

    void ApplyOpaqueWrap(object sender, RoutedEventArgs e)
    {
        if(Current is not {Template:"Wrapped cash"} note)return;
        try
        {
            BandBuilder.Rebuild(note);
            note.WrapSourceId=null;
            note.SourceCurrency="";
            note.ArtworkCurrency=note.Currency;
            note.SourceName="Opaque wrapping";
            MarkDirty();LoadLabel();RefreshLists();
        }
        catch(Exception ex){Error(ex);}
    }
}
