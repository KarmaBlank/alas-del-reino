// Traducido de test/features/combat/practice_prop_meshes_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class PracticePropMeshesTestLib
{

    /// <summary>
    /// Cuántas caras miran hacia adentro de [center] (con la luz y el recorte
    /// de caras de atrás se verían negras o no se verían).
    /// </summary>
    public static long Inward(MeshArrays m, System.Func<Vector3, Vector3> center)
    {
        float[] p = m.Positions;
        float[] n = m.Normals;
        long bad = 0;
        for (long k = 0; k < p.Length; k += 9L)
        {
            var c = Vector3.Create(((double)p[k] + (double)p[k + 3] + (double)p[k + 6]) / 3L, ((double)p[k + 1] + (double)p[k + 4] + (double)p[k + 7]) / 3L, ((double)p[k + 2] + (double)p[k + 5] + (double)p[k + 8]) / 3L);
            var normal = Vector3.Create((double)n[k], (double)n[k + 1], (double)n[k + 2]);
            if ((c - center(c)).Dot(normal) < (-1e-9))
            {
                bad++;
            }
        }
        return bad;
    }

    public static void MainOf()
    {
        Comprobar.Test("caja, cilindro y esfera con las caras hacia afuera (§2)", () =>
        {
            var box = new MeshArrays();
            PracticePropMeshes.Box(box, Vector3.Create(1.0, 2.0, 3.0), Vector3.Create(0.4, 0.2, 0.6), Vector3.Create(1.0, 1.0, 1.0));
            Comprobar.Expect(PracticePropMeshesTestLib.Inward(box, (Vector3 _1) => Vector3.Create(1.0, 2.0, 3.0)), 0L);
            foreach (var axis in DartList<Vector3>.Of(new Vector3[] { Vector3.Create(0.0, 1.0, 0.0), Vector3.Create(0.0, 0.0, 1.0) }))
            {
                var cyl = new MeshArrays();
                PracticePropMeshes.Cylinder(cyl, new Vector3(default(Vector3.CtorZero)), axis, 0.3, 0.1, 0.12, 8L, Vector3.Create(1.0, 1.0, 1.0));
                // Afuera del eje en los lados; las tapas, afuera del centro.
                Comprobar.Expect(PracticePropMeshesTestLib.Inward(cyl, (Vector3 _1) => new Vector3(default(Vector3.CtorZero))), 0L);
            }
            var ball = new MeshArrays();
            PracticePropMeshes.Ball(ball, Vector3.Create(0.0, 1.0, 0.0), 0.1, Vector3.Create(1.0, 1.0, 1.0));
            Comprobar.Expect(PracticePropMeshesTestLib.Inward(ball, (Vector3 _1) => Vector3.Create(0.0, 1.0, 0.0)), 0L);
        });
        Comprobar.Test("cada pieza del claro es una sola malla con algo adentro", () =>
        {
            foreach (var m in DartList<MeshArrays>.Of(new MeshArrays[]
            {
                PracticePropMeshes.Sack(sackAt: 0.36),
                PracticePropMeshes.Sack(sackAt: 0.36, band: true, cross: false),
                PracticePropMeshes.Arm(0.55),
                PracticePropMeshes.Target(radius: 0.3, y: 0.4),
                PracticePropMeshes.Rack(),
                PracticePropMeshes.BannerPole(3.2),
            }))
            {
                Comprobar.Expect(m.TriangleCount, Comprobar.GreaterThan(10L));
            }
        });
        Comprobar.Test("la flecha (§18.17): punta en el origen, hacia −Z, del largo justo", () =>
        {
            var m = ArrowMesh.Build();
            var b = m.Bounds;
            Comprobar.Expect(b.Max.Z, Comprobar.CloseTo(0L, 1e-9));
            Comprobar.Expect(b.Min.Z, Comprobar.CloseTo(-ArrowMesh.Length, 0.01));
            Comprobar.Expect(b.Max.X - b.Min.X, Comprobar.LessThan(0.04));
            // El astil, hacia afuera de su eje.
            Comprobar.Expect(PracticePropMeshesTestLib.Inward(m, (Vector3 p) => Vector3.Create(0.0, 0.0, p.Z)), Comprobar.LessThan(D.DivInt(m.TriangleCount, 2)));
            var small = ArrowMesh.Build(scale: 0.45).Bounds;
            Comprobar.Expect(small.Min.Z, Comprobar.CloseTo((-ArrowMesh.Length) * 0.45, 0.01));
        });
    }
}
