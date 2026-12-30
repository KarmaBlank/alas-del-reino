// Traducido de test/features/creatures/idle_mount_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


/// <summary>
/// Tierra en x ≥ 0 (0,3 u sobre el mar) y el mar en x &lt; 0, con playa en
/// pendiente (½) hasta [deep] u de hondo. Con [cove], en vez de eso una
/// bahía redonda de ese radio con centro en (−[cove], 0): la orilla es
/// curva y la cabeza toca tierra hacia varios lados.
/// </summary>
public partial class Shore : FlightWorld
{
    public readonly double Deep;
    public readonly double Cove;

    public Shore(double deep, double cove = 0.0)
    {
        this.Deep = deep;
        this.Cove = cove;
    }

    public double Ground(Vector3 d)
    {
        double x = d.X * IdleMountTestLib._r;
        double z = d.Z * IdleMountTestLib._r;
        if (Cove > 0L)
        {
            double from = System.Math.Sqrt((x + Cove) * (x + Cove) + z * z);
            return System.Math.Min(0.3, System.Math.Max(-Deep, (from - Cove) * 0.5));
        }
        if (x >= 0L)
        {
            return 0.3;
        }
        return System.Math.Max(-Deep, x * 0.5);
    }

    public double SeaRadius
    {
        get => IdleMountTestLib._r;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return IdleMountTestLib._r + System.Math.Max(Ground(d), (double)0L);
    }

    public double FloorRadius(Vector3 d)
    {
        return IdleMountTestLib._r + Ground(d);
    }

    public bool IsWater(Vector3 d)
    {
        return Ground(d) <= 0L;
    }

    public double Updraft(Vector3 p)
    {
        return 0.0;
    }

    public Vector3 ObstaclePush(Vector3 p, double r)
    {
        return null;
    }
}
public static partial class IdleMountTestLib
{
    public const double _r = 400.0;
    public const double _dt = 0.016666666666666666;

