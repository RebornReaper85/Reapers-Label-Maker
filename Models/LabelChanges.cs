using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace LabelMaker;

public sealed class LabelChanges : INotifyPropertyChanged
{
    static readonly ConditionalWeakTable<byte[], string> hashes = new();
    internal static string Digest(byte[] data) => data.Length == 0 ? "" :
        hashes.GetValue(data, bytes => Convert.ToHexString(SHA256.HashData(bytes)));

    sealed record Snapshot(string Fields, string Artwork, string Builder, string Stripe, string Centre)
    {
        public static Snapshot Of(Note n) => new(JsonSerializer.Serialize(n), Digest(n.Artwork),
            Digest(n.BuilderSource), Digest(n.BandTexture), Digest(n.BandBaseTexture));
    }

    Snapshot? saved;
    public string Badge { get; private set; } = "New";
    public event PropertyChangedEventHandler? PropertyChanged;

    public void Accept(Note note)
    {
        saved = Snapshot.Of(note);
        SetBadge("");
    }

    public void Update(Note note)
    {
        if (saved != null) SetBadge(saved == Snapshot.Of(note) ? "" : "Edited");
    }

    void SetBadge(string value)
    {
        if (Badge == value) return;
        Badge = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Badge)));
    }
}
