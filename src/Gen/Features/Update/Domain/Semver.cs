// Traducido de features/update/domain/semver.dart.
#nullable disable
namespace Worldloom.Features.Update.Domain;


/// <summary>
/// Versión semántica `MAYOR.MENOR.PARCHE[-pre][+build]` para comparar el
/// tag de un release de GitHub (`v0.2.0`) con la versión instalada. Ver
/// `distribution.md` §3 (copiado de Ecos del Tiempo).
///
/// Reglas de orden (SemVer 2.0): números de izquierda a derecha; una
/// versión con prerelease (`1.0.0-beta.1`) es MENOR que la misma sin
/// prerelease (`1.0.0`); los identificadores del prerelease se comparan
/// uno a uno (numéricos como número, el resto como texto, numérico &lt;
/// texto). El `+build` se ignora.
/// </summary>
public partial class SemVer : DartComparable<SemVer>
{
    public static readonly DartRegExp _pattern = new DartRegExp(("^[vV]?(0|[1-9]\\d*)\\.(0|[1-9]\\d*)\\.(0|[1-9]\\d*)" + "(?:-([0-9A-Za-z-]+(?:\\.[0-9A-Za-z-]+)*))?" + "(?:\\+[0-9A-Za-z-]+(?:\\.[0-9A-Za-z-]+)*)?$"));
    public readonly long Major;
    public readonly long Minor;
    public readonly long Patch;
    /// <summary>
    /// Identificadores del prerelease (`beta.1` → `['beta', '1']`); vacío
    /// en una versión final.
    /// </summary>
    public readonly DartList<string> Prerelease;

    public SemVer(long major, long minor, long patch, DartList<string> prerelease = null)
    {
        prerelease ??= new DartList<string>();
        this.Major = major;
        this.Minor = minor;
        this.Patch = patch;
        this.Prerelease = prerelease;
    }

    public bool IsPrerelease
    {
        get => Prerelease.IsNotEmpty;
    }

    /// <summary>
    /// `v1.2.3`, `1.2.3`, `1.2.3-rc.1`, `1.2.3+4`. Basura o vacío → `null`
    /// (nunca lanza: el tag lo escribe una persona).
    /// </summary>
    public static SemVer TryParse(string text)
    {
        if (text is null)
        {
            return null;
        }
        var m = _pattern.FirstMatch(DartString.Trim(text));
        if (m is null)
        {
            return null;
        }
        long? major = DartInt.TryParse(m.Group(1L));
        long? minor = DartInt.TryParse(m.Group(2L));
        long? patch = DartInt.TryParse(m.Group(3L));
        if ((major is null) || (minor is null) || (patch is null))
        {
            return null;
        }
        var pre = m.Group(4L);
        return new SemVer(major.Value, minor.Value, patch.Value, (pre is null) ? new DartList<string>() : DartString.Split(pre, "."));
    }

    public long CompareTo(SemVer other)
    {
        foreach (var it1_ in DartList<(long, long)>.Of(new (long, long)[]
        {
            (Major, other.Major),
            (Minor, other.Minor),
            (Patch, other.Patch),
        }))
        {
            long a = it1_.Item1;
            long b = it1_.Item2;
            if (a != b)
            {
                return D.Compare(a, b);
            }
        }
        if (Prerelease.IsEmpty || other.Prerelease.IsEmpty)
        {
            // Final > prerelease; dos finales iguales → 0.
            return D.Sign(other.Prerelease.Length) - D.Sign(Prerelease.Length);
        }
        long n = (Prerelease.Length < other.Prerelease.Length) ? Prerelease.Length : other.Prerelease.Length;
        for (long i = 0; i < n; i++)
        {
            long c = _compareIdent(Prerelease[i], other.Prerelease[i]);
            if (c != 0)
            {
                return c;
            }
        }
        return D.Compare(Prerelease.Length, other.Prerelease.Length);
    }

    public static long _compareIdent(string a, string b)
    {
        long? na = DartInt.TryParse(a);
        long? nb = DartInt.TryParse(b);
        if ((na is not null) && (nb is not null))
        {
            return D.Compare(na.Value, nb.Value);
        }
        if (na is not null)
        {
            return -1;
        }
        if (nb is not null)
        {
            return 1;
        }
        return string.CompareOrdinal(a, b);
    }

    public static bool operator >(SemVer a, SemVer b) => a.OpGreater(b);
    public bool OpGreater(SemVer other)
    {
        return CompareTo(other) > 0;
    }

    public static bool operator <(SemVer a, SemVer b) => a.OpLess(b);
    public bool OpLess(SemVer other)
    {
        return CompareTo(other) < 0;
    }

    public override bool Equals(object other)
    {
        return (other is SemVer) && (CompareTo(((SemVer)other)) == 0);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Major, Minor, Patch, Prerelease.Join(".")));
    }

    public override string ToString()
    {
        return $"{Major}.{Minor}.{Patch}{(IsPrerelease ? $"-{Prerelease.Join(".")}" : "")}";
    }

    public static bool operator ==(SemVer a, SemVer b) => D.Eq(a, b);
    public static bool operator !=(SemVer a, SemVer b) => !D.Eq(a, b);
}
