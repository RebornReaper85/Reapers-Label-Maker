using System.IO;
using System.Text.Json;
using System.Windows;

namespace LabelMaker;
public static class LabelClipboard
{
    const string Format="RebornReaper.LabelMaker.Label.v1";
    sealed record Payload(int Version,Note Label,string Artwork,string BuilderArtwork="",string Stripe="",string Centre="");
    public static string Encode(Note note)=>JsonSerializer.Serialize(new Payload(1,note,Convert.ToBase64String(note.Artwork),Convert.ToBase64String(note.BuilderSource),Convert.ToBase64String(note.BandTexture),Convert.ToBase64String(note.BandBaseTexture)));
    public static Note Decode(string text)
    {
        if(text.Length>192*1024*1024)throw new InvalidDataException("Copied label is too large.");
        var payload=JsonSerializer.Deserialize<Payload>(text)??throw new InvalidDataException("No label data on the clipboard.");
        if(payload.Version!=1||payload.Label==null||payload.Label.Template=="Denomination"||Project.AllowedStyles(payload.Label).Length!=1)
            throw new InvalidDataException("This clipboard data is not a supported label.");
        var note=payload.Label.Duplicate();note.Artwork=Convert.FromBase64String(payload.Artwork);
        if(note.IsCustom)
        {
            (note.Custom??throw new InvalidDataException("Custom label settings are missing.")).Validate();
            if(note.Artwork.Length>0)Renderer.Decode(note.Artwork);
            return note;
        }
        note.BuilderSource=Convert.FromBase64String(payload.BuilderArtwork??"");if(note.BuilderSource.Length>0)Renderer.Decode(note.BuilderSource);
        note.BandTexture=Convert.FromBase64String(payload.Stripe??"");if(note.BandTexture.Length>0)Renderer.Decode(note.BandTexture);
        note.BandBaseTexture=Convert.FromBase64String(payload.Centre??"");if(note.BandBaseTexture.Length>0)Renderer.Decode(note.BandBaseTexture);
        if(note.Artwork.Length==0)throw new InvalidDataException("The copied label is missing its artwork.");
        Renderer.Decode(note.Artwork);Renderer.Colour(note.Background);Renderer.Colour(note.Band);Renderer.Colour(note.BandBase);
        return note;
    }
    public static void Copy(Note note)
    {
        var data=new DataObject();data.SetData(Format,Encode(note));Clipboard.SetDataObject(data,true);
    }
    public static Note? Paste()=>Clipboard.GetData(Format) is string text?Decode(text):null;
}
