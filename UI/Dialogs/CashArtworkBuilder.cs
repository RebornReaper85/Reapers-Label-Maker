using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace LabelMaker;
public sealed class CashArtworkBuilder : NeonWindow
{
    public Note Draft {get;}
    readonly Image preview=new(){Stretch=Stretch.Uniform};
    readonly ComboBox previewMode=new(){SelectedIndex=0,Width=205,HorizontalAlignment=HorizontalAlignment.Right};
    readonly TextBlock previewCaption=new(){FontSize=11,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,0),Foreground=Renderer.Brush("#B8C1B4")};
    public bool GameView{get=>previewMode.SelectedIndex==1;set=>previewMode.SelectedIndex=value?1:0;}
    public Image PreviewImage=>preview;
    readonly ComboBox blockArtwork=new();
    public bool WrappedBlock {get=>Draft.BlockArtwork=="Wrapped";set{Draft.BlockArtwork=value?"Wrapped":"Native";blockArtwork.SelectedIndex=value?1:0;}}
    readonly StackPanel bands=new();
    readonly byte[] atlas;
    readonly bool standardAtlas;
    string textureDirectory;
    readonly Action<string>? folderChanged;
    public CashArtworkBuilder(Note source,byte[] front,byte[] original,string style,string textureDirectory="",Action<string>? folderChanged=null,bool useAtlasBands=true)
    {
        Title="Build cash artwork";Width=1040;Height=780;MinWidth=900;MinHeight=650;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        this.textureDirectory=textureDirectory;this.folderChanged=folderChanged;
        Draft=source.Duplicate();Draft.BuilderSource=front;Draft.BuilderStyle=style;Draft.Template=source.Template is "Bundled cash" or "Wrapped cash"?(style=="Bundled"?"Bundled cash":"Wrapped cash"):style;
        atlas=original;var image=Renderer.Decode(original);standardAtlas=image.PixelWidth>=512&&Math.Abs(image.PixelWidth/(double)image.PixelHeight-1)<.03;
        var root=new Grid{Margin=new Thickness(22,8,22,22)};
        root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition());root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var heading=new StackPanel();heading.Children.Add(new TextBlock{Text="Cash artwork builder",FontSize=25,FontWeight=FontWeights.Bold});heading.Children.Add(new TextBlock{Text="Choose printed band textures or solid colours. Review the result before building.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,14)});root.Children.Add(heading);
        var body=new Grid();body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(400)});body.ColumnDefinitions.Add(new ColumnDefinition());
        var editor=new StackPanel();
        if(style=="Wrapped"&&Draft.Template!="Wrapped cash")
        {
            editor.Children.Add(new TextBlock{Text="Block artwork",FontSize=18,FontWeight=FontWeights.SemiBold,Margin=new Thickness(4,0,0,8)});
            blockArtwork.Items.Add("Loose");blockArtwork.Items.Add("Fine stretch film");blockArtwork.SelectedIndex=WrappedBlock?1:0;
            blockArtwork.Margin=new Thickness(0,0,0,12);blockArtwork.SelectionChanged+=(_,_)=>{Draft.BlockArtwork=blockArtwork.SelectedIndex==1?"Wrapped":"Native";UpdatePreview();};editor.Children.Add(blockArtwork);
        }
        var automatic=new Button{Content="Use both bands from this note atlas",IsEnabled=standardAtlas};automatic.Click+=(_,_)=>UseAtlas();editor.Children.Add(automatic);
        editor.Children.Add(new TextBlock{Text=standardAtlas?"The stripe and centre are selected automatically from your note atlas.":"For prepared note fronts, choose a separate atlas or band image below.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4,8,4,12),Foreground=Renderer.Brush("#B8C1B4")});editor.Children.Add(bands);
        body.Children.Add(new ScrollViewer{Content=editor,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        var previewArea=new Grid{Margin=new Thickness(20,0,0,0)};previewArea.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});previewArea.RowDefinitions.Add(new RowDefinition());previewArea.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        previewMode.Items.Add("Live preview");previewMode.Items.Add("Game view · 256 × 256");previewMode.SelectedIndex=0;previewMode.SelectionChanged+=(_,_)=>RenderLabelPreview();previewArea.Children.Add(previewMode);Grid.SetRow(preview,1);previewArea.Children.Add(preview);Grid.SetRow(previewCaption,2);previewArea.Children.Add(previewCaption);
        Grid.SetColumn(previewArea,1);body.Children.Add(previewArea);Grid.SetRow(body,1);root.Children.Add(body);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,14,0,0)};actions.Children.Add(new Button{Content="Cancel",IsCancel=true});var build=new Button{Content="Build artwork",IsDefault=true};build.Click+=(_,_)=>{BandBuilder.Rebuild(Draft);DialogResult=true;};actions.Children.Add(build);Grid.SetRow(actions,2);root.Children.Add(actions);Content=root;
        if(standardAtlas&&useAtlasBands)UseAtlas();else Refresh();
        Loaded+=(_,_)=>RenderLabelPreview();DpiChanged+=(_,_)=>RenderLabelPreview();
    }
    public void UseAtlas()
    {
        if(!standardAtlas)return;
        foreach(var centre in new[]{false,true})
        {
            var review=new ArtworkImport(atlas,false,"Note atlas",band:true,bandCentre:centre);SetTexture(centre,review.SelectedArtwork());
        }
        Refresh();
    }
    public void SetTexture(bool centre,byte[] bytes)
    {
        var image=Renderer.Decode(bytes);int rotation=image.PixelWidth>image.PixelHeight?90:0;
        if(centre){Draft.BandBaseTexture=bytes;Draft.BandBaseTextureRotation=rotation;}else{Draft.BandTexture=bytes;Draft.BandTextureRotation=rotation;}
    }
    public void UseColour(bool centre){if(centre)Draft.BandBaseTexture=[];else Draft.BandTexture=[];Refresh();}
    void Choose(bool centre)
    {
        var file=new OpenFileDialog{Title="Choose a note atlas or band texture",InitialDirectory=ProjectDirectories.Existing(textureDirectory),Filter="Texture images|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff|All files|*.*"};if(file.ShowDialog(this)!=true)return;
        textureDirectory=Path.GetDirectoryName(file.FileName)??textureDirectory;folderChanged?.Invoke(textureDirectory);
        try{var review=new ArtworkImport(File.ReadAllBytes(file.FileName),false,Path.GetFileName(file.FileName),band:true,bandCentre:centre){Owner=this};if(review.ShowDialog()==true&&review.Result!=null){SetTexture(centre,review.Result);Refresh();}}catch(Exception ex){MessageBox.Show(this,ex.Message,"Band texture");}
    }
    public void Refresh()
    {
        bands.Children.Clear();
        foreach(var centre in new[]{false,true})
        {
            var bytes=centre?Draft.BandBaseTexture:Draft.BandTexture;bool textured=bytes.Length>0;
            bands.Children.Add(new TextBlock{Text=centre?"Band centre":"Band stripe",FontSize=18,FontWeight=FontWeights.SemiBold,Margin=new Thickness(4,10,0,8)});
            if(textured)bands.Children.Add(new Image{Source=Renderer.Decode(bytes),Height=48,Stretch=Stretch.Uniform,Margin=new Thickness(4,0,4,6)});
            bands.Children.Add(new TextBlock{Text=textured?"Printed texture · Rotation "+(centre?Draft.BandBaseTextureRotation:Draft.BandTextureRotation)+"°":"Solid colour",Margin=new Thickness(4,0,0,6)});
            var choose=new Button{Content=centre?"Choose centre texture…":"Choose stripe texture…"};choose.Click+=(_,_)=>Choose(centre);bands.Children.Add(choose);
            if(textured)
            {
                var row=new StackPanel{Orientation=Orientation.Horizontal};var rotate=new Button{Content="Rotate 90°"};rotate.Click+=(_,_)=>{if(centre)Draft.BandBaseTextureRotation=(Draft.BandBaseTextureRotation+90)%360;else Draft.BandTextureRotation=(Draft.BandTextureRotation+90)%360;Refresh();};row.Children.Add(rotate);var solid=new Button{Content="Use colour"};solid.Click+=(_,_)=>UseColour(centre);row.Children.Add(solid);bands.Children.Add(row);
            }
            else
            {
                var row=new DockPanel();var pick=new Button{Content="Colour picker"};DockPanel.SetDock(pick,Dock.Right);row.Children.Add(pick);var hex=new TextBox{Text=centre?Draft.BandBase:Draft.Band,VerticalContentAlignment=VerticalAlignment.Center};row.Children.Add(hex);
                hex.TextChanged+=(_,_)=>{try{Renderer.Colour(hex.Text);if(centre)Draft.BandBase=hex.Text;else Draft.Band=hex.Text;UpdatePreview();}catch{}};
                hex.LostFocus+=(_,_)=>hex.Text=centre?Draft.BandBase:Draft.Band;
                pick.Click+=(_,_)=>{var picker=new ColourPicker(centre?Draft.BandBase:Draft.Band){Owner=this};if(picker.ShowDialog()==true)hex.Text=picker.SelectedHex;};bands.Children.Add(row);
            }
        }
        UpdatePreview();
    }
    void UpdatePreview(){BandBuilder.Rebuild(Draft);RenderLabelPreview();}
    void RenderLabelPreview(){PreviewDisplay.Apply(preview,GameView);preview.Source=Renderer.Label(Draft,Draft.Template,size:GameView?256:512);previewCaption.Text=GameView?PreviewDisplay.ActualCaption:PreviewDisplay.LiveCaption;}
}
