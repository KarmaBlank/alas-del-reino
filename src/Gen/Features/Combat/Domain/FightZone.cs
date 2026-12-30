// Traducido de features/combat/domain/fight_zone.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>Forma de la zona de pelea (`combate.md` §3).</summary>
public sealed partial class ZoneShape : DartEnum
{
    /// <summary>En tierra: círculo en el suelo con pared de luz.</summary>
    public static readonly ZoneShape Ground = new("ground", 0);
    /// <summary>En el aire: esfera.</summary>
    public static readonly ZoneShape Air = new("air", 1);
    /// <summary>En el agua: cilindro desde el fondo hasta 6 u sobre la superficie.</summary>
    public static readonly ZoneShape Water = new("water", 2);

    public static readonly DartList<ZoneShape> Values = DartList<ZoneShape>.Unmodifiable(new ZoneShape[] { Ground, Air, Water });

    private ZoneShape(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Una zona de pelea en el mundo (`combate.md` §3): dentro todo afecta,
/// fuera nada. Dart puro: geometría, fundido y serialización.
/// </summary>
public partial class FightZone
{
    /// <summary>
    /// Alto de la pared sobre el suelo (tierra) y sobre la superficie (agua).
    /// Alto de la pared que se ve (`combate.md` §3: baja y tenue).
    /// </summary>
    public const double WallHeight = 4.0;
    /// <summary>Hasta qué altura sobre el suelo cuenta como dentro.</summary>
    public const double InsideHeight = 8.0;
    /// <summary>Hasta qué altura sobre el suelo cuenta como dentro.</summary>
    public const double WaterTop = 6.0;
    /// <summary>Hasta qué altura sobre el suelo cuenta como dentro.</summary>
    public const double GroundDepth = 4.0;
    /// <summary>Una zona nueva no se abre a menos de esto del borde de otra.</summary>
    public const double MinGap = 30.0;
    /// <summary>Fundido de la pared al abrir y cerrar (s).</summary>
    public const double FadeTime = 0.6;
    /// <summary>Identificador en la sala (lo da el anfitrión).</summary>
    public readonly long Id;
    /// <summary>Centro (en el suelo, en el aire o en la superficie del agua).</summary>
    public readonly Vector3 Center;
    /// <summary>«Arriba» del lugar (radial en el planeta).</summary>
    public readonly Vector3 Up;
    public readonly ZoneShape Shape;
    public readonly double Radius;
    /// <summary>En el agua: hondura bajo la superficie (u).</summary>
    public readonly double WaterDepth;
    /// <summary>0 cerrada, 1 abierta del todo. Lo mueve [stepFade].</summary>
    public double Fade = 0.0;
    /// <summary>Abriéndose (true) o cerrándose (false).</summary>
    public bool Opening = true;

    public FightZone(long id, Vector3 center, ZoneShape shape, double radius, double waterDepth = 0.0)
    {
        this.Id = id;
        this.Center = center;
        this.Shape = shape;
        this.Radius = radius;
        this.WaterDepth = waterDepth;
        this.Up = center.Normalized();
    }

    public static FightZone FromJson(DartMap<string, object> j)
    {
        var c = (D.AsList<object>(j["c"])).Cast<double>();
        return new FightZone(id: D.ToInt((D.Num(j["id"]))), center: Vector3.Create(c[0], c[1], c[2]), shape: ZoneShape.Values[D.ToInt((D.Num(j["s"])))], radius: (D.Num(j["r"])), waterDepth: ((D.NumOrNull(j["wd"])) is { } t1_ ? t1_ : default(double?)) ?? 0.0);
    }

    /// <summary>Radio: 12 u + 2 u por combatiente, como mucho 24 u.</summary>
    public static double RadiusFor(long combatants)
    {
        return System.Math.Min(24.0, 12.0 + 2.0 * combatants);
    }

    /// <summary>Avanza el fundido. Devuelve true si ya terminó de cerrarse.</summary>
    public bool StepFade(double dt)
    {
        Fade = D.Clamp((double)(Fade + ((Opening ? dt : -dt) / FadeTime)), 0.0, 1.0);
        return (!Opening) && Fade <= 0L;
    }

    /// <summary>Altura de [p] sobre el centro (a lo largo de [up]).</summary>
    public double HeightOf(Vector3 p)
    {
        return (p.X - Center.X) * Up.X + (p.Y - Center.Y) * Up.Y + (p.Z - Center.Z) * Up.Z;
    }

    /// <summary>Distancia horizontal (en el plano tangente) de [p] al centro.</summary>
    public double FlatDistance(Vector3 p)
    {
        double h = HeightOf(p);
        double dx = p.X - Center.X - Up.X * h;
        double dy = p.Y - Center.Y - Up.Y * h;
        double dz = p.Z - Center.Z - Up.Z * h;
        return System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }

    /// <summary>Si [p] está dentro de la zona.</summary>
    public bool Contains(Vector3 p)
    {
        switch (Shape)
        {
            case var c2_ when c2_ == ZoneShape.Ground:
                double h = HeightOf(p);
                return FlatDistance(p) <= Radius && h >= (-GroundDepth) && h <= InsideHeight;
            case var c3_ when c3_ == ZoneShape.Air:
                return p.DistanceTo(Center) <= Radius;
            case var c4_ when c4_ == ZoneShape.Water:
                double h2 = HeightOf(p);
                return FlatDistance(p) <= Radius && h2 >= (-(WaterDepth + 1L)) && h2 <= WaterTop;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>Si una zona nueva en [at] con radio [r] chocaría con esta.</summary>
    public bool TooClose(Vector3 at, double r)
    {
        return at.DistanceTo(Center) < Radius + r + MinGap;
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "id", Id },
            { "c", DartList<double>.Of(new double[] { Center.X, Center.Y, Center.Z }) },
            { "s", Shape.Index },
            { "r", Radius },
            { "wd", WaterDepth },
        };
    }
}

/// <summary>Las zonas abiertas en el mundo: nunca se cruzan (§3.6).</summary>
public partial class FightZones
{
    public readonly DartList<FightZone> Zones = new DartList<FightZone>();
    public long _nextId = 1;

    /// <summary>Si se puede abrir una zona en [at] de radio [r].</summary>
    public bool CanOpen(Vector3 at, double r)
    {
        return Zones.Every((FightZone z) => (!z.Opening) || (!z.TooClose(at, r)));
    }

    /// <summary>Abre una zona (solo si cabe); null si chocaría con otra.</summary>
    public FightZone Open(Vector3 at, ZoneShape shape, double r, double waterDepth = 0.0)
    {
        if (!CanOpen(at, r))
        {
            return null;
        }
        var z = new FightZone(id: _nextId++, center: at.Clone(), shape: shape, radius: r, waterDepth: waterDepth);
        Zones.Add(z);
        return z;
    }

    /// <summary>Agrega una zona que viene del anfitrión.</summary>
    public void Adopt(FightZone z)
    {
        Zones.RemoveWhere((FightZone o) => o.Id == z.Id);
        Zones.Add(z);
        _nextId = System.Math.Max(_nextId, z.Id + 1);
    }

    public FightZone ById(long id)
    {
        foreach (var z in Zones)
        {
            if (z.Id == id)
            {
                return z;
            }
        }
        return null;
    }

    /// <summary>La zona (abierta) que contiene [p], si hay.</summary>
    public FightZone At(Vector3 p)
    {
        foreach (var z in Zones)
        {
            if (z.Opening && z.Contains(p))
            {
                return z;
            }
        }
        return null;
    }

    /// <summary>Avanza los fundidos y quita las que terminaron de cerrarse.</summary>
    public void Step(double dt)
    {
        Zones.RemoveWhere((FightZone z) => z.StepFade(dt));
    }
}
