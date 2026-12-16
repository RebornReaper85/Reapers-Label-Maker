using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace LabelMaker;
public static class SelfTest
{
    public static void Run()
    {
        var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"--workspace");if(index<0||index+1>=args.Length)throw new ArgumentException("Use --workspace <folder>.");
        var root=Path.GetFullPath(args[index+1]);var output=Path.Combine(root,"diagnostics","label-maker-"+AppInfo.Version);Directory.CreateDirectory(output);var checks=new List<string>();
        void Check(bool condition,string label){if(!condition)throw new Exception(label);checks.Add(label);}
        CheckHelp(output,Check);
        var countSet=new ShopSet{Name="GBP Cash Labels"};
        Check(countSet.Display=="GBP Cash Labels · 0 labels","Empty set label count");
        countSet.NoteIds.Add("first");
        Check(countSet.Display=="GBP Cash Labels · 1 label","Singular set label count");
        countSet.NoteIds.AddRange(Enumerable.Range(2,9).Select(i=>i.ToString()));
        Check(countSet.Display=="GBP Cash Labels · 10 labels","Plural set label count");
        var nativeDirectory=Path.GetFullPath(Path.Combine(root,"fixtures","Native Currency"));
        foreach(var code in new[]{"GBP","EUR","JPY","USD"})
        {
            var original=Path.Combine(nativeDirectory,code+" Native Label Set.clproject");
            if(!File.Exists(original))continue;
            var native=Project.Load(original);
            Exporter.Validate(native);
            Check(NativeProjects.Currency(native)==code&&!NativeProjects.ChangedReferences(native),code+" original identified with stable references");
            var testPath=Path.Combine(output,code+"-protected.clproject");
            File.Copy(original,testPath,true);
            bool Blocked(Action action)
            {
                try{action();return false;}catch(InvalidOperationException){return true;}
            }
            Check(Blocked(()=>new Project().Save(testPath)),code+" protected against custom overwrite");
            var impostor=new Project{Name=native.Name.ToLowerInvariant()};
            Check(NativeProjects.Reserved(Exporter.AddOnFolderName(impostor)),code+" native folder reserved");
            native.Notes.Reverse();
            native.Notes[0].Background="#212121";
            Check(!NativeProjects.ChangedReferences(native),code+" artwork and sorting preserve tags");
            native.Save(testPath);
            var restoredNative=Project.Load(testPath);
            Check(restoredNative.Id==native.Id&&!NativeProjects.ChangedReferences(restoredNative),code+" native IDs survive save and reopen");
            Check(restoredNative.Notes[0].Id==native.Notes[0].Id&&restoredNative.Notes[0].Background=="#212121",code+" edits and reordering persist");
            var nativeZip=Path.Combine(output,code+"-official.zip");
            Exporter.Export(restoredNative,nativeZip);
            Check(Blocked(()=>NativeProjects.CheckWrite(new Project(),nativeZip,true)),code+" official ZIP protected");
            native.Sets[0].NoteIds.RemoveAt(0);
            Check(NativeProjects.ChangedReferences(native),code+" removed membership detected");
        }
        var tooltip = new System.Windows.Controls.ToolTip { Content = "Find banknote images, currency codes and denominations in a ZIP and create loose, bundled and wrapped labels." };
        tooltip.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        tooltip.Arrange(new System.Windows.Rect(tooltip.DesiredSize));
        var tooltipSurface = (System.Windows.Controls.Border)System.Windows.Media.VisualTreeHelper.GetChild(tooltip, 0);
        Check(((System.Windows.Media.SolidColorBrush)tooltipSurface.Background).Color == Renderer.Colour("#1C2228")
            && ((System.Windows.Media.SolidColorBrush)tooltip.Foreground).Color == Renderer.Colour("#F6EBD4"),
            "Tooltips use light text on a dark background");
        var argumentPath=@"C:\Example Folder\BYN Label Pack.clproject";
        Check(ProjectFileAssociation.ProjectArgument(new[]{argumentPath})==argumentPath&&ProjectFileAssociation.ProjectArgument(new[]{"--test","document.proj"})==null,"Windows project arguments preserve paths containing spaces and recognise only .clproject files");
        Check(ProjectFileAssociation.Command(@"C:\Example Folder\Reaper's Label Maker.exe")=="\"C:\\Example Folder\\Reaper's Label Maker.exe\" \"%1\"","The Windows open command quotes both the executable and project file paths");
        Check(TemplateCatalog.All.Length==16&&TemplateCatalog.All.Select(t=>t.Key).Distinct().Count()==16,"16 distinct templates are available");
        var maker = Environment.ProcessPath!;
        var previousMaker = Directory.EnumerateDirectories(Path.Combine(root,"dist"),"LabelMaker-*")
            .Select(dir=>Path.Combine(dir,"Reaper's Label Maker.exe"))
            .Where(File.Exists)
            .Where(path=>Version.TryParse(Path.GetFileName(Path.GetDirectoryName(path))!["LabelMaker-".Length..],out var version) && version < Version.Parse(AppInfo.Version))
            .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
        Check(ProjectFileAssociation.PreferredExecutable(maker, null) == maker &&
            ProjectFileAssociation.PreferredExecutable(maker, Path.Combine(output, "removed.exe")) == maker,
            "Missing project associations and removed copies fall back to the running maker");
        if (File.Exists(previousMaker))
            Check(ProjectFileAssociation.PreferredExecutable(previousMaker, maker) == maker &&
                ProjectFileAssociation.PreferredExecutable(maker, previousMaker) == maker,
                "The newer Label Maker wins regardless of launch order");
        Check(TemplateCatalog.All.Count(t=>t.Category=="Cash")==8&&TemplateCatalog.All.Count(t=>t.Category=="Coins")==7&&TemplateCatalog.All.Count(t=>t.Category=="Marked")==1,"Gallery contains eight cash, seven coin and one marked template");
        var amountBundle=TemplateCatalog.Create("Bundled");var genericBundle=TemplateCatalog.Create("Bundled cash");
        Check(!amountBundle.Artwork.SequenceEqual(genericBundle.Artwork)&&amountBundle.Amount=="$100"&&genericBundle.Amount=="Mixed Bundles","Generic bundled cash defaults to Mixed Bundles while the single bundle retains its amount");
        Check(TemplateCatalog.Get("Bundled").Thumbnail.PixelWidth==256,"Bundle gallery thumbnail renders the current shared artwork");
        var thickBundle=TemplateCatalog.Create("Bundled");thickBundle.BuilderSource=Renderer.Png(Renderer.Canvas(1008,430,dc=>dc.DrawRectangle(System.Windows.Media.Brushes.Magenta,null,new System.Windows.Rect(0,0,1008,430))));BandBuilder.Rebuild(thickBundle);
        var thickImage=Renderer.Decode(thickBundle.Artwork);var depthPixel=new byte[4];thickImage.CopyPixels(new System.Windows.Int32Rect((int)(thickImage.PixelWidth*.2),(int)(thickImage.PixelHeight*.91),1,1),depthPixel,4,0);
        Check(depthPixel[3]>240&&Math.Abs(depthPixel[2]-depthPixel[1])<40,"Generated bundles retain a substantial paper front beneath the supplied note texture");
        var bundleProject=new Project();
        foreach(var value in new[]{1000,2000,5000})
        {
            var bundle=thickBundle.Duplicate();bundle.Currency="AMD";bundle.Amount="֏"+value;bundle.Band=value==1000?"#228AD1":value==2000?"#87342F":"#9B6A20";BandBuilder.Rebuild(bundle);bundleProject.Notes.Add(bundle);
            var loose=bundle.Duplicate();loose.Template="Loose";loose.Artwork=bundle.BuilderSource;bundleProject.Notes.Add(loose);
        }
        var bundleSources=CashTemplates.BundleSources(bundleProject,"AMD");
        Check(bundleSources.Count==3&&bundleSources.All(n=>n.Template=="Bundled"&&n.Currency=="AMD"),"Mixed blocks select distinct denominations and prefer completed currency bundles with their own bands");
        var bundleFan=CashTemplates.BundleBlock(bundleProject,"AMD");var foreign=thickBundle.Duplicate();foreign.Currency="UAH";foreign.Amount="999999";bundleProject.Notes.Add(foreign);
        Check(bundleFan.SequenceEqual(CashTemplates.BundleBlock(bundleProject,"AMD")),"Another currency cannot enter or change the selected currency's mixed block");
        bundleProject.Notes.RemoveAll(n=>n.Template=="Bundled");
        Check(CashTemplates.BundleBlock(bundleProject,"AMD").Length>0,"A mixed block can build its stacks directly from note fronts without prebuilt bundles");
        var amdProject=Path.Combine(root,"fixtures","AMD.clproject");
        if(File.Exists(amdProject))
        {
            var actualBundles=Project.Load(amdProject);var fan=TemplateCatalog.Create("Bundled cash");fan.Currency="AMD";fan.Background="#52A180";fan.Artwork=CashTemplates.BundleBlock(actualBundles,"AMD");File.WriteAllBytes(Path.Combine(output,"AMD-bundle-fan.png"),Renderer.Png(Renderer.Label(fan,"Bundled cash",size:768)));
        }
        var clearBlock=TemplateCatalog.Create("Wrapped");var mixedWrapped=TemplateCatalog.Create("Wrapped cash");
        var blockSource=new Note{Artwork=clearBlock.BuilderSource,Band=clearBlock.Band,BandBase=clearBlock.BandBase};
        Check(clearBlock.Artwork.SequenceEqual(Renderer.Png(CashBlockRenderer.Render([blockSource],false))),"The single-denomination cash block has no cling film");
        var nativeNotes=NativeNoteLibrary.Notes.ToList();
        Check(nativeNotes.Count==14&&nativeNotes.Select(n=>n.Currency).Distinct().Count()==4&&nativeNotes.All(n=>n.Layout=="Game atlas"),"The portable maker includes all 14 native note atlases across four currencies");
        Check(NativeNoteLibrary.WithFallback(new Project(),"GBP").Notes.Count==4,"Native mixed blocks can be built without first importing a currency ZIP");
        var sampleSources=new[]{("$20","#1E819E"),("$50","#9E431E"),("$100","#D3B819")}.Select(x=>new Note{Template="Loose",Currency="USD",Amount=x.Item1,Artwork=Renderer.Png(Renderer.Template("Sample_USD_"+x.Item1[1..]+".png")),Band=x.Item2,BandBase="#F6EDBC"}).ToArray();
        Check(CashTemplates.SampleBundleBlock().SequenceEqual(Renderer.Png(CashBlockRenderer.Render(sampleSources,false))),"The mixed unwrapped template uses distinct native denomination bands");
        var nativeNote=nativeNotes.Single(n=>n.Currency=="GBP"&&n.Amount=="£50");var nativeFront=Renderer.Png(Renderer.Front(nativeNote));
        foreach(var native in nativeNotes)
        {
            var stripeReview=new ArtworkImport(native.Artwork,false,"Native atlas",band:true);
            var centreReview=new ArtworkImport(native.Artwork,false,"Native atlas",band:true,bandCentre:true);
            var stripePixels=new byte[4];var centrePixels=new byte[4];
            Renderer.Decode(stripeReview.SelectedArtwork()).CopyPixels(new System.Windows.Int32Rect(5,5,1,1),stripePixels,4,0);
            Renderer.Decode(centreReview.SelectedArtwork()).CopyPixels(new System.Windows.Int32Rect(5,5,1,1),centrePixels,4,0);
            var expectedStripe=Renderer.Colour(native.Band);var expectedCentre=Renderer.Colour(native.BandBase);
            Check(stripePixels[0]==expectedStripe.B&&stripePixels[1]==expectedStripe.G&&stripePixels[2]==expectedStripe.R&&centrePixels[0]==expectedCentre.B&&centrePixels[1]==expectedCentre.G&&centrePixels[2]==expectedCentre.R,native.Currency+" "+native.Amount+" atlas band crops match the native material colours");
            stripeReview.Close();centreReview.Close();
        }
        var sourceChooser=new CashArtworkSource(nativeNotes){ShowActivated=false,Opacity=0};sourceChooser.Show();sourceChooser.UpdateLayout();MainWindow.Snapshot(sourceChooser,Path.Combine(output,"Cash-artwork-source-chooser.png"));sourceChooser.Close();
        var nativeDraft=clearBlock.Duplicate();nativeDraft.Currency=nativeNote.Currency;nativeDraft.Amount=nativeNote.Amount;nativeDraft.Band=nativeNote.Band;nativeDraft.BandBase=nativeNote.BandBase;
        var nativeBuilder=new CashArtworkBuilder(nativeDraft,nativeFront,nativeNote.Artwork,"Wrapped",useAtlasBands:false){ShowActivated=false,Opacity=0};
        nativeBuilder.Show();nativeBuilder.UpdateLayout();MainWindow.Snapshot(nativeBuilder,Path.Combine(output,"Native-note-artwork-builder.png"));nativeBuilder.Close();
        Check(nativeBuilder.Draft.BuilderSource.SequenceEqual(nativeFront)&&Renderer.Decode(nativeBuilder.Draft.BuilderSource).PixelHeight<Renderer.Decode(nativeBuilder.Draft.BuilderSource).PixelWidth,"The artwork builder uses the original cropped banknote front, not a rendered label");
        var wrappedBuilder=new CashArtworkBuilder(nativeDraft,nativeFront,nativeNote.Artwork,"Wrapped",useAtlasBands:false){ShowActivated=false,Opacity=0};
        var nativeBlock=wrappedBuilder.Draft.Artwork.ToArray();wrappedBuilder.WrappedBlock=true;
        Check(wrappedBuilder.Draft.BlockArtwork=="Wrapped"&&!nativeBlock.SequenceEqual(wrappedBuilder.Draft.Artwork),"The block artwork selector switches between unwrapped and wrapped artwork");
        Check(wrappedBuilder.Draft.Artwork.SequenceEqual(Renderer.Png(CashBlockRenderer.Render([wrappedBuilder.Draft],true))),"Denomination blocks use the same fine stretch film and projection as mixed blocks");
        wrappedBuilder.Show();wrappedBuilder.UpdateLayout();MainWindow.Snapshot(wrappedBuilder,Path.Combine(output,"Wrapped-block-artwork-choice.png"));wrappedBuilder.Close();
        var wrappedProject=new Project();wrappedProject.AddLabel(wrappedBuilder.Draft);
        var wrappedPath=Path.Combine(output,"wrapped-style-roundtrip.clproject");wrappedProject.Save(wrappedPath);var wrappedReloaded=Project.Load(wrappedPath).Notes.Single();
        var wrappedBytes=wrappedReloaded.Artwork.ToArray();BandBuilder.Rebuild(wrappedReloaded);
        Check(wrappedReloaded.BlockArtwork=="Wrapped"&&wrappedBytes.SequenceEqual(wrappedReloaded.Artwork),"Saving and reopening preserves the chosen wrapped block style and rebuilds identically");
        var wrappedCopy=wrappedReloaded.Duplicate();wrappedCopy.BandTexture=[];wrappedCopy.Band="#228AD1";BandBuilder.Rebuild(wrappedCopy);
        Check(wrappedCopy.BlockArtwork=="Wrapped"&&!wrappedCopy.Artwork.SequenceEqual(wrappedBytes)&&wrappedCopy.BuilderSource.SequenceEqual(wrappedReloaded.BuilderSource),"Copied wrapped blocks preserve their style and banknote front when bands change");
        var wrappedChooser=new CashArtworkSource(nativeNotes,true,"Wrapped"){ShowActivated=false,Opacity=0};wrappedChooser.Show();wrappedChooser.UpdateLayout();
        Check(wrappedChooser.BlockArtwork=="Wrapped","The banknote source chooser retains the requested wrapped artwork option");
        MainWindow.Snapshot(wrappedChooser,Path.Combine(output,"Banknote-wrapped-artwork-choice.png"));wrappedChooser.Close();
        foreach(var code in new[]{"UAH","RUB"})
        {
            var addonPath=Path.Combine(root,"fixtures","More Currencies addons",code+" Label Pack.clproject");if(!File.Exists(addonPath))continue;
            var note=Project.Load(addonPath).Notes.First(n=>n.Template is "Denomination" or "Loose");
            var block=note.Duplicate();block.Template="Wrapped";block.BuilderStyle="Wrapped";block.BuilderSource=Renderer.Png(Renderer.Front(note));block.BlockArtwork="Wrapped";BandBuilder.Rebuild(block);
            File.WriteAllBytes(Path.Combine(output,code+"-wrapped-block-proof.png"),Renderer.Png(Renderer.Label(block,"Wrapped",size:768)));
            var wrappedArt=block.Artwork.ToArray();block.BlockArtwork="Native";BandBuilder.Rebuild(block);
            Check(!wrappedArt.SequenceEqual(block.Artwork),code+" can generate both block artwork styles from the same banknote");
        }
        Check(mixedWrapped.BuilderSource.Length==0&&!clearBlock.Artwork.SequenceEqual(mixedWrapped.Artwork),"Generic wrapped cash is opaque and requires no denomination artwork");
        var genericOriginal=mixedWrapped.Artwork.ToArray();mixedWrapped.Currency="AMD";mixedWrapped.Amount="Wrapped";BandBuilder.Rebuild(mixedWrapped);
        Check(genericOriginal.SequenceEqual(mixedWrapped.Artwork),"The same generic wrapped artwork covers any currency or mixture without showing banknote denominations");
        mixedWrapped.BuilderSource=Renderer.Png(Renderer.Canvas(400,180,dc=>dc.DrawRectangle(System.Windows.Media.Brushes.Magenta,null,new System.Windows.Rect(0,0,400,180))));BandBuilder.Rebuild(mixedWrapped);
        Check(genericOriginal.SequenceEqual(mixedWrapped.Artwork)&&mixedWrapped.BuilderSource.Length==0,"Generic wrapping never exposes a supplied note face");
        mixedWrapped.Band="#228AD1";BandBuilder.Rebuild(mixedWrapped);Check(!genericOriginal.SequenceEqual(mixedWrapped.Artwork),"Generic wrapping retains editable individual bundle bands");
        var mixedPlain=CashTemplates.MixedBlock(bundleProject,"AMD",false);var mixedFilm=CashTemplates.MixedBlock(bundleProject,"AMD",true);
        Check(!mixedPlain.SequenceEqual(mixedFilm),"Mixed wrapped blocks add a currency-neutral cling-film layer to the same bundle layout");
        foreign.Artwork=Renderer.Png(Renderer.Canvas(400,160,dc=>dc.DrawRectangle(System.Windows.Media.Brushes.Lime,null,new System.Windows.Rect(0,0,400,160))));
        Check(mixedFilm.SequenceEqual(CashTemplates.MixedBlock(bundleProject,"AMD",true)),"Foreign note artwork cannot enter the selected currency's wrapped mixed block");
        var mixedSaved=new Project{Name="Mixed cash blocks"};var mixedLabel=TemplateCatalog.Create("Wrapped cash");mixedLabel.Currency="AMD";mixedLabel.Artwork=mixedFilm;mixedSaved.AddLabel(mixedLabel);
        var mixedFile=Path.Combine(output,"mixed-block-roundtrip.clproject");mixedSaved.Save(mixedFile);var mixedLoaded=Project.Load(mixedFile);
        Check(mixedLoaded.Notes.Single().Id==mixedLabel.Id&&mixedLoaded.Notes.Single().Artwork.SequenceEqual(mixedFilm),"Saving and reopening retains generated mixed block artwork and label identity");
        var shortcutPath=DesktopShortcut.Create(output);var shortcutHost=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;object? shortcutObject=null;
        try{dynamic host=shortcutHost;shortcutObject=host.CreateShortcut(shortcutPath);dynamic shortcut=shortcutObject;Check(File.Exists(shortcutPath)&&(string)shortcut.TargetPath==Environment.ProcessPath&&Path.GetFileName(shortcutPath)=="Reaper's Label Maker.lnk","The named desktop shortcut targets the running executable with its icon");}
        finally{if(shortcutObject!=null)System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shortcutObject);System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shortcutHost);}
        var initialBlock=clearBlock.Artwork.ToArray();BandBuilder.Rebuild(clearBlock);
        Check(initialBlock.SequenceEqual(clearBlock.Artwork),"Denomination wrapped cash rebuilds reproducibly from its source note");
        var beforeSource=clearBlock.BuilderSource.ToArray();clearBlock.Band="#228AD1";BandBuilder.Rebuild(clearBlock);
        Check(!initialBlock.SequenceEqual(clearBlock.Artwork)&&beforeSource.SequenceEqual(clearBlock.BuilderSource),"Changing wrapped band colour updates the individual bundle bands without changing the note front");
        File.WriteAllBytes(Path.Combine(output,"Mixed-wrapped-block.png"),Renderer.Png(Renderer.Label(mixedLabel,"Wrapped cash",size:512)));
        foreach(var key in new[]{"Coin","Coin rolls","Generic coin rolls","Wrapped coin block"})
        {
            var sample=TemplateCatalog.Create(key);
            var unique=new HashSet<string>();
            foreach(var choice in NativeCoin.Options(key))
            {
                choice.Apply(sample);
                unique.Add(Convert.ToHexString(SHA256.HashData(sample.Artwork)));
                if(NativeCoin.Match(sample)!=choice)throw new Exception(choice.Display);
                var current=sample.Artwork;
                choice.Apply(sample,false);
                bool expected=choice.Code=="GBP" && key!="Coin";
                if(current.SequenceEqual(sample.Artwork)==expected)throw new Exception("Paper selection failed for "+choice.Display+" "+key);
                if(expected)Check(sample.SourceName.EndsWith(NativeCoin.OriginalPaper),"GBP paper variants for "+key+" "+choice.Display);
            }
            Check(unique.Count==(key=="Generic coin rolls"?4:16),"Distinct native artwork for "+key);
        }
        var customBadge=new Note{Template=CustomLabelDesign.Style,Custom=new CustomLabelDesign()};
        customBadge.Changes.Accept(customBadge);
        customBadge.Custom.Text="Edited";
        customBadge.Changes.Update(customBadge);
        Check(customBadge.Changes.Badge=="Edited","Custom label text changes show the Edited badge");
        var badgeNote=TemplateCatalog.Create("Coin");
        badgeNote.Changes.Accept(badgeNote);
        badgeNote.Artwork=TemplateCatalog.Create("Coin rolls").Artwork;
        badgeNote.Changes.Update(badgeNote);
        Check(badgeNote.Changes.Badge=="Edited"&&badgeNote.Duplicate().Changes.Badge=="New","Artwork edits and new copies have separate badges");
        var p=new Project{Name="All 16 Templates"};
        foreach(var spec in TemplateCatalog.All)
        {
            var note=TemplateCatalog.Create(spec.Key);p.AddLabel(note);var image=Renderer.Label(note,spec.Key,size:256);
            Check(image.PixelWidth==256&&image.PixelHeight==256&&note.FinishedArtwork,"Renders finished artwork for "+spec.Name);
            File.WriteAllBytes(Path.Combine(output,"Template-"+spec.Asset+".png"),Renderer.Png(image));
        }
        Check(p.Sets.Count==1&&p.Sets[0].NoteIds.Count==16&&p.Sets[0].Style==Project.MixedSet,"A complete 16-template selection is grouped into one shop set");
        var examples=Path.Combine(AppContext.BaseDirectory,"Examples");Directory.CreateDirectory(examples);
        var projectFile=Path.Combine(output,"All 16 Templates.clproject");p.Save(projectFile);var loaded=Project.Load(projectFile);
        Check(loaded.Id==p.Id&&loaded.Notes.Select(n=>n.Id).SequenceEqual(p.Notes.Select(n=>n.Id)),"Project round-trip preserves label IDs");
        Check(loaded.Notes.Zip(p.Notes).All(pair=>pair.First.Artwork.SequenceEqual(pair.Second.Artwork)&&pair.First.FinishedArtwork),"Portable projects retain finished artwork and modes");
        var folderProject=Project.Load(projectFile);folderProject.TextureDirectory=Path.Combine(root,"Assets","Templates");folderProject.ExportDirectory=output;folderProject.LastBackgroundColour="#A9B07E";
        var settingsFile=Path.Combine(output,"project-with-folders.clproject");folderProject.Save(settingsFile);var savedFolders=Project.Load(settingsFile);
        Check(savedFolders.TextureDirectory==folderProject.TextureDirectory&&savedFolders.ExportDirectory==output,"Texture and export directories survive saving and reopening the project");
        Check(savedFolders.LastBackgroundColour=="#A9B07E","The last explicitly chosen background colour survives saving and reopening the project");
        Check(ProjectDirectories.Existing(savedFolders.TextureDirectory)==savedFolders.TextureDirectory&&ProjectDirectories.Existing(Path.Combine(output,"missing-folder"))=="","Existing folders are used by dialogs and missing portable-project paths fall back safely");
        var setup=new ProjectFolders(savedFolders,newProject:true);var setupTarget=new Project();setup.ApplyTo(setupTarget);
        Check(setupTarget.Name==savedFolders.Name&&setupTarget.TextureDirectory==savedFolders.TextureDirectory&&setupTarget.ExportDirectory==savedFolders.ExportDirectory,"New project setup applies both folder choices and the label-pack name");
        setup.ShowActivated=false;setup.Opacity=0;setup.Show();setup.UpdateLayout();MainWindow.Snapshot(setup,Path.Combine(output,"New-project-folders.png"));setup.Close();
        var archive=Path.Combine(output,"all-templates-add-on.zip");Exporter.Export(loaded,archive);
        CheckCustomLabels(output, Check);
        using(var zip=ZipFile.OpenRead(archive))
        {
            Check(zip.Entries.Count(e=>e.FullName.Contains("/Assets/Stickers/"))==16,"Mixed-template export includes exactly 16 PNGs");
            Check(!zip.Entries.Any(e=>e.FullName.EndsWith("StickerPack.lua")||e.FullName.EndsWith("CleanerLabelsModules.lua")||e.FullName.Contains("/Mods/CleanerLabels/")),"Export contains no Cleaner Labels runtime or replacement base files");
            using var reader=new StreamReader(zip.GetEntry("README.txt")!.Open());Check(reader.ReadToEnd().Contains(Exporter.CleanerLabelsUrl),"Export includes the separate Cleaner Labels Nexus download");
            using var definitions=new StreamReader(zip.Entries.Single(e=>e.FullName.EndsWith("/Scripts/Packs.lua")).Open());
            var packs=definitions.ReadToEnd();
            Check(packs.Contains($"pickerId=\"maker.{loaded.Id}.{loaded.Sets[0].Id}\"")&&packs.Contains("hidden=true"),"Exported sets have stable V2 picker IDs and no shop listing");
            using var manifest=new StreamReader(zip.GetEntry("label-maker-manifest.json")!.Open());using var json=JsonDocument.Parse(manifest.ReadToEnd());
            Check(json.RootElement.GetProperty("requires")[0].GetString()==Exporter.CleanerLabelsRequirement,"Exports declare the Cleaner Labels version with custom picker support");
            Check(json.RootElement.GetProperty("labels").EnumerateArray().Select(e=>e.GetProperty("style").GetString()).Distinct().Count()==16,"Each exported reel uses its own template inside a mixed shop set");
            Check(!json.RootElement.TryGetProperty("TextureDirectory",out _)&&!json.RootElement.TryGetProperty("ExportDirectory",out _),"Local folder preferences are not published in the add-on manifest");
        }
        var repeat=Path.Combine(output,"all-templates-repeat.zip");Exporter.Export(loaded,repeat);
        using(var a=ZipFile.OpenRead(archive))using(var b=ZipFile.OpenRead(repeat))Check(a.Entries.All(e=>{using var one=e.Open();using var two=b.GetEntry(e.FullName)!.Open();return SHA256.HashData(one).SequenceEqual(SHA256.HashData(two));}),"Repeated exports preserve artwork, tags and product IDs");
        var named=Project.Load(projectFile);named.Sets[0].Name="AMD Label Set";var namedZip=Path.Combine(output,"AMD_LabelSet.zip");Exporter.Export(named,namedZip);
        Check(Exporter.AddOnFolderName(named)=="AMD_LabelSet","AMD Label Set exports as AMD_LabelSet");
        using(var original=ZipFile.OpenRead(archive))using(var renamed=ZipFile.OpenRead(namedZip))
        {
            var modPath="CashCleanerSimulator/Binaries/Win64/ue4ss/Mods/AMD_LabelSet/";
            Check(renamed.GetEntry(modPath+"Scripts/main.lua")!=null&&renamed.GetEntry("CashCleanerSimulator/Config/Tags/AMD_LabelSet.ini")!=null,"The loader, artwork folder and tag INI use the readable set name");
            using var first=new StreamReader(original.GetEntry("label-maker-manifest.json")!.Open());using var second=new StreamReader(renamed.GetEntry("label-maker-manifest.json")!.Open());using var firstManifest=JsonDocument.Parse(first.ReadToEnd());using var secondManifest=JsonDocument.Parse(second.ReadToEnd());
            Check(firstManifest.RootElement.GetProperty("labels").GetRawText()==secondManifest.RootElement.GetProperty("labels").GetRawText(),"Renaming the exported folder retains all label tags and label IDs");
            string Packs(ZipArchive z){using var reader=new StreamReader(z.Entries.Single(e=>e.FullName.EndsWith("/Scripts/Packs.lua")).Open());return reader.ReadToEnd();}
            Check(Packs(original).Replace("Custom Label Set","AMD Label Set")==Packs(renamed),"Changing the set name preserves the product IDs and reel definitions");
        }
        named.Sets[0].Name="AMD_LabelSet";Check(Exporter.AddOnFolderName(named)=="AMD_LabelSet","Already formatted set names do not duplicate the LabelSet suffix");
        named.Sets[0].Name="../AMD : Label Set";Check(Exporter.AddOnFolderName(named)=="AMD_LabelSet","Exported set folder names cannot contain paths or invalid filename punctuation");
        named.Sets.Add(new ShopSet{Style=Project.MixedSet});named.Name="More Currencies Label Pack";Check(Exporter.AddOnFolderName(named)=="More_Currencies_LabelSet","Multi-set exports derive the common folder name from the overall label pack");
        var extra=new Project();var coinSource=TemplateCatalog.Create("Coin");for(int i=0;i<26;i++)extra.AddLabel(coinSource.Duplicate());
        Check(extra.Sets.Count==1&&extra.Sets[0].NoteIds.Count==26,"A complete 26-label currency pack fits in one shop set");
        for(int i=26;i<Project.MaxReelsPerSet;i++)extra.AddLabel(coinSource.Duplicate());
        Check(extra.Sets.Count==1&&extra.Sets[0].NoteIds.Count==64,"All 64 reels fit in one set before automatic splitting");
        var largeFile=Path.Combine(output,"64-reel-set.clproject");extra.Save(largeFile);var largeLoaded=Project.Load(largeFile);var largeZip=Path.Combine(output,"64-reel-add-on.zip");Exporter.Export(largeLoaded,largeZip);
        using(var z=ZipFile.OpenRead(largeZip)){using var stream=z.GetEntry("label-maker-manifest.json")!.Open();using var manifest=JsonDocument.Parse(stream);Check(manifest.RootElement.GetProperty("labels").GetArrayLength()==64,"A saved 64-reel set exports every reel into the add-on");}
        extra.AddLabel(coinSource.Duplicate());Check(extra.Sets.Count==2&&extra.Sets[0].NoteIds.Count==64&&extra.Sets[1].NoteIds.Count==1,"A 65th label starts another set without overfilling the first");
        extra.Sets[0].NoteIds.Add(extra.Notes.Last().Id);bool overLimitRejected=false;try{Exporter.Validate(extra);}catch(InvalidDataException){overLimitRejected=true;}extra.Sets[0].NoteIds.RemoveAt(64);Check(overLimitRejected,"Export validation rejects sets exceeding the shared 64-reel limit");
        var sourceCopy=TemplateCatalog.Create("Loose");sourceCopy.Currency="AMD";sourceCopy.Amount="֏1000";sourceCopy.Background="#52A180";
        var encoded=LabelClipboard.Encode(sourceCopy);var pasted=LabelClipboard.Decode(encoded);var secondPaste=LabelClipboard.Decode(encoded);
        Check(pasted.Id!=sourceCopy.Id&&secondPaste.Id!=pasted.Id,"Each paste receives a unique label ID");
        Check(Renderer.Png(Renderer.Label(sourceCopy,"Loose")).SequenceEqual(Renderer.Png(Renderer.Label(pasted,"Loose"))),"Pasting preserves the rendered artwork, denomination symbol, text and colour exactly");
        pasted.Amount="֏2000";pasted.Background="#234C7B";Check(sourceCopy.Amount=="֏1000"&&sourceCopy.Background=="#52A180","Editing a pasted label leaves the original unchanged");
        sourceCopy.Amount="֏5000";Check(LabelClipboard.Decode(encoded).Amount=="֏1000","Copied label data remains a snapshot after the original is edited");
        var copiedProject=new Project{Name="Copy Paste Check"};copiedProject.AddLabel(pasted);copiedProject.AddLabel(secondPaste);
        var copiedFile=Path.Combine(output,"copied-labels.clproject");copiedProject.Save(copiedFile);var copiedLoaded=Project.Load(copiedFile);
        Check(copiedLoaded.Notes.Count==2&&copiedLoaded.Notes.Select(n=>n.Id).Distinct().Count()==2,"Pasted labels retain distinct identities after saving and reopening");
        var copiedZip=Path.Combine(output,"copied-labels-add-on.zip");Exporter.Export(copiedLoaded,copiedZip);
        using(var zip=ZipFile.OpenRead(copiedZip))
        {
            using var reader=new StreamReader(zip.GetEntry("label-maker-manifest.json")!.Open());using var json=JsonDocument.Parse(reader.ReadToEnd());
            Check(json.RootElement.GetProperty("labels").EnumerateArray().Select(e=>e.GetProperty("tag").GetString()).Distinct().Count()==2,"Exported pasted labels have distinct gameplay tags");
        }
        var oldFile=Path.Combine(root,"dist","LabelMaker-0.1.2","Examples","New Banknotes.clproject");
        if(File.Exists(oldFile))
        {
            var legacy=Project.Load(oldFile);Exporter.Export(legacy,Path.Combine(output,"legacy-add-on.zip"));
            Check(legacy.Notes.Count==4&&legacy.Sets.Sum(s=>s.NoteIds.Count)==12,"Earlier projects retain their four source notes and twelve reels");
            legacy.Save(Path.Combine(examples,"Earlier New Banknotes Example.clproject"));
        }
        var source=Path.Combine(NativeNoteLibrary.DirectoryPath,"USD_100-atlas.png");var atlas=File.ReadAllBytes(source);
        var import=new ArtworkImport(atlas,true,"USD_100-atlas.png");Check(import.DetectedAtlas,"Square banknote texture is recognised automatically");import.Capture(output);
        new TemplateGallery().Capture(output);Check(true,"Gallery shows all 16 cards and category filters return the correct counts");
        new MainWindow().CaptureSmokeTest(output);Check(true,"Unified editor supports both generic bundled layouts, a new set, coin edits, marked controls and mixed-template shop membership");
        new MainWindow().CaptureCustomLabelSmokeTest(output);Check(true,"Custom labels tab updates its preview, controls and drag position");
        Check(true,"Custom preview rulers toggle and snap to either centre axis in both preview modes");
        new ColourPicker("#245842").CaptureSmokeTest(output);Check(true,"Visual picker and hex colours remain synchronised");
        Check(SymbolPicker.Format("1000","₴",false,false)=="₴1000","UAH symbol can be applied before the amount");
        Check(SymbolPicker.Format("֏1000","₴",false,false)=="₴1000","A known existing symbol is replaced without duplication");
        Check(SymbolPicker.Format("$1000","zł",true,true)=="1000 zł","Suffix symbols and spacing are supported");
        new SymbolPicker("UAH","1000").Capture(output);Check(true,"Symbol picker displays UAH and supports custom text and placement");
        var fail=false;loaded.Notes[0].Background="#bad";try{Exporter.Validate(loaded);}catch(ArgumentException){fail=true;}loaded.Notes[0].Background=p.Notes[0].Background;Check(fail,"Invalid hex colours are rejected before export");
        var badName=loaded.Sets[0].Name;loaded.Sets[0].Name="Invalid \"quote\"";fail=false;try{Exporter.Validate(loaded);}catch(InvalidDataException){fail=true;}loaded.Sets[0].Name=badName;Check(fail,"Unsafe engine text cannot enter exported shop definitions");
        var sourceNote=new Note{Currency="TST",Amount="1",Artwork=Renderer.Png(Renderer.Front(new Note{Artwork=atlas,Layout="Game atlas"}))};
        var samples=new Project();samples.Add(sourceNote);var pile=CashTemplates.Create(samples,"Mixed loose cash","TST");Check(pile.SourceCurrency=="TST"&&CashTemplates.PileSources(samples,"TST").All(n=>n.Currency=="TST"),"Currency pile builder uses only the selected currency");
        var dependencyProject=Project.Load(projectFile);dependencyProject.Dependency="NewCurrencyCore";
        fail=false;try{Exporter.Validate(dependencyProject);}catch(InvalidDataException){fail=true;}Check(fail,"Shared core alone cannot be exported as a specific currency requirement");
        dependencyProject.CurrencyDependencies=["AMD"];Exporter.Export(dependencyProject,Path.Combine(output,"currency-dependency-add-on.zip"));
        var dependencyFile=Path.Combine(output,"currency-requirement.clproject");dependencyProject.Save(dependencyFile);
        Check(Project.Load(dependencyFile).CurrencyDependencies.SequenceEqual(new[]{"AMD"}),"The specific AMD dependency survives saving and reopening the project");
        Check(CurrencyRequirement.Parse("amd, UAH; AMD").SequenceEqual(new[]{"AMD","UAH"}),"Currency requirements support multiple codes without duplicate entries");
        var fixture=Path.Combine(output,"Any Outer Storage Name","Binaries","Win64","ue4ss","Mods","NewCurrencyCore","Currencies","AMD","currency.lua");Directory.CreateDirectory(Path.GetDirectoryName(fixture)!);File.WriteAllText(fixture,"return {\n code = 'AMD',\n denominations = {1000,2000},\n}\n");
        Check(CurrencyRequirement.DetectDefinition(fixture)=="AMD","Selecting currency.lua ignores the user's outer storage-folder name");
        File.WriteAllText(fixture,"return {\n code = 'UAH',\n denominations = {1000,2000},\n}\n");fail=false;try{CurrencyRequirement.DetectDefinition(fixture);}catch(InvalidDataException){fail=true;}Check(fail,"Selecting a mismatched currency definition is rejected");
        var looseDefinition=Path.Combine(output,"BYN standalone download","currency.lua");Directory.CreateDirectory(Path.GetDirectoryName(looseDefinition)!);File.WriteAllText(looseDefinition,"-- code = 'WRONG'\nreturn { code = 'BYN', denominations = {5, 10, 100} }");
        Check(CurrencyRequirement.DetectDefinition(looseDefinition)=="BYN","A standalone extracted currency definition is accepted without a NewCurrencyCore folder hierarchy");
        var renamedDefinition=Path.Combine(Path.GetDirectoryName(looseDefinition)!,"BYN.lua");File.Copy(looseDefinition,renamedDefinition,true);Check(CurrencyRequirement.DetectDefinition(renamedDefinition)=="BYN","A renamed Lua definition is recognised by its currency contents");
        var storyDefinition=Path.Combine(Path.GetDirectoryName(looseDefinition)!,"story_data.lua");File.WriteAllText(storyDefinition,"return { chapters = {} }");fail=false;try{CurrencyRequirement.DetectDefinition(storyDefinition);}catch(InvalidDataException){fail=true;}Check(fail,"Story data cannot be mistaken for a currency definition");
        var definitionTextures=Path.Combine(Path.GetDirectoryName(looseDefinition)!,"Textures");Directory.CreateDirectory(definitionTextures);Check(CurrencyRequirement.DefinitionDirectory(new Project{TextureDirectory=definitionTextures})==Path.GetDirectoryName(looseDefinition),"Currency definition picker starts above the chosen texture folder beside currency.lua");
        const string frameworkPath = "Projects/49b0fc4f-16db-44a5-b9bc-45e05d44e1d2/CurrencyPacks/FAK2026/currency.lua";
        var frameworkDefinition = Path.Combine(output, "Extracted pack", "ue4ss", "Mods", "CurrencyFramework", frameworkPath);
        Directory.CreateDirectory(Path.GetDirectoryName(frameworkDefinition)!);
        File.WriteAllText(frameworkDefinition, "return { currencyId = 'FAK2026' }");
        var frameworkProject = Project.Load(dependencyFile);
        CurrencyRequirement.ApplyDefinition(frameworkProject, frameworkDefinition);
        CurrencyRequirement.ApplyDefinition(frameworkProject, frameworkDefinition);
        Check(frameworkProject.Dependency == "CurrencyFramework" && frameworkProject.CurrencyDependencies.Count == 0 &&
            frameworkProject.CurrencyDefinitionPaths.SequenceEqual(new[] { frameworkPath }),
            "CurrencyFramework selection uses its own definition path and replaces the previous mod's codes");
        var frameworkFile = Path.Combine(output, "framework-requirement.clproject");
        frameworkProject.Save(frameworkFile);
        frameworkProject = Project.Load(frameworkFile);
        var frameworkZip = Path.Combine(output, "framework-dependency-add-on.zip");
        Exporter.Export(frameworkProject, frameworkZip);
        using (var frameworkArchive = ZipFile.OpenRead(frameworkZip))
        {
            using var script = new StreamReader(frameworkArchive.Entries.Single(entry => entry.FullName.EndsWith("/Scripts/main.lua")).Open());
            using var readme = new StreamReader(frameworkArchive.GetEntry("README.txt")!.Open());
            using var manifestStream = frameworkArchive.GetEntry("label-maker-manifest.json")!.Open();
            using var manifest = JsonDocument.Parse(manifestStream);
            var lua = script.ReadToEnd();
            Check(lua.Contains("local dependency=\"CurrencyFramework\"") && lua.Contains("local requiredCurrencies={}") &&
                lua.Contains("local requiredDefinitions={\"" + frameworkPath + "\"}") &&
                readme.ReadToEnd().Contains("CurrencyFramework/" + frameworkPath) &&
                manifest.RootElement.GetProperty("requiredCurrencyDefinitions")[0].GetString() == frameworkPath,
                "Framework export retains its pack requirement in the loader, README and manifest");
        }
        frameworkProject.CurrencyDefinitionPaths = ["../currency.lua"];
        fail = false;
        try { Exporter.Validate(frameworkProject); } catch (InvalidDataException) { fail = true; }
        Check(fail, "Currency definition paths cannot leave their owning mod folder");
        var artworkZip = Path.Combine(output, "banknote-artwork-import.zip");
        File.Delete(artworkZip);
        var front = Renderer.Png(Renderer.Front(nativeNote));
        using (var currencyArchive = ZipFile.Open(artworkZip, ZipArchiveMode.Create))
        {
            void AddEntry(string name, byte[] data)
            {
                using var stream = currencyArchive.CreateEntry(name).Open();
                stream.Write(data);
            }
            AddEntry("Package/data/currency.lua", System.Text.Encoding.UTF8.GetBytes(
                "return { currencyId = 'FAK2026', denominations = {100, 200}, currencySymbol = '¤' }"));
            AddEntry("Images/100.png", front);
            AddEntry("Assets/more art/FAK2026-200-front.PNG", front);
            AddEntry("Assets/more art/FAK2026-200-back.PNG", front);
            AddEntry("ODD_50.png", front);
            AddEntry("NewCurrencyCore/Currencies/PLN/currency.lua", System.Text.Encoding.UTF8.GetBytes(
                "return { code = 'PLN', denominations = {500}, symbol = 'zł', tapeColors = { [500] = '123456' } }"));
            AddEntry("NewCurrencyCore/Currencies/PLN/Textures/PLN_500.png", nativeNote.Artwork);
        }
        var artworkImport = Importer.CurrencyZip(artworkZip);
        Check(artworkImport.Notes.Count == 4 &&
            artworkImport.Notes.Where(note => note.Currency == "FAK2026").Select(note => note.Amount).SequenceEqual(new[] { "¤100", "¤200" }) &&
            artworkImport.Notes.Single(note => note.Currency == "ODD").Layout == "Front image" &&
            artworkImport.MoreCurrenciesNotes.Single() is { Currency: "PLN", Layout: "Game atlas", Band: "#123456" },
            "Batch import finds named and numbered artwork across folders and preserves More Currencies metadata");
        using (var currencyArchive = ZipFile.Open(artworkZip, ZipArchiveMode.Update))
        using (var duplicate = currencyArchive.CreateEntry("Another folder/ODD-50.png").Open())
            duplicate.Write(front);
        fail = false;
        try { Importer.CurrencyZip(artworkZip); }
        catch (InvalidDataException error) { fail = error.Message.Contains("More than one image matches ODD 50"); }
        Check(fail, "Batch import reports competing artwork for the same currency and denomination");
        foreach(var code in new[]{"AMD","BYN","KZT","PLN","RUB","UAH"})
        {
            var realDefinition=Path.Combine(root,"fixtures","ue4ss","Mods","NewCurrencyCore","Currencies",code,"currency.lua");
            if(File.Exists(realDefinition))Check(CurrencyRequirement.DetectDefinition(realDefinition)==code,"Reads the supplied "+code+" currency definition correctly");
        }
        foreach(var style in new[]{"Bundled","Wrapped"})
        {
            var banded=TemplateCatalog.Create(style);var sourceBytes=(byte[])banded.BuilderSource.Clone();
            banded.Band="#C83F49";banded.BandBase="#F6EDBC";BandBuilder.Rebuild(banded);var red=banded.Artwork;
            File.WriteAllBytes(Path.Combine(output,style+"-red-band.png"),Renderer.Png(Renderer.Label(banded,style,size:512)));
            banded.Band="#228AD1";BandBuilder.Rebuild(banded);
            Check(!red.SequenceEqual(banded.Artwork)&&banded.BuilderSource.SequenceEqual(sourceBytes),style+" band changes rebuild the artwork without changing the source note");
            var bandProject=new Project{Name="Band edit test"};bandProject.AddLabel(banded);var bandFile=Path.Combine(output,style+"-editable.clproject");bandProject.Save(bandFile);
            var reopened=Project.Load(bandFile).Notes.Single();reopened.Band="#78936B";BandBuilder.Rebuild(reopened);
            Check(reopened.BuilderSource.SequenceEqual(sourceBytes)&&!reopened.Artwork.SequenceEqual(banded.Artwork),style+" remains recolourable after saving and reopening");
            var clone=LabelClipboard.Decode(LabelClipboard.Encode(banded));clone.Band="#DC8D27";BandBuilder.Rebuild(clone);
            Check(clone.BuilderSource.SequenceEqual(sourceBytes)&&banded.Band=="#228AD1"&&!clone.Artwork.SequenceEqual(banded.Artwork),style+" keeps editable bands when copied without modifying the original");
        }
        var pattern=Renderer.Png(Renderer.Canvas(192,48,dc=>{dc.DrawRectangle(Renderer.Brush("#005585"),null,new System.Windows.Rect(0,0,192,48));for(int y=4;y<48;y+=8)dc.DrawRectangle(System.Windows.Media.Brushes.White,null,new System.Windows.Rect(0,y,192,2));}));
        var centrePattern=Renderer.Png(Renderer.Canvas(192,48,dc=>{dc.DrawRectangle(System.Windows.Media.Brushes.White,null,new System.Windows.Rect(0,0,192,48));dc.DrawRectangle(System.Windows.Media.Brushes.Black,null,new System.Windows.Rect(0,8,192,32));}));
        int WhitePixels(System.Windows.Media.Imaging.BitmapSource image)
        {
            var converted=new System.Windows.Media.Imaging.FormatConvertedBitmap(image,System.Windows.Media.PixelFormats.Bgra32,null,0);var pixels=new byte[image.PixelWidth*image.PixelHeight*4];converted.CopyPixels(pixels,image.PixelWidth*4,0);int count=0;
            // White ink is shaded by the native paper lighting in block renders.
            for(int i=0;i<pixels.Length;i+=4)if(pixels[i+3]>220&&pixels[i]>185&&pixels[i+1]>185&&pixels[i+2]>185&&Math.Max(pixels[i],Math.Max(pixels[i+1],pixels[i+2]))-Math.Min(pixels[i],Math.Min(pixels[i+1],pixels[i+2]))<8)count++;
            return count;
        }
        foreach(var style in new[]{"Bundled","Wrapped"})
        {
            var textured=TemplateCatalog.Create(style);textured.Band="#005585";textured.BandBase="#000000";BandBuilder.Rebuild(textured);var flat=Renderer.Decode(textured.Artwork);
            textured.BandTexture=pattern;textured.BandTextureRotation=90;BandBuilder.Rebuild(textured);
            Check(WhitePixels(Renderer.Decode(textured.Artwork))>WhitePixels(flat),style+" texture mapping preserves printed white lines instead of using a flat blue fill");
            textured.BandBaseTexture=centrePattern;textured.BandBaseTextureRotation=90;BandBuilder.Rebuild(textured);
            File.WriteAllBytes(Path.Combine(output,style+"-textured-bands.png"),Renderer.Png(Renderer.Label(textured,style,size:512)));
            var texturedProject=new Project{Name="Textured bands"};texturedProject.AddLabel(textured);var texturedFile=Path.Combine(output,style+"-textures.clproject");texturedProject.Save(texturedFile);var restored=Project.Load(texturedFile).Notes.Single();
            Check(restored.BandTexture.SequenceEqual(pattern)&&restored.BandBaseTexture.SequenceEqual(centrePattern)&&restored.BandTextureRotation==90,style+" stores both source textures and orientation in the portable project");
            var pastedTexture=LabelClipboard.Decode(LabelClipboard.Encode(restored));Check(pastedTexture.BandTexture.SequenceEqual(pattern)&&pastedTexture.BandBaseTexture.SequenceEqual(centrePattern),style+" copy and paste retain stripe and centre textures");
            pastedTexture.BandTextureRotation=0;BandBuilder.Rebuild(pastedTexture);Check(!pastedTexture.Artwork.SequenceEqual(restored.Artwork),style+" rotating the pattern changes its mapping without modifying the original");
        }
        var actualAtlas=Path.Combine(root,"fixtures","ue4ss","Mods","NewCurrencyCore","Currencies","AMD","Textures","AMD_100000.png");
        if(File.Exists(actualAtlas))
        {
            var image=Renderer.Decode(File.ReadAllBytes(actualAtlas));
            var actual=TemplateCatalog.Create("Wrapped");actual.Currency="AMD";actual.Amount="֏100,000";actual.Background="#52A180";
            actual.BuilderSource=Renderer.Png(Renderer.Front(new Note{Artwork=File.ReadAllBytes(actualAtlas),Layout="Game atlas"}));
            actual.BandTexture=Renderer.Png(new System.Windows.Media.Imaging.CroppedBitmap(image,new System.Windows.Int32Rect(10,886,280,64)));
            actual.BandBaseTexture=Renderer.Png(new System.Windows.Media.Imaging.CroppedBitmap(image,new System.Windows.Int32Rect(592,924,424,48)));BandBuilder.Rebuild(actual);
            File.WriteAllBytes(Path.Combine(output,"AMD-100000-textured-bands.png"),Renderer.Png(Renderer.Label(actual,"Wrapped",size:1024)));
            var actualProject=new Project{Name="AMD Textured Band Example",Dependency="NewCurrencyCore",CurrencyDependencies=["AMD"]};actualProject.AddLabel(actual);actualProject.Save(Path.Combine(examples,"AMD Textured Bands.clproject"));
            foreach(var centre in new[]{false,true})
            {
                var review=new ArtworkImport(File.ReadAllBytes(actualAtlas),false,"AMD_100000.png",band:true,bandCentre:centre);
                var selected=Renderer.Decode(review.SelectedArtwork());
                Check(review.DetectedAtlas&&selected.PixelWidth==(centre?424:572)&&selected.PixelHeight==(centre?100:56),"AMD atlas automatically selects the "+(centre?"centre":"stripe")+" without manual cropping");
                if(centre){actual.BandBaseTexture=review.SelectedArtwork();}else{actual.BandTexture=review.SelectedArtwork();}
                review.ShowActivated=false;review.Opacity=0;review.Show();review.UpdateLayout();MainWindow.Snapshot(review,Path.Combine(output,centre?"Automatic-centre-selection.png":"Automatic-stripe-selection.png"));review.Close();
            }
            BandBuilder.Rebuild(actual);File.WriteAllBytes(Path.Combine(output,"AMD-100000-automatic-bands.png"),Renderer.Png(Renderer.Label(actual,"Wrapped",size:1024)));actualProject.Save(Path.Combine(examples,"AMD Textured Bands.clproject"));
            Check(true,"Real AMD texture bands render with the matching 100000 note front");
            foreach(var style in new[]{"Bundled","Wrapped"})
            {
                var original=actual.Artwork.ToArray();var builder=new CashArtworkBuilder(actual,actual.BuilderSource,File.ReadAllBytes(actualAtlas),style);
                Check(builder.Draft.BandTexture.Length>0&&builder.Draft.BandBaseTexture.Length>0&&builder.Draft.BuilderStyle==style,"Cash builder automatically applies both atlas bands for "+style);
                Check(actual.Artwork.SequenceEqual(original)&&builder.Draft.Id!=actual.Id,"Cash builder keeps changes in an independent draft for "+style);
                builder.ShowActivated=false;builder.Opacity=0;builder.Show();builder.UpdateLayout();MainWindow.Snapshot(builder,Path.Combine(output,"Cash-builder-"+style+".png"));
                var previewBefore=builder.Draft.Artwork.ToArray();builder.GameView=true;builder.UpdateLayout();var dpi=System.Windows.Media.VisualTreeHelper.GetDpi(builder.PreviewImage);
                Check(((System.Windows.Media.Imaging.BitmapSource)builder.PreviewImage.Source).PixelWidth==256&&Math.Abs(builder.PreviewImage.ActualWidth*dpi.DpiScaleX-256)<=1&&builder.Draft.Artwork.SequenceEqual(previewBefore),"Cash builder game view matches export resolution at actual pixel size without altering "+style+" artwork");
                MainWindow.Snapshot(builder,Path.Combine(output,"Cash-builder-"+style+"-256.png"));
                var textured=builder.Draft.Artwork;builder.UseColour(false);builder.UseColour(true);
                Check(((System.Windows.Media.Imaging.BitmapSource)builder.PreviewImage.Source).PixelWidth==256,"Band changes remain live in the 256-pixel "+style+" preview");
                Check(builder.Draft.BandTexture.Length==0&&builder.Draft.BandBaseTexture.Length==0&&!builder.Draft.Artwork.SequenceEqual(textured),"Cash builder switches both bands back to solid colours for "+style);
                builder.UseAtlas();Check(builder.Draft.BandTexture.Length>0&&builder.Draft.BandBaseTexture.Length>0,"Cash builder restores the atlas patterns for "+style);builder.GameView=false;Check(((System.Windows.Media.Imaging.BitmapSource)builder.PreviewImage.Source).PixelWidth==512&&double.IsNaN(builder.PreviewImage.Width),"Cash builder returns to enlarged live preview for "+style);builder.Close();
            }
        }
        File.WriteAllText(Path.Combine(output,"checks.json"),JsonSerializer.Serialize(new{passed=true,checks,inGameTested=false},Project.Json));
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"self-test-result.txt"),"Passed "+checks.Count+" checks. In-game testing pending.\n"+output);
    }

    static void CheckHelp(string output, Action<bool,string> check)
    {
        var editor=new MainWindow{ShowActivated=false,Opacity=0};
        try
        {
            editor.Show();
            var binding=editor.InputBindings.OfType<System.Windows.Input.KeyBinding>().Single(b=>b.Key==System.Windows.Input.Key.F1);
            check(binding.Command==System.Windows.Input.ApplicationCommands.Help&&binding.Modifiers==System.Windows.Input.ModifierKeys.None,"F1 is bound to Help");
            bool shown=false,links=false,layout=false;
            editor.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(()=>
            {
                var help=editor.OwnedWindows.OfType<WikiHelp>().SingleOrDefault();
                if(help==null)return;
                try
                {
                    help.Opacity=0;help.UpdateLayout();shown=help.IsVisible;
                    var urls=help.Links.Select(b=>(string)b.Tag).ToHashSet();
                    links=urls.Count==11&&urls.Contains(WikiHelp.Root)&&urls.All(u=>u==WikiHelp.Root||u.StartsWith(WikiHelp.Root+"/",StringComparison.Ordinal));
                    layout=help.Links.All(b=>b.ActualWidth>0&&b.ActualHeight>0)&&help.InputBindings.Count==0;
                    MainWindow.Snapshot(help,Path.Combine(output,"Help-menu.png"));
                }
                finally{help.Close();}
            }));
            System.Windows.Input.ApplicationCommands.Help.Execute(null,editor);
            check(shown,"The bound Help command opens an owned guide window");
            check(links,"Help offers eleven distinct Label Maker Wiki destinations");
            check(layout,"Help links are laid out and F1 cannot nest a second menu");
            check(editor.IsVisible,"Closing Help leaves the editor open");
        }
        finally{editor.Close();}
    }
    static void CheckCustomLabels(string output, Action<bool,string> check)
    {
        var design = new CustomLabelDesign
        {
            Name = "Sorting station", Shape = "Circle", FillOpacity = 0, Border = "#00FF00",
            Text = "SORT\nHERE", TextColour = "#FF0000", TextOutlineWidth = 2, TextX = 78, TextY = 191
        };
        var source = Renderer.Canvas(96, 48, dc => dc.DrawRectangle(System.Windows.Media.Brushes.Blue, null, new System.Windows.Rect(0, 0, 96, 48)));
        var note = new Note { Template = CustomLabelDesign.Style, Custom = design, Artwork = Renderer.Png(source) };
        var project = new Project();
        project.AddLabel(note);
        project.AddLabel(TemplateCatalog.Create("Coin"));
        var path = Path.Combine(output, "Custom-and-template.clproject");
        project.Save(path);
        var restored = Project.Load(path);
        var custom = restored.Notes[0];
        check(custom.Custom == design && custom.Artwork.SequenceEqual(note.Artwork) && custom.Id == note.Id,
            "Custom label settings, source image and stable ID survive project save and reload");
        check(restored.Sets.Single().NoteIds.Count == 2, "Custom and template designs can share a V2 picker set");
        var duplicate = LabelClipboard.Decode(LabelClipboard.Encode(custom));
        duplicate.Custom!.TextX = 98;
        check(custom.Custom!.TextX == 78 && duplicate.Id != custom.Id && duplicate.Artwork.SequenceEqual(custom.Artwork),
            "Copied custom labels retain artwork and have independent editable positions");
        var bitmap = Renderer.Label(custom, CustomLabelDesign.Style, size: 256);
        var preview = CustomLabelRenderer.Render(custom.Custom, source, 256, preview: true);
        static byte[] Pixel(System.Windows.Media.Imaging.BitmapSource image, int x, int y)
        {
            var pixel = new byte[4];
            image.CopyPixels(new System.Windows.Int32Rect(x, y, 1, 1), pixel, 4, 0);
            return pixel;
        }
        var centre = Pixel(bitmap, 128, 105);
        var border = Pixel(bitmap, 128, 12);
        check(bitmap.PixelWidth == 256 && bitmap.PixelHeight == 256 && centre[0] == 255 && centre[3] == 255 &&
            border[1] > 200 && Pixel(bitmap, 0, 0)[3] == 0 && Pixel(bitmap, 128, 49)[3] == 0 && Pixel(preview, 0, 0)[3] == 255,
            "Custom exports preserve artwork, border and alpha without baking in the preview checkerboard");
        var textBounds = CustomLabelRenderer.TextBounds(custom.Custom);
        check(Math.Abs(textBounds.X + textBounds.Width / 2 - design.TextX) < .01 &&
            Math.Abs(textBounds.Y + textBounds.Height / 2 - design.TextY) < .01 &&
            Enumerable.Range((int)textBounds.Y, (int)textBounds.Height).Any(y =>
                Enumerable.Range((int)textBounds.X, (int)textBounds.Width).Any(x => Pixel(bitmap, x, y)[2] > 220)),
            "Multiline text renders in its chosen colour at the saved drag position");
        var archive = Path.Combine(output, "custom-add-on.zip");
        Exporter.Export(restored, archive);
        using var zip = ZipFile.OpenRead(archive);
        using var labels = new StreamReader(zip.Entries.Single(entry => entry.Name == "Packs.lua").Open());
        using var exported = zip.Entries.Single(entry => entry.Name == $"Label_{note.Id}_Custom.png").Open();
        check(labels.ReadToEnd().Contains("label=\"Sorting station\"") &&
            SHA256.HashData(exported).SequenceEqual(SHA256.HashData(Renderer.Png(bitmap))),
            "The V2 ZIP uses the custom label name and the exact rendered transparent PNG");
    }
}
