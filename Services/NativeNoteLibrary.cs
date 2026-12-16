using System.IO;
using System.Text.Json;

namespace LabelMaker;
public static class NativeNoteLibrary
{
    public static string DirectoryPath=>Path.Combine(AppContext.BaseDirectory,"Native Game Note Atlases");
    sealed record Entry(string Currency,string Amount,string File,string Band,string BandBase);
    static readonly Lazy<List<Note>> Library=new(()=>
    {
        var manifest=Path.Combine(DirectoryPath,"notes.json");if(!File.Exists(manifest))return [];
        var entries=JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(manifest))??[];
        return entries.Select(e=>new Note{Template="Loose",Currency=e.Currency,Amount=e.Amount,Band=e.Band,BandBase=e.BandBase,Layout="Game atlas",Artwork=File.ReadAllBytes(Path.Combine(DirectoryPath,e.File)),SourceName="Native atlas · "+e.File,ArtworkCurrency=e.Currency}).ToList();
    });
    public static IEnumerable<Note> Notes=>Library.Value;
    public static Project WithFallback(Project project,string currency)=>CashTemplates.BundleSources(project,currency).Count>0?project:new Project{Notes=Notes.Where(n=>n.Currency==currency).ToList()};
}
