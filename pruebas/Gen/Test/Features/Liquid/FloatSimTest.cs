// Traducido de test/features/liquid/float_sim_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Liquid;


/// <summary>
/// Agua de juguete: superficie a radio 101 y fondo a 100 mientras x &lt;
/// [shore]; corriente [flow] (u/s) hacia +x.
/// </summary>
public partial class Water : FloatWater
{
    public double Shore;
    public double Flow;
    public bool Dry = false;

    public Water(double shore = 1000000000.0, double flow = 0.0)
    {
        this.Shore = shore;
        this.Flow = flow;
    }

    public double? Surface(Vector3 d)
    {
        return (Dry || d.X * 101L >= Shore) ? (double?)(null) : (double?)(101.0);
    }

    public double Floor(Vector3 d)
    {
        return 100.0;
    }

    public Vector3 Current(Vector3 p)
    {
        if (Flow == 0)
        {
            return new Vector3(default(Vector3.CtorZero));
        }
        var up = p.Normalized();
        var x = Vector3.Create(1.0, 0.0, 0.0);
        x.AddScaled(up, -up.X);
        return x.Normalized() * Flow;
    }
}
public static partial class FloatSimTestLib
{

    public static Vector3 _at(double x)
    {
        return Vector3.Create(x, 0.0, 101.0).Normalized() * 101.0;
    }

    public static void MainOf()
    {
        Comprobar.Test("la madera flota y la corriente la lleva", () =>
        {
            var w = new Water(flow: 1.0);
            var b = new FloatBody(1L, FloatSimTestLib._at(0.0), floats: true);
            for (long k = 0; k < 30; k++)
            {
                Comprobar.Expect(FloatRules.Step(b, w), Comprobar.IsTrue);
            }
            // 3 s a ~1 u/s (arranca despacio).
            Comprobar.Expect(b.Position.X, Comprobar.InInclusiveRange(1.8, 3.0));
            Comprobar.Expect(b.Position.Length, Comprobar.CloseTo(101L - FloatRules.Draft, 1e-4));
        });
        Comprobar.Test("en agua quieta no se va: solo se mece", () =>
        {
            var b = new FloatBody(2L, FloatSimTestLib._at(0.0), floats: true);
            b.Velocity = Vector3.Create(0.5, 0.0, 0.0);
            var w = new Water();
            for (long k = 0; k < 40; k++)
            {
                FloatRules.Step(b, w);
            }
            Comprobar.Expect(b.Velocity.Length, Comprobar.LessThan(0.01));
            Comprobar.Expect(b.Position.X, Comprobar.LessThan(0.3));
            Comprobar.Expect(System.Math.Abs(FloatRules.Bob(2L, 0.3)), Comprobar.LessThanOrEqualTo(FloatRules.BobHeight));
            Comprobar.Expect(FloatRules.Bob(2L, 0.3), Comprobar.IsNot(FloatRules.Bob(3L, 0.3)));
        });
        Comprobar.Test("la piedra se hunde hasta el fondo y la corriente no la mueve", () =>
        {
            var w = new Water(flow: 1.0);
            var b = new FloatBody(3L, FloatSimTestLib._at(0.0), floats: false);
            for (long k = 0; k < 60; k++)
            {
                FloatRules.Step(b, w);
            }
            Comprobar.Expect(b.Resting, Comprobar.IsTrue);
            Comprobar.Expect(b.Position.Length, Comprobar.CloseTo(100L, 1e-6));
            Comprobar.Expect(b.Position.X, Comprobar.CloseTo(0L, 1e-9));
        });
        Comprobar.Test("la orilla lo frena y sin agua vuelve a caer como suelto", () =>
        {
            var w = new Water(flow: 1.5, shore: 1.0);
            var b = new FloatBody(4L, FloatSimTestLib._at(0.0), floats: true);
            for (long k = 0; k < 40; k++)
            {
                Comprobar.Expect(FloatRules.Step(b, w), Comprobar.IsTrue);
            }
            Comprobar.Expect(b.Position.X, Comprobar.LessThan(1L));
            w.Dry = true;
            Comprobar.Expect(FloatRules.Step(b, w), Comprobar.IsFalse);
        });
        Comprobar.Test("qué flota y qué se hunde", () =>
        {
            foreach (var i in DartList<string>.Of(new string[] { "madera", "palo", "hoja", "baya", "pluma", "flecha" }))
            {
                Comprobar.Expect(FloatRules.Floats(i), Comprobar.IsTrue, reason: i);
            }
            foreach (var i in DartList<string>.Of(new string[] { "piedra", "pedernal", "espada", "hacha_piedra" }))
            {
                Comprobar.Expect(FloatRules.Floats(i), Comprobar.IsFalse, reason: i);
            }
        });
        Comprobar.Test("determinista y se guarda", () =>
        {
            FloatBody run()
            {
                var b = new FloatBody(5L, FloatSimTestLib._at(0.0), floats: true);
                var w = new Water(flow: 0.8);
                for (long k = 0; k < 25; k++)
                {
                    FloatRules.Step(b, w);
                }
                return b;
            }
            var a = run();
            var c = run();
            Comprobar.Expect(a.Position, c.Position);
            var back = FloatBody.FromJson(a.ToJson());
            Comprobar.Expect(back.Position, a.Position);
            Comprobar.Expect(back.Velocity, a.Velocity);
            Comprobar.Expect(back.Floats, Comprobar.IsTrue);
        });
    }
}
