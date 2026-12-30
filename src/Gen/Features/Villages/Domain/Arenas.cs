// Traducido de features/villages/domain/arenas.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;


/// <summary>La arena de duelos de una aldea (`carreras_tierra_agua.md` §6).</summary>
public partial class Arena
{
    /// <summary>Radio del círculo de piedras (u).</summary>
    public const double Radius = 14.0;
    /// <summary>Tamaño del guardián respecto de su especie.</summary>
    public const double GuardianScale = 1.5;
    public readonly long VillageId;
    /// <summary>Dirección unitaria del centro y altura del suelo ahí (u sobre el mar).</summary>
    public readonly double X;
    /// <summary>Dirección unitaria del centro y altura del suelo ahí (u sobre el mar).</summary>
    public readonly double Y;
    /// <summary>Dirección unitaria del centro y altura del suelo ahí (u sobre el mar).</summary>
    public readonly double Z;
    /// <summary>Dirección unitaria del centro y altura del suelo ahí (u sobre el mar).</summary>
    public readonly double Ground;
    /// <summary>El guardián que descansa en el centro.</summary>
    public readonly DuelCreature Guardian;
    /// <summary>La cultura de la aldea (colores de los estandartes).</summary>
    public readonly CultureId Culture;

    public Arena(long villageId, double x, double y, double z, double ground, DuelCreature guardian, CultureId culture)
    {
        this.VillageId = villageId;
        this.X = x;
        this.Y = y;
        this.Z = z;
        this.Ground = ground;
        this.Guardian = guardian;
        this.Culture = culture;
    }

    public Vector3 Direction
    {
        get => Vector3.Create(X, Y, Z);
    }

    /// <summary>Clave para el progreso ([VillageProgress.arenaDay]).</summary>
    public string Key
    {
        get => $"{VillageId}";
    }
}

/// <summary>Dónde va cada arena y quién la cuida (§6). Dart puro, determinista.</summary>
public static partial class Arenas
{
    public const double MinDistance = 60.0;
    public const double MaxDistance = 160.0;
    /// <summary>Llano: pendiente ≤ esto en [flatRadius] u alrededor.</summary>
    public const double MaxSlope = 0.15;
    /// <summary>Llano: pendiente ≤ esto en [flatRadius] u alrededor.</summary>
    public const double FlatRadius = 20.0;

    /// <summary>Las arenas de las aldeas y la ciudad de la liga de [world].</summary>
    public static DartList<Arena> Plan(VillageWorld world, TerrainSampler sampler)
    {
        DartList<Arena> @out = new DartList<Arena>();
        foreach (var v in world.Villages)
        {
            // Solo las de la liga: los asentamientos al azar no tienen arena (§14.2).
            if (!v.LeagueSite)
            {
                continue;
            }
            var a = ArenaOf(v, sampler);
            if (a is not null)
            {
                @out.Add(a);
            }
        }
        return @out;
    }

    /// <summary>La arena de la aldea [v], o null si no hay llano cerca.</summary>
    public static Arena ArenaOf(Village v, TerrainSampler sampler)
    {
        double r = sampler.Config.Radius;
        double top = sampler.Config.MaxElevation;
        var up = Vector3.Create(v.X, v.Y, v.Z);
        up.Normalize();
        Vector3 helper = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = up.Cross(helper);
        e1.Normalize();
        var e2 = up.Cross(e1);
        e2.Normalize();
        double h(Vector3 d)
        {
            return sampler.Elevation(d.X, d.Y, d.Z) * top;
        }
        Vector3 at(Vector3 c, double ang, double dist)
        {
            var (a, b) = _basis(c);
            var o1_ = (c + (((a * System.Math.Cos(ang)) + (b * System.Math.Sin(ang))) * (dist / r)));
            o1_.Normalize();
            return o1_;
        }
        double turn = D.Mod((v.Id * 2.399963229728653), (2L * System.Math.PI));
        double from = System.Math.Max(MinDistance, v.Radius + Arena.Radius + 10L);
        foreach (double dist in DartList<double>.Of(new double[] { from, (from + MaxDistance) / 2L, MaxDistance }))
        {
            for (long k = 0; k < 16; k++)
            {
                double ang = turn + ((k * System.Math.PI) / 8L);
                var c = (up + (((e1 * System.Math.Cos(ang)) + (e2 * System.Math.Sin(ang))) * (dist / r)));
                c.Normalize();
                double hc = h(c);
                if (hc < 1L || (sampler.LakeLevel(c.X, c.Y, c.Z) is not null))
                {
                    continue;
                }
                bool flat = true;
                for (long j = 0; j < 8 && flat; j++)
                {
                    var p = at(c, (j * System.Math.PI) / 4L, FlatRadius);
                    double hp = h(p);
                    if (hp < 1L || (System.Math.Abs((hp - hc)) / FlatRadius) > MaxSlope)
                    {
                        flat = false;
                    }
                }
                if (!flat)
                {
                    continue;
                }
                return new Arena(villageId: v.Id, x: c.X, y: c.Y, z: c.Z, ground: hc, guardian: GuardianFor(v, hc, sampler), culture: v.Culture);
            }
        }
        return null;
    }

