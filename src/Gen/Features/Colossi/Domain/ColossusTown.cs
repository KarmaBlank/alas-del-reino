// Traducido de features/colossi/domain/colossus_town.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Domain;
using Building = global::Worldloom.Features.Villages.Domain.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Dónde está un vecino del pueblo en un momento: en el marco del cuerpo
/// ([x], [z] sobre la plaza, con el centro en el origen; [y] sobre el
/// piso de la plaza), hacia dónde
/// mira (radianes en el plano, 0 = +x, π/2 = +z) y si camina.
/// </summary>
public partial class TownPose
{
    public double X = 0.0;
    public double Y = 0.0;
    public double Z = 0.0;
    public double Heading = 0.0;
    public bool Moving = false;
}

/// <summary>
/// El pueblo del lomo de un colosal (`colosales.md` §10.4): un campamento
/// de piezas del jugador ([TownHouses.titanCamp]) en el centro de su
/// plaza, con su tendero, su maestra y sus vecinos. Dart puro; función de
/// la especie y de la semilla del mundo.
///
/// Se describe con los tipos de las aldeas ([Village], [Building],
/// [Villager]) en un plano tangente al polo +Y: el punto (u, v) del plano
/// queda en (x, z) = (−v, −u) del marco del cuerpo ([toBody]). Así sirven
/// tal cual las reglas y las mallas de las aldeas.
/// </summary>
public partial class ColossusTown
{
    /// <summary>
    /// Ciclo de los vecinos (s): quieto en la puerta, camina, quieto en la
    /// plaza y vuelve (§10.1).
    /// </summary>
    public const double Cycle = 40.0;
    /// <summary>
    /// Ciclo de los vecinos (s): quieto en la puerta, camina, quieto en la
    /// plaza y vuelve (§10.1).
    /// </summary>
    public const double Stay = 12.0;
    /// <summary>
    /// Ciclo de los vecinos (s): quieto en la puerta, camina, quieto en la
    /// plaza y vuelve (§10.1).
    /// </summary>
    public const double Walk = 8.0;
    /// <summary>
    /// El plano del campamento y sus piezas en el marco del cuerpo: el
    /// centro de la huella en el origen y h sobre el piso de la plaza.
    /// </summary>
    public static readonly Blueprint Plan = TownHouses.TitanCamp();
    public const double _c = 0.7;
    public static readonly DartList<(double H, string Type, double X, double Yaw, double Z)> Camp = D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l1_ =>
    {
        foreach ((double H, string Type, double X, double Yaw, double Z) p in Plan.Pieces)
        {
            l1_.Add((H: p.H, Type: p.Type, X: p.X - ((Plan.Width * _c) / 2L), Yaw: p.Yaw, Z: p.Z - ((Plan.Depth * _c) / 2L)));
        }
    });
    /// <summary>Lo que se pisa del campamento.</summary>
    public static readonly WalkSurfaces Walkway = new WalkSurfaces(D.Build(new DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>(), l2_ =>
    {
        foreach (var it3_ in Camp.Indexed)
        {
            long i = it3_.Item1;
            (double H, string Type, double X, double Yaw, double Z) p = it3_.Item2;
            if (Pieces.Of(p.Type) is var s4_ && s4_ is { } t5_ && t5_ is var d && ((d.Walk != WalkShape.None) && (!d.IsPath)))
            {
                l2_.Add((H: p.H, Id: i, Shape: d.Walk, X: p.X, Yaw: p.Yaw, Z: p.Z));
            }
        }
    }));
    /// <summary>Medio ancho y medio fondo de la huella (u).</summary>
    public static readonly double HalfX = (Plan.Width * _c) / 2L;
    /// <summary>Medio ancho y medio fondo de la huella (u).</summary>
    public static readonly double HalfZ = (Plan.Depth * _c) / 2L;
    /// <summary>
    /// Dónde atienden, en celdas del plano y piso: el tendero en la
    /// plataforma baja, junto al refugio; la maestra en la alta.
    /// </summary>
    public static readonly DartList<(double, double, long)> _posts = DartList<(double, double, long)>.Unmodifiable(new (double, double, long)[]
    {
        (2.9, 1.6, 1L),
        (10.1, 2.2, 2L),
    });
    public readonly ColossusKind Kind;
    /// <summary>La aldea (centro en +Y, suelo = [deck]).</summary>
    public readonly global::Worldloom.Features.Villages.Domain.Village Village;
    /// <summary>Alto de la plaza en el marco del cuerpo (u).</summary>
    public readonly double Deck;
    /// <summary>
    /// Por vecino: su puerta y su lugar en la plaza (x, z del cuerpo), o
    /// null si no camina (tendero y maestra).
    /// </summary>
    public readonly DartList<(Vector2, Vector2)?> _legs;

    public struct CtorPrivate { }
    public ColossusTown(CtorPrivate _, ColossusKind kind, global::Worldloom.Features.Villages.Domain.Village village, double deck, DartList<(Vector2, Vector2)?> _legs)
    {
        this.Kind = kind;
        this.Village = village;
        this.Deck = deck;
        this._legs = _legs;
    }

    /// <summary>Id de la aldea del lomo (lejos de los de `VillagePlanner`).</summary>
    public static long IdOf(ColossusKind kind)
    {
        return 900000 + kind.Index;
    }

    /// <summary>El pueblo de [kind] en el mundo [seed], o null si no tiene plaza.</summary>
    public static ColossusTown Of(ColossusKind kind, long seed)
    {
        if (!kind.HasTown)
        {
            return null;
        }
        double deck = kind.PlazaY * kind.Scale + ColossusCollider.Skin;
        var rng = new DartRandom(seed * 7919 + kind.Index * 131 + 5);
        var culture = CultureId.Values[rng.NextInt(CultureId.Values.Length)];
        var c = Culture.Of(culture);
        var names = new NameGen(c, seed * 61 + kind.Index * 7 + 1);
        DartList<Building> buildings = new DartList<Building>();
        DartList<Vector3> posts = new DartList<Vector3>();
        foreach (var it6_ in _posts.Indexed)
        {
            long i = it6_.Item1;
            double cx = it6_.Item2.Item1;
            double cz = it6_.Item2.Item2;
            long level = it6_.Item2.Item3;
            double x = cx * _c - HalfX;
            double z = cz * _c - HalfZ;
            double h = deck + level * BuildGrid.Level + 0.02;
            posts.Add(Vector3.Create(-z, -x, h));
            // Solo dice qué hay ahí (tienda, gremio): se dibuja [camp].
            buildings.Add(new Building(kind: (i == 0) ? BuildingKind.Market : BuildingKind.Sage, u: -z, v: -x, yaw: 0.0, width: 2L * _c, depth: 2L * _c, height: BuildGrid.Level, @base: deck, floor: h, windows: 0L, color: (i == 0) ? c.Cloth[0] : c.Trim));
        }
        const double reach = 7.0;
        DartList<Villager> people = new DartList<Villager>();
        DartList<(Vector2, Vector2)?> legs = new DartList<(Vector2, Vector2)?>();
        Villager person(long i, VillagerRole role, Vector3 home, Vector3 plaza)
        {
            return new Villager(id: $"lomo:{kind.EnumName}:{i}", name: names.Name(), role: role, temper: Temper.Values[rng.NextInt(Temper.Values.Length)], home: home, work: home, plaza: plaza, legs: new DartList<float[]>(), team: new DartList<DuelCreature>(), level: 10L, shift: 0.0, tint: c.Cloth[D.Mod(i, c.Cloth.Length)]);
        }
        Vector2 body(Vector3 uvh)
        {
            return Vector2.Create(-uvh.Y, -uvh.X);
        }
        foreach (var it7_ in DartList<(long, VillagerRole)>.Of(new (long, VillagerRole)[]
        {
            (0L, VillagerRole.Trader),
            (1L, VillagerRole.Sage),
        }))
        {
            long i = it7_.Item1;
            var role = it7_.Item2;
            people.Add(person(i, role, posts[i], posts[i]));
            legs.Add(null);
        }
        // Los vecinos, por la plaza delante del campamento.
        for (long i = 0; i < 3; i++)
        {
            Vector3 at(double x2, double z)
            {
                return Vector3.Create(-z, -x2, deck + 0.02);
            }
            double x = (-1.4) + 1.8 * i + (rng.NextDouble() - 0.5) * 0.5;
            var home = at(x, (-HalfZ) - 0.7);
            var spot = at(x + (rng.NextDouble() - 0.5) * 1.6, (-HalfZ) - 2.4 - rng.NextDouble() * 0.8);
            people.Add(person(2 + i, VillagerRole.Neighbor, home, spot));
            legs.Add((body(home), body(spot)));
        }
        var village = new global::Worldloom.Features.Villages.Domain.Village(id: IdOf(kind), name: $"Lomo de {(names.Name(@long: true))}", kind: VillageKind.Village, culture: culture, continentId: -1L, x: 0.0, y: 1.0, z: 0.0, ground: deck, radius: reach, buildings: buildings, people: people, level: 10L);
        return new ColossusTown(default(ColossusTown.CtorPrivate), kind, village, deck, legs);
    }

    /// <summary>(u, v, h) del plano de la aldea al marco del cuerpo.</summary>
    public static Vector3 ToBody(double u, double v, double h)
    {
        return Vector3.Create(-v, h, -u);
    }

    /// <summary>Cuánto se corre cada vecino en su ciclo (s), para que no vayan juntos.</summary>
    public static double OffsetOf(long i)
    {
        return i * 13.7;
    }

    /// <summary>Dónde está el aldeano [i] a los [t] s (en [out]).</summary>
    public void Pose(long i, double t, TownPose @out)
    {
        var p = Village.People[i];
        (Vector2, Vector2)? leg = _legs[i];
        if (leg is null)
        {
            var d = ToBody(p.Home.X, p.Home.Y, 0.0);
            // Mira al frente del campamento.
            var o8_ = @out;
            o8_.X = d.X;
            o8_.Y = p.Home.Z - Deck;
            o8_.Z = d.Z;
            o8_.Heading = (-System.Math.PI) / 2L;
            o8_.Moving = false;
            return;
        }
        var (home, spot) = leg.Value;
        double k = D.Mod((t + OffsetOf(i)), Cycle);
        if (k < 0L)
        {
            k += Cycle;
        }
        Vector2 from = default;
        Vector2 to = default;
        double f = default;
        if (k < Stay)
        {
            _ = (from, to, f) = (home, spot, 0.0);
            @out.Moving = false;
        }
        else if (k < Stay + Walk)
        {
            _ = (from, to, f) = (home, spot, (k - Stay) / Walk);
            @out.Moving = true;
        }
        else if (k < 2L * Stay + Walk)
        {
            _ = (from, to, f) = (spot, home, 0.0);
            @out.Moving = false;
        }
        else
        {
            _ = (from, to, f) = (spot, home, (k - 2L * Stay - Walk) / Walk);
            @out.Moving = true;
        }
        double s = f * f * (3L - 2L * f);
        // arranca y frena suave
        var o9_ = @out;
        o9_.Y = 0.02;
        o9_.X = from.X + (to.X - from.X) * s;
        o9_.Z = from.Y + (to.Y - from.Y) * s;
        o9_.Heading = System.Math.Atan2(to.Y - from.Y, to.X - from.X);
    }

    /// <summary>Si (x, z, h) del campamento cae sobre él (con [margin]).</summary>
    public static bool Over(double x, double z, double h, double margin = 0.0)
    {
        return System.Math.Abs(x) < HalfX + margin && System.Math.Abs(z) < HalfZ + margin && h > (-1L) && h < 6L;
    }

    /// <summary>Si el punto cae dentro de un techo (la cámara no lo atraviesa).</summary>
    public static bool InRoof(double x, double z, double h)
    {
        if (!Over(x, z, h))
        {
            return false;
        }
        (double Top, double Under)? r = Walkway.RoofSpan(x, z);
        return (r is not null) && h > r.Value.Under && h < r.Value.Top + 0.05;
    }
}
