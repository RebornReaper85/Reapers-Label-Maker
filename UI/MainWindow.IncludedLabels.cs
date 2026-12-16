using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace LabelMaker;

public partial class MainWindow
{
    const int IncludedHeight = 60;
    sealed record IncludedRow(Note Note, string Style, Image Image);
    readonly List<IncludedRow> includedRows = [];
    readonly Dictionary<(string Currency,string Digest),string> includedAmounts = [];
    bool previewPending;

    void EnableIncludedPreviews()
    {
        SetScroll.ScrollChanged += (_,e) =>
        {
            if (e.OriginalSource==SetScroll) QueueIncludedPreviews();
        };
        SetNotes.IsVisibleChanged += (_,_) =>
        {
            if (SetNotes.IsVisible)
            {
                LoadSet();
                QueueIncludedPreviews();
            }
        };
    }

    void PrepareIncludedRows()
    {
        includedRows.Clear();
        includedAmounts.Clear();
        foreach (var n in project.Notes)
        {
            if (n.Template is not ("Bundled" or "Loose" or "Denomination" or "Wrapped") ||
                n.Template=="Wrapped" && n.BlockArtwork=="Wrapped" || !n.Amount.Any(char.IsDigit)) continue;
            var bytes=n.BuilderSource.Length>0?n.BuilderSource:n.Artwork;
            if (bytes.Length==0) continue;
            var key=(n.Currency,LabelChanges.Digest(bytes));
            if (includedAmounts.TryGetValue(key,out var amount) && amount!=n.Amount)
                includedAmounts[key]="";
            else includedAmounts[key]=n.Amount;
        }
    }

    string IncludedTitle(Note n,string style,int index)
    {
        if (n.IsCustom) return n.Display;
        string code=n.Currency;
        var amount=n.Amount;
        if (style=="Wrapped" && !amount.Any(char.IsDigit) && n.BuilderSource.Length>0)
            amount=includedAmounts.GetValueOrDefault((code,LabelChanges.Digest(n.BuilderSource)),"");
        string value=string.IsNullOrWhiteSpace(amount)?code:code+" "+amount;
        string block=n.BlockArtwork=="Wrapped"?"Wrapped block":"Loose block";
        return style switch
        {
            "Bundled cash" when n.BundleLayout=="Fan"=>code+" · Mixed bundle fan",
            "Bundled cash" when n.BundleLayout=="Block"=>code+" · Mixed rectangular block",
            "Bundled cash"=>code+" · Mixed bundles #"+index,
            "Wrapped cash"=>code+" · Mixed wrapped block",
            "Wrapped" when !amount.Any(char.IsDigit)=>code+" · "+block+" #"+index,
            "Wrapped"=>value+" · "+block,
            "Loose"=>value+" · Single banknote",
            "Bundled"=>value+" · Banknote bundle",
            "Coin"=>value+" · Single coin",
            "Coin rolls"=>value+" · Coin rolls",
            "Wrapped coin block"=>value+" · Wrapped coin block",
            _=>n.Display
        };
    }

    CheckBox IncludedBox(Note note,ShopSet set)
    {
        string style=Project.StyleFor(note,set);
        int index=includedRows.Count+1;
        var image=new Image{Width=56,Height=56,Margin=new Thickness(6,0,10,0)};
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
        var title=new TextBlock{Text=IncludedTitle(note,style,index),TextWrapping=TextWrapping.Wrap,
            FontSize=13,MaxHeight=54,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
        var content=new DockPanel();
        content.Children.Add(image);
        content.Children.Add(title);
        var box=new CheckBox{Content=content,IsChecked=set.NoteIds.Contains(note.Id),Height=IncludedHeight,
            Margin=new Thickness(5,0,0,0),VerticalContentAlignment=VerticalAlignment.Center,HorizontalContentAlignment=HorizontalAlignment.Stretch};
        AutomationProperties.SetName(box,title.Text);
        var row=new IncludedRow(note,style,image);
        includedRows.Add(row);
        box.ToolTip=new ToolTip();
        box.ToolTipOpening+=(_,_)=>{
            RenderIncluded(row);
            var preview=new StackPanel();
            if(image.Source!=null)preview.Children.Add(new Image{Source=image.Source,Width=224,Height=224});
            if(image.Tag is string reason)preview.Children.Add(new TextBlock{Text=reason,MaxWidth=250,TextWrapping=TextWrapping.Wrap});
            preview.Children.Add(new TextBlock{Text=title.Text,MaxWidth=250,TextWrapping=TextWrapping.Wrap,HorizontalAlignment=HorizontalAlignment.Center});
            ((ToolTip)box.ToolTip).Content=preview;
        };
        return box;
    }

    static void RenderIncluded(IncludedRow row)
    {
        if(row.Image.Source!=null||row.Image.Tag!=null)return;
        try { row.Image.Source=Renderer.Label(row.Note,row.Style,size:256); }
        catch(Exception ex) { row.Image.Tag=ex.Message;row.Image.Opacity=0; }
    }

    void QueueIncludedPreviews()
    {
        if(previewPending||!SetNotes.IsVisible||includedRows.Count==0)return;
        previewPending=true;
        Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>
        {
            previewPending=false;
            if(!SetNotes.IsVisible||!SetNotes.IsArrangeValid)return;
            var y=-SetNotes.TranslatePoint(new Point(),SetScroll).Y;
            int start=Math.Max(0,(int)Math.Floor(y/IncludedHeight)-1);
            int end=Math.Min(includedRows.Count,(int)Math.Ceiling((y+SetScroll.ActualHeight)/IncludedHeight)+1);
            for(int i=start;i<end;i++)
            {
                var row=includedRows[i];
                if(row.Image.Source!=null||row.Image.Tag!=null)continue;
                RenderIncluded(row);
                QueueIncludedPreviews();
                break;
            }
        }));
    }
}
