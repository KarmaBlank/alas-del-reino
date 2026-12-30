// Traducido de test/features/building/v3_joints_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class V3JointsTestLib
{

    /// <summary>
    /// Paredes apiladas, sin faldón y el hueco sin parpadeo
    /// (`construccion_v3.md` §2.4 y §5).
    /// </summary>
    public static void MainOf()
    {
        const double lv = 0.735;
        long nextId = 1;
        PieceRecord pc(string t, double x, double z, double h = 0.0, double yaw = 0.0)
        {
            return new PieceRecord(id: nextId++, @base: 1L, type: t, x: x, z: z, h: h, yaw: yaw, author: "", born: 0.0);
        }
        double minY(MeshArraysOfMeshArrays m)
        {
            double y = DartDouble.Infinity;
            for (long i = 1; i < m.Positions.Length; i += 3L)
            {
                y = System.Math.Min(y, (double)m.Positions[i]);
            }
            return y;
        }
        Comprobar.Group("uniones", () =>
        {
            Comprobar.Test(("una pared sobre otra: la de abajo sin viga, la de arriba sin " + "solera; las puntas, con su marco"), () =>
            {
                var a = pc(Pieces.Pared, 0.0, 0.0);
                var b = pc(Pieces.Pared, 0.0, 0.0, h: lv);
                var c = pc(Pieces.Pared, 0.0, 0.0, h: 2L * lv, yaw: System.Math.PI);
                var j = WallJoints.Of(DartList<PieceRecord>.Of(new PieceRecord[] { a, b, c }));
                Comprobar.Expect(j.Get(a.Id), WallJoints.Above);
                Comprobar.Expect(j.Get(b.Id), WallJoints.Above | WallJoints.Below);
                // Girada 180° es el mismo borde.
                Comprobar.Expect(j.Get(c.Id), WallJoints.Below);
            });
            Comprobar.Test("al lado, más arriba o en otro borde no es unión", () =>
            {
                var a = pc(Pieces.Pared, 0.0, 0.0);
                var side = pc(Pieces.Pared, 0.7, 0.0, h: lv);
                var cross = pc(Pieces.Pared, 0.0, 0.0, h: lv, yaw: System.Math.PI / 2L);
                var high = pc(Pieces.Pared, 0.0, 0.0, h: 2L * lv);
                var fence = pc(Pieces.Cerca, 0.0, 0.0, h: lv);
                Comprobar.Expect(WallJoints.Of(DartList<PieceRecord>.Of(new PieceRecord[] { a, side, cross, high, fence })), Comprobar.IsEmpty);
            });
            Comprobar.Test(("cuenta cualquier pared encima (piedra, ventana); la media pared " + "mide medio nivel"), () =>
            {
                var a = pc(Pieces.Pared, 0.0, 0.0);
                var stone = pc(Pieces.ParedPiedra, 0.0, 0.0, h: lv);
                var half = pc(Pieces.MediaPared, 1.4, 0.0);
                var onHalf = pc(Pieces.Ventana, 1.4, 0.0, h: lv / 2L);
                var j = WallJoints.Of(DartList<PieceRecord>.Of(new PieceRecord[] { a, stone, half, onHalf }));
                Comprobar.Expect(j.Get(a.Id), WallJoints.Above);
                // La de piedra no tiene marco: no está en la lista.
                Comprobar.Expect(j.ContainsKey(stone.Id), Comprobar.IsFalse);
                Comprobar.Expect(j.Get(half.Id), WallJoints.Above);
                Comprobar.Expect(j.Get(onHalf.Id), WallJoints.Below);
            });
            Comprobar.Test("la malla de la pared apilada pierde la viga y la solera", () =>
            {
                long n(long joints)
                {
                    return PieceMeshes.Model(Pieces.Pared, joints: joints).VertexCount;
                }
                long solo = n(0L);
                long up = n(WallJoints.Above);
                long down = n(WallJoints.Below);
                long mid = n(WallJoints.Above | WallJoints.Below);
                // Cada caja (viga o solera) son sus vértices menos.
                Comprobar.Expect(up, Comprobar.LessThan(solo));
                Comprobar.Expect(down, Comprobar.LessThan(solo));
                Comprobar.Expect(mid, solo - (solo - up) - (solo - down));
                // La de arriba no tiene nada más alto que sus tablas y postes, ni la
                // de abajo nada bajo su pie.
                Comprobar.Expect(minY(PieceMeshes.Model(Pieces.Pared, joints: WallJoints.Below)), Comprobar.GreaterThan(-0.005));
            });
            Comprobar.Test("la malla unida usa la pared con su unión (y con huecos también)", () =>
            {
                float[] at(double h)
                {
                    return DartTyped.Float32ListFromList((D.Also(Matrix4.Identity(), o1_ => { o1_.SetTranslationRaw(0.0, h, 0.0); })).Storage);
                }
                var plain = ObraMeshes.Fuse(DartList<FusePart>.Of(new FusePart[] { new FusePart(Pieces.Pared, 0L, at(0.0)) }));
                var joined = ObraMeshes.Fuse(DartList<FusePart>.Of(new FusePart[] { new FusePart(Pieces.Pared, 0L, at(0.0), joints: WallJoints.Above) }));
                var want = WallHoleMeshes.Build(Pieces.Pared, 0L, joints: WallJoints.Above);
                Comprobar.Expect(joined.PlainNear.VertexCount, want.VertexCount);
                Comprobar.Expect(joined.PlainNear.VertexCount, Comprobar.IsNot(plain.PlainNear.VertexCount));
                // De lejos también la suya (como una variante de hueco).
                Comprobar.Expect(joined.PlainFar.VertexCount, want.VertexCount);
                long hole = WallHoles.Bit(1L, 1L);
                var holed = ObraMeshes.Fuse(DartList<FusePart>.Of(new FusePart[] { new FusePart(Pieces.Pared, hole, at(0.0), joints: WallJoints.Below) }));
                Comprobar.Expect(holed.PlainNear.VertexCount, WallHoleMeshes.Build(Pieces.Pared, hole, joints: WallJoints.Below).VertexCount);
                // Una pieza sin marco ignora la unión.
                var stone = ObraMeshes.Fuse(DartList<FusePart>.Of(new FusePart[]
                {
                    new FusePart(Pieces.ParedPiedra, 0L, at(0.0), joints: WallJoints.Above),
                }));
                Comprobar.Expect(stone.StoneNear.VertexCount, PieceMeshes.Build(Pieces.ParedPiedra).VertexCount);
            });
        });
        Comprobar.Group("sin faldón", () =>
        {
            Comprobar.Test("ninguna pared, ventana ni puerta baja de su pie", () =>
            {
                var ids = D.Build(new DartSet<string>(), l2_ =>
                {
                    l2_.AddAll(WallHoles.Holeable);
                    l2_.AddAll(Pieces.Frames.Keys);
                    l2_.Add(Pieces.Ventana);
                    l2_.Add(Pieces.Puerta);
                    l2_.Add(Pieces.Hastial);
                    l2_.Add(Pieces.HastialLadrillo);
                    l2_.Add(Pieces.HastialTroncos);
                    l2_.Add(Pieces.HastialSillar);
                    l2_.Add(Pieces.HastialAdobe);
                    l2_.Add(Pieces.VentanaSillar);
                    l2_.Add(Pieces.VentanaLadrillo);
                    l2_.Add(Pieces.VentanaRedonda);
                    l2_.Add(Pieces.PuertaRedonda);
                    l2_.Add(Pieces.Arco);
                });
                foreach (var id in ids)
                {
                    // Antes −0,15 (el faldón); los troncos redondos asoman 6 mm.
                    Comprobar.Expect(minY(PieceMeshes.Model(id)), Comprobar.GreaterThan(-0.02), reason: id);
                }
                // Los pisos sí conservan el suyo (no es este pedido).
                Comprobar.Expect(minY(PieceMeshes.Model(Pieces.Suelo)), Comprobar.LessThan(-0.1));
            });
            Comprobar.Test(("casa de dos pisos sin entrepiso: la pared sobre la puerta no tapa " + "el vano hasta el suelo"), () =>
            {
                var @base = new BuildBase(1L, Vector3.Create(0.0, 12500.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "");
                var f = @base.Frame;
                var door = pc(Pieces.Puerta, 0.0, 0.0);
                var pieces = DartList<PieceRecord>.Of(new PieceRecord[]
                {
                    door,
                    pc(Pieces.Pared, 0.0, 0.0, h: lv),
                    pc(Pieces.Pared, 0.7, 0.0),
                    pc(Pieces.Pared, 0.7, 0.0, h: lv),
                    pc(Pieces.Pared, -0.7, 0.0),
                    pc(Pieces.Pared, -0.7, 0.0, h: lv),
                });
                var solids = new SceneryObstacles();
                solids.Put("obra", PieceRecords.Solids(@base, pieces, open: DartSet<long>.Of(new long[] { door.Id }), groundAt: (double x, double z) => 0.0));
                // En medio del vano, a la altura del pecho y a la de las rodillas.
                foreach (double y in DartList<double>.Of(new double[] { 0.2, 0.5 }))
                {
                    Comprobar.Expect(solids.Push(f.ToWorld(0.0, 0.0, y), 0.08), Comprobar.IsNull, reason: $"a {D.S(y)} u");
                }
                // La pared alta sigue chocando donde está.
                Comprobar.Expect(solids.Push(f.ToWorld(0.0, 0.0, lv + 0.4), 0.08), Comprobar.IsNotNull);
            });
        });
        Comprobar.Group("hueco sin parpadeo", () =>
        {
            Comprobar.Test(("la versión de antes queda en la malla unida hasta que llega la " + "nueva"), () =>
            {
                Comprobar.Expect(FuseSwap.Of(baked: true, older: false, bakeable: true), FuseShow.Fused);
                // X: otra máscara, la de antes en la malla unida: nada suelto.
                Comprobar.Expect(FuseSwap.Of(baked: false, older: true, bakeable: true), FuseShow.WaitFused);
                // Recién puesta (nunca horneada): suelta.
                Comprobar.Expect(FuseSwap.Of(baked: false, older: false, bakeable: true), FuseShow.Loose);
                // Elegida, animada o yéndose: suelta aunque esté horneada.
                Comprobar.Expect(FuseSwap.Of(baked: true, older: false, bakeable: false), FuseShow.Loose);
                Comprobar.Expect(FuseSwap.Of(baked: false, older: true, bakeable: false), FuseShow.Loose);
            });
        });
    }
}
