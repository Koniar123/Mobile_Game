using System.Collections.Generic;
using System.Globalization;
using System.Text;

// Mały czytnik i zapis JSON (słowniki z dowolnymi kluczami - JsonUtility tego nie umie).
// Wynik: Dictionary<string, object>, List<object>, double, string, bool albo null.
public static class MiniJson
{
    public static object Parse(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        int i = 0;
        try { return Value(json, ref i); }
        catch { return null; }
    }

    static void Skip(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

    static object Value(string s, ref int i)
    {
        Skip(s, ref i);
        char c = s[i];
        if (c == '{')
        {
            var d = new Dictionary<string, object>();
            i++; Skip(s, ref i);
            if (s[i] == '}') { i++; return d; }
            while (true)
            {
                Skip(s, ref i);
                string key = Str(s, ref i);
                Skip(s, ref i); i++;   // ':'
                d[key] = Value(s, ref i);
                Skip(s, ref i);
                if (s[i] == ',') { i++; continue; }
                i++; return d;         // '}'
            }
        }
        if (c == '[')
        {
            var l = new List<object>();
            i++; Skip(s, ref i);
            if (s[i] == ']') { i++; return l; }
            while (true)
            {
                l.Add(Value(s, ref i));
                Skip(s, ref i);
                if (s[i] == ',') { i++; continue; }
                i++; return l;         // ']'
            }
        }
        if (c == '"') return Str(s, ref i);
        if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
        if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
        if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
        int start = i;
        while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
        return double.Parse(s.Substring(start, i - start), CultureInfo.InvariantCulture);
    }

    static string Str(string s, ref int i)
    {
        var sb = new StringBuilder();
        i++;   // '"'
        while (s[i] != '"')
        {
            char c = s[i++];
            if (c != '\\') { sb.Append(c); continue; }
            char e = s[i++];
            switch (e)
            {
                case 'n': sb.Append('\n'); break;
                case 't': sb.Append('\t'); break;
                case 'r': sb.Append('\r'); break;
                case 'b': sb.Append('\b'); break;
                case 'f': sb.Append('\f'); break;
                case 'u': sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber)); i += 4; break;
                default: sb.Append(e); break;
            }
        }
        i++;
        return sb.ToString();
    }

    public static string Write(object o)
    {
        var sb = new StringBuilder();
        Write(sb, o);
        return sb.ToString();
    }

    static void Write(StringBuilder sb, object o)
    {
        if (o == null) { sb.Append("null"); return; }
        if (o is string str)
        {
            sb.Append('"');
            foreach (char c in str)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            sb.Append('"');
            return;
        }
        if (o is bool b) { sb.Append(b ? "true" : "false"); return; }
        if (o is int n) { sb.Append(n.ToString(CultureInfo.InvariantCulture)); return; }
        if (o is long ln) { sb.Append(ln.ToString(CultureInfo.InvariantCulture)); return; }
        if (o is float f) { sb.Append(f.ToString(CultureInfo.InvariantCulture)); return; }
        if (o is double db) { sb.Append(db.ToString(CultureInfo.InvariantCulture)); return; }
        if (o is Dictionary<string, object> d)
        {
            sb.Append('{');
            bool first = true;
            foreach (var kv in d)
            {
                if (!first) sb.Append(',');
                first = false;
                Write(sb, kv.Key);
                sb.Append(':');
                Write(sb, kv.Value);
            }
            sb.Append('}');
            return;
        }
        if (o is List<object> l)
        {
            sb.Append('[');
            for (int i = 0; i < l.Count; i++) { if (i > 0) sb.Append(','); Write(sb, l[i]); }
            sb.Append(']');
            return;
        }
        Write(sb, o.ToString());
    }

    // Pomocnicze odczyty z wyniku Parse.
    public static Dictionary<string, object> Obj(object o) => o as Dictionary<string, object>;
    public static string S(Dictionary<string, object> d, string key) => d != null && d.TryGetValue(key, out var v) && v != null ? v.ToString() : "";
    public static int I(Dictionary<string, object> d, string key) => d != null && d.TryGetValue(key, out var v) && v is double x ? (int)x : 0;
}
