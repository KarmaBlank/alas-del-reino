// Traducido de features/update/domain/patch_notes.dart.
#nullable disable
namespace Worldloom.Features.Update.Domain;


/// <summary>Una versión con sus notas en un asset.</summary>
public partial class PatchNoteEntry
{
    /// <summary>`0.36.0`.</summary>
    public readonly string Version;
    public readonly string Asset;

    public PatchNoteEntry(string version, string asset)
    {
        this.Version = version;
        this.Asset = asset;
    }

    public DartList<long> Parts
    {
        get => D.Build(new DartList<long>(), l1_ =>
        {
            foreach (var p in DartString.Split(Version, "."))
            {
                l1_.Add(DartInt.Parse(p));
            }
        });
    }
}

public sealed partial class NoteBlockKind : DartEnum
{
    public static readonly NoteBlockKind Heading = new("heading", 0);
    public static readonly NoteBlockKind Bullet = new("bullet", 1);
    public static readonly NoteBlockKind Paragraph = new("paragraph", 2);

    public static readonly DartList<NoteBlockKind> Values = DartList<NoteBlockKind>.Unmodifiable(new NoteBlockKind[] { Heading, Bullet, Paragraph });

    private NoteBlockKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Un bloque del markdown: encabezado (nivel 1-3), viñeta (sangría 0+) o
/// párrafo.
/// </summary>
public partial class NoteBlock
{
    public readonly NoteBlockKind Kind;
    public readonly string Text;
    /// <summary>Encabezado: 1-3. Viñeta: sangría (0 = primer nivel).</summary>
    public readonly long Level;

    public NoteBlock(NoteBlockKind kind, string text, long level = 0)
    {
        this.Kind = kind;
        this.Text = text;
        this.Level = level;
    }

    public override string ToString()
    {
        return $"{Kind.EnumName}({Level}): {Text}";
    }
}
public static partial class PatchNotesLib
{
    public static readonly DartRegExp _numbered = new DartRegExp("^v(\\d+)\\.(\\d+)\\.(\\d+)\\.md$");
    public static readonly DartRegExp _heading = new DartRegExp("^(#{1,6})\\s+(.*)$");
    public static readonly DartRegExp _bullet = new DartRegExp("^(\\s*)[-*+]\\s+(.*)$");

    /// <summary>
    /// Las notas de [assets] (`docs/release_notes/vX.Y.Z.md`), la más nueva
    /// primero (orden semántico). Otros nombres se ignoran.
    /// </summary>
    public static DartList<PatchNoteEntry> PatchNotesFrom(IEnumerable<string> assets)
    {
        DartList<PatchNoteEntry> @out = new DartList<PatchNoteEntry>();
        foreach (var a in assets)
        {
            if (!DartString.StartsWith(a, "docs/release_notes/"))
            {
                continue;
            }
            var rest = DartString.Substring(a, DartString.LastIndexOf(a, "/") + 1);
            var m = PatchNotesLib._numbered.FirstMatch(rest);
            if (m is null)
            {
                continue;
            }
            @out.Add(new PatchNoteEntry($"{D.S(m[1L])}.{D.S(m[2L])}.{D.S(m[3L])}", a));
        }
        @out.Sort((PatchNoteEntry a, PatchNoteEntry b) =>
        {
            var x = a.Parts;
            var y = b.Parts;
            for (long i = 0; i < 3; i++)
            {
                if (x[i] != y[i])
                {
                    return D.Compare(y[i], x[i]);
                }
            }
            return 0;
        });
        return @out;
    }

    /// <summary>Compara versiones `X.Y.Z` (semántico); una inválida cuenta como 0.0.0.</summary>
    public static long ComparePatchVersions(string a, string b)
    {
        DartList<long> parts(string v)
        {
            var p = DartString.Split(v, ".").Map((a0) => DartInt.TryParse(a0)).ToList();
            return D.Build(new DartList<long>(), l2_ =>
            {
                for (long i = 0; i < 3; i++)
                {
                    l2_.Add((i < p.Length) ? p[i] ?? 0 : 0L);
                }
            });
        }
        var x = parts(a);
        var y = parts(b);
        for (long i = 0; i < 3; i++)
        {
            if (x[i] != y[i])
            {
                return D.Compare(x[i], y[i]);
            }
        }
        return 0;
    }

    /// <summary>
    /// Hay notas sin leer (`distribution.md` §6): la más nueva de [entries]
    /// es posterior a [seen] (vacío = nunca abrió las notas).
    /// </summary>
    public static bool HasUnseenPatchNotes(DartList<PatchNoteEntry> entries, string seen)
    {
        return entries.IsNotEmpty && (DartString.IsEmpty(seen) || PatchNotesLib.ComparePatchVersions(((PatchNoteEntry)(object)entries.First).Version, seen) > 0);
    }

    /// <summary>`**x**`, `__x__`, `` `x` ``, `[t](url)` → texto plano (sin negrita).</summary>
    public static string PlainInline(string s)
    {
        return DartString.Trim(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAllMapped(s, new DartRegExp("\\[([^\\]]+)\\]\\([^)]*\\)"), (DartMatch m) => m[1L]), "**", ""), "__", ""), "`", ""));
    }

    /// <summary>Markdown de las notas → bloques.</summary>
    public static DartList<NoteBlock> ParsePatchNotes(string md)
    {
        DartList<NoteBlock> @out = new DartList<NoteBlock>();
        var buf = new DartStringBuffer();
        NoteBlockKind kind = default;
        long level = 0;
        void flush()
        {
            var t = PatchNotesLib.PlainInline(D.S(buf));
            if ((kind is not null) && DartString.IsNotEmpty(t))
            {
                @out.Add(new NoteBlock(kind, t, level: level));
            }
            buf.Clear();
            kind = null;
        }
        foreach (var lineItem in DartString.Split(DartString.ReplaceAll(md, "\r", ""), "\n"))
        {
            var line = lineItem;
            line = DartString.ReplaceAll(line, "\ufeff", "");
            if (DartString.IsEmpty(DartString.Trim(line)))
            {
                flush();
                continue;
            }
            var h = PatchNotesLib._heading.FirstMatch(line);
            if (h is not null)
            {
                flush();
                kind = NoteBlockKind.Heading;
                level = D.Clamp(DartString.Length(h[1L]), 1L, 3L);
                buf.Write(h[2L]);
                flush();
                continue;
            }
            var b = PatchNotesLib._bullet.FirstMatch(line);
            if (b is not null)
            {
                flush();
                kind = NoteBlockKind.Bullet;
                level = D.Floor(((double)DartString.Length(DartString.ReplaceAll(b[1L], "\t", "  ")) / 2));
                buf.Write(b[2L]);
                continue;
            }
            // Continuación de la viñeta / párrafo abierto.
            if (kind is null)
            {
                kind = NoteBlockKind.Paragraph;
                level = 0L;
            }
            else
            {
                buf.Write(" ");
            }
            buf.Write(DartString.Trim(line));
        }
        flush();
        return @out;
    }
}
