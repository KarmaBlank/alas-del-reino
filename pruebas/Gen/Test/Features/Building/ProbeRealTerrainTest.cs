// Traducido de test/features/building/probe_real_terrain_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;

public static partial class ProbeRealTerrainTestLib
{

    /// <summary>
    /// Los planos de `--prueba-obra` en el terreno de verdad
    /// (`construccion_v3.md` §11): alrededor del punto de inicio de la
    /// semilla del primer mundo (42: `--prueba-obra` corre aislado, con un
    /// APPDATA nuevo, y el primer mundo es `WorldList.firstSeed`; el viajero
    /// aparece en `PracticeSite.startOf`, la cuenta de `WorldGame.startPoint`
    /// sin voxels) y de la 7,
    /// mirando a 8 rumbos, la obra de prueba delante y los de v3 a 13 u. Como
    /// el martillo (`buildPlanAhead(search: true)`): en algún rumbo el asiento
    /// no avisa nada y el apoyo del plano no deja piezas en el aire. (En la
    /// 2024 el inicio es tan empinado que la obra de v2 no cabe en ningún
    /// rumbo: la prueba lo dice en `prueba_obra.txt` y no arma.)
    /// </summary>
    public static void MainOf()
    {
        var plans = DartList<(Blueprint, double)>.Of(new (Blueprint, double)[]
        {
            (ObraProbe.Blueprint, 0.0),
            (ObraProbe.PillarHouse, 13.0),
            (ObraProbe.Balcony, 13.0),
            (ObraProbe.SteepHouse, 13.0),
            (ObraProbe.HoledWalls, 13.0),
        });
        foreach (long seed in DartList<long>.Of(new long[] { WorldList.FirstSeed, 7L }))
        {
            Comprobar.Test($"semilla {seed}: los planos de la prueba se arman en el terreno", () =>
            {
                var s = new TerrainSampler(new PlanetConfig(seed: seed));
                var start = PracticeSite.StartOf(s);
                double surface(Vector3 d)
                {
                    return s.SurfaceRadius(d.X, d.Y, d.Z);
                }
                // Lo que hace `buildPlanAhead(search: true)`: el rumbo de la vista
                // y, si no se puede, los otros 7 de a 45°.
                string tryPlan(Blueprint bp, Vector3 me, Vector3 look)
                {
                    string first = default;
                    var meDir = me.Normalized();
                    var f0 = new BaseFrame(meDir * surface(meDir), meDir);
                    var side = meDir.Cross(look);
                    side.Normalize();
                    for (long h = 0; h < 8; h++)
                    {
                        double ang = (h * System.Math.PI) / 4L;
                        var ahead = (look * System.Math.Cos(ang)) + (side * System.Math.Sin(ang));
                        const double cell = 0.7;
                        var (w, d) = bp.SizeTurned(0L);
                        var (cx, cz) = PlanAnchor.Center(w, d, 0.0, 0.0, ahead.Dot(f0.East), ahead.Dot(f0.North));
                        var dir = f0.ToWorld(cx, cz).Normalized();
                        var frame = new BaseFrame(dir * surface(dir), dir);
                        double groundAt(double x, double z)
                        {
                            var dd = frame.ToWorld(x, z).Normalized();
                            return frame.ToLocal(dd * surface(dd)).H;
                        }
                        double ox = (-(D.DivInt(w, 2))) * cell;
                        double oz = (-(D.DivInt(d, 2))) * cell;
                        var seat = PlanSeat.Seat(bp, 0L, ox, oz, groundAt);
                        if (seat.Why is not null)
                        {
                            first ??= seat.Why;
                            continue;
                        }
                        // La misma cuenta que el martillo (`_aimPlan`).
                        long loose = PlanSeat.LooseOf(seat, groundAt).Length;
                        if (loose == 0)
                        {
                            return null;
                        }
                        first ??= $"{loose} sin apoyo";
                    }
                    return first;
                }
                DartList<string> problems = new DartList<string>();
                var here = new BaseFrame(start, start.Normalized());
                for (long k = 0; k < 8; k++)
                {
                    double a = (k * System.Math.PI) / 4L;
                    var look = (here.East * System.Math.Cos(a)) + (here.North * System.Math.Sin(a));
                    foreach (var it1_ in plans)
                    {
                        var bp = it1_.Item1;
                        double away = it1_.Item2;
                        var me = here.ToWorld(look.Dot(here.East) * away, look.Dot(here.North) * away);
                        var why = tryPlan(bp, me, look);
                        if (why is not null)
                        {
                            problems.Add($"{bp.Id} mirando a {k * 45}°: {why}");
                        }
                    }
                }
                Comprobar.Expect(problems, Comprobar.IsEmpty);
            });
        }
    }
}
