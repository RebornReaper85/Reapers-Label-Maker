using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;

namespace LabelMaker;

public sealed record CurrencyImport(List<Note> Notes, HashSet<Note> MoreCurrenciesNotes);

public static class Importer
{
    static readonly Regex NoteName = new(
        @"\A(?:(?<code>[A-Z][A-Z0-9]{1,23})[ _.-]+)?(?<value>[0-9]+)(?:[ _.-]+(?<kind>front|atlas))?\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff" };

    sealed record Definition(string Code, string Symbol, string Palette, string BandBase, HashSet<long> Denominations, bool MoreCurrencies);
    sealed record Artwork(ZipArchiveEntry Entry, string Code, long Value, string Kind, Definition? Definition);

    public static byte[] Read(ZipArchiveEntry entry)
    {
        if (entry.Length > 32*1024*1024) throw new InvalidDataException("Artwork file exceeds 32 MB: " + entry.Name);
        using var input = entry.Open(); using var output = new MemoryStream(); input.CopyTo(output); return output.ToArray();
    }

    public static CurrencyImport CurrencyZip(string path)
    {
        using var zip = ZipFile.OpenRead(path);
        var entries = zip.Entries.Select(entry => (Entry: entry, Path: entry.FullName.Replace('\\', '/'))).ToList();
        var definitions = new Dictionary<string, Definition>(StringComparer.OrdinalIgnoreCase);
        foreach (var (entry, file) in entries.Where(row => Path.GetFileName(row.Path).Equals("currency.lua", StringComparison.OrdinalIgnoreCase)))
        {
            var definition = ReadDefinition(entry, file);
            if (definition != null && !definitions.TryAdd(Folder(file), definition))
                throw new InvalidDataException("More than one currency.lua defines currency artwork in " + Folder(file) + ".");
        }
        var definitionsByCode = definitions.Values.ToLookup(definition => definition.Code);
        var definitionsByValue = definitions.Values.SelectMany(definition => definition.Denominations.Select(value => (value, definition)))
            .ToLookup(row => row.value, row => row.definition);
        var candidates = new List<Artwork>();
        foreach (var (entry, file) in entries)
        {
            if (!ImageExtensions.Contains(Path.GetExtension(file))) continue;
            var name = NoteName.Match(Path.GetFileNameWithoutExtension(file));
            if (!name.Success || !long.TryParse(name.Groups["value"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var value) || value == 0)
                continue;

            var namedCode = name.Groups["code"].Value;
            var code = namedCode.ToUpperInvariant();
            var definition = EnclosingDefinition(definitions, file);
            if (code.Length == 0)
            {
                if (definition == null)
                {
                    var matching = definitionsByValue[value].Take(2).ToArray();
                    if (matching.Length == 1) definition = matching[0];
                }
                if (definition == null || !definition.Denominations.Contains(value)) continue;
                code = definition.Code;
            }
            else if (definition?.Code != code)
            {
                var matching = definitionsByCode[code].Take(2).ToArray();
                definition = matching.Length == 1 ? matching[0] : null;
            }
            if (definition == null && !(code.Length >= 3 && namedCode == code) && !Regex.IsMatch(code, @"\A[A-Z]{3}[0-9]*\z"))
                continue;
            candidates.Add(new Artwork(entry, code, value, name.Groups["kind"].Value.ToLowerInvariant(), definition));
        }

        var groups = candidates.GroupBy(artwork => (artwork.Code, artwork.Value)).Take(501).ToList();
        if (groups.Count == 0)
            throw new InvalidDataException("No banknote artwork could be matched. Use image names such as FAK2026_100.png, or include a currency.lua listing the currency and denominations for numbered images.");
        if (groups.Count > 500)
            throw new InvalidDataException("Too many banknotes in this archive.");

        var result = new CurrencyImport([], []);
        foreach (var group in groups)
        {
            var atlases = group.Where(artwork => artwork.Kind == "atlas").ToArray();
            var fronts = group.Where(artwork => artwork.Kind == "front").ToArray();
            var choices = atlases.Length > 0 ? atlases : fronts.Length > 0 ? fronts : group.ToArray();
            if (choices.Length != 1)
                throw new InvalidDataException($"More than one image matches {group.Key.Code} {group.Key.Value}: {string.Join(", ", choices.Take(4).Select(artwork => artwork.Entry.FullName))}. Keep one matching image or identify the banknote artwork with a _front or _atlas suffix.");

            var artwork = choices[0];
            var note = ReadNote(artwork);
            result.Notes.Add(note);
            if (artwork.Definition?.MoreCurrencies == true)
                result.MoreCurrenciesNotes.Add(note);
        }
        return result;
    }

    static string Folder(string path)
    {
        int slash = path.LastIndexOf('/');
        return slash < 0 ? "" : path[..slash];
    }

    static Definition? EnclosingDefinition(Dictionary<string, Definition> definitions, string file)
    {
        for (var folder = Folder(file); ; folder = Folder(folder))
        {
            if (definitions.TryGetValue(folder, out var definition)) return definition;
            if (folder.Length == 0) return null;
        }
    }

    static Definition? ReadDefinition(ZipArchiveEntry entry, string path)
    {
        var text = System.Text.Encoding.UTF8.GetString(Read(entry));
        text = Regex.Replace(text, @"--\[(=*)\[[\s\S]*?\]\1\]|--[^\r\n]*", "");
        var code = Regex.Match(text, """\b(?:code|currencyCode|currencyId)\s*=\s*['"]([A-Za-z][A-Za-z0-9]{1,23})['"]""")
            .Groups[1].Value.ToUpperInvariant();
        if (code.Length == 0) return null;

        var symbol = Regex.Match(text, """\b(?:symbol|currencySymbol)\s*=\s*['"]([^'"\r\n]*)['"]""").Groups[1].Value;
        var palette = Regex.Match(text, @"\btapeColors\s*=\s*\{([^}]+)\}").Groups[1].Value;
        var bandBase = Regex.Match(text, """\btapeBase\s*=\s*['"]([A-Fa-f0-9]{6})['"]""").Groups[1].Value;
        var values = Regex.Match(text, @"\bdenominations\s*=\s*\{([0-9,\s;]+)\}").Groups[1].Value;
        var denominations = new HashSet<long>();
        foreach (Match match in Regex.Matches(values, "[0-9]+"))
            if (long.TryParse(match.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
                denominations.Add(value);

        bool moreCurrencies = Regex.IsMatch(path, @"(?:\A|/)NewCurrencyCore/Currencies/[^/]+/currency\.lua\z", RegexOptions.IgnoreCase);
        return new Definition(code, symbol, palette, bandBase, denominations, moreCurrencies);
    }

    static Note ReadNote(Artwork artwork)
    {
        var image = Renderer.Decode(Read(artwork.Entry));
        var definition = artwork.Definition;
        var value = artwork.Value.ToString(CultureInfo.InvariantCulture);
        var band = Regex.Match(definition?.Palette ?? "", @"\[\s*" + value + """\s*\]\s*=\s*['"]([A-Fa-f0-9]{6})['"]""").Groups[1].Value;
        bool atlas = artwork.Kind == "atlas" ||
            (artwork.Kind != "front" && image.PixelWidth >= 512 && Math.Abs(image.PixelWidth / (double)image.PixelHeight - 1) < .03);
        if (atlas && image.PixelHeight < 2)
            throw new InvalidDataException("Banknote atlas is too short: " + artwork.Entry.FullName);
        return new Note
        {
            Currency = artwork.Code,
            Amount = (string.IsNullOrEmpty(definition?.Symbol) ? artwork.Code + " " : definition.Symbol) + artwork.Value.ToString("N0", CultureInfo.InvariantCulture),
            Background = artwork.Code switch
            {
                "RUB" => "#87342F", "PLN" => "#593879", "AMD" => "#245842", "KZT" => "#276571",
                "UAH" => "#234C7B", "BYN" => "#776029", _ => "#245842"
            },
            Band = band.Length == 6 ? "#" + band : "#A57994",
            BandBase = definition?.BandBase.Length == 6 ? "#" + definition.BandBase : "#F3E7C8",
            Layout = atlas ? "Game atlas" : "Front image",
            SourceName = artwork.Entry.Name,
            Artwork = Renderer.Png(image)
        };
    }
}
