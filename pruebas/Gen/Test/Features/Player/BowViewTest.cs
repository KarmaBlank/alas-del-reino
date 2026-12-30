// Traducido de test/features/player/bow_view_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class BowViewTestLib
{

    /// <summary>
    /// `combate.md` §18.18: el arco en la vista, medido en la pantalla
    /// (1456 × 819, campo vertical de 50°).
    /// </summary>
    public static void MainOf()
    {
        const double w = 1456.0;
        const double h = 819.0;
        double f = (h / 2L) / System.Math.Tan((25L * System.Math.PI) / 180L);
        Vector2 screen(Vector3 p)
        {
            return Vector2.Create((w / 2L) + ((f * p.X) / p.Z), (h / 2L) - ((f * p.Y) / p.Z));
        }
        var cross = Vector2.Create(w / 2L, h / 2L);
        // Distancia en pantalla del punto [p] a la línea por [a] y [b].
        double toLine(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a;
            return System.Math.Abs(((p - a).Cross(d) / d.Length));
        }
        Comprobar.Test(("tensado (§18.26): casi acostado, entero en ~35–75 % del ancho, " + "apenas bajo la mira"), () =>
        {
            foreach (double d in DartList<double>.Of(new double[] { 0.5, 1.0 }))
            {
                var l = HandView.BowLayout(d, raise: 1.0);
                var up = screen(l.TipUp);
                var down = screen(l.TipDown);
                // La pala de arriba a la derecha, subiendo apenas.
                Comprobar.Expect(up.X, Comprobar.GreaterThan(down.X), reason: $"d {D.S(d)}");
                double rise = (System.Math.Atan2(down.Y - up.Y, up.X - down.X) * 180L) / System.Math.PI;
                Comprobar.Expect(rise, Comprobar.InInclusiveRange(0L, 20L), reason: $"d {D.S(d)}");
                double span = (up.X - down.X) / w;
                Comprobar.Expect(span, Comprobar.InInclusiveRange(0.35, 0.75), reason: $"d {D.S(d)}");
                // Debajo de la mira; la empuñadura justo abajo, al centro.
                Comprobar.Expect(up.Y, Comprobar.GreaterThan(h / 2L), reason: $"d {D.S(d)}");
                Comprobar.Expect(down.Y, Comprobar.GreaterThan(h / 2L), reason: $"d {D.S(d)}");
                var grip = screen(l.Fist);
                Comprobar.Expect(System.Math.Abs((grip.X - (w / 2L))), Comprobar.LessThan(40L), reason: $"d {D.S(d)}");
                Comprobar.Expect(grip.Y, Comprobar.InInclusiveRange((h / 2L) + 20L, (h / 2L) + 120L), reason: $"d {D.S(d)}");
            }
        });
        Comprobar.Test("en reposo: abajo a la izquierda, más lejos, de perfil y sin flecha", () =>
        {
            var low = HandView.BowLayout(0.0);
            var up = HandView.BowLayout(1.0);
            var a = screen(low.Fist);
            var b = screen(up.Fist);
            Comprobar.Expect(a.X, Comprobar.LessThan(b.X - 60L));
            // Al tensar se acerca.
            Comprobar.Expect(low.Fist.Z, Comprobar.GreaterThan(up.Fist.Z + 0.05));
            // Entero en pantalla y de perfil: la cuerda recta, apartada de la
            // empuñadura (se lee la D).
            foreach (var p in DartList<Vector3>.Of(new Vector3[] { low.TipUp, low.Fist }))
            {
                var q = screen(p);
                Comprobar.Expect(q.X, Comprobar.InInclusiveRange(0L, w));
                Comprobar.Expect(q.Y, Comprobar.InInclusiveRange(0L, h));
            }
            var mid = (low.TipUp + low.TipDown);
            mid.Scale(0.5);
            Comprobar.Expect(low.Nock.DistanceTo(mid), Comprobar.LessThan(1e-6));
            Comprobar.Expect(toLine(screen(low.Fist), screen(low.TipUp), screen(low.TipDown)), Comprobar.GreaterThan(25L));
            Comprobar.Expect(low.ArrowTail, Comprobar.IsNull);
            // La derecha, fuera de cuadro.
            Comprobar.Expect(screen(low.Hand).Y, Comprobar.GreaterThan(h));
            // Sube solo: con tensión o recién soltado se alza.
            Comprobar.Expect(HandView.BowLayout(0.05).Fist.DistanceTo(up.Fist), Comprobar.LessThan(1e-6));
            Comprobar.Expect(HandView.BowLayout(0.0, release: 0.5).Fist.DistanceTo(up.Fist), Comprobar.LessThan(1e-6));
        });
        Comprobar.Test("la curva se ve (no es un palo recto de canto)", () =>
        {
            // El agarre se aparta de la recta entre las puntas, y más a tope.
            double bow(double d)
            {
                var l = HandView.BowLayout(d, raise: 1.0);
                return toLine(screen(((Vector3)(object)l.LimbUp.First)), screen(l.TipUp), screen(l.TipDown));
            }
            // Más lejos desde §18.26: la curva mide menos en pantalla.
            Comprobar.Expect(bow(0.0), Comprobar.GreaterThan(3L));
            Comprobar.Expect(bow(1.0), Comprobar.GreaterThan(bow(0.0) + 2L));
        });
        Comprobar.Test("el puño del arco no se mueve al tensar", () =>
        {
            var a = HandView.BowLayout(0.0, raise: 1.0);
            var b = HandView.BowLayout(1.0);
            Comprobar.Expect(a.Fist.DistanceTo(b.Fist), 0L);
            Comprobar.Expect(((Vector3)(object)a.LimbUp.First).DistanceTo(((Vector3)(object)b.LimbUp.First)), 0L);
        });
        Comprobar.Test("al empezar a tensar la derecha encaja la flecha en la cuerda", () =>
        {
            double n = HandView.BowNockPart;
            var early = HandView.BowLayout(n * 0.3, raise: 1.0);
            Comprobar.Expect(early.ArrowTail, Comprobar.IsNull);
            // Mientras la trae, la cuerda sigue recta.
            var coming = HandView.BowLayout(n * 0.8, raise: 1.0);
            var mid = (coming.TipUp + coming.TipDown);
            mid.Scale(0.5);
            Comprobar.Expect(coming.Nock.DistanceTo(mid), Comprobar.LessThan(1e-6));
            Comprobar.Expect(coming.ArrowTail, Comprobar.IsNotNull);
            // Encajada: la cuerda en la mano, apenas detrás de la empuñadura.
            var nocked = HandView.BowLayout(n, raise: 1.0);
            Comprobar.Expect(nocked.Hand.DistanceTo(nocked.Nock), Comprobar.LessThan(1e-6));
            Comprobar.Expect(nocked.Hand.DistanceTo(nocked.Fist), Comprobar.LessThan(0.05));
            // Sin flechas no hay nada que encajar: la cuerda sigue recta.
            var empty = HandView.BowLayout(0.6, loaded: false, raise: 1.0);
            Comprobar.Expect(empty.ArrowTail, Comprobar.IsNull);
            var m2 = (empty.TipUp + empty.TipDown);
            m2.Scale(0.5);
            Comprobar.Expect(empty.Nock.DistanceTo(m2), Comprobar.LessThan(1e-6));
        });
        Comprobar.Test("tensado: la mano abajo al centro, la cuerda en V y la flecha a la mira", () =>
        {
            var l = HandView.BowLayout(1.0);
            Comprobar.Expect(l.Hand.DistanceTo(HandView.BowAnchor), Comprobar.LessThan(1e-6));
            Comprobar.Expect(l.Nock.DistanceTo(l.Hand), Comprobar.LessThan(1e-6));
            var hand = screen(l.Hand);
            Comprobar.Expect(hand.X, Comprobar.InInclusiveRange((w / 2L) - 100L, (w / 2L) + 100L));
            Comprobar.Expect(hand.Y, Comprobar.GreaterThan(h * 0.85));
            Comprobar.Expect(l.Hand.Z, Comprobar.LessThan(l.Fist.Z * 0.6));
            // La V: las dos mitades de la cuerda abren un ángulo claro.
            var a = screen(l.TipUp) - hand;
            var b = screen(l.TipDown) - hand;
            double ang = System.Math.Acos(a.Dot(b) / (a.Length * b.Length));
            Comprobar.Expect(ang, Comprobar.GreaterThan((25L * System.Math.PI) / 180L));
        });
        Comprobar.Test("la flecha: de la mano por la empuñadura, la punta hacia la mira", () =>
        {
            foreach (double d in DartList<double>.Of(new double[] { 0.2, 0.5, 1.0 }))
            {
                var l = HandView.BowLayout(d, raise: 1.0);
                var tail = l.ArrowTail;
                var tip2 = l.ArrowTip;
                var dir = (tip2 - tail);
                dir.Normalize();
                // Pasa por la empuñadura, justo arriba del puño.
                var atBow = tail + (dir * ((l.Fist.Z - tail.Z) / dir.Z));
                Comprobar.Expect(atBow.DistanceTo(l.Fist), Comprobar.LessThan(0.025), reason: $"d {D.S(d)}");
                Comprobar.Expect(atBow.Y, Comprobar.GreaterThan(l.Fist.Y), reason: $"d {D.S(d)}");
                // Asoma delante del arco y sube en la pantalla hacia la mira.
                Comprobar.Expect(tip2.Z, Comprobar.GreaterThan(l.Fist.Z), reason: $"d {D.S(d)}");
                Comprobar.Expect(screen(tip2).Y, Comprobar.LessThan(screen(tail).Y), reason: $"d {D.S(d)}");
                Comprobar.Expect(System.Math.Abs((screen(tip2).X - (w / 2L))), Comprobar.LessThan(60L), reason: $"d {D.S(d)}");
            }
            // A tope la punta queda debajo de la mira, cerca.
            var full = HandView.BowLayout(1.0);
            var tip = screen(full.ArrowTip);
            Comprobar.Expect(tip.Y, Comprobar.GreaterThan(h / 2L));
            Comprobar.Expect((tip - cross).Length, Comprobar.LessThan(0.3 * h));
        });
        Comprobar.Test("el tensado arranca rápido y frena al final (easing)", () =>
        {
            double z(double d)
            {
                return HandView.BowLayout(d, raise: 1.0).Hand.Z;
            }
            double n = HandView.BowNockPart;
            double q = (1L - n) / 4L;
            double first = z(n) - z(n + q);
            double last = z(1L - q) - z(1.0);
            Comprobar.Expect(first, Comprobar.GreaterThan(2L * last));
        });
        Comprobar.Test("al soltar: la mano sigue atrás y baja, la cuerda vibra", () =>
        {
            var start = HandView.BowLayout(0.0, release: 1.0);
            Comprobar.Expect(start.Hand.DistanceTo(HandView.BowAnchor), Comprobar.LessThan(1e-6));
            Comprobar.Expect(start.ArrowTail, Comprobar.IsNull);
            var follow = HandView.BowLayout(0.0, release: 0.75);
            Comprobar.Expect(follow.Hand.DistanceTo(HandView.BowFollow), Comprobar.LessThan(1e-6));
            var late = HandView.BowLayout(0.0, release: 0.01);
            Comprobar.Expect(late.Hand.DistanceTo(HandView.BowIdleHand), Comprobar.LessThan(0.01));
            Comprobar.Expect(late.ArrowTail, Comprobar.IsNull);
            var nocks = D.Build(new DartList<double>(), l1_ =>
            {
                foreach (double r in DartList<double>.Of(new double[] { 0.95, 0.85, 0.75 }))
                {
                    l1_.Add(HandView.BowLayout(0.0, release: r).Nock.Z);
                }
            });
            Comprobar.Expect(nocks.ToSet().Length, Comprobar.GreaterThan(1L));
        });
        Comprobar.Test("a tope mucho rato tiembla apenas; al principio, nada", () =>
        {
            Comprobar.Expect(HandView.BowTremor(1.0, 3.0), (0.0, 0.0));
            double most = 0.0;
            for (double t = 0.0; t < 3L; t += 0.05)
            {
                var (x, y) = HandView.BowTremor(4.0, t);
                most = System.Math.Max(most, System.Math.Sqrt(x * x + y * y));
            }
            Comprobar.Expect(most, Comprobar.InInclusiveRange(0.0005, 0.003));
        });
        Comprobar.Test("con otro campo de visión se ve igual (100° en el juego del dueño)", () =>
        {
            double f100 = (h / 2L) / System.Math.Tan((50L * System.Math.PI) / 180L);
            Vector2 screen100(Vector3 p)
            {
                return Vector2.Create((w / 2L) + ((f100 * p.X) / p.Z), (h / 2L) - ((f100 * p.Y) / p.Z));
            }
            foreach (double d in DartList<double>.Of(new double[] { 0.0, 0.5, 1.0 }))
            {
                var l = HandView.BowLayout(d, raise: 1.0);
                var m = HandView.BowForFov(l, (100L * System.Math.PI) / 180L);
                foreach (var it2_ in DartList<(Vector3, Vector3)>.Of(new (Vector3, Vector3)[]
                {
                    (l.Fist, m.Fist),
                    (l.TipUp, m.TipUp),
                    (l.TipDown, m.TipDown),
                }))
                {
                    var a = it2_.Item1;
                    var b = it2_.Item2;
                    Comprobar.Expect((screen(a) - screen100(b)).Length, Comprobar.LessThan(0.5), reason: $"d {D.S(d)}");
                }
                foreach (var p in DartList<Vector3>.Of(new Vector3[] { m.Fist, m.Hand, m.TipUp, m.TipDown, m.Nock }))
                {
                    Comprobar.Expect(p.Z, Comprobar.GreaterThanOrEqualTo(HandView.MinDepth - 1e-5));
                }
            }
        });
    }
}
