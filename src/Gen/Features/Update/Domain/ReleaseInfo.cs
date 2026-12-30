// Traducido de features/update/domain/release_info.dart.
#nullable disable
namespace Worldloom.Features.Update.Domain;


/// <summary>Un archivo adjunto a un release de GitHub.</summary>
public partial class ReleaseAsset
{
    public readonly string Name;
    /// <summary>`browser_download_url` (redirige a la CDN de GitHub).</summary>
    public readonly DartUri Url;
    /// <summary>Bytes según GitHub; la descarga tiene que medir exactamente esto.</summary>
    public readonly long Size;

    public ReleaseAsset(string name, DartUri url, long size)
    {
        this.Name = name;
        this.Url = url;
        this.Size = size;
    }

    public static ReleaseAsset TryFromJson(object json)
    {
        if (!(D.IsMap(json)))
        {
            return null;
        }
        var name = D.AsMap<object, object>(json)["name"];
        var url = D.AsMap<object, object>(json)["browser_download_url"];
        var size = D.AsMap<object, object>(json)["size"];
        if ((!(name is string)) || (!(url is string)) || (!(size is long)) || ((long)size) < 0)
        {
            return null;
        }
        var uri = DartUri.TryParse(((string)url));
        if ((uri is null) || (!_allowedUrl(uri)))
        {
            return null;
        }
        return new ReleaseAsset(name: ((string)name), url: uri, size: ((long)size));
    }

    /// <summary>Solo `https` (o `http` a la propia máquina, para las pruebas).</summary>
    public static bool _allowedUrl(DartUri u)
    {
        return (u.Scheme == "https") || ((u.Scheme == "http") && DartSet<string>.Of(new string[] { "127.0.0.1", "localhost" }).Contains(u.Host));
    }
}

/// <summary>
/// Lo que importa de `GET /repos/KarmaBlank/alas-del-reino/releases/latest`
/// (`distribution.md` §4–5). Copiado de Ecos del Tiempo.
/// </summary>
public partial class ReleaseInfo
{
    /// <summary>Prefijo del instalador que sube `tool/release.ps1` (en minúsculas).</summary>
    public const string InstallerPrefix = "alasdelreino-setup-";
    /// <summary>
    /// Antes de esta marca van las notas; después, las capturas (en el
    /// juego no se ven imágenes).
    /// </summary>
    public const string ScreenshotsMarker = "<!-- capturas -->";
    /// <summary>Tag tal cual (`v0.2.0`).</summary>
    public readonly string Tag;
    public readonly SemVer Version;
    /// <summary>Cuerpo del release (markdown; se muestra como texto).</summary>
    public readonly string Notes;
    /// <summary>El instalador `AlasDelReino-Setup-&lt;versión&gt;.exe`.</summary>
    public readonly ReleaseAsset Installer;
    /// <summary>`&lt;instalador&gt;.sha256`, si el release lo trae.</summary>
    public readonly ReleaseAsset Checksum;
    /// <summary>Página web del release, para bajarlo a mano.</summary>
    public readonly DartUri PageUrl;

    public ReleaseInfo(string tag, SemVer version, string notes, ReleaseAsset installer, ReleaseAsset checksum = null, DartUri pageUrl = null)
    {
        this.Tag = tag;
        this.Version = version;
        this.Notes = notes;
        this.Installer = installer;
        this.Checksum = checksum;
        this.PageUrl = pageUrl;
    }

    /// <summary>
    /// `null` si no sirve como actualización: borrador, prerelease, tag que
    /// no es `vX.Y.Z` o sin instalador. Nunca lanza con JSON inesperado.
    /// </summary>
    public static ReleaseInfo TryFromJson(object json)
    {
        if (!(D.IsMap(json)))
        {
            return null;
        }
        if ((D.Eq(D.AsMap<object, object>(json)["draft"], true)) || (D.Eq(D.AsMap<object, object>(json)["prerelease"], true)))
        {
            return null;
        }
        var tag = D.AsMap<object, object>(json)["tag_name"];
        if (!(tag is string))
        {
            return null;
        }
        var version = SemVer.TryParse(((string)tag));
        if ((version is null) || version.IsPrerelease)
        {
            return null;
        }
        var rawAssets = D.AsMap<object, object>(json)["assets"];
        DartList<ReleaseAsset> assets = (D.IsList(rawAssets)) ? D.WhereType<ReleaseAsset>(D.AsList<object>(rawAssets).Map(ReleaseAsset.TryFromJson)).ToList() : new DartList<ReleaseAsset>();
        var installer = PickInstaller(assets, version);
        if (installer is null)
        {
            return null;
        }
        var body = D.AsMap<object, object>(json)["body"];
        var html = D.AsMap<object, object>(json)["html_url"];
        return new ReleaseInfo(tag: ((string)tag), version: version, notes: (body is string) ? StripScreenshots(((string)body)) : "", installer: installer, checksum: PickChecksum(assets, installer), pageUrl: (html is string) ? (DartUri)(DartUri.TryParse(((string)html))) : (DartUri)(null));
    }

    /// <summary>El `.exe` del instalador; si hay varios, el que nombra esta versión.</summary>
    public static ReleaseAsset PickInstaller(DartList<ReleaseAsset> assets, SemVer v)
    {
        var candidates = assets.Where((ReleaseAsset a) =>
        {
            var n = DartString.ToLowerCase(a.Name);
            return DartString.StartsWith(n, InstallerPrefix) && DartString.EndsWith(n, ".exe") && a.Size > 0;
        }).ToList();
        if (candidates.IsEmpty)
        {
            return null;
        }
        var exact = candidates.Where((ReleaseAsset a) => DartString.ToLowerCase(a.Name) == $"{InstallerPrefix}{D.S(v)}.exe");
        return exact.IsNotEmpty ? ((ReleaseAsset)(object)exact.First) : ((ReleaseAsset)(object)candidates.First);
    }

    public static ReleaseAsset PickChecksum(DartList<ReleaseAsset> assets, ReleaseAsset installer)
    {
        var want = DartString.ToLowerCase($"{installer.Name}.sha256");
        foreach (var a in assets)
        {
            if (DartString.ToLowerCase(a.Name) == want)
            {
                return a;
            }
        }
        return null;
    }

    public static string StripScreenshots(string body)
    {
        long i = DartString.IndexOf(body, ScreenshotsMarker);
        return DartString.Trim(((i < 0) ? body : DartString.Substring(body, 0L, i)));
    }
}
