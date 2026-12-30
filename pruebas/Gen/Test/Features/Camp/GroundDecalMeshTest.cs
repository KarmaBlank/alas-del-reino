// Traducido de test/features/camp/ground_decal_mesh_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Camp;

public static partial class GroundDecalMeshTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("la caída es suave y llega a 0 en el borde, sin escalón", () =>
        {
            Comprobar.Expect(GroundDecalMesh.Falloff(0.0), 1L);
            Comprobar.Expect(GroundDecalMesh.Falloff(1.0), 0L);
            Comprobar.Expect(GroundDecalMesh.Falloff(1.2), 0L);
            double prev = 1.0;
            for (long i = 1; i <= 20; i++)
            {
                double v = GroundDecalMesh.Falloff((double)i / 20);
                Comprobar.Expect(v, Comprobar.LessThanOrEqualTo(prev));
                // Sin saltos grandes entre muestras vecinas.
                Comprobar.Expect(prev - v, Comprobar.LessThan(0.2));
                prev = v;
            }
        });
        Comprobar.Test("cada vértice queda pegado al suelo aunque haya lomas", () =>
        {
            const double @base = 100.0;
            // Un suelo con lomas: el radio cambia con la dirección.
            double surface(Vector3 d)
            {
                return @base + 0.3 * System.Math.Sin(d.X * 40L) + 0.2 * d.Z;
            }
            var center = Vector3.Create(0.0, @base, 0.0);
            (DartList<double> Col, DartList<long> Idx, DartList<double> Pos) m = GroundDecalMesh.Build(center: center, up: Vector3.Create(0.0, 1.0, 0.0), major: Vector3.Create(1.0, 0.0, 0.0), rMajor: 1.4, rMinor: 1.4, surface: surface, lift: 0.02);
            for (long i = 0; i < m.Pos.Length; i += 3L)
            {
                var p = Vector3.Create(m.Pos[i], m.Pos[i + 1], m.Pos[i + 2]) + center;
                double want = surface(p.Normalized()) + 0.02;
                Comprobar.Expect(p.Length, Comprobar.CloseTo(want, 1e-4));
                // vector_math va en float32
            }
            // Centro opaco, borde transparente.
            Comprobar.Expect(m.Col[3], 1L);
            Comprobar.Expect(D.R(m.Col.Last), 0L);
        });
        Comprobar.Test("elipse: el eje mayor va hacia donde se pide", () =>
        {
            var center = Vector3.Create(0.0, 50.0, 0.0);
            (DartList<double> Col, DartList<long> Idx, DartList<double> Pos) m = GroundDecalMesh.Build(center: center, up: Vector3.Create(0.0, 1.0, 0.0), major: Vector3.Create(0.0, 0.0, 1.0), rMajor: 0.3, rMinor: 0.1, surface: (Vector3 _1) => 50.0, rings: 2L, segments: 4L);
            double maxZ = 0.0;
            double maxX = 0.0;
            for (long i = 0; i < m.Pos.Length; i += 3L)
            {
                maxX = System.Math.Max(maxX, System.Math.Abs(m.Pos[i]));
                maxZ = System.Math.Max(maxZ, System.Math.Abs(m.Pos[i + 2]));
            }
            Comprobar.Expect(maxZ, Comprobar.CloseTo(0.3, 0.01));
            Comprobar.Expect(maxX, Comprobar.CloseTo(0.1, 0.01));
        });
    }
}