    /// <summary>
    /// El guardián: de tierra, del hábitat de la zona, nivel de la región
    /// + 5 (10 cerca del inicio, hasta 45 lejos).
    /// </summary>
    public static DuelCreature GuardianFor(Village v, double ground, TerrainSampler sampler)
    {
        Habitat habitat = (ground > 60L) ? Habitat.Peaks : Habitat.Forest;
        bool landish(SpeciesDef s)
        {
            return s.Implemented && (!s.Aquatic) && ((s.Plan == BodyPlan.Quadruped) || (s.Plan == BodyPlan.Biped));
        }
        var pool = D.Build(new DartList<SpeciesDef>(), l2_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (landish(s) && s.Habitats.Contains(habitat))
                {
                    l2_.Add(s);
                }
            }
        });
        if (pool.IsEmpty)
        {
            pool = D.Build(new DartList<SpeciesDef>(), l3_ =>
            {
                foreach (var s in CreatureFamilyLib.CodexSpecies)
                {
                    if (landish(s))
                    {
                        l3_.Add(s);
                    }
                }
            });
        }
        long seed = (v.Id * 7919 + sampler.Config.Seed * 104729) & 0x7fffffff;
        var species = pool[D.Mod(seed, pool.Length)];
        return new DuelCreature(species.Number, LevelAt(v, sampler), seed);
    }

    /// <summary>
    /// Nivel del guardián: el de la región (5 + 1 por km desde el inicio,
    /// hasta 40) + 5.
    /// </summary>
    public static long LevelAt(Village v, TerrainSampler sampler)
    {
        var s = TerrainSampler.StartDirection.Normalized();
        double d = D.Clamp((double)Vector3.Create(v.X, v.Y, v.Z).Normalized().Dot(s), -1.0, 1.0);
        double km = (System.Math.Acos(d) * sampler.Config.Radius) / 1000L;
        return D.Clamp(D.Round((5L + km)), 5L, 40L) + 5;
    }

    /// <summary>
    /// El pedido de duelo contra el guardián de [a] (centro en el mundo:
    /// [planetRadius] más el suelo).
    /// </summary>
    public static DuelRequest Request(Arena a, double planetRadius, bool coop = true)
    {
        return new DuelRequest(id: $"arena:{a.Key}", kind: DuelKind.Arena, title: "Guardián de la arena", center: a.Direction * (planetRadius + a.Ground), zoneRadius: Arena.Radius, team: DartList<DuelCreature>.Of(new DuelCreature[] { a.Guardian }), coop: coop);
    }

    /// <summary>Por qué no se puede retar hoy (null: se puede).</summary>
    public static string Blocked(Arena a, VillageProgress p, long day)
    {
        return (p.ArenaDay.Get(a.Key) == day) ? (string)("El guardián descansa hasta mañana") : (string)(null);
    }

    /// <summary>
    /// Se le ganó al guardián [a] el día [day]: anota y da el premio
    /// (id → cantidad). [roll] en [0, 1) decide el cristal extra (1 de 4).
    /// </summary>
    public static DartMap<string, long> Win(Arena a, VillageProgress p, long day, double roll)
    {
        p.ArenaDay[a.Key] = day;
        return new DartMap<string, long> { { "escama", 2L }, { "cristal", (roll < 0.25) ? 2L : 1L } };
    }

    public static (Vector3, Vector3) _basis(Vector3 up)
    {
        Vector3 helper = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = up.Cross(helper);
        e1.Normalize();
        var e2 = up.Cross(e1);
        e2.Normalize();
        return (e1, e2);
    }
}
