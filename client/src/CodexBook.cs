using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>One page of the Codex: a title, the topic area it is filed under, the picture and rows of its infobox, and its text as paragraphs, section headings and list items. Text is the Codex's own markup: **bold**, [[page]] and [[page|words]] for links.</summary>
public class CodexPage
{
    public string Id = "", Title = "", Area = "", Pic = "";
    /// <summary>Other names it is found by, in links and in search.</summary>
    public List<string> Also = new();
    public List<(string k, string v)> Info = new();
    /// <summary>The text: kind 0 a paragraph, 1 a section heading, 2 an item in a list.</summary>
    public List<(int kind, string text)> Blocks = new();
    /// <summary>The sections, in order, for the contents box.</summary>
    public IEnumerable<string> Sections => Blocks.Where(b => b.kind == 1).Select(b => b.text);
    /// <summary>The words of the page without markup, lower case, for search.</summary>
    public string Plain => _plain ??= CodexBook.Strip(string.Join(" ", Blocks.Select(b => b.text).Concat(Info.Select(i => i.k + " " + i.v)))).ToLowerInvariant(); string? _plain;
    /// <summary>The first sentence of the first paragraph, plain: a search result's line.</summary>
    public string Gist { get { var p = Blocks.FirstOrDefault(b => b.kind == 0).text ?? ""; var s = CodexBook.Strip(p); int i = s.IndexOf(". "); return i > 0 ? s[..(i + 1)] : s; } }
}

/// <summary>The Codex's contents: pages made from the game's own data (every good, hull, module, weapon, shield, faction and kind of station), then the hand-written pages in client/codex/*.txt, which add to a made page of the same name or stand alone. Read once, the first time it is asked for.</summary>
public static class CodexBook
{
    /// <summary>The six topic areas of the home page: id, name, icon (an SVG path in a 24 unit square) and its top entries.</summary>
    public static readonly List<(string id, string name, string icon, string[] top)> Areas = new();
    static Dictionary<string, CodexPage>? _pages; static readonly Dictionary<string, string> Names = new();
    public static IReadOnlyDictionary<string, CodexPage> Pages { get { if (_pages == null) Build(); return _pages!; } }
    /// <summary>The address of a title: lower case, words joined by hyphens.</summary>
    public static string Slug(string s) => string.Join("-", new string(s.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries));
    /// <summary>The page a link names: by its id, its title or another name, also without a plural s. Null if there is none.</summary>
    public static CodexPage? Find(string target)
    {
        _ = Pages; var k = Slug(target); if (k == "") return null; if (Names.TryGetValue(k, out var id)) return _pages![id];
        foreach (var t in new[] { k.EndsWith("ies") ? k[..^3] + "y" : "", k.EndsWith("es") ? k[..^2] : "", k.EndsWith('s') ? k[..^1] : "" }) if (t != "" && Names.TryGetValue(t, out id)) return _pages![id];
        return null;
    }
    /// <summary>Markup taken out: links become their words, bold becomes plain.</summary>
    public static string Strip(string s) => System.Text.RegularExpressions.Regex.Replace(s.Replace("**", ""), @"\[\[([^\]|]*)\|?([^\]]*)\]\]", m => m.Groups[2].Value != "" ? m.Groups[2].Value : m.Groups[1].Value);
    /// <summary>Every link in a page's text and infobox, by the words inside the brackets.</summary>
    public static IEnumerable<string> Links(CodexPage p) => p.Blocks.Select(b => b.text).Concat(p.Info.Select(i => i.v)).SelectMany(t => System.Text.RegularExpressions.Regex.Matches(t, @"\[\[([^\]|]*)").Select(m => m.Groups[1].Value));
    /// <summary>Pages that answer a search, best first: the title starting with it, the title or another name holding it, then the text holding every word.</summary>
    public static List<CodexPage> Search(string q)
    {
        q = q.Trim().ToLowerInvariant(); if (q == "") return new(); var words = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int Score(CodexPage p) { var t = p.Title.ToLowerInvariant(); if (t == q) return 100; if (t.StartsWith(q)) return 80; if (t.Contains(q)) return 60; if (p.Also.Any(a => a.ToLowerInvariant().Contains(q))) return 50; if (words.All(w => t.Contains(w))) return 40; if (words.All(w => p.Plain.Contains(w))) return 10 + Math.Min(9, words.Sum(w => Count(p.Plain, w))); return 0; }
        return Pages.Values.Select(p => (p, s: Score(p))).Where(x => x.s > 0).OrderByDescending(x => x.s).ThenBy(x => x.p.Title).Select(x => x.p).Take(40).ToList();
    }
    static int Count(string s, string w) { int n = 0, i = 0; while ((i = s.IndexOf(w, i, StringComparison.Ordinal)) >= 0) { n++; i += w.Length; } return n; }

