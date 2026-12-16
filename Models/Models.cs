using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace LabelMaker;
public sealed class Note
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Currency { get; set; } = "USD";
    public string Amount { get; set; } = "$5";
    public string Background { get; set; } = "#245842";
    public string Band { get; set; } = "#A57994";
    public string BandBase { get; set; } = "#F3E7C8";
    public string Layout { get; set; } = "Front image";
    public string SourceName { get; set; } = "";
    public string Template { get; set; } = "Denomination";
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public CustomLabelDesign? Custom { get; set; }
    public string SourceCurrency { get; set; } = "";
    public bool FinishedArtwork { get; set; }
    public string ArtworkCurrency { get; set; } = "";
    [JsonIgnore] public byte[] Artwork { get; set; } = [];
    public string BuilderStyle { get; set; } = "";
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public string? WrapSourceId { get; set; }
    public string BlockArtwork { get; set; } = "Native";
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public string? BundleLayout { get; set; }
    [JsonIgnore] public byte[] BuilderSource { get; set; } = [];
    [JsonIgnore] public byte[] BandTexture { get; set; } = [];
    [JsonIgnore] public byte[] BandBaseTexture { get; set; } = [];
    public int BandTextureRotation { get; set; } = 90;
    public int BandBaseTextureRotation { get; set; } = 90;
    [JsonIgnore] public LabelChanges Changes { get; private set; } = new();
    [JsonIgnore] public bool IsCustom => Template==CustomLabelDesign.Style;
    [JsonIgnore] public string ListHeading => IsCustom?"Custom":Currency;
    [JsonIgnore] public string Display => IsCustom?Custom?.Name??"Custom label":Currency+" "+(Template=="Denomination"?Amount:(TemplateCatalog.Get(Template).Footer=="Amount"?Amount+" ":"")+TemplateCatalog.Get(Template).Name);
    public Note Duplicate()
    {
        var copy=(Note)MemberwiseClone();copy.Changes=new();copy.Id=Guid.NewGuid().ToString("N");copy.Artwork=(byte[])Artwork.Clone();copy.BuilderSource=(byte[])BuilderSource.Clone();copy.BandTexture=(byte[])BandTexture.Clone();copy.BandBaseTexture=(byte[])BandBaseTexture.Clone();
        if(Custom!=null)copy.Custom=Custom with {};
        return copy;
    }
}
public sealed class ShopSet
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "New Label Set";
    public string Style { get; set; } = "Loose";
    public List<string> NoteIds { get; set; } = [];
    [JsonIgnore] public string Display => Name + " · " + NoteIds.Count + (NoteIds.Count==1?" label":" labels");
}
public sealed class Project
{
    public const int MaxReelsPerSet=64;
    public const string MixedSet="Mixed templates";
    public bool GroupOnSave { get; set; } = true;
    public int Version { get; set; } = 1;
    public Project Grouped()
    {
        var result=(Project)MemberwiseClone();
        result.Notes=Notes.OrderBy(n=>n.Template switch
        {
            "Denomination" or "Loose"=>0,
            "Cash fan"=>1,
            "Mixed loose cash"=>2,
            "Counterfeit"=>3,
            "Bundled"=>4,
            "Bundled cash" when n.BundleLayout=="Fan"=>5,
            "Wrapped" when n.BlockArtwork!="Wrapped"=>6,
            "Bundled cash"=>7,
            "Wrapped"=>8,
            "Wrapped cash"=>9,
            "Coin"=>10,
            "Mixed coins"=>11,
            "Loose coin pile"=>12,
            "Generic coin rolls"=>13,
            "Coin rolls"=>14,
            "Wrapped coin block"=>15,
            "Wrapped coins"=>16,
            "Marked"=>17,
            _=>18
        }).ToList();
        return result;
    }
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "My Label Pack";
    public string Author { get; set; } = "RebornReaper";
    public string TextureDirectory { get; set; } = "";
    public string ExportDirectory { get; set; } = "";
    public string LastBackgroundColour { get; set; } = "";
    public string Dependency { get; set; } = "";
    public List<string> CurrencyDependencies { get; set; } = [];
    public List<string> CurrencyDefinitionPaths { get; set; } = [];
    public List<Note> Notes { get; set; } = [];
    public List<ShopSet> Sets { get; set; } = [];
    public static readonly string[] DenominationStyles = ["Loose","Bundled","Wrapped"];
    public static readonly string[] SpecialStyles = ["Counterfeit","Wrapped cash","Mixed loose cash"];
    public static readonly string[] Styles = TemplateCatalog.All.Select(t=>t.Key).ToArray();
    public static string[] AllowedStyles(Note note)=>note.Template=="Denomination"?DenominationStyles:note.IsCustom||Styles.Contains(note.Template)?[note.Template]:[];
    public static string StyleFor(Note note,ShopSet set)=>note.Template=="Denomination"?set.Style:note.Template;
    public static bool CanInclude(Note note,ShopSet set)=>set.Style==MixedSet?note.Template!="Denomination":AllowedStyles(note).Contains(set.Style);
    public static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    public static bool ValidId(string id) => Regex.IsMatch(id ?? "", "^[a-f0-9]{32}$");
    public void Add(Note note)
    {
        if(note.IsCustom){AddLabel(note);return;}
        Notes.Add(note);
        foreach (var style in AllowedStyles(note))
            Assign(note,style);
    }
    public void AddLabel(Note note,ShopSet? target=null)
    {
        if(note.Template=="Denomination")throw new ArgumentException("Choose one template for a new label.");
        Notes.Add(note);
        target=target!=null&&CanInclude(note,target)&&target.NoteIds.Count<MaxReelsPerSet?target:Sets.FirstOrDefault(s=>s.Style==MixedSet&&s.NoteIds.Count<MaxReelsPerSet);
        if(target==null){target=new ShopSet{Name="Custom Label Set"+(Sets.Count(s=>s.Style==MixedSet)>0?" "+(Sets.Count(s=>s.Style==MixedSet)+1):""),Style=MixedSet};Sets.Add(target);}
        target.NoteIds.Add(note.Id);
    }
    public void Assign(Note note,string style)
    {
        if(!AllowedStyles(note).Contains(style))throw new ArgumentException("The label does not use this template.");
        {
            var name = note.Currency+" "+TemplateCatalog.Get(style).Name+" Set";
            var set = Sets.FirstOrDefault(s => s.Name == name && s.Style == style);
            if (set == null) { set = new ShopSet { Name = name, Style = style }; Sets.Add(set); }
            if(!set.NoteIds.Contains(note.Id))set.NoteIds.Add(note.Id);
        }
    }
    public void Save(string path)
    {
        NativeProjects.CheckWrite(this,path,false);
        var temp = path + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            using (var zip = ZipFile.Open(temp,ZipArchiveMode.Create))
            {
                using (var writer = new StreamWriter(zip.CreateEntry("project.json").Open())) writer.Write(JsonSerializer.Serialize(this,Json));
                foreach (var n in Notes.Where(n=>n.Artwork.Length>0))
                { using var stream = zip.CreateEntry("artwork/"+n.Id+".png").Open(); stream.Write(n.Artwork); }
                foreach (var n in Notes.Where(n=>n.BuilderSource.Length>0))
                { using var stream = zip.CreateEntry("builder/"+n.Id+".png").Open(); stream.Write(n.BuilderSource); }
                foreach(var n in Notes)
                {
                    if(n.BandTexture.Length>0){using var stream=zip.CreateEntry("bands/"+n.Id+"-stripe.png").Open();stream.Write(n.BandTexture);}
                    if(n.BandBaseTexture.Length>0){using var stream=zip.CreateEntry("bands/"+n.Id+"-centre.png").Open();stream.Write(n.BandBaseTexture);}
                }
            }
            File.Move(temp,path,true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    public static Project Load(string path)
    {
        using var zip = ZipFile.OpenRead(path);
        var entry = zip.GetEntry("project.json") ?? throw new InvalidDataException("This is not a Label Maker project.");
        using var stream = entry.Open();
        var p = JsonSerializer.Deserialize<Project>(stream) ?? throw new InvalidDataException("Empty project.");
        if (p.Version != 1 || !ValidId(p.Id)) throw new InvalidDataException("Unsupported project format.");
        if (p.Notes.Count>1000 || p.Sets.Count>1000) throw new InvalidDataException("Project is too large.");
        var ids = new HashSet<string>();
        foreach (var note in p.Notes)
        {
            if(AllowedStyles(note).Length==0)throw new InvalidDataException("Unknown label template in project.");
            if(note.IsCustom)(note.Custom??throw new InvalidDataException("Custom label settings are missing.")).Validate();
            if (!ValidId(note.Id) || !ids.Add(note.Id)) throw new InvalidDataException("Invalid or duplicated note ID.");
            var art = zip.GetEntry("artwork/"+note.Id+".png");
            if (art != null) note.Artwork = Importer.Read(art);
            var builder=zip.GetEntry("builder/"+note.Id+".png");if(builder!=null)note.BuilderSource=Importer.Read(builder);
            var stripe=zip.GetEntry("bands/"+note.Id+"-stripe.png");if(stripe!=null)note.BandTexture=Importer.Read(stripe);
            var centre=zip.GetEntry("bands/"+note.Id+"-centre.png");if(centre!=null)note.BandBaseTexture=Importer.Read(centre);
        }
        ids.Clear();
        foreach (var set in p.Sets)
            if (!ValidId(set.Id) || !ids.Add(set.Id) || (!Styles.Contains(set.Style)&&set.Style!=MixedSet) || set.NoteIds.Distinct().Count()!=set.NoteIds.Count || set.NoteIds.Any(id=>!p.Notes.Any(n=>n.Id==id)))
                throw new InvalidDataException("Invalid shop set definition.");
        return p;
    }
}
