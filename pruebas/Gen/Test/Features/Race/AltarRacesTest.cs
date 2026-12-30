// Traducido de test/features/race/altar_races_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Race;

public static partial class AltarRacesTestLib
{

    /// <summary>El panel del altar (`carreras_tierra_agua.md` §5.1).</summary>
    public static void MainOf()
    {
        SamplerCourseGround ground = default;
        DartList<RaceTrack> tracks = default;
        Comprobar.SetUpAll(() =>
        {
            var config = new PlanetConfig(seed: 42L);
            var atlas = AtlasBuilder.Build(config);
            config = config.WithAtlas(atlas);
            ground = new SamplerCourseGround(new TerrainSampler(config));
            tracks = RaceTracks.Near(atlas, ground);
        });
        Vector3 onGround(Vector3 dir)
        {
            return dir.Normalized() * (ground.Radius + ground.Height(dir));
        }
        Comprobar.Test("el rumbo sale del lugar: tangente, el mismo cada vez", () =>
        {
            var at = onGround(((RaceTrack)(object)tracks.First).Start);
            var f = AltarRaces.ForwardAt(at);
            Comprobar.Expect(f.Length, Comprobar.CloseTo(1L, 1e-6));
            Comprobar.Expect(System.Math.Abs(f.Dot(at.Normalized())), Comprobar.LessThan(1e-6));
            Comprobar.Expect(AltarRaces.ForwardAt(at.Clone()), f);
            // Moverlo menos de media unidad no lo cambia; otro lugar, otro rumbo.
            var moved = at + Vector3.Create(0.2, -0.1, 0.1);
            Comprobar.Expect(AltarRaces.ForwardAt(moved).DistanceTo(f), Comprobar.LessThan(0.02));
            var other = AltarRaces.ForwardAt(onGround(tracks[7].Start));
            Comprobar.Expect(other.DistanceTo(f), Comprobar.GreaterThan(1e-3));
        });
        Comprobar.Test("desde una base junto al agua: tierra desde el altar y agua cerca", () =>
        {
            // Bases junto a las pistas que tienen muelle (tierra y agua cerca).
            var both = D.Build(new DartSet<long>(), l1_ =>
            {
                foreach (var t in tracks.Where((RaceTrack t2) => t2.Kind == RaceKind.Water))
                {
                    l1_.Add(t.SiteId);
                }
            });
            var homes = D.Build(new DartList<RaceTrack>(), l2_ =>
            {
                foreach (var t in tracks)
                {
                    if ((t.Kind == RaceKind.Land) && both.Contains(t.SiteId))
                    {
                        l2_.Add(t);
                    }
                }
            }).Take(8L).ToList();
            Comprobar.Expect(homes, Comprobar.IsNotEmpty);
            long land = 0;
            long water = 0;
            foreach (var t in homes)
            {
                var at = onGround(t.Start);
                var p = AltarRaces.Plan(at, ground);
                Comprobar.Expect(p.Air.At, at);
                (Vector3 At, Vector3 Forward)? l = p.Land;
                if (l is not null)
                {
                    land++;
                    Comprobar.Expect(l.Value.At, at);
                    Comprobar.Expect(System.Math.Abs(l.Value.Forward.Dot(at.Normalized())), Comprobar.LessThan(1e-6));
                }
                (Vector3 At, Vector3 Forward)? w = p.Water;
                if (w is not null)
                {
                    water++;
                    var d = w.Value.At.Normalized();
                    (double Height, double? Water) probe = ground.Probe(d);
                    Comprobar.Expect(probe.Water, Comprobar.IsNotNull);
                    Comprobar.Expect(probe.Water.Value - probe.Height, Comprobar.GreaterThanOrEqualTo(TerrainCourse.MinDepth));
                    // Sale en la superficie del agua, a ≤ 400 u del altar.
                    Comprobar.Expect(w.Value.At.Length, Comprobar.CloseTo(ground.Radius + probe.Water.Value, 1e-2));
                    Comprobar.Expect(w.Value.At.DistanceTo(at), Comprobar.LessThan(RaceTracks.WaterReach + 40L));
                }
                // Lo mismo dos veces.
                var again = AltarRaces.Plan(at, ground);
                Comprobar.Expect((again.Land is { } t3_ ? t3_.Forward : default(Vector3)), (p.Land is { } t4_ ? t4_.Forward : default(Vector3)));
                Comprobar.Expect((again.Water is { } t5_ ? t5_.At : default(Vector3)), (p.Water is { } t6_ ? t6_.At : default(Vector3)));
            }
            D.Print($"altar: {homes.Length} bases, tierra {land}, agua {water}");
            Comprobar.Expect(land, Comprobar.GreaterThan(0L));
            Comprobar.Expect(water, Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("en tierra seca lejos del agua no hay carrera de agua", () =>
        {
            var dry = tracks.Where((RaceTrack t) => t.Kind == RaceKind.Land).FirstWhere((RaceTrack t) => RaceTracks.NearestWater(t.Start, ground) is null);
            Comprobar.Expect(AltarRaces.Plan(onGround(dry.Start), ground).Water, Comprobar.IsNull);
        });
        Comprobar.Test("el rumbo en palabras, respecto de la cámara", () =>
        {
            var me = Vector3.Create(0.0, 100.0, 0.0);
            var ahead = Vector3.Create(0.0, 0.0, -1.0);
            // Como la cámara: derecha = arriba × adelante.
            var right = Vector3.Create(0.0, 1.0, 0.0).Cross(ahead);
            Vector3 at(Vector3 d)
            {
                return me + (d * 5.0);
            }
            Comprobar.Expect(AltarRaces.Bearing(me, at(ahead), ahead), "adelante");
            Comprobar.Expect(AltarRaces.Bearing(me, at(right), ahead), "a la derecha");
            Comprobar.Expect(AltarRaces.Bearing(me, at(-right), ahead), "a la izquierda");
            Comprobar.Expect(AltarRaces.Bearing(me, at(-ahead), ahead), "atrás");
            Comprobar.Expect(AltarRaces.Bearing(me, at(ahead + right), ahead), "adelante a la derecha");
        });
    }
}
