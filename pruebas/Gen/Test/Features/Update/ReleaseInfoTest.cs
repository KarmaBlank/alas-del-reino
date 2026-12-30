// Traducido de test/features/update/release_info_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Update;

public static partial class ReleaseInfoTestLib
{

    public static DartMap<string, object> Asset(string name, long size = 100, string url = null)
    {
        return new DartMap<string, object>
        {
            { "name", name },
            { "size", size },
            { "browser_download_url", url ?? $"https://github.com/KarmaBlank/alas-del-reino/releases/download/v0.2.0/{name}" },
        };
    }

    public static DartMap<string, object> Release(string tag = "v0.2.0", DartList<object> assets = null, object body = null, bool draft = false)
    {
        body ??= "- Nuevo jefe\n- Arreglos";
        return new DartMap<string, object>
        {
            { "tag_name", tag },
            { "name", $"Alas del Reino {tag}" },
            { "draft", draft },
            { "prerelease", false },
            { "body", body },
            { "html_url", $"https://github.com/KarmaBlank/alas-del-reino/releases/tag/{tag}" },
            { "assets", assets ?? DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
            {
                ReleaseInfoTestLib.Asset("AlasDelReino-Setup-0.2.0.exe", size: 30000000L),
                ReleaseInfoTestLib.Asset("AlasDelReino-Setup-0.2.0.exe.sha256", size: 96L),
            }).Cast<object>() },
        };
    }

    public static void MainOf()
    {
        Comprobar.Test("parsea el release de la API con instalador y checksum", () =>
        {
            var r = ReleaseInfo.TryFromJson(ReleaseInfoTestLib.Release());
            Comprobar.Expect(r.Tag, "v0.2.0");
            Comprobar.Expect(r.Version, new SemVer(0L, 2L, 0L));
            Comprobar.Expect(r.Notes, "- Nuevo jefe\n- Arreglos");
            Comprobar.Expect(r.Installer.Name, "AlasDelReino-Setup-0.2.0.exe");
            Comprobar.Expect(r.Installer.Size, 30000000L);
            Comprobar.Expect(r.Checksum.Name, "AlasDelReino-Setup-0.2.0.exe.sha256");
            Comprobar.Expect(D.S(r.PageUrl), Comprobar.Contains("/releases/tag/v0.2.0"));
        });
        Comprobar.Test("elige el .exe de esta versión entre varios e ignora lo demás", () =>
        {
            var r = ReleaseInfo.TryFromJson(ReleaseInfoTestLib.Release(assets: DartList<object>.Of(new object[]
            {
                ReleaseInfoTestLib.Asset("notas.txt"),
                ReleaseInfoTestLib.Asset("AlasDelReino-Setup-0.1.9.exe"),
                ReleaseInfoTestLib.Asset("alasdelreino-setup-0.2.0.EXE"),
                ReleaseInfoTestLib.Asset("AlasDelReino-Setup-0.2.0.zip"),
                ReleaseInfoTestLib.Asset("alasdelreino-setup-0.2.0.exe.SHA256"),
            })));
            Comprobar.Expect(r.Installer.Name, "alasdelreino-setup-0.2.0.EXE");
            Comprobar.Expect(r.Checksum.Name, "alasdelreino-setup-0.2.0.exe.SHA256");
        });
        Comprobar.Test("sin checksum: igual parsea (la descarga decide)", () =>
        {
            var r = ReleaseInfo.TryFromJson(ReleaseInfoTestLib.Release(assets: DartList<object>.Of(new object[] { ReleaseInfoTestLib.Asset("AlasDelReino-Setup-0.2.0.exe") })));
            Comprobar.Expect(r.Checksum, Comprobar.IsNull);
        });
        Comprobar.Test("sin instalador, tag basura, borrador o JSON raro → null", () =>
        {
            Comprobar.Expect(ReleaseInfo.TryFromJson(ReleaseInfoTestLib.Release(assets: DartList<object>.Of(new object[] { ReleaseInfoTestLib.Asset("x.zip") }))), Comprobar.IsNull);
            Comprobar.Expect(ReleaseInfo.TryFromJson(ReleaseInfoTestLib.Release(assets: new DartList<object>())), Comprobar.IsNull);
            Comprobar.Expect(ReleaseInfo.TryFromJson(ReleaseInfoTestLib.Release(tag: "latest")), Comprobar.IsNull);
            Comprobar.Expect(ReleaseInfo.TryFromJson(ReleaseInfoTestLib.Release(draft: true)), Comprobar.IsNull);
            Comprobar.Expect(ReleaseInfo.TryFromJson(null), Comprobar.IsNull);
            Comprobar.Expect(ReleaseInfo.TryFromJson(DartList<long>.Of(new long[] { 1L, 2L })), Comprobar.IsNull);
            Comprobar.Expect(ReleaseInfo.TryFromJson(new DartMap<string, long> { { "tag_name", 3L } }), Comprobar.IsNull);
            Comprobar.Expect(ReleaseInfo.TryFromJson(ReleaseInfoTestLib.Release(assets: DartList<object>.Of(new object[]
            {
                new DartMap<string, string> { { "name", "AlasDelReino-Setup-0.2.0.exe" }, { "size", "9" } },
            }))), Comprobar.IsNull);
            // Instalador vacío o por http a otro host: no sirve.
            Comprobar.Expect(ReleaseInfo.TryFromJson(ReleaseInfoTestLib.Release(assets: DartList<object>.Of(new object[] { ReleaseInfoTestLib.Asset("AlasDelReino-Setup-0.2.0.exe", size: 0L) }))), Comprobar.IsNull);
            Comprobar.Expect(ReleaseInfo.TryFromJson(ReleaseInfoTestLib.Release(assets: DartList<object>.Of(new object[]
            {
                ReleaseInfoTestLib.Asset("AlasDelReino-Setup-0.2.0.exe", url: "http://evil.example/x.exe"),
            }))), Comprobar.IsNull);
        });
        Comprobar.Test("cuerpo ausente → notas vacías", () =>
        {
            Comprobar.Expect(ReleaseInfo.TryFromJson(D.Also(ReleaseInfoTestLib.Release(), o1_ => { o1_["body"] = null; })).Notes, "");
        });
        Comprobar.Test("las capturas del release no se muestran en el juego", () =>
        {
            var r = ReleaseInfo.TryFromJson(ReleaseInfoTestLib.Release(body: "# v0.9\n- algo\n\n<!-- capturas -->\n## Capturas\n![a](x.png)"));
            Comprobar.Expect(r.Notes, "# v0.9\n- algo");
        });
    }
}