    /// <summary>
    /// Montada y sin tocar nada junto a la orilla, de frente a ella: la física
    /// del jinete y el cuerpo llevado como en `CreatureController._carry`.
    /// [waves]: la lluvia y el viento mueven el agua bajo el cuerpo (± u).
    /// </summary>
    public static (double Above, double BodyTurn, double Curl, double Gap, double Speed, double TailJump, double Turn) _idle(SpeciesDef s, double x, double deep, double minutes, double waves = 0.0, double cove = 0.0, double facing = 1.0, double preTurn = 0.0, double preSwim = 0.0)
    {
        var g = CreatureGenome.Create(s, 1L);
        var t = MountTuning.ForGenome(g);
        var world = new Shore(deep, cove: cove);
        var p = new FlightPhysics(world: world, tuning: t, canFly: false);
        var dir = Vector3.Create(x / IdleMountTestLib._r, 1.0, 0.0);
        dir.Normalize();
        bool water = world.IsWater(dir);
        var rider = new FlightState(position: dir * (IdleMountTestLib._r + System.Math.Max(0.0, world.Ground(dir)) + t.GroundOffset), forward: Vector3.Create(facing, 0.0, 0.0));
        rider.InWater = water;
        double seat = MountTuning.SaddleHeight(g);
        bool aquatic = s.Aquatic;
        LocalGround groundAt(Vector3 at, double time2, double reach = 0.6)
        {
            var d = at.Normalized();
            double floor = world.FloorRadius(d);
            double wave = waves * System.Math.Sin(time2 * 1.7) * System.Math.Sin(time2 * 0.37 + 1L);
            // Como el mundo (`CreatureWorldAdapter.localGround`): el parche se
            // ajusta al fondo (en la playa, inclinado) y la hondura se mide donde
            // se consulta.
            double depth = world.SurfaceRadius(d) - floor;
            return LocalGround.Fit(at, (Vector3 q) =>
            {
                var e = q.Normalized();
                return e * world.FloorRadius(e);
            }, up: d, reach: reach, waterHeight: (depth > 0L) ? depth + wave : 0.0);
        }
        var b = new CreatureBody(g, position: rider.Position - (dir * seat), heading: Vector3.Create(facing, 0.0, 0.0), ground: groundAt(rider.Position, 0.0));
        Vector3 gapOf()
        {
            var up = rider.Position.Normalized();
            var e = (rider.Position - (up * seat)) - b.SaddleSpine;
            if (!(aquatic && b.RideInWater))
            {
                e.Sub(up * e.Dot(up));
            }
            return e;
        }
        void carry()
        {
            var up = rider.Position.Normalized();
            // Como `_carry`: la de agua, por la cabeza solo nadando.
            bool aquatic2 = s.Aquatic && b.RideInWater;
            var gap2 = gapOf();
            if (gap2.Length > 3L)
            {
                b.Teleport(b.Center + gap2);
                return;
            }
            var fwd = rider.Forward - (up * rider.Forward.Dot(up));
            if (fwd.Length2 > 1e-8)
            {
                fwd.Normalize();
            }
            // Como `_carry`: las nadadoras, por la cabeza (`rideError`).
            var err = b.RideError(rider.Position - (up * seat), aquatic2 ? rider.Forward.Normalized() : fwd);
            if (!aquatic2)
            {
                err.Sub(up * err.Dot(up));
            }
            var v = rider.Velocity.Clone();
            if (!aquatic2)
            {
                v.Sub(up * v.Dot(up));
            }
            b.Ridden = true;
            b.AccelScale = 6.0;
            // como `CreatureController._mount`
            b.DesiredVelocity.SetFrom(v + (err * 6.0));
            b.FaceTarget = b.Center + ((aquatic2 ? rider.Forward : fwd) * 10.0);
            b.LookTarget = b.HeadPosition + (fwd * 5.0);
        }
        // Que se acomode.
        for (long i = 0; i < 120; i++)
        {
            carry();
            b.Step(IdleMountTestLib._dt);
        }
        double time = 0.0;
        b.GroundSource = ((Vector3 probe, double reach) => groundAt(probe, time, reach));
        // Los eslabones lejos del parche miden el suelo real (como el juego).
        b.FootQuery = ((Vector3 p2) =>
        {
            var d = p2.Normalized();
            return d * world.FloorRadius(d);
        });
        // Como en el juego antes de quedarse quieta: gira [preTurn] rad en el
        // lugar (2 s) y nada [preSwim] s hacia donde quedó mirando.
        var up0 = rider.Position.Normalized();
        long turnSteps = D.Round((2L / IdleMountTestLib._dt));
        for (long i = 0; i < turnSteps && (preTurn != 0); i++)
        {
            time += IdleMountTestLib._dt;
            var o1_ = Quaternion.AxisAngle(up0, preTurn / turnSteps).Rotated(rider.Forward);
            o1_.Normalize();
            rider.Forward = o1_;
            p.Step(rider, new FlightInput(), IdleMountTestLib._dt);
            carry();
            b.Step(IdleMountTestLib._dt);
        }
        for (long i = 0; i < D.Round((preSwim / IdleMountTestLib._dt)); i++)
        {
            time += IdleMountTestLib._dt;
            var f = rider.Forward - (up0 * rider.Forward.Dot(up0));
            p.Step(rider, new FlightInput(walk: f.Normalized()), IdleMountTestLib._dt);
            carry();
            b.Step(IdleMountTestLib._dt);
        }
        var f0 = rider.Forward.Clone();
        var b0 = b.Forward.Clone();
        double gap = 0.0;
        double above = 0.0;
        double bodyTurn = 0.0;
        double speed = 0.0;
        double tailJump = 0.0;
        // La punta de cada cola (o de la columna, sin cola) en el paso anterior.
        DartList<Vector3> tips()
        {
            return D.Build(new DartList<Vector3>(), l2_ =>
            {
                foreach (var t2 in b.Tails)
                {
                    l2_.Add(t2.Point(t2.Count - 1));
                }
                l2_.Add(b.Spine.Point(b.Spine.Count - 1));
            });
        }
        var last = tips();
        var lastCenter = b.Center.Clone();
        long n = D.Round(((minutes * 60L) / IdleMountTestLib._dt));
        for (long i = 0; i < n; i++)
        {
            time = i * IdleMountTestLib._dt;
            p.Step(rider, new FlightInput(), IdleMountTestLib._dt);
            carry();
            b.Step(IdleMountTestLib._dt);
            var now = tips();
            // Desde los 20 s: lo que tiembla sin parar, no lo que se acomoda.
            if (i > 1200)
            {
                // Lo más que salta una punta en un paso, sin lo que se movió el
                // cuerpo entero (la cola quieta con el cuerpo quieto).
                for (long k = 0; k < now.Length; k++)
                {
                    var d = (now[k] - last[k]) - (b.Center - lastCenter);
                    tailJump = System.Math.Max(tailJump, d.Length / IdleMountTestLib._dt);
                }
            }
            last = now;
            lastCenter = b.Center.Clone();
            if (i > 600)
            {
                gap = System.Math.Max(gap, gapOf().Length);
                speed = System.Math.Max(speed, b.Speed);
                bodyTurn = System.Math.Max(bodyTurn, System.Math.Acos(D.Clamp((double)b.Forward.Dot(b0), -1.0, 1.0)));
                if (aquatic)
                {
                    // Lo más que asoma un eslabón sobre el agua (en radios).
                    for (long k = 0; k < b.Spine.Count; k++)
                    {
                        var q = b.Spine.Point(k);
                        // A menos de dos radios de lo seco o de agua más baja que eso no
                        // cuenta: ahí se apoya en el fondo o en la playa.
                        double rr = 2L * b.Spine.Radii[k];
                        bool shallow(Vector3 o)
                        {
                            var d = (q + o).Normalized();
                            return world.SurfaceRadius(d) - world.FloorRadius(d) < rr;
                        }
                        if (DartList<Vector3>.Of(new Vector3[]
                        {
                            new Vector3(default(Vector3.CtorZero)),
                            Vector3.Create(rr, 0.0, 0.0),
                            Vector3.Create(-rr, 0.0, 0.0),
                            Vector3.Create(0.0, 0.0, rr),
                            Vector3.Create(0.0, 0.0, -rr),
                        }).Any(shallow))
                        {
                            continue;
                        }
                        // Sobre el nivel del agua (el mar, en vertical real).
                        double h = q.Length - IdleMountTestLib._r;
                        above = System.Math.Max(above, h / b.Spine.Radii[k]);
                    }
                }
            }
        }
        foreach (double v in b.Frames)
        {
            Comprobar.Expect(double.IsFinite(v), Comprobar.IsTrue, reason: s.Name);
        }
        return D.Let<(double, double, double, double, double, double, double), (double Above, double BodyTurn, double Curl, double Gap, double Speed, double TailJump, double Turn)>((System.Math.Acos(D.Clamp((double)rider.Forward.Dot(f0), -1.0, 1.0)), gap, above, bodyTurn, IdleMountTestLib._curl(b), speed, tailJump), static r_ => (Above: r_.Item3, BodyTurn: r_.Item4, Curl: r_.Item5, Gap: r_.Item2, Speed: r_.Item6, TailJump: r_.Item7, Turn: r_.Item1));
    }

