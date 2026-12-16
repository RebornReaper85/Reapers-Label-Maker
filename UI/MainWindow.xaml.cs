using Microsoft.Win32;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace LabelMaker;
public partial class MainWindow : NeonWindow
{
    Project project=new();string? projectPath,lastExport;bool loading=true,dirty;
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(260)};
    Note? Current=>NotesList.SelectedItems.Count==1?NotesList.SelectedItem as Note:null;
    ShopSet? CurrentSet=>SetsList.SelectedItem as ShopSet;
    string PreviewStyle=>Current?.Template=="Denomination"?StyleChoice.SelectedItem as string??"Loose":Current?.Template??"Loose";
    public MainWindow()
    {
        InitializeComponent();StyleChoice.ItemsSource=Project.DenominationStyles;StyleChoice.SelectedIndex=0;
        RulersOverlay.Preview=MainPreview;
        MainPreview.SizeChanged+=(_,_)=>RulersOverlay.InvalidateVisual();
        CustomEditor.CreateRequested+=AddCustomLabel;
        CustomEditor.Changed+=CustomLabelChanged;
        CustomEditor.Failed+=Error;
        CustomEditor.ImageDirectory=()=>project.TextureDirectory;
        CustomEditor.ImageImported+=RememberTextureFile;
        Loaded+=(_,_)=>ApplyPreviewDisplay();DpiChanged+=(_,_)=>ApplyPreviewDisplay();
        NotesList.InputBindings.Add(new KeyBinding(ApplicationCommands.Copy,new KeyGesture(Key.C,ModifierKeys.Control)));
        NotesList.InputBindings.Add(new KeyBinding(ApplicationCommands.Paste,new KeyGesture(Key.V,ModifierKeys.Control)));
        NotesList.CommandBindings.Add(new CommandBinding(ApplicationCommands.Copy,CopyLabel,(_,e)=>{e.CanExecute=Current!=null;e.Handled=true;}));
        NotesList.CommandBindings.Add(new CommandBinding(ApplicationCommands.Paste,PasteLabel,(_,e)=>{e.CanExecute=true;e.Handled=true;}));
        EnableLabelReordering();
        EnableIncludedPreviews();
        foreach(var colour in Renderer.Presets){var b=new Button{Width=40,Height=30,Background=Renderer.Brush(colour),Padding=new Thickness(0),ToolTip=colour};b.Click+=(_,_)=>ApplyBackgroundColour(colour);Swatches.Children.Add(b);}
        timer.Tick+=(_,_)=>{timer.Stop();RenderPreview();};LoadControls();dirty=false;
    }
    void LoadControls()
    {
        loading=true;GroupOnSave.IsChecked=project.GroupOnSave;ProjectName.Text=project.Name;AuthorText.Text=project.Author;LoadCurrencyRequirements();
        NotesList.ItemsSource=null;NotesList.ItemsSource=project.Notes;SetsList.ItemsSource=null;SetsList.ItemsSource=project.Sets;
        loading=false;NotesList.SelectedIndex=project.Notes.Count>0?0:-1;SetsList.SelectedIndex=project.Sets.Count>0?0:-1;LoadLabel();LoadSet();RefreshCounts();UpdateLastBackgroundSwatch();
    }
    void RefreshCounts()=>CountLabel.Text=$"{project.Notes.Count} entries · {project.Sets.Sum(s=>s.NoteIds.Count)} designs";
    void RefreshLists(){NotesList.Items.Refresh();SetsList.Items.Refresh();RefreshCounts();}
    void MarkDirty()
    {
        if(Current is { } note)note.Changes.Update(note);
        dirty=true;
        UnsavedHint.Visibility=Visibility.Visible;
        Title=AppInfo.Title+" · "+project.Name+" *";
    }
    void AcceptProject()
    {
        foreach(var note in project.Notes)note.Changes.Accept(note);
        dirty=false;
        UnsavedHint.Visibility=Visibility.Collapsed;
        Title=AppInfo.Title+" · "+project.Name;
    }
    void UpdateLastBackgroundSwatch()
    {
        try{LastUsedColourButton.Background=Renderer.Brush(project.LastBackgroundColour);LastUsedColourButton.IsEnabled=true;LastUsedColourButton.ToolTip="Last used colour · "+project.LastBackgroundColour;}
        catch(ArgumentException){LastUsedColourButton.Background=Renderer.Brush("#1C2228");LastUsedColourButton.IsEnabled=false;LastUsedColourButton.ToolTip="Last used colour · Choose a background colour first";}
    }
    void RememberBackgroundColour(string colour)
    {
        Renderer.Colour(colour);colour=colour.ToUpperInvariant();if(project.LastBackgroundColour==colour)return;project.LastBackgroundColour=colour;UpdateLastBackgroundSwatch();MarkDirty();
    }
    void ApplyBackgroundColour(string colour){if(Current==null)return;BackgroundText.Text=colour;RememberBackgroundColour(colour);}
    void ReuseLastBackground(object sender,RoutedEventArgs e){if(LastUsedColourButton.IsEnabled)ApplyBackgroundColour(project.LastBackgroundColour);}
    void RememberTextureDirectory(string directory){if(project.TextureDirectory==directory)return;project.TextureDirectory=directory;MarkDirty();}
    void RememberTextureFile(string file)=>RememberTextureDirectory(Path.GetDirectoryName(file)??"");
    void RememberExportDirectory(string directory){if(project.ExportDirectory==directory)return;project.ExportDirectory=directory;MarkDirty();}
    void NoteSelected(object sender,SelectionChangedEventArgs e){if(!loading)LoadLabel();}
    void LoadLabel()
    {
        loading=true;var n=Current;var template=n!=null&&!n.IsCustom;
        RemoveLabelButton.IsEnabled=n!=null;
        CopyLabelButton.IsEnabled=n!=null;Editor.IsEnabled=template;EditorScroll.Visibility=template?Visibility.Visible:Visibility.Collapsed;EmptyEditor.Visibility=template?Visibility.Collapsed:Visibility.Visible;
        EmptyEditor.Text=n?.IsCustom==true?"Edit this design in Custom labels.":"Choose a label template first.\n\nIts artwork, text and colour controls will appear here.";
        if(NotesList.SelectedItems.Count>1)
            EmptyEditor.Text="Drag any selected label to move the group. Ctrl+click to add or remove labels, or Shift+click to select a range. Click one label to edit it.";
        LoadCustomLabel(n);
        if(n!=null&&!n.IsCustom)
        {
            BandBuilder.AttachDefault(n);
            var spec=TemplateCatalog.Get(PreviewStyle);TemplateTitle.Text=spec.Name;TemplateInfo.Text=spec.Description;
            LegacyPanel.Visibility=n.Template=="Denomination"?Visibility.Visible:Visibility.Collapsed;
            CurrencyText.Text=n.Currency;AmountText.Text=n.Amount;BackgroundText.Text=n.Background;BackgroundSample.Background=Renderer.Brush(n.Background);
            FooterPanel.Visibility=spec.HasFooter?Visibility.Visible:Visibility.Collapsed;FooterLabel.Text=spec.Footer=="Amount"?"Denomination text":"Bottom text";
            SymbolButton.Visibility=spec.Footer=="Amount"?Visibility.Visible:Visibility.Collapsed;
            BandPanel.Visibility=BandBuilder.Supports(PreviewStyle)&&n.BuilderStyle!="MixedFilm"?Visibility.Visible:Visibility.Collapsed;
            BandText.Text=n.Band;BandBaseText.Text=n.BandBase;BandSample.Background=Renderer.Brush(n.Band);BandBaseSample.Background=Renderer.Brush(n.BandBase);
            BandInputs.IsEnabled=n.Template is "Denomination" or "Wrapped cash"||n.BuilderSource.Length>0;
            BandHint.Text=n.Template=="Wrapped cash"?"Each bundle has its own band beneath the opaque wrapping. No denomination artwork is needed.":BandInputs.IsEnabled?"Changes update the artwork directly. The source note is kept with the project and copied labels.":"This is a finished image. Use Build cash artwork from a note once to enable editable band colours.";
            StripeSolidRow.IsEnabled=n.BandTexture.Length==0;CentreSolidRow.IsEnabled=n.BandBaseTexture.Length==0;
            StripeTexturePreview.Source=n.BandTexture.Length>0?Renderer.Decode(n.BandTexture):null;StripeTexturePreview.Visibility=n.BandTexture.Length>0?Visibility.Visible:Visibility.Collapsed;
            CentreTexturePreview.Source=n.BandBaseTexture.Length>0?Renderer.Decode(n.BandBaseTexture):null;CentreTexturePreview.Visibility=n.BandBaseTexture.Length>0?Visibility.Visible:Visibility.Collapsed;
            RotateStripeButton.IsEnabled=ClearStripeButton.IsEnabled=n.BandTexture.Length>0;RotateCentreButton.IsEnabled=ClearCentreButton.IsEnabled=n.BandBaseTexture.Length>0;
            StripeTextureInfo.Text=n.BandTexture.Length>0?"Printed texture active · Rotation "+n.BandTextureRotation+"°":"Solid colour. Choose a texture to preserve printed lines.";
            CentreTextureInfo.Text=n.BandBaseTexture.Length>0?"Printed texture active · Rotation "+n.BandBaseTextureRotation+"°":"Solid colour. A separate centre pattern is optional.";
            SourceLabel.Text=n.SourceName;
            var coins=NativeCoin.Options(n.Template);
            NativeCoinPanel.Visibility=coins.Length>0?Visibility.Visible:Visibility.Collapsed;
            CorrectedPaper.IsChecked=!n.SourceName.EndsWith(NativeCoin.OriginalPaper,StringComparison.Ordinal);
            NativeCoinChoice.ItemsSource=coins;
            NativeCoinChoice.SelectedItem=NativeCoin.Match(n)??coins.FirstOrDefault(c=>c.Code==n.Currency)??coins.FirstOrDefault();
            ProjectArtworkButton.Visibility=PreviewStyle=="Loose"?Visibility.Visible:Visibility.Collapsed;
            CashBuildButton.Visibility=PreviewStyle is "Bundled" or "Wrapped"?Visibility.Visible:Visibility.Collapsed;
            GeneratedPanel.Visibility=PreviewStyle is "Cash fan" or "Bundled cash" or "Counterfeit" or "Mixed loose cash"?Visibility.Visible:Visibility.Collapsed;
            BundleLayoutPanel.Visibility=PreviewStyle=="Bundled cash"?Visibility.Visible:Visibility.Collapsed;
            BundleLayoutChoice.SelectedValue=n.BundleLayout;
            if(BundleLayoutChoice.SelectedIndex<0)BundleLayoutChoice.SelectedIndex=0;
            var currencies=project.Notes.Where(row=>row.Template is "Denomination" or "Loose"||((PreviewStyle is "Bundled cash" or "Wrapped cash")&&row.Template=="Bundled")).Select(row=>row.Currency).Concat(NativeNoteLibrary.Notes.Select(row=>row.Currency)).Distinct().ToList();
            BlockFinishPanel.Visibility=n.Template=="Wrapped"&&n.BuilderSource.Length>0?Visibility.Visible:Visibility.Collapsed;
            WrapPanel.Visibility=PreviewStyle=="Wrapped cash"?Visibility.Visible:Visibility.Collapsed;
            if(PreviewStyle=="Wrapped cash")LoadWrapChoices(n,currencies);
            SourceCurrencyChoice.ItemsSource=currencies;SourceCurrencyChoice.SelectedItem=currencies.Contains(n.SourceCurrency)?n.SourceCurrency:currencies.Contains(n.Currency)?n.Currency:currencies.FirstOrDefault();
            GenerateButton.IsEnabled=currencies.Count>0&&(PreviewStyle!="Bundled cash"||BundleLayoutChoice.SelectedValue is string);
            ArtworkHint.Text=ArtworkMessage(n,spec);
        }
        else{TemplateTitle.Text="Choose a template";TemplateInfo.Text="All 16 label types are available in the gallery.";}
        loading=false;RenderPreview();
    }
    void NativeCoinChanged(object sender,SelectionChangedEventArgs e)
    {
        CorrectedPaper.Visibility=NativeCoinChoice.SelectedItem is NativeCoin coin && coin.HasPaperChoice(PreviewStyle)
            ?Visibility.Visible:Visibility.Collapsed;
    }

    void UseNativeCoin(object sender,RoutedEventArgs e)
    {
        if(Current is not { } note||NativeCoinChoice.SelectedItem is not NativeCoin coin)return;
        coin.Apply(note,CorrectedPaper.IsChecked==true);
        MarkDirty();LoadLabel();RefreshLists();
    }

    static string ArtworkMessage(Note n,LabelTemplate spec)
    {
        if(NativeCoin.Options(spec.Key).Length>0)return "Use native artwork sets the heading and denomination too. Editing text alone keeps your current image.";
        if(spec.Key=="Wrapped cash")return "Fine stretch film uses the notes and bands from the selected block. Apply again to pick up changes. Opaque wrapping has its own editable bands.";
        if(spec.Key=="Bundled cash")return "Choose a layout, then build it using this currency's banknotes and bands.";
        if(n.SourceName.StartsWith("Included CL artwork"))return "Included CL artwork for "+n.ArtworkCurrency+". Replace it for your currency. "+(spec.Key is "Bundled" or "Wrapped" or "Bundled cash" or "Wrapped cash"?"Use a finished object image, or Build cash artwork to apply a banknote texture.":"Your artwork is placed inside the fixed CL frame.");
        if(n.Template=="Denomination")return "This earlier project entry supplies three cash styles. Existing label sets and saved label IDs are retained.";
        return "Replace artwork opens a crop preview. Supply a transparent PNG for clean edges.";
    }
    void FieldsChanged(object sender,RoutedEventArgs e)
    {
        if(loading||Current==null||Current.IsCustom)return;Current.Currency=CurrencyText.Text;Current.Amount=AmountText.Text;
        try
        {
            Renderer.Colour(BackgroundText.Text);Renderer.Colour(BandText.Text);Renderer.Colour(BandBaseText.Text);
            var stripe=BandText.Text.ToUpperInvariant();var centre=BandBaseText.Text.ToUpperInvariant();var changed=Current.Band!=stripe||Current.BandBase!=centre;
            var background=BackgroundText.Text.ToUpperInvariant();if(Current.Background!=background)RememberBackgroundColour(background);
            Current.Background=background;Current.Band=stripe;Current.BandBase=centre;
            if(changed&&(Current.BuilderSource.Length>0||(Current.Template=="Wrapped cash"&&Current.BuilderStyle!="MixedFilm")))BandBuilder.Rebuild(Current);
            BackgroundSample.Background=Renderer.Brush(Current.Background);BandSample.Background=Renderer.Brush(Current.Band);BandBaseSample.Background=Renderer.Brush(Current.BandBase);
        }
        catch(ArgumentException){StatusText.Text="Enter a colour as #RRGGBB.";MarkDirty();return;}
        RefreshLists();MarkDirty();timer.Stop();timer.Start();
    }
    void StyleChanged(object sender,SelectionChangedEventArgs e){if(!loading)LoadLabel();}
    bool GamePreview=>PreviewModeChoice?.SelectedIndex==1;
    void ApplyPreviewDisplay(){PreviewDisplay.Apply(MainPreview,GamePreview);PreviewCaption.Text=GamePreview?PreviewDisplay.ActualCaption:PreviewDisplay.LiveCaption;}
    void PreviewModeChanged(object sender,SelectionChangedEventArgs e){if(!loading&&MainPreview!=null)RenderPreview();}
    void RenderPreview()
    {
        ApplyPreviewDisplay();
        var selected=NotesList.SelectedItems.Count;
        GroupHint.Visibility=selected>1?Visibility.Visible:Visibility.Collapsed;
        if(selected>1)
        {
            MainPreview.Source=null;Welcome.Visibility=Visibility.Collapsed;
            GroupHint.Text=$"{selected} labels selected";
            StatusText.Text="Drag the selection to the green line to move it.";
            return;
        }
        if(Current==null){MainPreview.Source=null;Welcome.Visibility=Visibility.Visible;StatusText.Text="Select a label to edit.";return;}
        if(Current.IsCustom)
        {
            RenderCustomPreview();
            return;
        }
        try{MainPreview.Source=Renderer.Label(Current,PreviewStyle,size:GamePreview?256:512);Welcome.Visibility=Visibility.Collapsed;StatusText.Text="Preview ready · "+TemplateCatalog.Get(PreviewStyle).Name;}
        catch(Exception ex){MainPreview.Source=null;StatusText.Text=ex.Message;}
    }
    void ChooseTemplate(object sender,RoutedEventArgs e)
    {
        var gallery=new TemplateGallery{Owner=this};if(gallery.ShowDialog()!=true||gallery.SelectedTemplate==null)return;
        AddGalleryLabel(gallery.SelectedTemplate);
    }
    void AddGalleryLabel(string key)
    {
        var note=TemplateCatalog.Create(key);project.AddLabel(note,CurrentSet);RefreshLists();NotesList.SelectedItem=note;
        SetsList.SelectedItem=project.Sets.First(s=>s.NoteIds.Contains(note.Id));LoadSet();MarkDirty();
    }
    byte[]? ImportImage(bool banknote,string title)
    {
        var file=new OpenFileDialog{Title=title,InitialDirectory=ProjectDirectories.Existing(project.TextureDirectory),Filter="Artwork images|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff|All files|*.*"};
        if(file.ShowDialog(this)!=true)return null;
        RememberTextureFile(file.FileName);
        var review=new ArtworkImport(File.ReadAllBytes(file.FileName),banknote,Path.GetFileName(file.FileName)){Owner=this};
        return review.ShowDialog()==true?review.Result:null;
    }
    void ReplaceArtwork(object sender,RoutedEventArgs e)
    {
        if(Current==null)return;
        try
        {
            var spec=TemplateCatalog.Get(PreviewStyle);var bytes=ImportImage(spec.Banknote&&PreviewStyle=="Loose","Choose note artwork, a game atlas, or a finished object image");if(bytes==null)return;
            if(Current.Template=="Denomination")Current.Layout="Front image";
            Current.Artwork=bytes;Current.WrapSourceId=null;Current.BuilderSource=[];Current.BuilderStyle="";Current.FinishedArtwork=Current.Template!="Denomination";Current.Layout="Front image";Current.SourceName="Your artwork · confirmed crop";Current.ArtworkCurrency="";MarkDirty();LoadLabel();
        }
        catch(Exception ex){Error(ex);}
    }
    void UseProjectArtwork(object sender,RoutedEventArgs e)
    {
        if(Current==null)return;var choices=project.Notes.Where(n=>n!=Current&&n.Template is "Denomination" or "Loose").ToList();
        if(choices.Count==0){MessageBox.Show(this,"Import a currency ZIP first to choose one of its note fronts, or use Replace artwork to select your own image.","Imported artwork");return;}
        var list=new ListBox{ItemsSource=choices,DisplayMemberPath="Display",Height=330,SelectedIndex=0};var panel=new StackPanel{Margin=new Thickness(20)};panel.Children.Add(new TextBlock{Text="Use an imported note front",FontSize=22,Margin=new Thickness(0,0,0,12)});panel.Children.Add(list);var use=new Button{Content="Use selected note",IsDefault=true};panel.Children.Add(use);
        var window=new NeonWindow{Title="Imported note artwork",Owner=this,Width=500,SizeToContent=SizeToContent.Height,Content=panel,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner};use.Click+=(_,_)=>window.DialogResult=list.SelectedItem!=null;
        if(window.ShowDialog()!=true||list.SelectedItem is not Note source)return;
        Current.Artwork=Renderer.Png(Renderer.Front(source));Current.Layout="Front image";Current.FinishedArtwork=true;Current.Currency=source.Currency;Current.Amount=source.Amount;Current.Background=source.Background;Current.SourceName="Imported front · "+source.Display;Current.ArtworkCurrency=source.Currency;MarkDirty();LoadLabel();RefreshLists();
    }
    void BuildCashArtwork(object sender,RoutedEventArgs e)
    {
        if(Current==null)return;
        try
        {
            var choices=project.Notes.Where(n=>n.Template is "Loose" or "Denomination"||n.Template=="Bundled"&&n.BuilderSource.Length>0).Concat(NativeNoteLibrary.Notes).OrderByDescending(n=>n.Currency==Current.Currency).ToList();
            var pick=new CashArtworkSource(choices,PreviewStyle=="Wrapped",Current.BlockArtwork){Owner=this};if(pick.ShowDialog()!=true)return;
            if(pick.Action=="import")
            {
                var zip=new OpenFileDialog{Title="Import the currency ZIP containing the original note atlases",Filter="Currency mod ZIP|*.zip"};if(zip.ShowDialog(this)!=true)return;
                var import=Importer.CurrencyZip(zip.FileName);var imported=import.Notes;
                var added=imported.Where(n=>!project.Notes.Any(old=>old.SourceName==n.SourceName&&old.Currency==n.Currency)).ToList();foreach(var n in added)project.Add(n);
                RecordMoreCurrenciesImport(import, imported);LoadCurrencyRequirements();RefreshLists();MarkDirty();
                pick=new CashArtworkSource(imported,PreviewStyle=="Wrapped",pick.BlockArtwork){Owner=this};if(pick.ShowDialog()!=true||pick.Action!="note")return;
            }
            byte[] front,original;var draft=Current.Duplicate();draft.BlockArtwork=pick.BlockArtwork;bool useAtlasBands=pick.Action=="image";
            if(pick.SelectedNote is Note selected)
            {
                original=selected.Artwork;front=selected.BuilderSource.Length>0?selected.BuilderSource:Renderer.Png(Renderer.Front(selected));
                draft.Currency=selected.Currency;draft.Amount=selected.Amount;draft.Band=selected.Band;draft.BandBase=selected.BandBase;draft.BandTexture=selected.BandTexture;draft.BandBaseTexture=selected.BandBaseTexture;draft.BandTextureRotation=selected.BandTextureRotation;draft.BandBaseTextureRotation=selected.BandBaseTextureRotation;
            }
            else
            {
                var file=new OpenFileDialog{Title="Choose an original banknote front or atlas",InitialDirectory=Directory.Exists(NativeNoteLibrary.DirectoryPath)?NativeNoteLibrary.DirectoryPath:ProjectDirectories.Existing(project.TextureDirectory),Filter="Banknote source images|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff|All files|*.*"};if(file.ShowDialog(this)!=true)return;
                RememberTextureFile(file.FileName);original=File.ReadAllBytes(file.FileName);var review=new ArtworkImport(original,true,Path.GetFileName(file.FileName)){Owner=this};if(review.ShowDialog()!=true||review.Result==null)return;front=review.Result;
            }
            var window=new CashArtworkBuilder(draft,front,original,PreviewStyle=="Bundled"?"Bundled":"Wrapped",project.TextureDirectory,RememberTextureDirectory,useAtlasBands){Owner=this};
            if(window.ShowDialog()!=true)return;
            var result=window.Draft;Current.Currency=result.Currency;Current.Amount=result.Amount;Current.BlockArtwork=result.BlockArtwork;Current.BuilderSource=result.BuilderSource;Current.BuilderStyle=result.BuilderStyle;Current.Band=result.Band;Current.BandBase=result.BandBase;Current.BandTexture=result.BandTexture;Current.BandBaseTexture=result.BandBaseTexture;Current.BandTextureRotation=result.BandTextureRotation;Current.BandBaseTextureRotation=result.BandBaseTextureRotation;
            BandBuilder.Rebuild(Current);Current.SourceName="Built from your banknote front";Current.ArtworkCurrency=Current.Currency;MarkDirty();LoadLabel();
        }
        catch(Exception ex){Error(ex);}
    }
    void BundleLayoutChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!loading)
            GenerateButton.IsEnabled = SourceCurrencyChoice.SelectedItem is string && BundleLayoutChoice.SelectedValue is string;
    }
    void GenerateArtwork(object sender,RoutedEventArgs e)
    {
        if(Current==null||SourceCurrencyChoice.SelectedItem is not string currency)return;
        try
        {
            var sources=NativeNoteLibrary.WithFallback(project,currency);
            var style = PreviewStyle;
            var layout = BundleLayoutChoice.SelectedValue as string;
            if (style == "Bundled cash" && layout is not ("Fan" or "Block")) return;
            var artwork = style switch
            {
                "Mixed loose cash" => CashTemplates.Pile(sources, currency),
                "Bundled cash" when layout == "Fan" => CashTemplates.BundleFan(sources, currency),
                "Bundled cash" => CashTemplates.MixedBlock(sources, currency, false),
                _ => CashTemplates.Fan(sources, currency)
            };
            if (style != "Bundled cash" || Current.SourceCurrency != currency)
            {
                Current.Background = sources.Notes.First(n => n.Currency == currency &&
                    (n.Template is "Denomination" or "Loose" || ((style is "Bundled cash" or "Wrapped cash") && n.Template == "Bundled"))).Background;
                Current.Currency = currency;
            }
            Current.Artwork = artwork;
            if (style == "Bundled cash") Current.BundleLayout = layout;
            Current.BuilderSource=[];Current.BuilderStyle="";
            Current.FinishedArtwork=true;Current.Layout="Front image";Current.SourceCurrency=currency;Current.SourceName="Built from "+currency+" denominations";Current.ArtworkCurrency=currency;
            MarkDirty();LoadLabel();RefreshLists();
        }
        catch(Exception ex){Error(ex);}
    }
    async void ImportZip(object sender,RoutedEventArgs e)
    {
        var file=new OpenFileDialog{Title="Select a ZIP containing banknote artwork",Filter="ZIP archives|*.zip"};if(file.ShowDialog(this)!=true)return;
        try
        {
            CurrencyImport? import=null;await Busy("Reading currency artwork…",()=>import=Importer.CurrencyZip(file.FileName));if(import==null)return;
            var notes = import.Notes;
            var selected=ChooseCurrencies(notes);if(selected==null)return;
            var added=notes.Where(n=>selected.Contains(n.Currency)&&!project.Notes.Any(old=>old.SourceName==n.SourceName&&old.Currency==n.Currency)).ToList();
            if (added.Count == 0) return;
            foreach(var n in added)project.Add(n);
            var recorded = RecordMoreCurrenciesImport(import, added);
            LoadControls();NotesList.SelectedItem=added[0];MarkDirty();
            StatusText.Text = recorded
                ? $"Imported {added.Count} notes and recorded their More Currencies requirements."
                : project.Dependency.Length > 0
                    ? $"Imported {added.Count} notes as artwork. This project requires {project.Dependency}."
                    : $"Imported {added.Count} notes as artwork. Set any required mod under Label sets.";
        }
        catch(Exception ex){Error(ex);}
    }
    bool RecordMoreCurrenciesImport(CurrencyImport import, IEnumerable<Note> notes)
    {
        if (project.Dependency.Length > 0 && !CurrencyRequirement.SharedCore(project.Dependency)) return false;
        var codes = notes.Where(import.MoreCurrenciesNotes.Contains).Select(note => note.Currency).Distinct().ToList();
        if (codes.Count == 0) return false;
        project.Dependency = "NewCurrencyCore";
        project.CurrencyDependencies = project.CurrencyDependencies.Concat(codes).Distinct().Order().ToList();
        return true;
    }
    HashSet<string>? ChooseCurrencies(List<Note> notes)
    {
        var panel=new StackPanel{Margin=new Thickness(20)};panel.Children.Add(new TextBlock{Text="Import currency artwork",FontSize=23});
        panel.Children.Add(new TextBlock{Text="Choose currencies. Each note creates loose, bundled and wrapped designs. These files are read without executing the mod.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,14)});
        var boxes=notes.GroupBy(n=>n.Currency).Select(g=>new CheckBox{Content=g.Key+" · "+g.Count()+" notes",Tag=g.Key,IsChecked=true}).ToList();
        var choices = new StackPanel();
        foreach (var box in boxes) choices.Children.Add(box);
        panel.Children.Add(new ScrollViewer { Content = choices, MaxHeight = 360, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var use=new Button{Content="Import selected",IsDefault=true};panel.Children.Add(use);var window=new NeonWindow{Title="Batch currency import",Owner=this,Content=panel,Width=470,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner};use.Click+=(_,_)=>window.DialogResult=true;
        return window.ShowDialog()==true?boxes.Where(b=>b.IsChecked==true).Select(b=>(string)b.Tag).ToHashSet():null;
    }
    void PickBackground(object sender,RoutedEventArgs e){if(Current==null)return;var picker=new ColourPicker(Current.Background){Owner=this};if(picker.ShowDialog()==true)ApplyBackgroundColour(picker.SelectedHex);}
    void PickBand(object sender,RoutedEventArgs e){if(Current==null||!BandInputs.IsEnabled)return;var picker=new ColourPicker(Current.Band){Owner=this};if(picker.ShowDialog()==true)BandText.Text=picker.SelectedHex;}
    void PickBandBase(object sender,RoutedEventArgs e){if(Current==null||!BandInputs.IsEnabled)return;var picker=new ColourPicker(Current.BandBase){Owner=this};if(picker.ShowDialog()==true)BandBaseText.Text=picker.SelectedHex;}
    void ImportStripeTexture(object sender,RoutedEventArgs e)=>ImportBandTexture(false);
    void ImportCentreTexture(object sender,RoutedEventArgs e)=>ImportBandTexture(true);
    void ImportBandTexture(bool centre)
    {
        if(Current==null||!BandInputs.IsEnabled)return;
        var file=new OpenFileDialog{Title=centre?"Choose the texture containing the band centre":"Choose the note texture containing the coloured band",InitialDirectory=ProjectDirectories.Existing(project.TextureDirectory),Filter="Texture images|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff|All files|*.*"};if(file.ShowDialog(this)!=true)return;
        RememberTextureFile(file.FileName);
        try
        {
            var review=new ArtworkImport(File.ReadAllBytes(file.FileName),false,Path.GetFileName(file.FileName),band:true,bandCentre:centre){Owner=this};if(review.ShowDialog()!=true||review.Result==null)return;
            var image=Renderer.Decode(review.Result);var rotation=image.PixelWidth>image.PixelHeight?90:0;
            if(centre){Current.BandBaseTexture=review.Result;Current.BandBaseTextureRotation=rotation;}else{Current.BandTexture=review.Result;Current.BandTextureRotation=rotation;}
            RebuildBandArtwork();
        }
        catch(Exception ex){Error(ex);}
    }
    void RebuildBandArtwork(){if(Current==null)return;if(Current.BuilderSource.Length>0||Current.Template=="Wrapped cash")BandBuilder.Rebuild(Current);MarkDirty();LoadLabel();}
    void RotateStripeTexture(object sender,RoutedEventArgs e){if(Current==null)return;Current.BandTextureRotation=(Current.BandTextureRotation+90)%360;RebuildBandArtwork();}
    void RotateCentreTexture(object sender,RoutedEventArgs e){if(Current==null)return;Current.BandBaseTextureRotation=(Current.BandBaseTextureRotation+90)%360;RebuildBandArtwork();}
    void ClearStripeTexture(object sender,RoutedEventArgs e){if(Current==null)return;Current.BandTexture=[];RebuildBandArtwork();}
    void ClearCentreTexture(object sender,RoutedEventArgs e){if(Current==null)return;Current.BandBaseTexture=[];RebuildBandArtwork();}
    void ResetBandDefaults(object sender,RoutedEventArgs e){if(Current==null||!BandInputs.IsEnabled)return;BandBuilder.ResetBands(Current);RebuildBandArtwork();}
    void PickSymbol(object sender,RoutedEventArgs e){if(Current==null)return;var picker=new SymbolPicker(Current.Currency,AmountText.Text){Owner=this};if(picker.ShowDialog()==true)AmountText.Text=picker.Result;}
    void ApplyCurrencyColour(object sender,RoutedEventArgs e){if(Current==null)return;try{Renderer.Colour(BackgroundText.Text);RememberBackgroundColour(BackgroundText.Text);foreach(var n in project.Notes.Where(n=>n.Currency==Current.Currency)){n.Background=BackgroundText.Text;n.Changes.Update(n);}MarkDirty();RenderPreview();}catch(Exception ex){Error(ex);}}
    void RemoveLabel(object sender,RoutedEventArgs e)
    {
        if(Current is not Note n)return;if(MessageBox.Show(this,"Remove "+n.Display+" from the project?","Remove label",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
        project.Notes.Remove(n);foreach(var set in project.Sets)set.NoteIds.Remove(n.Id);project.Sets.RemoveAll(s=>s.NoteIds.Count==0);LoadControls();MarkDirty();
    }
    Note CopySnapshot()
    {
        var source=Current??throw new InvalidOperationException("Select a label first.");var copy=source.Duplicate();
        if(copy.Template=="Denomination")
        {
            copy.Artwork=Renderer.Png(Renderer.Art(source,PreviewStyle));copy.Template=PreviewStyle;copy.Layout="Front image";copy.FinishedArtwork=true;copy.SourceName="Copied "+TemplateCatalog.Get(PreviewStyle).Name;copy.ArtworkCurrency=source.Currency;
            if(BandBuilder.Supports(PreviewStyle)){copy.BuilderSource=Renderer.Png(Renderer.Front(source));copy.BuilderStyle=PreviewStyle;}
        }
        return copy;
    }
    void CopyLabel(object sender,RoutedEventArgs e)
    {
        if(Current==null)return;try{ValidateEditor();LabelClipboard.Copy(CopySnapshot());StatusText.Text="Label copied · Paste to make an independent copy with the same artwork, text and colours.";}catch(Exception ex){Error(ex);}e.Handled=true;
    }
    void PasteLabel(object sender,RoutedEventArgs e)
    {
        e.Handled=true;try{var note=LabelClipboard.Paste();if(note==null){StatusText.Text="Copy a label in Label Maker first, then paste it here.";return;}AddPastedLabel(note);StatusText.Text="Label pasted · Edit its text or replace the artwork. The original is unchanged.";}catch(Exception ex){Error(ex);}
    }
    void AddPastedLabel(Note note)
    {
        int next=NotesList.SelectedIndex+1;project.AddLabel(note,CurrentSet);
        if(next>0&&next<project.Notes.Count){project.Notes.Remove(note);project.Notes.Insert(next,note);}
        RefreshLists();NotesList.SelectedItem=note;NotesList.ScrollIntoView(note);SetsList.SelectedItem=project.Sets.First(s=>s.NoteIds.Contains(note.Id));LoadSet();MarkDirty();
    }
    void LoadCurrencyRequirements()
    {
        var wasLoading = loading;
        loading = true;
        DependencyText.Text = project.Dependency;
        CurrencyDependencyText.Text = string.Join(", ", project.CurrencyDependencies);
        CurrencyDependencyPanel.Visibility = CurrencyRequirement.SharedCore(project.Dependency) ? Visibility.Visible : Visibility.Collapsed;
        CurrencyDefinitionPanel.Visibility = project.CurrencyDefinitionPaths.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        CurrencyDefinitionsList.ItemsSource = project.CurrencyDefinitionPaths.ToArray();
        loading = wasLoading;
    }
    void ProjectChanged(object sender, TextChangedEventArgs e)
    {
        if (loading) return;
        project.Name = ProjectName.Text;
        project.Author = AuthorText.Text;
        var folder = DependencyText.Text.Trim();
        if (!folder.Equals(project.Dependency, StringComparison.OrdinalIgnoreCase))
        {
            project.Dependency = folder;
            project.CurrencyDependencies.Clear();
            project.CurrencyDefinitionPaths.Clear();
            LoadCurrencyRequirements();
        }
        project.CurrencyDependencies = CurrencyRequirement.Parse(CurrencyDependencyText.Text);
        MarkDirty();
    }
    void RemoveCurrencyDefinition(object sender, RoutedEventArgs e)
    {
        if (CurrencyDefinitionsList.SelectedItem is not string path) return;
        project.CurrencyDefinitionPaths.Remove(path);
        LoadCurrencyRequirements();
        MarkDirty();
    }
    void DetectCurrencyDependencies(object sender,RoutedEventArgs e)
    {
        CurrencyDependencyText.Text=string.Join(", ",CurrencyRequirement.FromLabels(project));
        StatusText.Text=CurrencyDependencyText.Text.Length>0?"Required currency packs: "+CurrencyDependencyText.Text:"No currency codes found in label headings. Choose the required currency.lua file.";
    }
    void ChooseCurrencyDependency(object sender,RoutedEventArgs e)
    {
        var file=new OpenFileDialog{Title="Choose the required currency definition (currency.lua)",InitialDirectory=CurrencyRequirement.DefinitionDirectory(project),FileName="currency.lua",Filter="Currency definition (currency.lua)|currency.lua|Lua files|*.lua"};if(file.ShowDialog(this)!=true)return;
        try
        {
            CurrencyRequirement.ApplyDefinition(project, file.FileName);
            LoadCurrencyRequirements();
            MarkDirty();
            StatusText.Text = "Currency requirement added for " + project.Dependency + ".";
        }
        catch(Exception ex){Error(new InvalidDataException(ex.Message+"\n\nSelected file:\n"+file.FileName,ex));}
    }
    void SetSelected(object sender,SelectionChangedEventArgs e){if(!loading)LoadSet();}
    void LoadSet()
    {
        loading=true;var set=CurrentSet;SetName.Text=set?.Name??"";SetName.IsEnabled=set!=null;SetNotes.Children.Clear();
        PrepareIncludedRows();
        if(set!=null)foreach(var note in project.Notes.Where(n=>Project.CanInclude(n,set)))
        {
            var box=IncludedBox(note,set);
            box.Click+=(_,_)=>{if(box.IsChecked==true){if(set.NoteIds.Count>=Project.MaxReelsPerSet){box.IsChecked=false;MessageBox.Show(this,$"This set already has {Project.MaxReelsPerSet} designs. Create another set for the remaining labels.");return;}if(!set.NoteIds.Contains(note.Id))set.NoteIds.Add(note.Id);}else set.NoteIds.Remove(note.Id);MarkDirty();RefreshLists();UpdatePrice();UpdateIncludedSelection();};SetNotes.Children.Add(box);
        }
        loading=false;UpdatePrice();UpdateIncludedSelection();QueueIncludedPreviews();
    }
    void UpdateIncludedSelection()
    {
        var set=CurrentSet;var notes=set==null?new List<Note>():project.Notes.Where(n=>Project.CanInclude(n,set)).ToList();
        SelectAllIncluded.IsEnabled=notes.Count>0;
        int selected=set==null?0:notes.Count(n=>set.NoteIds.Contains(n.Id));
        SelectAllIncluded.IsChecked=selected==0?false:selected==notes.Count?true:null;
        SelectAllIncluded.ToolTip=$"Select or clear labels in this set. Maximum {Project.MaxReelsPerSet} designs.";
    }
    void ToggleIncludedLabels(object sender,RoutedEventArgs e)
    {
        if(loading||CurrentSet is not ShopSet set)return;
        var notes=project.Notes.Where(n=>Project.CanInclude(n,set)).ToList();
        bool clear=notes.All(n=>set.NoteIds.Contains(n.Id))||set.NoteIds.Count>=Project.MaxReelsPerSet;
        if(clear)set.NoteIds.Clear();
        else foreach(var note in notes)if(set.NoteIds.Count<Project.MaxReelsPerSet&&!set.NoteIds.Contains(note.Id))set.NoteIds.Add(note.Id);
        MarkDirty();RefreshLists();LoadSet();
        if(!clear&&notes.Count>Project.MaxReelsPerSet)StatusText.Text=$"Selected {set.NoteIds.Count} of {notes.Count} labels. Put the remaining labels in another set.";
    }
    void UpdatePrice()=>SetPrice.Text=CurrentSet==null?"Create a set to organise your labels.":$"{CurrentSet.NoteIds.Count} designs\n{(CurrentSet.Style==Project.MixedSet?"Any label type":"Earlier set: "+CurrentSet.Style)} · Maximum {Project.MaxReelsPerSet} designs";
    void SetFieldsChanged(object sender,TextChangedEventArgs e){if(loading||CurrentSet==null)return;CurrentSet.Name=SetName.Text;RefreshLists();MarkDirty();}
    void AddSet(object sender,RoutedEventArgs e){var set=new ShopSet{Name="New Label Set",Style=Project.MixedSet};project.Sets.Add(set);RefreshLists();SetsList.SelectedItem=set;MarkDirty();}
    void RemoveSet(object sender,RoutedEventArgs e){if(CurrentSet==null)return;if(MessageBox.Show(this,"Remove this label set? Its artwork remains in the project.","Remove set",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;project.Sets.Remove(CurrentSet);RefreshLists();SetsList.SelectedIndex=project.Sets.Count>0?0:-1;LoadSet();MarkDirty();}
    bool ConfirmUnsaved(){if(!dirty)return true;var answer=MessageBox.Show(this,"Save changes to this project?","Label Maker",MessageBoxButton.YesNoCancel);return answer==MessageBoxResult.No||(answer==MessageBoxResult.Yes&&Save());}
    void NewProject(object sender,RoutedEventArgs e)
    {
        if(!ConfirmUnsaved())return;
        var next=new Project{Author=project.Author,TextureDirectory=project.TextureDirectory,ExportDirectory=project.ExportDirectory,LastBackgroundColour=project.LastBackgroundColour};var setup=new ProjectFolders(next,newProject:true){Owner=this};if(setup.ShowDialog()!=true)return;
        setup.ApplyTo(next);project=next;projectPath=null;LoadControls();MarkDirty();StatusText.Text="Project ready · Choose a template to start your new pack.";
    }
    void EditProjectFolders(object sender,RoutedEventArgs e)
    {
        var setup=new ProjectFolders(project){Owner=this};if(setup.ShowDialog()!=true)return;setup.ApplyTo(project);ProjectName.Text=project.Name;MarkDirty();StatusText.Text="Project folders updated · Save the project to keep these choices.";
    }
    void OpenProject(object sender,RoutedEventArgs e)=>Open(false);
    void OpenExamples(object sender,RoutedEventArgs e)=>Open(true);
    void Open(bool examples)
    {
        if(!ConfirmUnsaved())return;var file=new OpenFileDialog{Filter="Label Maker project|*.clproject",Title=examples?"Open an example project":"Open project"};if(examples)file.InitialDirectory=Path.Combine(AppContext.BaseDirectory,"Examples");if(file.ShowDialog(this)!=true)return;
        OpenProjectFile(file.FileName,examples);
    }
    public bool OpenProjectFile(string path,bool example=false)
    {
        try
        {
            var fullPath=Path.GetFullPath(path);
            var loaded=Project.Load(fullPath);
            project=loaded;projectPath=example?null:fullPath;LoadControls();AcceptProject();
            StatusText.Text="Project opened. Artwork is included in the project.";
            return true;
        }
        catch(Exception ex){Error(ex);return false;}
    }
    void GroupOnSaveChanged(object sender,RoutedEventArgs e)
    {
        project.GroupOnSave=GroupOnSave.IsChecked==true;
        MarkDirty();
    }
    bool ApplyOrder(List<Note> order)
    {
        if(project.Notes.SequenceEqual(order))return false;
        var selected=NotesList.SelectedItems.Cast<Note>().ToArray();
        project.Notes.Clear();
        project.Notes.AddRange(order);
        if(selected.Length>0)SelectMovedLabels(selected,selected[0],true);
        else NotesList.Items.Refresh();
        LoadSet();
        return true;
    }
    void SortLabels(object sender,RoutedEventArgs e)
    {
        if(ApplyOrder(project.Grouped().Notes))
        {
            MarkDirty();
            StatusText.Text="Grouped by template. Save to keep this order.";
        }
        else StatusText.Text="Labels are already grouped.";
    }
    void SaveEditorProject(string path)
    {
        var saved=project.GroupOnSave?project.Grouped():project;
        saved.Save(path);
        projectPath=path;
        if(saved!=project)ApplyOrder(saved.Notes);
        AcceptProject();
    }
    bool Save()
    {
        var file=new SaveFileDialog{Filter="Label Maker project|*.clproject",InitialDirectory=ProjectDirectories.Existing(projectPath==null?project.ExportDirectory:Path.GetDirectoryName(projectPath)),FileName=projectPath==null?SafeFilename(project.Name)+".clproject":Path.GetFileName(projectPath)};if(file.ShowDialog(this)!=true)return false;
        try{SaveEditorProject(file.FileName);StatusText.Text="Saved with portable artwork and stable label IDs.";return true;}catch(Exception ex){Error(ex);return false;}
    }
    void SaveProject(object sender,RoutedEventArgs e)=>Save();
    void OpenCleanerLabels(object sender,System.Windows.Navigation.RequestNavigateEventArgs e){e.Handled=true;try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Exporter.CleanerLabelsUrl){UseShellExecute=true});}catch(Exception ex){Error(ex);}}
    async void OpenDiscord(object sender,RoutedEventArgs e)
    {
        try
        {
            StatusText.Text="Opening the Reborn Modding Discord invite…";
            var desktop=await DiscordLauncher.Open();
            StatusText.Text=desktop?"Invite opened in Discord · "+Exporter.DiscordUrl:"Invite opened in your browser · "+Exporter.DiscordUrl;
        }
        catch(Exception ex){Error(ex);}
    }
    static string SafeFilename(string value){var text=new string(value.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c).ToArray()).Trim().TrimEnd('.');return text.Length==0?"Label Pack":text;}
    async void ExportZip(object sender,RoutedEventArgs e)
    {
        try
        {
            ValidateEditor();Exporter.Validate(project);
            if(NativeProjects.ChangedReferences(project)&&MessageBox.Show(this,
                "The label references differ from the original native set. Moving, replacing or removing labels can leave placed labels without a matching design.\n\nExport this revision anyway?",
                "Review native references",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            if((dirty||projectPath==null)&&!Save())return;
            var file=new SaveFileDialog{Filter="Add-on ZIP|*.zip",InitialDirectory=ProjectDirectories.Existing(project.ExportDirectory),FileName=Exporter.AddOnFolderName(project)+".zip"};if(file.ShowDialog(this)!=true)return;
            await Busy("Generating add-on…",()=>Exporter.Export(project,file.FileName,(done,total)=>Dispatcher.BeginInvoke(()=>StatusText.Text=$"Rendering {done}/{total} labels…")));
            RememberExportDirectory(Path.GetDirectoryName(file.FileName)??project.ExportDirectory);
            RecordExport(file.FileName);
        }
        catch(Exception ex){Error(ex);}
    }
    async void ExportPngs(object sender,RoutedEventArgs e)
    {
        try
        {
            ValidateEditor();Exporter.Validate(project);var folder=new OpenFolderDialog{Title="Choose where to save the label PNGs",InitialDirectory=ProjectDirectories.Existing(project.ExportDirectory)};if(folder.ShowDialog(this)!=true)return;
            RememberExportDirectory(folder.FolderName);
            var output=Path.Combine(folder.FolderName,SafeFilename(project.Name)+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            await Busy("Exporting PNGs…",()=>{Directory.CreateDirectory(output);foreach(var note in project.Notes)foreach(var style in Project.AllowedStyles(note))File.WriteAllBytes(Path.Combine(output,SafeFilename(note.IsCustom?note.Display:note.Currency+" "+note.Amount+" "+style)+"_"+note.Id[..8]+".png"),Renderer.Png(Renderer.Label(note,style,size:256)));});RecordExport(output);
        }
        catch(Exception ex){Error(ex);}
    }
    void ValidateEditor(){if(Current?.IsCustom==true)Current.Custom!.Validate();else if(Current!=null){Renderer.Colour(BackgroundText.Text);Renderer.Colour(BandText.Text);Renderer.Colour(BandBaseText.Text);}}
    void RecordExport(string path){lastExport=path;StatusText.Text="Saved to "+path;StatusText.ToolTip=path;OpenExportButton.Visibility=Visibility.Visible;}
    void ShowExport(object sender,RoutedEventArgs e)
    {
        if(lastExport==null)return;
        try{if(File.Exists(lastExport))System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe"){Arguments="/select,\""+lastExport+"\"",UseShellExecute=true});else System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(lastExport){UseShellExecute=true});}catch(Exception ex){Error(ex);}
    }
    async Task Busy(string text,Action action)
    {
        timer.Stop();IsEnabled=false;StatusText.Text=text;
        try{var done=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);var worker=new Thread(()=>{try{action();done.SetResult();}catch(Exception ex){done.SetException(ex);}}){IsBackground=true};worker.SetApartmentState(ApartmentState.STA);worker.Start();await done.Task;}
        finally{IsEnabled=true;}
    }
    void Error(Exception ex){StatusText.Text=ex.Message;MessageBox.Show(this,ex.Message,"Label Maker",MessageBoxButton.OK,MessageBoxImage.Warning);}
    void WindowClosing(object? sender,CancelEventArgs e){if(!ConfirmUnsaved())e.Cancel=true;}
    public static void Snapshot(Window window,string path){var content=(FrameworkElement)window.Content;content.UpdateLayout();var image=Renderer.Canvas((int)content.ActualWidth,(int)content.ActualHeight,dc=>dc.DrawRectangle(new VisualBrush(content),null,new Rect(0,0,content.ActualWidth,content.ActualHeight)));File.WriteAllBytes(path,Renderer.Png(image));}
    public void CaptureSmokeTest(string output)
    {
        try
        {
            ShowActivated=false;Opacity=0;Show();UpdateLayout();Snapshot(this,Path.Combine(output,"Welcome-screen.png"));
            var openingPath=Path.Combine(AppContext.BaseDirectory,"Examples","All 16 Templates.clproject");var originalProjectBytes=File.ReadAllBytes(openingPath);
            if(!OpenProjectFile(openingPath)||project.Notes.Count!=16||projectPath!=Path.GetFullPath(openingPath)||dirty||!Title.Contains("All 16 Templates"))throw new Exception("Opening a project directly did not restore its contents, title and save path.");
            if(!File.ReadAllBytes(openingPath).SequenceEqual(originalProjectBytes))throw new Exception("Opening a project modified the saved file.");
            if(project.Notes.Any(n=>n.Changes.Badge!=""))throw new Exception("Opened labels are marked dirty.");
            var edited=project.Notes[0];
            var amount=edited.Amount;
            AmountText.Text="£123";
            if(edited.Changes.Badge!="Edited")throw new Exception("Missing edited badge.");
            AmountText.Text=amount;
            if(edited.Changes.Badge!="")throw new Exception("Reverted label still marked.");
            AmountText.Text="£123";
            AddPastedLabel(edited.Duplicate());
            var pastedBadge=Current!;
            if(pastedBadge.Changes.Badge!="New" || edited.Changes.Badge!="Edited")throw new Exception("Paste badge failed.");
            UpdateLayout();Snapshot(this,Path.Combine(output,"Pending-labels.png"));
            try{SaveEditorProject(Path.Combine(output,"missing-folder","test.clproject"));throw new Exception("Invalid save succeeded.");}
            catch(DirectoryNotFoundException){}
            if(!dirty||edited.Changes.Badge!="Edited"||pastedBadge.Changes.Badge!="New")throw new Exception("Failed save cleared changes.");
            var beforeSet=project.Sets[0].NoteIds.ToArray();
            var groupedPath=Path.Combine(output,"Grouped.clproject");
            SaveEditorProject(groupedPath);
            var grouped=Project.Load(groupedPath);
            if(dirty||project.Notes.Any(n=>n.Changes.Badge!="")||UnsavedHint.Visibility==Visibility.Visible||
                !grouped.Notes.Select(n=>n.Id).SequenceEqual(project.Notes.Select(n=>n.Id))||
                grouped.Notes[0].Id!=edited.Id||grouped.Notes[1].Id!=pastedBadge.Id||
                grouped.Notes.FindIndex(n=>n.Template=="Counterfeit")>grouped.Notes.FindIndex(n=>n.Template=="Bundled")||
                !beforeSet.SequenceEqual(grouped.Sets[0].NoteIds))throw new Exception("Grouping or clearing badges on save failed.");
            MoveLabel(pastedBadge,project.Notes[^1],true);
            if(!dirty||project.Notes.Any(n=>n.Changes.Badge!=""))throw new Exception("Reordering marked artwork edited.");
            project.GroupOnSave=false;
            SaveEditorProject(groupedPath);
            if(Project.Load(groupedPath).Notes[^1].Id!=pastedBadge.Id)throw new Exception("Manual order changed.");
            SortLabels(this,new RoutedEventArgs());
            if(project.Notes[1]!=pastedBadge||!dirty)throw new Exception("Manual grouping failed.");
            AcceptProject();
            project=new Project();projectPath=null;LoadControls();dirty=false;
            foreach(var template in TemplateCatalog.All)AddGalleryLabel(template.Key);
            if(project.Sets.Count!=1||project.Sets[0].NoteIds.Count!=16)throw new Exception("A complete gallery set was not grouped into one picker set.");
            var initialOrder = project.Notes.ToArray();
            var setOrder = project.Sets[0].NoteIds.ToArray();
            MoveLabel(initialOrder[^1], initialOrder[0], false);
            if (Current != initialOrder[^1] || NotesList.SelectedIndex != 0)
                throw new Exception("Moving the last label to the top lost the selection.");
            var reorderedPath = Path.Combine(output, "Reordered.clproject");
            project.Save(reorderedPath);
            var reordered = Project.Load(reorderedPath);
            if (!reordered.Notes.Select(note => note.Id).SequenceEqual(project.Notes.Select(note => note.Id)) ||
                !reordered.Sets[0].NoteIds.SequenceEqual(setOrder))
                throw new Exception("Reordering failed to preserve the project list or set order.");
            MoveLabel(initialOrder[^1], initialOrder[^2], true);
            if (!project.Notes.SequenceEqual(initialOrder)) throw new Exception("Moving a label down failed.");
            var group = new[] { initialOrder[1], initialOrder[4], initialOrder[6] };
            NotesList.SelectedItem=group[2];
            NotesList.SelectedItems.Add(group[0]);
            NotesList.SelectedItems.Add(group[1]);
            if(Current!=null || RemoveLabelButton.IsEnabled || CopyLabelButton.IsEnabled)
                throw new Exception("Group selection enabled single-label actions.");
            MoveLabel(group[1],initialOrder[^1],true);
            if(!project.Notes.SequenceEqual(initialOrder.Except(group).Concat(group)) || NotesList.SelectedItems.Count!=3)
                throw new Exception("Moving a group down lost selection or list order.");
            MoveLabel(group[0],initialOrder[0],false);
            if(!project.Notes.SequenceEqual(group.Concat(initialOrder.Except(group))))
                throw new Exception("Moving a group up failed.");
            dirty=false;
            MoveLabel(group[2],group[1],true);
            if(dirty)throw new Exception("Dropping inside an unchanged group modified the project.");
            project.Save(reorderedPath);
            var moved=Project.Load(reorderedPath);
            if(!moved.Notes.Select(n=>n.Id).SequenceEqual(project.Notes.Select(n=>n.Id)) ||
               !moved.Sets[0].NoteIds.SequenceEqual(setOrder))
                throw new Exception("Group move did not persist or changed set order.");
            UpdateLayout();
            Snapshot(this,Path.Combine(output,"Multi-selection.png"));
            SelectMovedLabels([group[1]],group[1]);
            if(Current!=group[1])throw new Exception("Single selection failed after a group move.");
            project.Notes.Clear();project.Notes.AddRange(initialOrder);RefreshLists();
            NotesList.SelectedItem=project.Notes.First(n=>n.Template=="Coin");BackgroundText.Text="#32675A";RenderPreview();if(Current?.Background!="#32675A"||MainPreview.Source==null)throw new Exception("Editing a coin template failed.");
            UpdateLayout();Snapshot(this,Path.Combine(output,"Label-Maker-interface.png"));
            var previewArt=Current!.Artwork.ToArray();var previewDirty=dirty;PreviewModeChoice.SelectedIndex=1;UpdateLayout();
            var gameImage=(System.Windows.Media.Imaging.BitmapSource)MainPreview.Source;var gameDpi=VisualTreeHelper.GetDpi(MainPreview);
            if(gameImage.PixelWidth!=256||gameImage.PixelHeight!=256||Math.Abs(MainPreview.ActualWidth*gameDpi.DpiScaleX-256)>1||Math.Abs(MainPreview.ActualHeight*gameDpi.DpiScaleY-256)>1)throw new Exception("Game preview is not 256 physical pixels at the current Windows display scale.");
            if(!Renderer.Png(gameImage).SequenceEqual(Renderer.Png(Renderer.Label(Current,PreviewStyle,size:256)))||dirty!=previewDirty||!Current.Artwork.SequenceEqual(previewArt))throw new Exception("Game preview differs from the export or modifies the label.");
            Snapshot(this,Path.Combine(output,"Game-view-256.png"));PreviewModeChoice.SelectedIndex=0;UpdateLayout();
            if(((System.Windows.Media.Imaging.BitmapSource)MainPreview.Source).PixelWidth!=512||!double.IsNaN(MainPreview.Width))throw new Exception("Switching back to live preview did not restore the enlarged view.");
            var recentColourSource=Current!;ApplyBackgroundColour("#A9B07E");
            if(Swatches.Children[0]!=LastUsedColourButton||!LastUsedColourButton.IsEnabled||project.LastBackgroundColour!="#A9B07E")throw new Exception("Last-used colour swatch was not added before the preset colours.");
            NotesList.SelectedItem=project.Notes.First(n=>n.Template=="Loose");
            if(project.LastBackgroundColour!="#A9B07E")throw new Exception("Switching labels replaced the last chosen colour.");
            BackgroundText.Text="#12";if(project.LastBackgroundColour!="#A9B07E")throw new Exception("An incomplete hex entry replaced the last valid colour.");BackgroundText.Text=Current!.Background;
            LastUsedColourButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            if(Current.Background!="#A9B07E"||((SolidColorBrush)LastUsedColourButton.Background).Color!=Renderer.Colour("#A9B07E"))throw new Exception("Clicking the highlighted swatch did not apply the remembered colour.");
            RenderPreview();UpdateLayout();BackgroundText.BringIntoView();UpdateLayout();Snapshot(this,Path.Combine(output,"Last-used-background-colour.png"));NotesList.SelectedItem=recentColourSource;
            NotesList.SelectedItem=project.Notes.First(n=>n.Template=="Marked");if(FooterPanel.Visibility!=Visibility.Visible||TemplateTitle.Text!="Marked label")throw new Exception("Marked template controls are missing.");
            SettingsTabs.SelectedItem=LabelSetsTab;UpdateLayout();if(SetNotes.Children.Count!=16)throw new Exception("Mixed-template shop membership is incomplete.");Snapshot(this,Path.Combine(output,"Shop-sets.png"));
            var exported=Path.Combine(output,"all-templates-add-on.zip");RecordExport(exported);
            if(OpenExportButton.Visibility!=Visibility.Visible||!StatusText.Text.Contains(exported)||StatusText.ToolTip as string!=exported)throw new Exception("Export location and reveal action are missing.");
            SettingsTabs.SelectedIndex=0;NotesList.SelectedItem=project.Notes.First(n=>n.Template=="Loose");
            var original=Current!;var copied=CopySnapshot();AddPastedLabel(LabelClipboard.Decode(LabelClipboard.Encode(copied)));
            if(project.Notes.Count!=17||Current?.Id==original.Id||Current?.Background!=original.Background||Current?.Amount!=original.Amount)throw new Exception("Paste did not select an independent copy with matching styling.");
            AmountText.Text="$999";RenderPreview();if(original.Amount=="$999")throw new Exception("Editing the pasted label modified the source.");
            UpdateLayout();Snapshot(this,Path.Combine(output,"Label-copy-paste.png"));
            CurrencyText.Text="AMD";DependencyText.Text="NewCurrencyCore";DetectCurrencyDependencies(this,new RoutedEventArgs());
            if(!project.CurrencyDependencies.Contains("AMD")||CurrencyDependencyPanel.Visibility!=Visibility.Visible)throw new Exception("Currency dependency controls did not detect the pack.");
            SettingsTabs.SelectedItem=LabelSetsTab;UpdateLayout();CurrencyDependencyText.BringIntoView();UpdateLayout();Snapshot(this,Path.Combine(output,"Currency-requirement-editor.png"));
            SettingsTabs.SelectedIndex=0;NotesList.SelectedItem=project.Notes.First(n=>n.Template=="Bundled");
            if(BandPanel.Visibility!=Visibility.Visible||!BandInputs.IsEnabled)throw new Exception("Editable band controls are missing from bundled banknotes.");
            var before=Current!.Artwork;BandText.Text="#C83F49";BandBaseText.Text="#F6EDBC";RenderPreview();
            if(Current.Band!="#C83F49"||before.SequenceEqual(Current.Artwork))throw new Exception("Main-editor band colour controls did not update the artwork.");
            UpdateLayout();BandPanel.BringIntoView();UpdateLayout();Snapshot(this,Path.Combine(output,"Band-colour-editor.png"));
            var pattern=Renderer.Png(Renderer.Canvas(192,48,dc=>{dc.DrawRectangle(Renderer.Brush("#005585"),null,new Rect(0,0,192,48));for(int y=4;y<48;y+=8)dc.DrawRectangle(Brushes.White,null,new Rect(0,y,192,2));}));
            Current!.BandTexture=pattern;Current.BandTextureRotation=90;RebuildBandArtwork();
            if(StripeSolidRow.IsEnabled||!RotateStripeButton.IsEnabled||StripeTexturePreview.Source==null)throw new Exception("Pattern mode controls did not replace the solid stripe mode.");
            var mapped=Current.Artwork;RotateStripeTexture(this,new RoutedEventArgs());if(mapped.SequenceEqual(Current.Artwork))throw new Exception("Rotating the band texture did not update its artwork.");
            ClearStripeTexture(this,new RoutedEventArgs());if(!StripeSolidRow.IsEnabled||Current.BandTexture.Length>0)throw new Exception("Use colour did not return to solid band mode.");
            Current.BandTexture=pattern;Current.BandTextureRotation=90;RebuildBandArtwork();UpdateLayout();BandPanel.BringIntoView();UpdateLayout();Snapshot(this,Path.Combine(output,"Band-texture-editor.png"));
            NotesList.SelectedItem=project.Notes.First(n=>n.Template=="Wrapped");
            var single=Current!;
            var looseBytes=single.Artwork;var originalAmount=single.Amount;
            if(BlockFinishPanel.Visibility!=Visibility.Visible)throw new Exception("Missing block finish controls.");
            FineBlockButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            if(single.BlockArtwork!="Wrapped"||single.Artwork.SequenceEqual(looseBytes)||single.Amount!=originalAmount)
                throw new Exception("Film shortcut failed.");
            UpdateLayout();Snapshot(this,Path.Combine(output,"Fine-stretch-denomination.png"));
            ((Button)BlockFinishPanel.Children[0]).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            if(single.BlockArtwork!="Native"||!single.Artwork.SequenceEqual(looseBytes))throw new Exception("Loose block was not restored.");
            NotesList.SelectedItem=project.Notes.First(n=>n.Template=="Wrapped cash");BandText.Text="#228AD1";ResetBandDefaults(this,new RoutedEventArgs());
            if(Current!.Band!="#AEB4B8"||Current.BandBase!="#FFFFFF"||BandText.Text!="#AEB4B8"||BandBaseText.Text!="#FFFFFF")throw new Exception("Reset bands did not apply the shared grey and white defaults to the model and controls.");
            UpdateLayout();BandPanel.BringIntoView();UpdateLayout();Snapshot(this,Path.Combine(output,"Wrapped-default-bands.png"));
            NotesList.SelectedItem=project.Notes.First(n=>n.Template=="Bundled cash");SourceCurrencyChoice.SelectedItem="USD";
            if(GeneratedPanel.Visibility!=Visibility.Visible||BundleLayoutPanel.Visibility!=Visibility.Visible||CashBuildButton.Visibility!=Visibility.Collapsed||BandPanel.Visibility!=Visibility.Collapsed)throw new Exception("Generic bundled cash is missing its layout and currency controls.");
            GenerateArtwork(this,new RoutedEventArgs());
            var unwrappedMixed=Current!.Artwork;
            Current.BundleLayout=null;
            LoadLabel();
            if(GenerateButton.IsEnabled||!Current.Artwork.SequenceEqual(unwrappedMixed))throw new Exception("An older label must retain its artwork until a layout is chosen.");
            BundleLayoutChoice.SelectedValue="Fan";
            if(!GenerateButton.IsEnabled||!Current.Artwork.SequenceEqual(unwrappedMixed))throw new Exception("Choosing a layout must wait for Build before replacing artwork.");
            GenerateArtwork(this,new RoutedEventArgs());
            var fan=Current;
            if(fan.BundleLayout!="Fan"||fan.SourceCurrency!="USD"||fan.BuilderSource.Length>0||fan.Artwork.SequenceEqual(unwrappedMixed))throw new Exception("Fanned bundles did not generate distinct USD artwork.");
            var layoutProject=new Project();
            layoutProject.AddLabel(fan);
            var layoutFile=Path.Combine(output,"Fanned-bundles.clproject");
            layoutProject.Save(layoutFile);
            var reopened=Project.Load(layoutFile).Notes.Single();
            var pastedFan=LabelClipboard.Decode(LabelClipboard.Encode(reopened));
            if(pastedFan.BundleLayout!="Fan"||!pastedFan.Artwork.SequenceEqual(fan.Artwork))throw new Exception("The fan layout was lost on save, reopen or paste.");
            UpdateLayout();Snapshot(this,Path.Combine(output,"Bundle-fan-editor.png"));
            BundleLayoutChoice.SelectedValue="Block";
            GenerateArtwork(this,new RoutedEventArgs());
            if(Current!.BundleLayout!="Block"||!Current.Artwork.SequenceEqual(unwrappedMixed))throw new Exception("Switching back must restore the rendered rectangular block.");
            UpdateLayout();Snapshot(this,Path.Combine(output,"Bundle-block-editor.png"));
            NotesList.SelectedItem=project.Notes.First(n=>n.Template=="Wrapped cash");SourceCurrencyChoice.SelectedItem="USD";
            if(GeneratedPanel.Visibility!=Visibility.Collapsed||!BandInputs.IsEnabled)throw new Exception("Generic wrapped cash must offer editable bands without requiring note generation.");
            BandText.Text="#228AD1";RebuildBandArtwork();
            if(Current!.BuilderSource.Length>0||Current.Artwork.SequenceEqual(unwrappedMixed))throw new Exception("Generic wrapped cash requires a source note or reused unwrapped mixed art.");
            UpdateLayout();Snapshot(this,Path.Combine(output,"Mixed-wrapped-block-editor.png"));
            var opaque=Current.Artwork;
            var caption=Current.Amount;
            if(WrapChoice.SelectedItem is not WrapSource { Block: not null })throw new Exception("Mixed block missing from wrap chooser.");
            ApplyClearWrap(this,new RoutedEventArgs());
            var clear=Current.Artwork;
            if(clear.SequenceEqual(opaque)||clear.SequenceEqual(unwrappedMixed)||Current.Amount!=caption||
                Current.WrapSourceId!=fan.Id||BandPanel.Visibility!=Visibility.Collapsed)throw new Exception("Clear wrap did not use the selected mixed block.");
            var wrapFile=Path.Combine(output,"Clear-film.clproject");
            project.Save(wrapFile);
            var restored=Project.Load(wrapFile).Notes.Single(n=>n.Id==Current.Id);
            if(!restored.Artwork.SequenceEqual(clear)||restored.WrapSourceId!=fan.Id)throw new Exception("Clear film did not survive saving.");
            UpdateLayout();Snapshot(this,Path.Combine(output,"Clear-film-editor.png"));
            WrapChoice.SelectedItem=WrapChoice.Items.Cast<WrapSource>().First(c=>c.Block==null&&c.Currency=="USD");
            ApplyClearWrap(this,new RoutedEventArgs());
            if(Current.WrapSourceId!=null||Current.BuilderStyle!="MixedFilm"||Current.Artwork.SequenceEqual(unwrappedMixed))throw new Exception("Wrapped denominations failed.");
            ApplyOpaqueWrap(this,new RoutedEventArgs());
            if(!Current.Artwork.SequenceEqual(opaque)||BandPanel.Visibility!=Visibility.Visible)throw new Exception("Restoring opaque film lost band settings.");
            SettingsTabs.SelectedItem=LabelSetsTab;CurrentSet!.NoteIds.Clear();LoadSet();ToggleIncludedLabels(this,new RoutedEventArgs());
            if(SelectAllIncluded.IsChecked!=true||CurrentSet.NoteIds.Count!=project.Notes.Count)throw new Exception("Select all did not include the project's labels.");
            var firstIncluded=(CheckBox)SetNotes.Children[0];firstIncluded.IsChecked=false;firstIncluded.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            if(SelectAllIncluded.IsChecked!=null)throw new Exception("Partial label selection did not show an indeterminate checkbox.");
            ToggleIncludedLabels(this,new RoutedEventArgs());if(SelectAllIncluded.IsChecked!=true)throw new Exception("Select all did not complete a partial selection.");
            UpdateLayout();SelectAllIncluded.BringIntoView();UpdateLayout();
            foreach(var row in includedRows)RenderIncluded(row);
            if(includedRows.Any(row=>row.Image.Source==null))throw new Exception("An included label failed to render.");
            UpdateLayout();Snapshot(this,Path.Combine(output,"Included-labels-select-all.png"));
            ToggleIncludedLabels(this,new RoutedEventArgs());if(CurrentSet.NoteIds.Count!=0||SelectAllIncluded.IsChecked!=false)throw new Exception("Select all did not clear the set.");
            var firstSet=CurrentSet;firstSet.NoteIds.Add(project.Notes[0].Id);var earlierSet=new ShopSet{Style="Loose",Name="Earlier loose set"};project.Sets.Add(earlierSet);RefreshLists();SetsList.SelectedItem=earlierSet;LoadSet();ToggleIncludedLabels(this,new RoutedEventArgs());
            if(earlierSet.NoteIds.Any(id=>!Project.CanInclude(project.Notes.Single(n=>n.Id==id),earlierSet))||firstSet.NoteIds.Count!=1)throw new Exception("Bulk selection included incompatible templates or changed another set.");
            var bulk=new Project();var prototype=TemplateCatalog.Create("Coin");for(int i=0;i<65;i++)bulk.Notes.Add(prototype.Duplicate());bulk.Sets.Add(new ShopSet{Style=Project.MixedSet});project=bulk;LoadControls();ToggleIncludedLabels(this,new RoutedEventArgs());
            if(CurrentSet!.NoteIds.Count!=Project.MaxReelsPerSet||SelectAllIncluded.IsChecked!=null||!StatusText.Text.Contains("64 of 65"))throw new Exception("Bulk selection did not respect the 64-design limit.");
            ToggleIncludedLabels(this,new RoutedEventArgs());if(CurrentSet.NoteIds.Count!=0)throw new Exception("Bulk selection at capacity could not be cleared.");
        }
        finally{dirty=false;Close();}
    }
}
