using System.Globalization;
using System.Text;
using System.Text.Json;

internal sealed class SetupError(string text) : Exception(text);
internal sealed record Plan(bool Enabled, float Timer, float Hold, byte[]? Replacement, bool Headshots, bool Fragments)
{
    public const int TargetSeconds = 180;
}

internal static class ReviveConfig
{
    private static readonly JsonReaderOptions Reader = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
    private static readonly JsonDocumentOptions Document = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, AllowDuplicateProperties = false };
    private readonly record struct Slot(int Start, int End);
    private readonly record struct Edit(int Start, int End, string NewValue);
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

    // Byte ranges refer to the original UTF-8, including any BOM. Never reserialize the server's other settings.
    private static Dictionary<string,Slot> Fields(byte[] data, int start, out int insertAt)
    {
        var fields = new Dictionary<string,Slot>(StringComparer.Ordinal);
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var r = new Utf8JsonReader(data.AsSpan(start), Reader);
        if (!r.Read() || r.TokenType != JsonTokenType.StartObject) throw new JsonException();
        insertAt = start + (int)r.BytesConsumed;
        while (r.Read())
        {
            if (r.TokenType == JsonTokenType.EndObject) return fields;
            if (r.TokenType != JsonTokenType.PropertyName) throw new JsonException();
            var key = r.GetString()!;
            if (!keys.Add(key) || !r.Read()) throw new JsonException();
            var first = start + (int)r.TokenStartIndex;
            r.Skip();
            fields.Add(key, new(first, start + (int)r.BytesConsumed));
        }
        throw new JsonException();
    }

    private static Slot? Get(Dictionary<string,Slot> fields, string key)
    {
        if (fields.TryGetValue(key, out var value)) return value;
        if (fields.Keys.Any(k => k.Equals(key, StringComparison.OrdinalIgnoreCase))) throw new JsonException();
        return null;
    }

    private static byte[] Rewrite(byte[] input, IEnumerable<Edit> edits)
    {
        using var stream = new MemoryStream();
        int offset = 0;
        foreach (var e in edits.OrderBy(e => e.Start))
        {
            stream.Write(input.AsSpan(offset, e.Start - offset));
            stream.Write(Utf8.GetBytes(e.NewValue));
            offset = e.End;
        }
        stream.Write(input.AsSpan(offset));
        return stream.ToArray();
    }

    internal static Plan Prepare(byte[] input, float hold)
    {
        int bom = input.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? 3 : 0;
        _ = Utf8.GetCharCount(input);
        using var doc = JsonDocument.Parse(input.AsMemory(bom), Document);
        var root = Fields(input,bom,out _);
        if (Get(root,"client") is not Slot client)
            throw new SetupError("缺少 client 配置。请先运行一次 Fika 服务端。 / Missing client section. Start Fika Server once first.");
        var clients = Fields(input,client.Start,out int clientPos);
        var section = Get(clients,"reviveConfig");
        int pos=0;
        var fields = section.HasValue ? Fields(input,section.Value.Start,out pos) : new Dictionary<string,Slot>();
        string Raw(Slot s) => Utf8.GetString(input,s.Start,s.End-s.Start);
        bool Flag(string name) => Get(fields,name) is not Slot f ? false :
            Raw(f) switch { "true" => true, "false" => false, _ => throw new JsonException() };
        bool enabled = Flag("enabled");
        bool head = Flag("headshotKills");
        bool frag = Flag("grenadesKills");
        float timer = 60f; // Fika 3.0.0 defaults when the property is absent.
        var time = Get(fields,"bleedoutTime");
        if (time.HasValue && (!float.TryParse(Raw(time.Value), NumberStyles.Float, CultureInfo.InvariantCulture, out timer) || !float.IsFinite(timer)))
            throw new JsonException();
        var edits = new List<Edit>();
        var add = new List<string>();
        if (!enabled)
        {
            if (Get(fields,"enabled") is Slot flag) edits.Add(new(flag.Start,flag.End,"true"));
            else add.Add("\"enabled\": true");
        }
        if (timer != Plan.TargetSeconds)
        {
            if (time is Slot t) edits.Add(new(t.Start,t.End,Plan.TargetSeconds.ToString(CultureInfo.InvariantCulture)));
            else add.Add($"\"bleedoutTime\": {Plan.TargetSeconds}");
        }
        if (add.Count > 0)
        {
            string entry = string.Join(", ",add);
            if (section == null) edits.Add(new(clientPos,clientPos,"\"reviveConfig\": {"+entry+"}"+(clients.Count>0?", ":"")));
            else edits.Add(new(pos,pos,entry+(fields.Count>0?", ":"")));
        }
        byte[]? replacement = edits.Count == 0 ? null : Rewrite(input,edits);
        if (replacement != null)
        {
            using var check = JsonDocument.Parse(replacement.AsMemory(bom),Document);
            var rev = check.RootElement.GetProperty("client").GetProperty("reviveConfig");
            if (!rev.GetProperty("enabled").GetBoolean() ||
                !rev.TryGetProperty("bleedoutTime", out var v) || v.GetSingle() != Plan.TargetSeconds) throw new JsonException();
        }
        return new(enabled,timer,hold,replacement,head,frag);
    }
}