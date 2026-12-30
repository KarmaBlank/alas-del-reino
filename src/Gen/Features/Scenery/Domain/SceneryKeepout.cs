// Traducido de features/scenery/domain/scenery_keepout.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Domain;


/// <summary>
/// Un lugar donde la escenografía no pone nada (`tutorial_combate.md`
/// §2): una cápsula sobre el suelo, del punto [a] al [b], de radio
/// [radius] (u). Dart puro; viaja en los trabajos de los isolates.
/// </summary>
public partial class SceneryKeepout
{
    public readonly Vector3 A;
    public readonly Vector3 B;
    public readonly double Radius;

    public SceneryKeepout(Vector3 a, Vector3 b, double radius)
    {
        this.A = a;
        this.B = b;
        this.Radius = radius;
    }

    /// <summary>
    /// Si [p] cae dentro. Sin crear vectores: se llama por cada candidato
    /// de cada parche, contra todos los claros.
    /// </summary>
    public bool Covers(Vector3 p)
    {
        double ax = A.X;
        double ay = A.Y;
        double az = A.Z;
        double abx = B.X - ax;
        double aby = B.Y - ay;
        double abz = B.Z - az;
        double px = p.X - ax;
        double py = p.Y - ay;
        double pz = p.Z - az;
        double l2 = abx * abx + aby * aby + abz * abz;
        double t = (l2 < 1e-12) ? 0.0 : (px * abx + py * aby + pz * abz) / l2;
        if (t < 0L)
        {
            t = 0.0;
        }
        if (t > 1L)
        {
            t = 1.0;
        }
        double dx = px - abx * t;
        double dy = py - aby * t;
        double dz = pz - abz * t;
        return dx * dx + dy * dy + dz * dz < Radius * Radius;
    }

    /// <summary>Si [p] cae dentro de alguno de [all].</summary>
    public static bool Any(DartList<SceneryKeepout> all, Vector3 p)
    {
        foreach (var k in all)
        {
            if (k.Covers(p))
            {
                return true;
            }
        }
        return false;
    }
}

/// <summary>
/// Claros que piden otros sistemas para la semilla en curso (los
/// asentamientos, `aldeas_y_liga.md` §14.10): la escenografía los suma a
/// los suyos al armar cada parche.
/// </summary>
public static partial class SceneryClearings
{
    [System.ThreadStatic] static DartMap<string, DartList<SceneryKeepout>> _byOwn; [System.ThreadStatic] static bool _byHas;
    public static DartMap<string, DartList<SceneryKeepout>> _by
    {
        get { if (!_byHas) { _byOwn = new DartMap<string, DartList<SceneryKeepout>>(); _byHas = true; } return _byOwn; }
        set { _byOwn = value; _byHas = true; }
    }
    [System.ThreadStatic] static DartList<SceneryKeepout> _allOwn; [System.ThreadStatic] static bool _allHas;
    public static DartList<SceneryKeepout> _all
    {
        get { if (!_allHas) { _allOwn = new DartList<SceneryKeepout>(); _allHas = true; } return _allOwn; }
        set { _allOwn = value; _allHas = true; }
    }

    /// <summary>Reemplaza los claros de [owner] (lista vacía: los quita).</summary>
    public static void Put(string owner, DartList<SceneryKeepout> keepouts)
    {
        if (keepouts.IsEmpty)
        {
            _by.Remove(owner);
        }
        else
        {
            _by[owner] = DartList<SceneryKeepout>.Unmodifiable(keepouts);
        }
        _all = DartList<SceneryKeepout>.Unmodifiable(D.Build(new DartList<object>(), l1_ =>
        {
            foreach (var l in _by.Values)
            {
                l1_.AddAll(l);
            }
        }));
    }

    /// <summary>Todos los claros registrados.</summary>
    public static DartList<SceneryKeepout> All
    {
        get => _all;
    }
}