    static void Build()
    {
        _pages = new(); Names.Clear(); Areas.Clear();
        foreach (var p in CodexData.Made()) Add(p);
        var asm = typeof(CodexBook).Assembly; foreach (var n in asm.GetManifestResourceNames().Where(n => n.StartsWith("codex/") && n.EndsWith(".txt")).OrderBy(n => n))
        { using var st = asm.GetManifestResourceStream(n)!; Read(new StreamReader(st).ReadToEnd()); }
        foreach (var a in Areas) { var idx = new CodexPage { Id = "area-" + a.id, Title = Cap(a.name), Area = a.id }; foreach (var p in _pages.Values.Where(p => p.Area == a.id).OrderBy(p => p.Title)) idx.Blocks.Add((2, $"[[{p.Id}|{p.Title}]]")); Add(idx); }
    }
    static string Cap(string s) => s.Length == 0 ? s : char.ToUpper(s[0]) + s[1..].ToLowerInvariant();
    static void Add(CodexPage p)
    {
        if (p.Id == "") p.Id = Slug(p.Title); _pages![p.Id] = p; Names[p.Id] = p.Id; Names.TryAdd(Slug(p.Title), p.Id); foreach (var a in p.Also) Names.TryAdd(Slug(a), p.Id);
    }
    /// <summary>Reads a file of pages. "= Title" starts a page; the lines straight after it may set id, area, also (other names, by commas), pic and info ("name | value"); then paragraphs split by blank lines, "== Heading" for a section and "- " for an item in a list. "@area id | NAME | icon path | entry, entry" lines set the home page's areas. Lines starting "#" are notes and are skipped. {name} puts in a number from the game (<see cref="CodexData.Vals"/>).</summary>
    static void Read(string text)
    {
        CodexPage? p = null; bool head = false; var para = new List<string>(); bool fresh = false; int insert = -1;
        void Flush() { if (p == null || para.Count == 0) { para.Clear(); return; } var t = Fill(string.Join(" ", para)); para.Clear(); if (insert >= 0) p.Blocks.Insert(insert++, (0, t)); else p.Blocks.Add((0, t)); }
        void Put(int kind, string t) { t = Fill(t); if (insert >= 0) p!.Blocks.Insert(insert++, (kind, t)); else p!.Blocks.Add((kind, t)); }
        foreach (var raw in text.Replace("\r", "").Split('\n'))
        {
            var line = raw.TrimEnd(); if (line.StartsWith('#')) continue;
            if (line.StartsWith("@area "))
            {
                var f = line[6..].Split('|').Select(x => x.Trim()).ToArray(); if (f.Length >= 4) Areas.Add((f[0], f[1], f[2], f[3].Split(',').Select(x => x.Trim()).Where(x => x != "").ToArray())); continue;
            }
            if (line.StartsWith("= ")) { Flush(); var title = line[2..].Trim(); var have = Find(title); fresh = have == null; p = have ?? new CodexPage { Title = title }; if (fresh) Add(p); insert = fresh ? -1 : p.Blocks.FindIndex(b => b.kind != 0); /* a made page: the written text goes after its lead, before its sections */ head = true; continue; }
            if (p == null) continue;
            if (head && line.Length > 0 && System.Text.RegularExpressions.Regex.Match(line, @"^(id|area|also|pic|info):\s*(.*)$") is { Success: true } m)
            {
                var v = m.Groups[2].Value.Trim();
                switch (m.Groups[1].Value)
                {
                    case "id": if (fresh) { _pages!.Remove(p.Id); p.Id = v; Add(p); } break;
                    case "area": p.Area = v; break; case "pic": p.Pic = v; break;
                    case "also": foreach (var a in v.Split(',').Select(x => x.Trim()).Where(x => x != "")) { p.Also.Add(a); Names.TryAdd(Slug(a), p.Id); } break;
                    case "info": { int bar = v.IndexOf('|'); if (bar > 0) p.Info.Add((v[..bar].Trim(), Fill(v[(bar + 1)..].Trim()))); } break;
                }
                continue;
            }
            head = false;
            if (line.Trim() == "") { Flush(); continue; }
            if (line.StartsWith("== ")) { Flush(); Put(1, line[3..].Trim()); continue; }
            if (line.StartsWith("- ")) { Flush(); Put(2, line[2..].Trim()); continue; }
            para.Add(line.Trim());
        }
        Flush();
    }
    /// <summary>Puts the game's numbers into {name} marks.</summary>
    static string Fill(string s) => s.Contains('{') ? System.Text.RegularExpressions.Regex.Replace(s, @"\{(\w+)\}", m => CodexData.Vals.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value) : s;
    /// <summary>Forgets everything read, so the next look reads it all again.</summary>
    public static void Reload() => _pages = null;
}
