using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LabelMaker;
public static class Exporter
{
    public const string CleanerLabelsUrl="https://www.nexusmods.com/cashcleanersimulator/mods/197";
    public const string CleanerLabelsRequirement="Cleaner Labels 2.2.1";
    public const string DiscordUrl="https://discord.gg/9w5kmZN6mP";
    public const string DiscordAppUri="discord://-/invite/9w5kmZN6mP";
    public static Uri CleanerLabelsUri { get; } = new(CleanerLabelsUrl);
    public static string AddOnFolderName(Project project)
    {
        if(NativeProjects.Currency(project) is string code)return code+"_Native_LabelSet";
        var name=project.Sets.Count==1?project.Sets[0].Name:project.Name;
        name=System.Text.RegularExpressions.Regex.Replace(name.Trim(),@"(?:[\s_-]*(?:labels?[\s_-]*(?:set|pack)|labels?))$","",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        name=System.Text.RegularExpressions.Regex.Replace(name,@"[^A-Za-z0-9]+","_").Trim('_');
        if(name.Length>80)name=name[..80].TrimEnd('_');
        return (name.Length==0?"Custom":name)+"_LabelSet";
    }
    public static string Lua(string text)
    {
        var b=new StringBuilder("\"");
        foreach(char c in text){if(c=='\\')b.Append("\\\\");else if(c=='\"')b.Append("\\\"");else if(c=='\n')b.Append("\\n");else if(c=='\r')b.Append("\\r");else if(c=='\t')b.Append("\\t");else if(char.IsControl(c))b.Append("\\"+((int)c).ToString("D3"));else b.Append(c);}
        return b.Append('"').ToString();
    }
    static void SafeText(string text,string label,int length=100)
    {
        if(string.IsNullOrWhiteSpace(text)||text.Length>length||text.Any(c=>char.IsControl(c)||c=='"'||c=='\\'))
            throw new InvalidDataException(label+" must be 1–"+length+" characters without quotes, backslashes or line breaks.");
    }
    public static void Validate(Project p)
    {
        if(!Project.ValidId(p.Id))throw new InvalidDataException("Invalid project ID.");
        if(!NativeProjects.Official(p)&&NativeProjects.Reserved(AddOnFolderName(p)))
            throw new InvalidDataException("This folder is reserved for an official native set. Rename your pack or single set before exporting.");
        SafeText(p.Name,"Pack name");SafeText(p.Author,"Author");
        if(p.Dependency.Length>0&&!CurrencyRequirement.ValidModFolder(p.Dependency))throw new InvalidDataException("Dependency folder must contain only letters, numbers, underscores or hyphens.");
        if(p.CurrencyDependencies.Any(code=>!System.Text.RegularExpressions.Regex.IsMatch(code,@"^[A-Z][A-Z0-9]{1,7}$"))||p.CurrencyDependencies.Distinct().Count()!=p.CurrencyDependencies.Count)
            throw new InvalidDataException("Use unique currency codes such as AMD or UAH, separated by commas.");
        if(CurrencyRequirement.SharedCore(p.Dependency)&&p.CurrencyDependencies.Count==0)throw new InvalidDataException("Select the required currency pack(s) for NewCurrencyCore, for example AMD. The core alone does not identify a currency.");
        if(p.CurrencyDependencies.Count>0&&!CurrencyRequirement.SharedCore(p.Dependency))throw new InvalidDataException("Currency-pack codes currently apply to NewCurrencyCore. Select its currency.lua file, or clear the currency codes for another mod.");
        if (p.CurrencyDefinitionPaths.Count > 0 &&
            (p.Dependency.Length == 0 || CurrencyRequirement.SharedCore(p.Dependency) ||
             p.CurrencyDefinitionPaths.Any(path => !CurrencyRequirement.ValidDefinitionPath(path)) ||
             p.CurrencyDefinitionPaths.Distinct(StringComparer.OrdinalIgnoreCase).Count() != p.CurrencyDefinitionPaths.Count))
            throw new InvalidDataException("Choose the required currency definitions from their UE4SS mod folder.");
        if(p.Notes.Count==0||p.Sets.Count==0)throw new InvalidDataException("Add artwork and at least one shop set before exporting.");
        var setIds=new HashSet<string>();
        foreach(var set in p.Sets)
        {
            if(!Project.ValidId(set.Id)||!setIds.Add(set.Id)||(!Project.Styles.Contains(set.Style)&&set.Style!=Project.MixedSet))throw new InvalidDataException("Invalid shop set.");
            SafeText(set.Name,"Shop set name");
            if(set.NoteIds.Count==0)throw new InvalidDataException(set.Name+" is empty. Add notes or remove the empty set.");
            if(set.NoteIds.Count>Project.MaxReelsPerSet)throw new InvalidDataException(set.Name+$" has more than {Project.MaxReelsPerSet} labels. Split it into smaller sets.");
            if(set.NoteIds.Distinct().Count()!=set.NoteIds.Count)throw new InvalidDataException("Duplicated notes in shop set.");
            foreach(var id in set.NoteIds)
            {
                var note=p.Notes.SingleOrDefault(n=>n.Id==id)??throw new InvalidDataException("Shop set references a missing note.");
                if(!Project.CanInclude(note,set))throw new InvalidDataException(set.Name+" contains an incompatible label: "+note.Display+". Use a matching shop-set template.");
            }
        }
        var ids=new HashSet<string>();
        foreach(var n in p.Notes)
        {
            if(!Project.ValidId(n.Id)||!ids.Add(n.Id))throw new InvalidDataException("Invalid or duplicate note ID.");
            if(n.IsCustom)
            {
                var custom=n.Custom??throw new InvalidDataException("Custom label settings are missing.");
                custom.Validate();SafeText(custom.Name,"Custom label name",80);
                if(custom.FillOpacity==0&&custom.BorderWidth==0&&n.Artwork.Length==0&&string.IsNullOrWhiteSpace(custom.Text))
                    throw new InvalidDataException("Add a visible shape, image or text to "+n.Display+".");
                continue;
            }
            SafeText(n.Currency,"Currency heading",24);if(n.Template=="Denomination"||TemplateCatalog.Get(n.Template).HasFooter)SafeText(n.Amount,"Label text",32);
            if(Project.AllowedStyles(n).Length==0)throw new InvalidDataException("Unknown label template.");
            if(n.Template=="Mixed loose cash"&&!n.FinishedArtwork&&n.SourceCurrency.Length==0)throw new InvalidDataException("Choose Currency artwork for "+n.Display+" to generate a pile from its own currency before exporting.");
            Renderer.Colour(n.Background);Renderer.Colour(n.Band);Renderer.Colour(n.BandBase);
            if(n.Artwork.Length==0)throw new InvalidDataException("Add artwork for "+n.Display+".");
            if(n.Layout!="Front image"&&n.Layout!="Game atlas")throw new InvalidDataException("Unknown artwork layout.");
        }
    }
    public static void Export(Project p,string path,Action<int,int>? progress=null)
    {
        Validate(p);
        NativeProjects.CheckWrite(p,path,true);
        var payload=new SortedDictionary<string,byte[]>(StringComparer.Ordinal);
        var folder=AddOnFolderName(p);
        var root="CashCleanerSimulator/Binaries/Win64/ue4ss/Mods/"+folder+"/";
        void Write(string name,string text)=>payload[name]=new UTF8Encoding(false).GetBytes(text);
        var definitions=new StringBuilder("-- Generated by Reaper's Label Maker for Label Gun V2.\nreturn {\n");
        var tags=new StringBuilder("[/Script/GameplayTags.GameplayTagsList]\n");
        var seen=new Dictionary<string,BitmapCache>();
        var records=new List<object>();int count=0,total=p.Sets.Sum(s=>s.NoteIds.Count);
        foreach(var set in p.Sets)
        {
            var hash=SHA256.HashData(Encoding.UTF8.GetBytes(p.Id+set.Id));
            int c=BitConverter.ToInt32(hash,0)&int.MaxValue,d=BitConverter.ToInt32(hash,4)&int.MaxValue;
            var prefix="CLM_"+p.Id+"_"+set.Id;
            var icon="Set_"+set.Id+".png";
            var desc=$"{set.NoteIds.Count} designs for Label Gun V2.";
            definitions.Append("{name=").Append(Lua(set.Name)).Append(", description=").Append(Lua(desc)).Append(", assetPrefix=").Append(Lua(prefix))
                .Append(", icon=").Append(Lua(icon)).Append(", pickerId=").Append(Lua("maker."+p.Id+"."+set.Id))
                .Append($", hidden=true, productId={{A=1129071169,B=20261201,C={c},D={d}}}, specs={{\n");
            var previews=new List<System.Windows.Media.Imaging.BitmapSource>();
            foreach(var id in set.NoteIds)
            {
                var n=p.Notes.Single(n=>n.Id==id);var style=Project.StyleFor(n,set);var key=n.Id+style;
                if(!seen.TryGetValue(key,out var rendered))
                {
                    var label=Renderer.Label(n,style,size:256);rendered=new BitmapCache(label,Renderer.Png(label));seen[key]=rendered;
                }
                var name="Label_"+n.Id+"_"+style.Replace(" ","");
                var file=name+".png";
                var tag="Sticker.Specific.CleanerLabels.Maker.P"+p.Id+".S"+set.Id+"."+name;
                payload[root+"Assets/Stickers/"+file]=rendered.Png;
                definitions.Append("{name=").Append(Lua(name)).Append(",file=").Append(Lua(file)).Append(",tag=").Append(Lua(tag)).Append(",label=").Append(Lua(n.IsCustom?n.Display:n.Display+" "+style)).Append("},\n");
                tags.Append("GameplayTagList=(Tag=\"").Append(tag).Append("\",DevComment=\"Label Maker\")\n");
                if(previews.Count<3)previews.Add(rendered.Image);
                records.Add(new{noteId=n.Id,setId=set.Id,tag,file,style});progress?.Invoke(++count,total);
            }
            definitions.Append("}},\n");payload[root+"Assets/"+icon]=Renderer.Png(Renderer.Icon(previews));
        }
        definitions.Append("}\n");
        Write(root+"Scripts/Packs.lua",definitions.ToString());
        Write(root+"Scripts/main.lua",System.Text.RegularExpressions.Regex.Replace(
            Bootstrap, @"__(?:CLEANER_LABELS|DEPENDENCY|CURRENCIES|DEFINITIONS)__", token => token.Value switch
            {
                "__DEPENDENCY__" => Lua(p.Dependency),
                "__CURRENCIES__" => "{" + string.Join(",", p.CurrencyDependencies.Select(Lua)) + "}",
                "__DEFINITIONS__" => "{" + string.Join(",", p.CurrencyDefinitionPaths.Select(Lua)) + "}",
                _ => CleanerLabelsRequirement
            }));
        payload[root+"enabled.txt"]=[];
        Write("CashCleanerSimulator/Config/Tags/"+folder+".ini",tags.ToString());
        var readme=$"{p.Name}\nBy {p.Author}\nCreated with Reaper's Label Maker {AppInfo.Version}\n\nREQUIREMENTS\n{CleanerLabelsRequirement} or later, with its UE4SS requirements.\nDownload: {CleanerLabelsUrl}\n"+
            (p.Dependency.Length>0?$"Also requires the enabled UE4SS mod folder: {p.Dependency}.\n":"")+
            (p.CurrencyDependencies.Count>0?"Required More Currencies pack(s): "+string.Join(", ",p.CurrencyDependencies)+".\n"+string.Join("",p.CurrencyDependencies.Select(code=>$"Keep {p.Dependency}/Currencies/{code}/currency.lua and Content/Paks/~mods/NewCurrency{code}_P.pak installed.\n")):"")+
            string.Concat(p.CurrencyDefinitionPaths.Select(path=>$"Required currency definition: {p.Dependency}/{path}\n"))+
            "\nINSTALLATION\nClose the game. Extract this ZIP beside CashCleanerSim.exe, merging CashCleanerSimulator.\n"+
            $"When upgrading, replace the previous add-on folder and its matching tag INI. Older GUID-named exports use CleanerLabelsPack_{p.Id} for both. Re-exporting the same project keeps existing label tags and product IDs.\n\nLABEL GUN V2\n"+
            "With V2 held, open the L picker and find your sets under Add-ons, or press B to browse sets. Use Blank Label Reels from Black Market Supplies to refill the gun.\n"+
            string.Join("\n",p.Sets.Select(s=>$"{s.Name}: {s.NoteIds.Count} designs"))+
            $"\n\nREMOVAL\nKeep this add-on installed while its labels remain placed in your save.\nFolder: Binaries/Win64/ue4ss/Mods/{folder}\nTags: Config/Tags/{folder}.ini\n\nDISCORD\nJoin RebornReaper's server: {DiscordUrl}\n\nTEST STATUS\nGenerated export; validate selection, printing, save and load in game before release.\n";
        Write(root+"README.txt",readme);Write("README.txt",readme);
        Write("label-maker-manifest.json",JsonSerializer.Serialize(new{tool="Reaper's Label Maker",version=AppInfo.Version,author=p.Author,projectId=p.Id,name=p.Name,modFolder=folder,cleanerLabelsUrl=CleanerLabelsUrl,requires=new[]{CleanerLabelsRequirement,p.Dependency}.Where(x=>x.Length>0),requiredCurrencyPacks=p.CurrencyDependencies,requiredCurrencyDefinitions=p.CurrencyDefinitionPaths,sets=p.Sets,labels=records,gameValidationPending=true},Project.Json));
        var temp=path+".tmp-"+Guid.NewGuid().ToString("N");
        try{using(var zip=ZipFile.Open(temp,ZipArchiveMode.Create)){foreach(var pair in payload){using var stream=zip.CreateEntry(pair.Key,CompressionLevel.Optimal).Open();stream.Write(pair.Value);}}File.Move(temp,path,true);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    record BitmapCache(System.Windows.Media.Imaging.BitmapSource Image,byte[] Png);
    public const string Bootstrap = """
-- RebornReaper. Data-only label pack loader; the runtime is supplied by Cleaner Labels.
local directory=assert(debug.getinfo(1,'S').source:match('^@(.+)[/\\][^/\\]+$'))
local mods=directory..'/../..'
local base=mods..'/CleanerLabels/Scripts'
local function log(message) print('[LabelMaker] '..message..'\n') end
local function read(path)
    local f=io.open(path,'rb');if not f then return nil end
    local text=f:read('*a');f:close();return text
end
local function enabled(folder)
    if read(mods..'/'..folder..'/enabled.txt')~=nil then return true end
    local list=read(mods..'/mods.txt') or ''
    for line in list:gmatch('[^\r\n]+') do
        local name,state=line:match('^%s*([%w_-]+)%s*:%s*(%d+)')
        if name==folder then return state=='1' end
    end
    return false
end
local function initialize()
    if not enabled('CleanerLabels') or not read(base..'/PickerAddOns.lua') then
        log('Inactive: download and enable __CLEANER_LABELS__: https://www.nexusmods.com/cashcleanersimulator/mods/197');return
    end
    local dependency=__DEPENDENCY__
    if dependency~='' and (not enabled(dependency) or not read(mods..'/'..dependency..'/Scripts/main.lua')) then
        log('Inactive: install and enable '..dependency..'.');return
    end
    local requiredCurrencies=__CURRENCIES__
    local requiredDefinitions=__DEFINITIONS__
    for _,definition in ipairs(requiredDefinitions) do
        local file=io.open(mods..'/'..dependency..'/'..definition,'rb')
        if not file then log('Inactive: required currency definition is missing ('..dependency..'/'..definition..').');return end
        file:close()
    end
    for _,code in ipairs(requiredCurrencies) do
        local definition=mods..'/'..dependency..'/Currencies/'..code..'/currency.lua'
        local tagsPak=mods..'/../../../../Content/Paks/~mods/NewCurrency'..code..'_P.pak'
        if not read(definition) then log('Inactive: required '..code..' currency pack is missing ('..definition..').');return end
        local pak=io.open(tagsPak,'rb')
        if not pak then log('Inactive: required '..code..' gameplay tags are missing (NewCurrency'..code..'_P.pak).');return end
        pak:close()
    end
    local folder=assert(directory:match('[/\\]([%w_%-]+)[/\\]Scripts$'),'Invalid add-on folder')
    assert(ModRef,'UE4SS shared variables unavailable')
    package.path=base..'/?.lua;'..package.path
    local bundle=base..'/CleanerLabelsModules.lua'
    if read(bundle) then assert(loadfile(bundle))() end
    local source=read(base..'/StickerPack.lua')
    if not source then
        local loader=package.preload.StickerPack
        assert(type(loader)=='function','Cleaner Labels runtime not found')
        for i=1,30 do
            local name,value=debug.getupvalue(loader,i)
            if not name then break end
            if name=='source' then source=value;break end
        end
    end
    assert(type(source)=='string','Unsupported Cleaner Labels runtime')
    -- Rebind the factory source path so its PNG imports target this add-on.
    -- No copy of the Cleaner Labels runtime is included in the exported ZIP.
    local factory=assert(load(source,'@'..directory..'/StickerPack.lua','t',_ENV))()
    assert(type(factory.new)=='function','Cleaner Labels pack factory unavailable')
    local packs={}
    for _,config in ipairs(assert(loadfile(directory..'/Packs.lua'))()) do
        packs[#packs+1]=factory.new(config)
    end
    local ok,err=pcall(RegisterHook,'/Script/CashCleanerSim.SaveSubsystem:TransitToSaveData',
        function() for _,pack in ipairs(packs) do pack.beforeLoad(log) end end,
        function() for _,pack in ipairs(packs) do pack.afterLoad(log) end end)
    if not ok then log('Inactive: save lifecycle hook unavailable: '..tostring(err));return end
    require('VisualRefresh').start(log)
    for _,pack in ipairs(packs) do pack.start(log) end
    local key='CleanerLabels.LabelMaker.ActiveFolders'
    local active=ModRef:GetSharedVariable(key) or ''
    if not ('\n'..active..'\n'):find('\n'..folder..'\n',1,true) then
        ModRef:SetSharedVariable(key,active..folder..'\n')
    end
    log('Started '..#packs..' label sets for Label Gun V2.')
end
local ok,err=pcall(initialize)
if not ok then log('Add-on stopped: '..tostring(err)) end
""";
}
