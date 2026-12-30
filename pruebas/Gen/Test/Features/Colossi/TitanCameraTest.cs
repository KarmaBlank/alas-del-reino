// Traducido de test/features/colossi/titan_camera_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;

public static partial class TitanCameraTestLib
{
    public const double _r = 12500.0;

    /// <summary>
    /// La cámara contra el caparazón de un titán (`colosales.md` §9.1; pedido
    /// del dueño, 2026-12-13: «al bajarme del lomo la cámara atraviesa el
    /// cuerpo y se ve por dentro»). Abajo del lomo no había nada sólido para
    /// la cámara arriba del borde: el lomo solo es suelo mientras vas encima.
    /// </summary>
    public static void MainOf()
    {
        foreach (var kind in DartList<ColossusKind>.Of(new ColossusKind[]
        {
            ColossusKind.Tortuga,
            ColossusKind.Duna,
            ColossusKind.Cresta,
        }))
        {
            Comprobar.Test($"{kind.Label}: la cámara no entra en el caparazón", () =>
            {
                var from = Vector3.Create(0.0, 1.0, 0.0);
                var to = Vector3.Create(System.Math.Sin(3000L / TitanCameraTestLib._r), System.Math.Cos(3000L / TitanCameraTestLib._r), 0.0);
                var w = new ColossusWalker(ColossusPlan.SkyLine(from, to, TitanCameraTestLib._r), (Vector3 _1) => TitanCameraTestLib._r, scale: kind.Scale);
                var col = new ColossusCollider(kind);
                for (long t = 0; t < 30L * 10L; t++)
                {
                    w.Update((double)1L / 30L);
                }
                col.Update(w);
                var pose = col.Pose;
                double s = kind.Scale;
                // Adentro: bajo el lomo y sobre el vientre, en varios puntos.
                foreach (var it1_ in DartList<(double, double)>.Unmodifiable(new (double, double)[] { (0.0, 0.0), (0.6, 0.2), (-0.3, -0.7) }))
                {
                    double u = it1_.Item1;
                    double v = it1_.Item2;
                    double x = u * kind.ShellW * s;
                    double z = v * kind.ShellL * s;
                    double top = kind.ShellTop(x / s, z / s).Value * s;
                    Comprobar.Expect(col.InsideShell(pose.ToWorld(Vector3.Create(x, top - 3L, z))), Comprobar.IsTrue);
                    Comprobar.Expect(col.InsideShell(pose.ToWorld(Vector3.Create(x, kind.RimY * s, z))), Comprobar.IsTrue);
                    // Parado en el lomo, los ojos quedan afuera.
                    Comprobar.Expect(col.InsideShell(pose.ToWorld(Vector3.Create(x, top + 0.6, z))), Comprobar.IsFalse);
                }
                // Afuera del borde y bajo el vientre (entre las patas): libre.
                Comprobar.Expect(col.InsideShell(pose.ToWorld(Vector3.Create(kind.ShellW * s * 1.05, 40.0, 0.0))), Comprobar.IsFalse);
                Comprobar.Expect(col.InsideShell(pose.ToWorld(Vector3.Create(0.0, 5.0, 0.0))), Comprobar.IsFalse);
                // Recién bajado por un costado: el viajero al pie de la pared, la
                // cámara de 3.ª persona a 6 u por detrás, metida en el caparazón.
                double side = kind.ShellW * s;
                var pivot = pose.ToWorld(Vector3.Create(side * 1.02, kind.RimY * s, 0.0));
                var eye = pose.ToWorld(Vector3.Create(side * 1.02 - 6L, kind.RimY * s + 2L, 0.0));
                Comprobar.Expect(col.InsideShell(eye), Comprobar.IsTrue, reason: "la prueba no la mete");
                double k = CameraClearance.ReachFine(pivot, eye, col.InsideShell);
                Comprobar.Expect(k, Comprobar.LessThan(1L));
                var shown = pivot + ((eye - pivot) * k);
                Comprobar.Expect(col.InsideShell(shown), Comprobar.IsFalse);
                // Y no se pega a la cara del viajero de más: queda algo de brazo si
                // el borde está lejos.
                Comprobar.Expect(k, Comprobar.GreaterThanOrEqualTo(0L));
            });
        }
    }
}
