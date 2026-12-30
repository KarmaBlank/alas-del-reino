// Traducido de test/features/camp/scenery_logs_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Camp;

public static partial class SceneryLogsTestLib
{

    /// <summary>
    /// El tronco y el tocón genéricos van con el material de la escenografía
    /// (`recursos.md` §5.11.5): corteza con su marca, tapas de madera recién cortada (§5.11.6) y un
    /// registro que se ve de cerca (sin fundido de entrada).
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("lados de corteza y tapas de madera lisa, normales unitarias", () =>
        {
            var m = SceneryLogsLib.LogMesh();
            long bark = 0;
            long plain = 0;
            for (long i = 0; i < m.VertexCount; i++)
            {
                double mark = (double)m.Colors[i * 4 + 3];
                if (System.Math.Abs((mark - SurfaceMark.Bark)) < 1e-4)
                {
                    bark++;
                }
                if (System.Math.Abs((mark - SurfaceMark.CutWood)) < 1e-4)
                {
                    plain++;
                }
                Comprobar.Expect(m.Normal(i).Length, Comprobar.CloseTo(1L, 1e-5));
                var p = m.Position(i);
                Comprobar.Expect(System.Math.Abs(p.Y), Comprobar.LessThanOrEqualTo(0.5 + 1e-6));
                Comprobar.Expect(p.X * p.X + p.Z * p.Z, Comprobar.LessThanOrEqualTo(1L + 1e-5));
            }
            Comprobar.Expect(bark, 7L * 4L);
            Comprobar.Expect(plain, 2L * (1L + 2L * 7L));
            Comprobar.Expect(m.TriangleCount, 7L * 2L + 2L * 7L);
        });
        Comprobar.Test("el registro: su matriz, sin fundido de entrada, tono del quemado", () =>
        {
            var mat = Matrix4.Compose(Vector3.Create(1.0, 2.0, 3.0), Quaternion.Identity(), Vector3.Create(0.2, 3.0, 0.2));
            float[] r = SceneryLogsLib.LogRecordOf(mat, tone: Vector3.Create(0.5, 0.4, 0.3));
            Comprobar.Expect(r.Length, SceneryRecordsLib.RecordStride);
            for (long i = 0; i < 16; i++)
            {
                Comprobar.Expect((double)r[i], Comprobar.CloseTo((double)mat.Storage[i], 1e-6));
            }
            Comprobar.Expect((double)r[16], Comprobar.LessThan(-1000L));
            // nació «desde siempre»
            Comprobar.Expect((double)r[17], Comprobar.GreaterThan(100L));
            // se ve hasta lejos
            Comprobar.Expect((double)r[18], Comprobar.GreaterThan((double)r[17]));
            Comprobar.Expect(DartList<double>.Of(new double[] { (double)r[20], (double)r[21], (double)r[22] }), DartList<Matcher>.Of(new Matcher[]
            {
                Comprobar.CloseTo(0.5, 1e-6),
                Comprobar.CloseTo(0.4, 1e-6),
                Comprobar.CloseTo(0.3, 1e-6),
            }));
            Comprobar.Expect((double)r[27], 0L);
            // no se mece
            Comprobar.Expect(SceneryRecordsLib.PrototypeOf(r, 0L), 0L);
        });
    }
}
