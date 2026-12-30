// Traducido de test/features/combat/arrow_physics_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class ArrowPhysicsTestLib
{

    /// <summary>
    /// `combate.md` §18.30: la flecha con física y lo que le pasa según dónde
    /// cae. Planeta de prueba de radio 1000, suelo liso.
    /// </summary>
    public static void MainOf()
    {
        const double r = 1000.0;
        const double dt = 0.016666666666666666;
        double ground(Vector3 _)
        {
            return r;
        }
        // Vuela hasta tocar algo (o 20 s); devuelve el primer golpe.
        (Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface)? fly(ArrowFlight f, System.Func<Vector3, ArrowSurface> kind = null, System.Func<Vector3, Vector3, (ArrowSurface Surface, double T)?> solid = null, DartList<(Vector3 Center, string Key, double Radius)> targets = null, DartList<(Vector3 Center, double Radius)> fires = null, System.Action<Arrow> watch = null)
        {
            targets ??= new DartList<(Vector3 Center, string Key, double Radius)>();
            fires ??= new DartList<(Vector3 Center, double Radius)>();
            for (long i = 0; i < 20L * 60L; i++)
            {
                if ((watch is not null) && f.Arrows.IsNotEmpty)
                {
                    watch(((Arrow)(object)f.Arrows.First));
                }
                var hits = f.Step(dt, ground: ground, groundKind: kind, solid: solid, targets: targets, fires: fires);
                if (hits.IsNotEmpty)
                {
                    return (((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface))(object)hits.First);
                }
            }
            return null;
        }
        Comprobar.Test("hacia arriba sube, se frena y vuelve a caer", () =>
        {
            var f = new ArrowFlight();
            var from = Vector3.Create(0.0, r + 1L, 0.0);
            f.Shoot(from, Vector3.Create(0.0, 1.0, 0.0), 1.0);
            double top = 0.0;
            (Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface)? hit = fly(f, watch: (Arrow a) => { top = (a.Position.Y > top) ? a.Position.Y : top; });
            Comprobar.Expect(hit, Comprobar.IsNotNull, reason: "vuelve al suelo antes de 16 s");
            // v² / 2g = 50² / 14 ≈ 179 u de alto.
            Comprobar.Expect(top - from.Y, Comprobar.CloseTo(178.6, 3L));
            // Cae casi donde salió.
            Comprobar.Expect(Vector2.Create(hit.Value.At.X, hit.Value.At.Z).Length, Comprobar.LessThan(1L));
        });
        Comprobar.Test("más tensión, más lejos", () =>
        {
            double range(double draw)
            {
                var f = new ArrowFlight();
                f.Shoot(Vector3.Create(0.0, r + 1L, 0.0), D.Also(Vector3.Create(0.0, 1.0, 1.0), o1_ => { o1_.Normalize(); }), draw);
                return fly(f).Value.At.Z;
            }
            double weak = range(0.2);
            double mid = range(0.6);
            double full = range(1.0);
            Comprobar.Expect(weak, Comprobar.LessThan(mid));
            Comprobar.Expect(mid, Comprobar.LessThan(full));
            // A 45° con 50 u/s: ~ v²/g = 357 u.
            Comprobar.Expect(full, Comprobar.CloseTo(357L, 10L));
        });
        // El dueño (2026-12-12): «la flecha siempre sale a la misma fuerza». Salía
        // derecho a la mira: a la altura de la mano todas caían en ~0,7 s, y ni
        // a tope llegaba a lo apuntado (§5).
        Comprobar.Test("a tope llega a la mira y recta; floja cae corta", () =>
        {
            var from = Vector3.Create(0.0, r + 1.5, 0.0);
            // En el suelo (el planeta de prueba es curvo).
            var mark = Vector3.Create(0.0, r, 40.0).Normalized() * r;
            double land(double draw, bool aimed = true)
            {
                Vector3 dir2 = aimed ? ArrowFlight.AimFor(from, mark, draw) : (D.Also((mark - from), o2_ => { o2_.Normalize(); }));
                var f = new ArrowFlight();
                f.Shoot(from, dir2, draw);
                return fly(f).Value.At.Z;
            }
            double weak = land(0.2);
            double mid = land(0.6);
            double full = land(1.0);
            Comprobar.Expect(full, Comprobar.CloseTo(40L, 2L));
            Comprobar.Expect(mid, Comprobar.InInclusiveRange(15L, 32L));
            Comprobar.Expect(weak, Comprobar.LessThan(mid / 2L));
            // Antes: sin compensar la caída, ni a tope llegaba.
            Comprobar.Expect(land(1.0, aimed: false), Comprobar.LessThan(32L));
            // A tope casi no sube: se lee recta (< 4° sobre la línea a la mira).
            var dir = ArrowFlight.AimFor(from, mark, 1.0);
            var line = (mark - from);
            line.Normalize();
            Comprobar.Expect(dir.AngleTo(line), Comprobar.LessThan(0.07));
        });
        // Dueño, v0.5.2: «la flecha sigue saliendo recta, no respeta a dónde
        // estoy apuntando». El parche de 7b201f2 la aplanaba cuando la mira
        // tocaba suelo cerca. Ahora siempre va a lo que cruza la mira desde el
        // ojo y sale de la mano (paralaje). A tope cae en la mira; floja, antes
        // y por el mismo rumbo (§5.0).
        Comprobar.Group("la flecha va a la mira (§5.0)", () =>
        {
            // El viajero de pie en (0, r, 0) mirando +z; ojo de 1.ª persona a
            // 0,44 u y la flecha sale de la mano, abajo y a la derecha.
            var eye = Vector3.Create(0.0, r + 0.44, 0.0);
            var hand = Vector3.Create(-0.12, r + 0.3, 0.25);
            Vector3 lookAt(double pitchDeg, double yawDeg = 0.0)
            {
                double p = (pitchDeg * System.Math.PI) / 180L;
                double y = (yawDeg * System.Math.PI) / 180L;
                return Vector3.Create(System.Math.Sin(y) * System.Math.Cos(p), System.Math.Sin(p), System.Math.Cos(y) * System.Math.Cos(p));
            }
            // Donde el rayo de la vista cruza el suelo liso (o null si no).
            double? groundReach(Vector3 look)
            {
                for (double k = 0.5; k < 200L; k += 0.01)
                {
                    if ((eye + (look * k)).Length <= r)
                    {
                        return k;
                    }
                }
                return null;
            }
            // Vuela; devuelve el punto de impacto (suelo o blanco) y lo más
            // cerca que pasó de [aim].
            (Vector3, double) shot(Vector3 aim, double draw, DartList<(Vector3 Center, string Key, double Radius)> targets = null)
            {
                targets ??= new DartList<(Vector3 Center, string Key, double Radius)>();
                var f = new ArrowFlight();
                f.Shoot(hand, ArrowFlight.AimFor(hand, aim, draw), draw);
                double closest = DartDouble.Infinity;
                (Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface) h = fly(f, targets: targets, watch: (Arrow a) => { closest = System.Math.Min(closest, a.Position.DistanceTo(aim)); }).Value;
                return (h.At, System.Math.Min(closest, h.At.DistanceTo(aim)));
            }
            // El rumbo horizontal (en grados) de [p] visto desde el viajero.
            double heading(Vector3 p)
            {
                return (System.Math.Atan2(p.X, p.Z) * 180L) / System.Math.PI;
            }
            Comprobar.Test("mirando al suelo cerca (~3 u) no sale recta: cae en la mira", () =>
            {
                var look = lookAt(-8.4);
                double reach = groundReach(look).Value;
                Comprobar.Expect(reach, Comprobar.InInclusiveRange(2.5, 3.5));
                var aim = ArrowFlight.AimPoint(eye: eye, look: look, reach: reach);
                var (at, miss) = shot(aim, 1.0);
                Comprobar.Expect(at.DistanceTo(aim), Comprobar.LessThanOrEqualTo(0.5));
                Comprobar.Expect(miss, Comprobar.LessThanOrEqualTo(0.5));
                // Antes salía horizontal y se iba lejos.
                Comprobar.Expect(at.Z, Comprobar.LessThan(4L));
            });
            Comprobar.Test("a un blanco a 20 u y a uno a 60 u: a tope en la mira", () =>
            {
                foreach (double dist in DartList<double>.Of(new double[] { 20.0, 60.0 }))
                {
                    var c = Vector3.Create(3.0, r + 0.4, dist);
                    var look = (c - eye).Normalized();
                    (Vector3 Center, string Key, double Radius) t = (Center: c, Key: "b", Radius: 0.5);
                    double reach = (c - eye).Dot(look) - 0.5;
                    var aim = ArrowFlight.AimPoint(eye: eye, look: look, reach: reach);
                    var (at, miss) = shot(aim, 1.0, targets: DartList<(Vector3 Center, string Key, double Radius)>.Of(new (Vector3 Center, string Key, double Radius)[]
                    {
                        t,
                    }));
                    Comprobar.Expect(miss, Comprobar.LessThanOrEqualTo(0.5), reason: $"a {D.S(dist)} u");
                    Comprobar.Expect(at.DistanceTo(c), Comprobar.LessThanOrEqualTo(0.5 + 0.5), reason: $"pega al blanco a {D.S(dist)} u");
                }
            });
            Comprobar.Test("hacia arriba (30°) pasa por la mira, no sale recta", () =>
            {
                var look = lookAt(30.0, yawDeg: 10.0);
                var aim = ArrowFlight.AimPoint(eye: eye, look: look, reach: 60.0);
                var (_, miss) = shot(aim, 1.0);
                Comprobar.Expect(miss, Comprobar.LessThanOrEqualTo(0.5));
            });
            Comprobar.Test("a media tensión cae corto, pero por el mismo rumbo (±3°)", () =>
            {
                var cases = DartList<(Vector3, double?)>.Of(new (Vector3, double?)[]
                {
                    (lookAt(-8.4, yawDeg: -20.0), (double?)(null)),
                    (lookAt(-4.0, yawDeg: 15.0), (double?)(null)),
                    (lookAt(-2.2, yawDeg: 5.0), (double?)(null)),
                    (lookAt(30.0, yawDeg: 10.0), 60.0),
                });
                foreach (var it3_ in cases)
                {
                    var look = it3_.Item1;
                    double? @fixed = it3_.Item2;
                    double reach = @fixed ?? groundReach(look).Value;
                    var aim = ArrowFlight.AimPoint(eye: eye, look: look, reach: reach);
                    var (full, _) = shot(aim, 1.0);
                    var (half, _) = shot(aim, 0.5);
                    double flatAim = Vector3.Create(aim.X, 0.0, aim.Z).Length;
                    double flatHalf = Vector3.Create(half.X, 0.0, half.Z).Length;
                    if (@fixed is null)
                    {
                        Comprobar.Expect(flatHalf, Comprobar.LessThan(flatAim + 0.1), reason: "corta");
                        Comprobar.Expect(full.DistanceTo(aim), Comprobar.LessThanOrEqualTo(0.5));
                    }
                    Comprobar.Expect(System.Math.Abs((heading(half) - heading(aim))), Comprobar.LessThanOrEqualTo(3L), reason: $"rumbo a {D.ToStringAsFixed(heading(aim), 0L)}°");
                }
            });
        });
        Comprobar.Test("en madera se clava, se queda y se recoge", () =>
        {
            var f = new ArrowFlight();
            f.Shoot(Vector3.Create(0.0, r + 1L, 0.0), Vector3.Create(0.0, 0.0, 1.0), 1.0);
            // Un tronco a 10 u.
            (ArrowSurface Surface, double T)? trunk(Vector3 a2, Vector3 b)
            {
                return (a2.Z < 10L && b.Z >= 10L) ? ((ArrowSurface Surface, double T)?)((Surface: ArrowSurface.Wood, T: (10L - a2.Z) / (b.Z - a2.Z))) : ((ArrowSurface Surface, double T)?)(null);
            }
            (Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface) hit = fly(f, solid: trunk).Value;
            Comprobar.Expect(hit.Surface, ArrowSurface.Wood);
            var a = ((Arrow)(object)f.Arrows.Single);
            Comprobar.Expect(a.Lodged, Comprobar.IsTrue);
            Comprobar.Expect(a.Position.Z, Comprobar.CloseTo(10L + ArrowFlight.WoodBite, 0.01));
            // Pasan 5 minutos: sigue ahí.
            for (long i = 0; i < 300; i++)
            {
                f.Step(1.0, ground: ground, solid: trunk);
            }
            Comprobar.Expect(f.Arrows, Comprobar.HasLength(1L));
            // Lejos no se recoge; al pasar al lado, sí.
            Comprobar.Expect(f.PickNear(Vector3.Create(0.0, r + 1L, 5.0), 0.9), 0L);
            Comprobar.Expect(f.PickNear(Vector3.Create(0.0, r + 1L, 9.5), 0.9), 1L);
            Comprobar.Expect(f.Arrows, Comprobar.IsEmpty);
        });
        Comprobar.Test("en piedra se rompe; en tierra cae; en agua se hunde", () =>
        {
            foreach (var s in DartList<ArrowSurface>.Of(new ArrowSurface[] { ArrowSurface.Stone, ArrowSurface.Soil, ArrowSurface.Water }))
            {
                var f2 = new ArrowFlight();
                f2.Shoot(Vector3.Create(0.0, r + 1L, 0.0), Vector3.Create(0.0, 0.0, 1.0), 0.5);
                (Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface) hit2 = fly(f2, kind: (Vector3 _1) => s).Value;
                Comprobar.Expect(hit2.Surface, s);
                Comprobar.Expect(hit2.Key, Comprobar.IsNull);
                Comprobar.Expect(f2.Arrows, Comprobar.IsEmpty, reason: $"{D.S(s)}");
            }
            // Una piedra de por medio también la rompe.
            var f = new ArrowFlight();
            f.Shoot(Vector3.Create(0.0, r + 1L, 0.0), Vector3.Create(0.0, 0.0, 1.0), 1.0);
            (Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface) hit = fly(f, solid: (Vector3 a, Vector3 b) => (a.Z < 5L && b.Z >= 5L) ? ((ArrowSurface Surface, double T)?)((Surface: ArrowSurface.Stone, T: (5L - a.Z) / (b.Z - a.Z))) : ((ArrowSurface Surface, double T)?)(null)).Value;
            Comprobar.Expect(hit.Surface, ArrowSurface.Stone);
            Comprobar.Expect(hit.At.Z, Comprobar.CloseTo(5L, 0.01));
            Comprobar.Expect(f.Arrows, Comprobar.IsEmpty);
        });
        Comprobar.Test("la criatura de delante del árbol se lleva la flecha", () =>
        {
            var f = new ArrowFlight();
            f.Shoot(Vector3.Create(0.0, r + 1L, 0.0), Vector3.Create(0.0, 0.0, 1.0), 1.0);
            (Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface) hit = fly(f, targets: DartList<(Vector3 Center, string Key, double Radius)>.Of(new (Vector3 Center, string Key, double Radius)[]
            {
                (Center: Vector3.Create(0.0, r + 1L, 6.0), Key: "w", Radius: 0.5),
            }), solid: (Vector3 a, Vector3 b) => (a.Z < 10L && b.Z >= 10L) ? ((ArrowSurface Surface, double T)?)((Surface: ArrowSurface.Wood, T: (10L - a.Z) / (b.Z - a.Z))) : ((ArrowSurface Surface, double T)?)(null)).Value;
            Comprobar.Expect(hit.Key, "w");
            Comprobar.Expect(hit.Surface, Comprobar.IsNull);
        });
        Comprobar.Test("al pasar por fuego se prende y llega encendida", () =>
        {
            var f = new ArrowFlight();
            f.Shoot(Vector3.Create(0.0, r + 1L, 0.0), Vector3.Create(0.0, 0.0, 1.0), 1.0);
            (Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface) hit = fly(f, fires: DartList<(Vector3 Center, double Radius)>.Of(new (Vector3 Center, double Radius)[]
            {
                (Center: Vector3.Create(0.0, r + 1L, 3.0), Radius: 0.35),
            })).Value;
            Comprobar.Expect(hit.Burning, Comprobar.IsTrue);
            var g = new ArrowFlight();
            g.Shoot(Vector3.Create(0.0, r + 1L, 0.0), Vector3.Create(0.0, 0.0, 1.0), 1.0);
            (Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface) miss = fly(g, fires: DartList<(Vector3 Center, double Radius)>.Of(new (Vector3 Center, double Radius)[]
            {
                (Center: Vector3.Create(2.0, r + 1L, 3.0), Radius: 0.35),
            })).Value;
            Comprobar.Expect(miss.Burning, Comprobar.IsFalse);
        });
        Comprobar.Test("las clavadas en madera se guardan y vuelven igual", () =>
        {
            var f = new ArrowFlight();
            f.Shoot(Vector3.Create(0.0, r + 1L, 0.0), Vector3.Create(0.0, 0.0, 1.0), 1.0);
            fly(f, solid: (Vector3 a2, Vector3 b2) => (a2.Z < 4L && b2.Z >= 4L) ? ((ArrowSurface Surface, double T)?)((Surface: ArrowSurface.Wood, T: (4L - a2.Z) / (b2.Z - a2.Z))) : ((ArrowSurface Surface, double T)?)(null));
            var json = f.ToJson();
            Comprobar.Expect(json, Comprobar.HasLength(1L));
            var g = new ArrowFlight();
            g.LoadJson(json.Cast<object>());
            var a = ((Arrow)(object)f.Arrows.Single);
            var b = ((Arrow)(object)g.Arrows.Single);
            Comprobar.Expect(b.Lodged, Comprobar.IsTrue);
            Comprobar.Expect(b.Position.DistanceTo(a.Position), Comprobar.LessThan(1e-6));
            Comprobar.Expect(b.Velocity.Normalized().Dot(a.Velocity.Normalized()), Comprobar.CloseTo(1L, 1e-6));
            // Una nueva no repite el id.
            Comprobar.Expect(g.Shoot(Vector3.Create(0.0, r + 1L, 0.0), Vector3.Create(0.0, 0.0, 1.0), 1.0).Id, Comprobar.GreaterThan(b.Id));
        });
        // Los lagos y canales de celdas (`water.md` §12) paran la flecha.
        Comprobar.Test("un lago de celdas la para: se hunde donde entra", () =>
        {
            // Agua de celdas a partir de z = 6, hasta 0,5 u sobre el suelo.
            bool wet(Vector3 p)
            {
                return p.Z >= 6L && p.Length < r + 0.5;
            }
            var f = new ArrowFlight();
            f.Shoot(Vector3.Create(0.0, r + 0.45, 0.0), Vector3.Create(0.0, 0.0, 1.0), 0.5);
            (Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface) hit = fly(f, solid: (Vector3 a, Vector3 b) =>
            {
                double? t = ArrowWater.FirstWet(a, b, wet);
                return (t is null) ? ((ArrowSurface Surface, double T)?)(null) : ((ArrowSurface Surface, double T)?)((Surface: ArrowSurface.Water, T: t.Value));
            }).Value;
            Comprobar.Expect(hit.Surface, ArrowSurface.Water);
            Comprobar.Expect(hit.At.Z, Comprobar.InInclusiveRange(6L, 6.8));
            Comprobar.Expect(f.Arrows, Comprobar.IsEmpty);
        });
        Comprobar.Test("si ya iba dentro del agua no la para el tramo", () =>
        {
            Comprobar.Expect(ArrowWater.FirstWet(new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 0.0, 1.0), (Vector3 _1) => true), Comprobar.IsNull);
            Comprobar.Expect(ArrowWater.FirstWet(new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 0.0, 1.0), (Vector3 p) => p.Z > 0.6), Comprobar.CloseTo((double)4 / ArrowWater.Samples, 1e-9));
        });
    }
}
