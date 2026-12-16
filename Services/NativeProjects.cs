using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LabelMaker;

internal static class NativeProjects
{
    static readonly Dictionary<string,(string Currency,string Layout)> originals=new()
    {
        ["8897b2ee4aad4ea294c21b5054d8f601"]=("EUR","5DA309E3B90407F55931037EEAE5E44BCA351C209F255BD589E53BB5AB606985"),
        ["af6b5c2149734feb9ddbc3d79aafaa5d"]=("GBP","1EAF111C54CCDB056A6954655CA9D8A51AC7B9FAED32F122531492D3878DB2ED"),
        ["2d62f09089104b55896652cb950481a0"]=("JPY","39467005795D5CFFD38F445F47D6154B62284DF8C5F851C4A40AC31F02EF56E7"),
        ["6275bea370a94f33a665103aa0269dff"]=("USD","A264EF831710941EA8B0348B22D3AF902641BCDE1B14BD80D002A3EDE5267E7C"),
    };
    internal static bool Official(Project p)=>originals.ContainsKey(p.Id);
    internal static string? Currency(Project p)=>originals.TryGetValue(p.Id,out var info)?info.Currency:null;
    internal static bool Reserved(string folder)=>originals.Values.Any(v=>folder.Equals(v.Currency+"_Native_LabelSet",StringComparison.OrdinalIgnoreCase));

    internal static bool ChangedReferences(Project p)
    {
        if(!originals.TryGetValue(p.Id,out var info))return false;
        var notes=p.Notes.ToDictionary(n=>n.Id);
        var entries=p.Sets.SelectMany(s=>s.NoteIds.Select(id=>s.Id+"/"+id+"/"+Project.StyleFor(notes[id],s))).Order(StringComparer.Ordinal);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n",entries))))!=info.Layout;
    }

    internal static void CheckWrite(Project p,string path,bool export)
    {
        if(!File.Exists(path))return;
        using var zip=ZipFile.OpenRead(path);
        foreach(var name in new[]{"project.json","label-maker-manifest.json"})
        {
            var entry=zip.GetEntry(name);
            if(entry==null)continue;
            if(entry.Length>16*1024*1024)throw new InvalidDataException("Cannot verify this destination. Choose a new file.");
            using var stream=entry.Open();
            using var json=JsonDocument.Parse(stream);
            bool addon=name!="project.json";
            if(!json.RootElement.TryGetProperty(addon?"projectId":"Id",out var value))continue;
            var id=value.GetString();
            if(id!=null&&(originals.ContainsKey(id)||Official(p))&&(id!=p.Id||addon!=export))
                throw new InvalidOperationException("That file belongs to another project or export. Choose a new filename to preserve the original.");
        }
    }
}
