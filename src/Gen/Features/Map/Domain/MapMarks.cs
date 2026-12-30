// Traducido de features/map/domain/map_marks.dart.
#nullable disable
namespace Worldloom.Features.Map.Domain;


/// <summary>
/// Los íconos de las marcas (`mapa_y_marcas.md` §5.1), cada uno con su
/// color (0xRRGGBB).
/// </summary>
public sealed partial class MarkIcon : DartEnum
{
    public static readonly MarkIcon Estrella = new("estrella", 0, "Estrella", 0xF2C14EL);
    public static readonly MarkIcon Bandera = new("bandera", 1, "Bandera", 0xE0533DL);
    public static readonly MarkIcon Casa = new("casa", 2, "Casa", 0xA9744FL);
    public static readonly MarkIcon Gema = new("gema", 3, "Gema", 0x5CC8E8L);
    public static readonly MarkIcon Ojo = new("ojo", 4, "Ojo", 0x9B7BE0L);
    public static readonly MarkIcon Hoja = new("hoja", 5, "Hoja", 0x6DBE5AL);

    public static readonly DartList<MarkIcon> Values = DartList<MarkIcon>.Unmodifiable(new MarkIcon[] { Estrella, Bandera, Casa, Gema, Ojo, Hoja });
    public readonly string Label;
    public readonly long Rgb;

    public MarkIcon(string enumName, long enumIndex, string label, long rgb) : base(enumName, enumIndex)
    {
        this.Label = label;
        this.Rgb = rgb;
    }
}

/// <summary>
/// Una marca del jugador: dónde (dirección unitaria), qué ícono y si
/// lleva haz de luz en el mundo (§5.2).
/// </summary>
public partial class MapMark
{
    public readonly long Id;
    public readonly Vector3 Dir;
    public readonly MarkIcon Icon;
    public bool Beam;

    public MapMark(long id, Vector3 dir, MarkIcon icon, bool beam = false)
    {
        this.Id = id;
        this.Dir = dir;
        this.Icon = icon;
        this.Beam = beam;
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_["id"] = Id;
            l1_["x"] = Dir.X;
            l1_["y"] = Dir.Y;
            l1_["z"] = Dir.Z;
            l1_["i"] = Icon.EnumName;
            if (Beam)
            {
                l1_["haz"] = true;
            }
        });
    }

    public static MapMark FromJson(object o)
    {
        if (!(D.IsMap(o)))
        {
            return null;
        }
        var id = D.AsMap<object, object>(o)["id"];
        var x = D.AsMap<object, object>(o)["x"];
        var y = D.AsMap<object, object>(o)["y"];
        var z = D.AsMap<object, object>(o)["z"];
        if ((!(id is long)) || (!(D.IsNum(x))) || (!(D.IsNum(y))) || (!(D.IsNum(z))))
        {
            return null;
        }
        var d = Vector3.Create(D.Num(x), D.Num(y), D.Num(z));
        if (d.Length2 < 1e-12)
        {
            return null;
        }
        var icon = ((MarkIcon)(object)MarkIcon.Values.Where((MarkIcon m) => D.Eq(m.EnumName, D.AsMap<object, object>(o)["i"])).FirstOrNull) ?? MarkIcon.Estrella;
        return new MapMark(id: ((long)id), dir: D.Also(d, o2_ => { o2_.Normalize(); }), icon: icon, beam: D.Eq(D.AsMap<object, object>(o)["haz"], true));
    }
}

/// <summary>Las marcas del jugador (§5): poner, quitar, alternar el haz, con tope.</summary>
public partial class MapMarks
{
    /// <summary>Cuántas caben.</summary>
    public const long Limit = 60;
    public readonly DartList<MapMark> _all = new DartList<MapMark>();
    public long _next = 1;

    public DartList<MapMark> All
    {
        get => DartList<MapMark>.Unmodifiable(_all);
    }

    public long Length
    {
        get => _all.Length;
    }

    public bool Full
    {
        get => _all.Length >= Limit;
    }

    /// <summary>Pone una marca en [dir]; null si ya está el tope.</summary>
    public MapMark Add(Vector3 dir, MarkIcon icon, bool beam = false)
    {
        if (Full)
        {
            return null;
        }
        var m = new MapMark(id: _next++, dir: dir.Normalized(), icon: icon, beam: beam);
        _all.Add(m);
        return m;
    }

    public bool Remove(long id)
    {
        long n = _all.Length;
        _all.RemoveWhere((MapMark m) => m.Id == id);
        return _all.Length != n;
    }

    /// <summary>La marca más cerca de [dir] a menos de [maxAngle] radianes, o null.</summary>
    public MapMark Nearest(Vector3 dir, double maxAngle)
    {
        var d = dir.Normalized();
        double cosMax = System.Math.Cos(maxAngle);
        MapMark best = default;
        double bestCos = cosMax;
        foreach (var m in _all)
        {
            double c = m.Dir.Dot(d);
            if (c >= bestCos)
            {
                bestCos = c;
                best = m;
            }
        }
        return best;
    }

    /// <summary>
    /// La marca que se ve más cerca de la dirección de la mirada [view]
    /// desde [eye] (posiciones de mundo: la marca está en `dir * radio`),
    /// dentro de [maxAngle] radianes.
    /// </summary>
    public MapMark Aimed(Vector3 eye, Vector3 view, double maxAngle, System.Func<Vector3, double> surface)
    {
        var v = view.Normalized();
        double cosMax = System.Math.Cos(maxAngle);
        MapMark best = default;
        double bestCos = cosMax;
        foreach (var m in _all)
        {
            var p = m.Dir * surface(m.Dir);
            var to = p - eye;
            if (to.Length2 < 1e-6)
            {
                continue;
            }
            double c = to.Normalized().Dot(v);
            if (c >= bestCos)
            {
                bestCos = c;
                best = m;
            }
        }
        return best;
    }

    public bool ToggleBeam(long id)
    {
        foreach (var m in _all)
        {
            if (m.Id == id)
            {
                m.Beam = !m.Beam;
                return true;
            }
        }
        return false;
    }

    public DartList<DartMap<string, object>> ToJson()
    {
        return D.Build(new DartList<DartMap<string, object>>(), l3_ =>
        {
            foreach (var m in _all)
            {
                l3_.Add(m.ToJson());
            }
        });
    }

    public void Load(object json)
    {
        _all.Clear();
        _next = 1L;
        if (!(D.IsList(json)))
        {
            return;
        }
        foreach (var o in D.AsList<object>(json))
        {
            var m = MapMark.FromJson(o);
            if ((m is null) || _all.Length >= Limit)
            {
                continue;
            }
            if (_all.Any((MapMark x) => x.Id == m.Id))
            {
                continue;
            }
            _all.Add(m);
            _next = System.Math.Max(_next, m.Id + 1);
        }
    }
}
