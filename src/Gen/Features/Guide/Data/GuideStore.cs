// Traducido de features/guide/data/guide_store.dart.
#nullable disable
namespace Worldloom.Features.Guide.Data;
using Guide = global::Worldloom.Features.Guide.Domain.Guide;


/// <summary>
/// Guarda el avance de la guía en `%APPDATA%\alas_del_reino\guia.json`
/// (`guia.md` §3). Si falla, sigue sin quejarse.
/// </summary>
public partial class GuideStore
{

    public static DartFile _file
    {
        get
        {
            return SavePaths.WorldFile("guia.json");
        }
    }

    public static Guide Load()
    {
        try
        {
            var f = _file;
            if ((f is null) || (!f.ExistsSync()))
            {
                return new Guide();
            }
            var data = D.JsonDecode(f.ReadAsStringSync());
            return (D.IsMap(data)) ? Guide.FromJson(D.AsMap<string, object>(data)) : new Guide();
        }
        catch (System.Exception _)
        {
            return new Guide();
        }
    }

    public static void Save(Guide g)
    {
        // `--prueba` no toca el avance de la guía de siempre.
        if (TestMode.On)
        {
            return;
        }
        try
        {
            var f = _file;
            if (f is null)
            {
                return;
            }
            f.Parent.CreateSync(recursive: true);
            f.WriteAsStringSync(D.JsonEncode(g.ToJson()));
        }
        catch (System.Exception _)
        {
        }
    }
}
