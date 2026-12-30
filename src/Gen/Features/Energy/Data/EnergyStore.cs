// Traducido de features/energy/data/energy_store.dart.
#nullable disable
namespace Worldloom.Features.Energy.Data;


/// <summary>
/// Los hilos de cada mundo (`energia_y_maquinas.md` §9), en
/// `mundos\&lt;semilla&gt;\energia.json`. Escritura atómica; si algo falla,
/// sigue sin quejarse.
/// </summary>
public partial class EnergyStore
{
    /// <summary>El archivo dentro de la carpeta del mundo.</summary>
    public readonly string Name;
    public readonly DartDirectory _override;
    public long _turn = 0;

    public EnergyStore(DartDirectory root = null, string name = "energia.json")
    {
        this.Name = name;
        this._override = root;
    }

    public DartFile _file(long seed)
    {
        var @base = (_override is { } t1_ ? t1_.Path : default(string)) ?? SavePaths.World;
        if (@base is null)
        {
            return null;
        }
        return new DartFile(DartList<string>.Of(new string[] { @base, "mundos", $"{seed}", Name }).Join(DartPlatform.PathSeparator));
    }

    public DartMap<string, object> Load(long seed)
    {
        try
        {
            var f = _file(seed);
            if ((f is null) || (!f.ExistsSync()))
            {
                return null;
            }
            var d = D.JsonDecode(f.ReadAsStringSync());
            return (D.IsMap(d)) ? (DartMap<string, object>)(D.AsMap<string, object>(d)) : (DartMap<string, object>)(null);
        }
        catch (System.Exception _)
        {
            return null;
        }
    }

    /// <summary>
    /// Guarda sin frenar el cuadro (el disco tardaba hasta 7 ms). Si mientras
    /// tanto entra otro guardado, este se descarta.
    /// </summary>
    public async Task SaveLater(long seed, DartMap<string, object> data)
    {
        long turn = (++_turn);
        try
        {
            var f = _file(seed);
            if (f is null)
            {
                return;
            }
            var text = D.JsonEncode(data);
            await f.Parent.Create(recursive: true);
            var tmp = await new DartFile($"{f.Path}.{turn}.tmp").WriteAsString(text);
            if (turn != _turn)
            {
                await tmp.Delete();
                return;
            }
            tmp.RenameSync(f.Path);
        }
        catch (System.Exception _)
        {
        }
    }

    /// <summary>Guarda ya (al salir o cambiar de mundo).</summary>
    public void Save(long seed, DartMap<string, object> data)
    {
        _turn++;
        try
        {
            var f = _file(seed);
            if (f is null)
            {
                return;
            }
            f.Parent.CreateSync(recursive: true);
            var tmp = new DartFile($"{f.Path}.tmp");
            tmp.WriteAsStringSync(D.JsonEncode(data));
            if (f.ExistsSync())
            {
                f.DeleteSync();
            }
            tmp.RenameSync(f.Path);
        }
        catch (System.Exception _)
        {
        }
    }
}
