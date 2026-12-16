using System.IO;
using System.Text.RegularExpressions;

namespace LabelMaker;
public static class CurrencyRequirement
{
    public static bool SharedCore(string folder)=>folder.Equals("NewCurrencyCore",StringComparison.OrdinalIgnoreCase);
    public static List<string> Parse(string text)=>Regex.Split(text.Trim(),@"[,;\s]+").Where(s=>s.Length>0).Select(s=>s.ToUpperInvariant()).Distinct().ToList();
    public static List<string> FromLabels(Project p)=>p.Notes.Where(n=>!n.IsCustom).SelectMany(n=>new[]{n.Currency,n.SourceCurrency}).Where(c=>Regex.IsMatch(c,@"^[A-Z]{3}$")&&!new[]{"USD","EUR","GBP","JPY"}.Contains(c)).Distinct().Order().ToList();
    public static bool ValidModFolder(string name) => Regex.IsMatch(name, @"\A[A-Za-z0-9_-]+\z");
    public static bool ValidDefinitionPath(string path)
    {
        var parts = path.Split('/');
        return parts[^1].Equals("currency.lua", StringComparison.OrdinalIgnoreCase) &&
            parts.All(part => part.Length > 0 && !part.EndsWith('.') && !part.EndsWith(' ') &&
                part.IndexOfAny(Path.GetInvalidFileNameChars()) < 0);
    }

    public static void ApplyDefinition(Project project, string filename)
    {
        var file = new FileInfo(filename);
        var mod = file.Directory;
        while (mod != null && !(string.Equals(mod.Parent?.Name, "Mods", StringComparison.OrdinalIgnoreCase) &&
                               string.Equals(mod.Parent?.Parent?.Name, "ue4ss", StringComparison.OrdinalIgnoreCase)))
            mod = mod.Parent;

        var folder = mod?.Name ?? "NewCurrencyCore";
        if (!ValidModFolder(folder))
            throw new InvalidDataException("The required UE4SS mod folder has an unsupported name.");

        var isMoreCurrencies = SharedCore(folder);
        var requirement = isMoreCurrencies
            ? DetectDefinition(filename)
            : Path.GetRelativePath(mod!.FullName, file.FullName).Replace('\\', '/');
        if (!isMoreCurrencies && (!file.Exists || !ValidDefinitionPath(requirement)))
            throw new InvalidDataException("Choose a currency.lua inside the currency pack's UE4SS mod folder.");

        if (!project.Dependency.Equals(folder, StringComparison.OrdinalIgnoreCase))
        {
            project.CurrencyDependencies.Clear();
            project.CurrencyDefinitionPaths.Clear();
        }
        project.Dependency = folder;
        var requirements = isMoreCurrencies ? project.CurrencyDependencies : project.CurrencyDefinitionPaths;
        if (!requirements.Contains(requirement, StringComparer.OrdinalIgnoreCase))
            requirements.Add(requirement);
    }

    public static string DetectDefinition(string filename)
    {
        var file=new FileInfo(filename);var currency=file.Directory;var currencies=currency?.Parent;
        if(!file.Extension.Equals(".lua",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Choose the currency's Lua definition file, usually currency.lua.");
        var text=Regex.Replace(File.ReadAllText(filename),@"--\[\[.*?\]\]","",RegexOptions.Singleline);text=Regex.Replace(text,@"--[^\r\n]*","");
        var match=Regex.Match(text,"(?m)(?:^|[,{])\\s*code\\s*=\\s*['\"]([A-Za-z][A-Za-z0-9]{1,7})['\"]");
        var code=match.Groups[1].Value.ToUpperInvariant();
        if(code.Length==0||!Regex.IsMatch(text,@"\bdenominations\s*=\s*\{\s*\d"))throw new InvalidDataException("This file does not contain a supported currency definition. Choose the currency.lua with code and denominations, rather than story_data.lua or the core's main.lua.");
        if(string.Equals(currencies?.Name,"Currencies",StringComparison.OrdinalIgnoreCase)&&Regex.IsMatch(currency!.Name,@"^[A-Z][A-Z0-9]{1,7}$")&&!code.Equals(currency.Name,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("The currency definition's code "+code+" does not match its currency folder "+currency.Name+".");
        return code;
    }
    public static string DefinitionDirectory(Project project)
    {
        var path=ProjectDirectories.Existing(project.TextureDirectory);
        for(int i=0;path.Length>0&&i<6;i++)
        {
            if(File.Exists(Path.Combine(path,"currency.lua")))return path;
            path=Path.GetDirectoryName(path)??"";
        }
        return ProjectDirectories.Existing(project.TextureDirectory);
    }
}