    /// <summary>Lo que dobla la columna, sumando cada articulación (rad).</summary>
    public static double _curl(CreatureBody b)
    {
        double sum = 0.0;
        for (long k = 2; k < b.Spine.Count; k++)
        {
            var a = (b.Spine.Point(k - 1) - b.Spine.Point(k - 2));
            a.Normalize();
            var c = (b.Spine.Point(k) - b.Spine.Point(k - 1));
            c.Normalize();
            sum += System.Math.Acos(D.Clamp((double)a.Dot(c), -1.0, 1.0));
        }
        return sum;
    }

    /// <summary>
    /// `criaturas.md` §7.3.8: montada y quieta, nunca gira sola, ni junto a la
    /// orilla ni con lluvia (el dueño: «le pasa a todas las criaturas cuando
    /// estás montado y te quedas quieto»).
    /// </summary>
    public static void MainOf()
    {
        SpeciesDef byName(string n)
        {
            return CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Name == n);
        }
        const double five = 0.08726646259971647;
        Comprobar.Test("terrestre en llano, de frente al agua honda: 5 min quieta", () =>
        {
            foreach (var name in DartList<string>.Of(new string[] { "Carnero de tormenta", "Oso de escarcha" }))
            {
                var s = byName(name);
                var t = MountTuning.ForGenome(CreatureGenome.Create(s, 1L));
                // Al borde de lo vadeable: la cabeza ya sobre el agua honda.
                // En tierra, de frente al agua honda: la cabeza ya sobre ella.
                (double Above, double BodyTurn, double Curl, double Gap, double Speed, double TailJump, double Turn) r = IdleMountTestLib._idle(s, x: 0.3 * t.ShoreReach, deep: 3.0, minutes: 5.0, facing: -1.0);
                Comprobar.Expect(r.Turn, Comprobar.LessThan(five), reason: $"{name} jinete");
                Comprobar.Expect(r.BodyTurn, Comprobar.LessThan(five), reason: $"{name} cuerpo");
                Comprobar.Expect(r.Gap, Comprobar.LessThan(0.1 + 0.6 * CreatureGenome.Create(s, 1L).Size), reason: $"{name} silla");
            }
        });
        foreach (double waves in DartList<double>.Of(new double[] { 0.0, 0.25 }))
        {
            Comprobar.Test(($"acuática en agua {((waves > 0L) ? "con lluvia y viento" : "calma")}, " + "de frente a la orilla: 5 min quieta"), () =>
            {
                foreach (var name in DartList<string>.Of(new string[] { "Guardián de la bahía", "Manta del velo" }))
                {
                    var s = byName(name);
                    var t = MountTuning.ForGenome(CreatureGenome.Create(s, 1L));
                    // Al pie de la playa (la cola y la cabeza llegan a lo bajo), en la
                    // pendiente, y junto a la orilla de una bahía redonda.
                    foreach (var it3_ in DartList<(double, double)>.Of(new (double, double)[]
                    {
                        (-7.0, 0.0),
                        (-4.5, 0.0),
                        ((-0.3) * t.ShoreReach, 2L * t.ShoreReach),
                    }))
                    {
                        double x = it3_.Item1;
                        double cove = it3_.Item2;
                        (double Above, double BodyTurn, double Curl, double Gap, double Speed, double TailJump, double Turn) r = IdleMountTestLib._idle(s, x: x, deep: 3.0, minutes: 5.0, waves: waves, cove: cove);
                        Comprobar.Expect(r.Turn, Comprobar.LessThan(five), reason: $"{name} jinete");
                        Comprobar.Expect(r.BodyTurn, Comprobar.LessThan(five), reason: $"{name} cuerpo");
                        // No sale del plano del agua: ningún eslabón asoma más que un
                        // radio (los cuerpos flotan a ras).
                        Comprobar.Expect(r.Above, Comprobar.LessThan(1.0), reason: $"{name} asoma");
                        Comprobar.Expect(r.Gap, Comprobar.LessThan(0.1 + 0.6 * CreatureGenome.Create(s, 1L).Size), reason: $"{name} silla");
                    }
                }
            });
        }
        // El dueño: el Guardián quieto montado quedaba enroscado en anillo y
        // daba vueltas (la cabeza orbitaba al jinete a ~5 u/s). Pasaba tras girar
        // en el lugar y nadar (volver hacia la orilla).
        Comprobar.Test(("acuática que gira en el lugar y nada: quieta se estira y no " + "orbita"), () =>
        {
            foreach (var name in DartList<string>.Of(new string[] { "Guardián de la bahía", "Manta del velo" }))
            {
                var s = byName(name);
                foreach (var it4_ in DartList<(double, double)>.Of(new (double, double)[]
                {
                    (System.Math.PI, 3.0),
                    (2.5, 1.0),
                    ((-System.Math.PI) / 2L, 2.0),
                }))
                {
                    double turn = it4_.Item1;
                    double swim = it4_.Item2;
                    (double Above, double BodyTurn, double Curl, double Gap, double Speed, double TailJump, double Turn) r = IdleMountTestLib._idle(s, x: -10.0, deep: 3.0, minutes: 5.0, preTurn: turn, preSwim: swim);
                    var why = $"{name} giro {D.S(turn)} nado {D.S(swim)}";
                    // Recta o en una curva suave, nunca en anillo.
                    Comprobar.Expect(r.Curl, Comprobar.LessThan((30L * System.Math.PI) / 180L), reason: $"{why} curva");
                    // Quieta de verdad: la cabeza no da vueltas.
                    Comprobar.Expect(r.Speed, Comprobar.LessThan(0.3), reason: $"{why} rapidez");
                    Comprobar.Expect(r.Turn, Comprobar.LessThan(five), reason: $"{why} jinete");
                    Comprobar.Expect(r.Above, Comprobar.LessThan(1.0), reason: $"{why} asoma");
                    Comprobar.Expect(r.Gap, Comprobar.LessThan(0.1 + 0.6 * CreatureGenome.Create(s, 1L).Size), reason: $"{why} silla");
                }
            }
        });
        // El dueño (0.5.4): «montura serpiente: montada y quieta, la cola se
        // levanta de golpe y tiembla». Las serpientes de agua de los planetas
        // tienen cola de 4 eslabones (las clásicas, no). §7.3.8.
        Comprobar.Test(("serpiente de agua de un planeta, montada y quieta: la cola no " + "tiembla"), () =>
        {
            DartList<SpeciesDef> serpents = new DartList<SpeciesDef>();
            for (long seed = 1; serpents.Length < 6 && seed < 600; seed++)
            {
                foreach (var s in PlanetCodex.Generate(seed).Species)
                {
                    if ((s.Plan == BodyPlan.Serpent) && (s.Mount != MountKind.None) && s.TailCount > 0)
                    {
                        serpents.Add(s);
                        break;
                    }
                }
            }
            Comprobar.Expect(serpents, Comprobar.IsNotEmpty);
            foreach (var s in serpents)
            {
                foreach (double x in DartList<double>.Of(new double[] { -10.0, -4.5, -1.0, 2.0 }))
                {
                    (double Above, double BodyTurn, double Curl, double Gap, double Speed, double TailJump, double Turn) r = IdleMountTestLib._idle(s, x: x, deep: 3.0, minutes: 1.0);
                    // Quieta, la punta de la cola se mece despacio (< 0,6 u/s), sin
                    // contar lo que se mueve el cuerpo entero.
                    Comprobar.Expect(r.TailJump, Comprobar.LessThan(0.6), reason: $"{s.Name} x={D.S(x)}");
                    // En tierra y en lo hondo, quieta del todo (en la orilla misma, con
                    // medio cuerpo en lo bajo, se mece un poco).
                    if (x != (-1.0))
                    {
                        Comprobar.Expect(r.Speed, Comprobar.LessThan(0.3), reason: $"{s.Name} x={D.S(x)} quieta");
                    }
                }
            }
        });
    }
}
