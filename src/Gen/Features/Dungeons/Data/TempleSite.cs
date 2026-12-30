// Traducido de features/dungeons/data/temple_site.dart.
#nullable disable
namespace Worldloom.Features.Dungeons.Data;
using Building = global::Worldloom.Features.Villages.Domain.Building;


/// <summary>
/// Un templo como un asentamiento de piezas sin gente, para que lo dibuje y
/// lo haga chocar el mismo `FolkTowns` de las aldeas (`mazmorras.md` §1).
/// </summary>
public partial class TempleSite
{
    /// <summary>Los ids de aldea que usan los templos: lejos de los de verdad.</summary>
    public const long IdBase = 268435456;
    public readonly DungeonSite Site;
    public readonly global::Worldloom.Features.Villages.Domain.Village Village;
    /// <summary>El marco del templo: x a lo ancho, z hacia el fondo, desde el medio.</summary>
    public BaseFrame Frame;

    public TempleSite(DungeonSite site, double planetRadius)
    {
        this.Site = site;
        this.Village = _village(site, planetRadius);
        var up = Site.Center;
        var (e1, e2) = VillageLib.TangentBasis(up);
        var f = ((e1 * _cos(Site.Yaw)) + (e2 * _sin(Site.Yaw)));
        f.Normalize();
        Frame = new BaseFrame(default(BaseFrame.CtorAxes), up * Site.Floor, up, -(up.Cross(f)));
    }

    public static double _cos(double a)
    {
        return System.Math.Cos(a);
    }

    public static double _sin(double a)
    {
        return System.Math.Sin(a);
    }

    public Vector3 World((double H, double X, double Z) p, double up = 0.0)
    {
        return Frame.ToWorld(p.X - TemplePlan.HalfWidth, p.Z - TemplePlan.HalfDepth, p.H + up);
    }

    /// <summary>Dónde está [p] desde la esquina del frente.</summary>
    public (double H, double X, double Z) Local(Vector3 p)
    {
        (double H, double X, double Z) l = Frame.ToLocal(p);
        return (H: l.H, X: l.X + TemplePlan.HalfWidth, Z: l.Z + TemplePlan.HalfDepth);
    }

    public static global::Worldloom.Features.Villages.Domain.Village _village(DungeonSite s, double planetRadius)
    {
        double h0 = s.Floor - planetRadius;
        var @base = new FolkPlan(u: 0.0, v: 0.0, yaw: s.Yaw, h0: h0, pieces: new DartList<(double H, string Type, double X, double Yaw, double Z)>());
        return new global::Worldloom.Features.Villages.Domain.Village(id: IdBase + s.Id, name: "templo", kind: VillageKind.Ruin, culture: ((CultureId)(object)CultureId.Values.First), continentId: 0L, x: s.Center.X, y: s.Center.Y, z: s.Center.Z, ground: h0, radius: TemplePlan.HalfDepth + 4L, buildings: new DartList<Building>(), people: new DartList<Villager>(), level: 1L, streets: new DartList<float[]>(), plans: D.Build(new DartList<FolkPlan>(), l1_ =>
        {
            foreach (var r in TempleRoom.Values)
            {
                l1_.Add(((System.Func<FolkPlan>)(() =>
                {
                    // Cada sala con su propio centro: choca y se pisa por partes.
                    double cz = (r.Start + ((double)r.Depth / 2)) * TemplePlan.C;
                    // `Village.at` mide a la altura del mar; el piso está más alto.
                    double k = planetRadius / s.Floor;
                    var (u, v) = @base.UvOf(0.0, (cz - TemplePlan.HalfDepth) * k);
                    return new FolkPlan(u: u, v: v, yaw: s.Yaw, h0: h0, house: new FolkHouse(default(FolkHouse.CtorHall), width: TemplePlan.Width, depth: r.Depth, wallTop: TemplePlan.L * ((r == TempleRoom.Tesoro) ? TemplePlan.Tower : TemplePlan.Height), apron: (r == TempleRoom.Atrio) ? s.Steps * TemplePlan.C + 1L : 0.0, below: (TemplePlan.Podium + s.Skirt) * TemplePlan.L), pieces: D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l2_ =>
                    {
                        foreach ((double H, string Type, double X, double Yaw, double Z) p in TemplePlan.Room(r, steps: s.Steps, skirt: s.Skirt, seed: s.Id))
                        {
                            l2_.Add((H: p.H, Type: p.Type, X: p.X - TemplePlan.HalfWidth, Yaw: p.Yaw, Z: p.Z - cz));
                        }
                    }));
                }))());
            }
        }));
    }
}
public static partial class TempleSiteLib
{

    /// <summary>
    /// El suelo seco del terreno original para buscar lugar (§3); donde hay
    /// lago, 0: ahí no va un templo.
    /// </summary>
    public static System.Func<Vector3, double> DungeonGround(TerrainSampler s)
    {
        return (Vector3 d) =>
        {
            double g = s.SurfaceRadius(d.X, d.Y, d.Z);
            double? lake = s.LakeLevel(d.X, d.Y, d.Z);
            return ((lake is not null) && g < s.Config.Radius + lake.Value + 0.5) ? 0.0 : g;
        };
    }
}
