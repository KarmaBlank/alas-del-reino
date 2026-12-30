// Traducido de test/features/scenery/tree_cut_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class TreeCutTestLib
{

    /// <summary>La tala en la misma malla (`recursos.md` §5.11).</summary>
    public static void MainOf()
    {
        // La malla de la variante al marco derecho, como en el juego (escala 1,3
        // y algo girada).
        MeshArraysOfMeshArrays upright(PlantVariant v)
        {
            var lin = Matrix3.RotationY(0.7);
            lin.Scale(1.3);
            return TreeCutter.UprightTree(v.Lod0, lin, Matrix3.Identity());
        }
        var trees = D.Build(new DartList<PlantVariant>(), l1_ =>
        {
            foreach (var k in PlantKind.Values)
            {
                if (k.IsTree)
                {
                    for (long v = 0; v < 2; v++)
                    {
                        l1_.Add(PlantGeneratorLib.BuildPlant(k, 42L, v));
                    }
                }
            }
        });
        Comprobar.Test("la sombra de una pieza la da la madera metida hacia adentro", () =>
        {
            // Rayas negras al hachar (2026-12-17): la pieza daba sombra con la
            // misma superficie que se ve y el tronco se tapaba a sí mismo.
            var m = upright(((PlantVariant)(object)trees.First));
            var s = MeshArraysLib2.ShadowInset(m, by: 0.025);
            long wood = 0;
            long leaves = 0;
            for (long i = 0; i < m.VertexCount; i++)
            {
                double a = (double)m.Colors[i * 4 + 3];
                var moved = m.Position(i) - s.Position(i);
                var n = m.Normal(i);
                if (a < 0.45 && n.Length > 1e-6)
                {
                    wood++;
                    // Hacia adentro: contra la normal, 0,025.
                    Comprobar.Expect(moved.Length, Comprobar.CloseTo(0.025, 1e-5));
                    Comprobar.Expect(moved.Normalized().Dot(n.Normalized()), Comprobar.CloseTo(1L, 1e-4));
                }
                else if (a > 0.8 && a < 0.97)
                {
                    leaves++;
                    Comprobar.Expect(moved.Length, Comprobar.LessThan(1e-9));
                }
            }
            Comprobar.Expect(wood, Comprobar.GreaterThan(50L));
            Comprobar.Expect(leaves, Comprobar.GreaterThan(50L));
            Comprobar.Expect(s.Indices, m.Indices);
        });
        Comprobar.Test("pino cortado arriba de su primer piso: el piso se va con el tronco", () =>
        {
            var v = trees.FirstWhere((PlantVariant t) => t.Kind == PlantKind.Pine);
            var m = upright(v);
            // La hoja más baja y el corte apenas arriba de ella.
            double low = DartDouble.Infinity;
            long leafTris = 0;
            for (long t = 0; t < m.Indices.Length; t += 3L)
            {
                double a = (double)m.Colors[(long)m.Indices[t] * 4 + 3];
                if (a <= 0.8 || a >= 0.97)
                {
                    continue;
                }
                leafTris++;
                for (long k = 0; k < 3; k++)
                {
                    low = System.Math.Min(low, m.Position((long)m.Indices[t + k]).Y);
                }
            }
            double y = low + 0.15;
            double r = v.TrunkRadius * 1.3;
            var trunk = new TreeTrunk(m);
            (MeshArraysOfMeshArrays Leaves, MeshArraysOfMeshArrays Stump, MeshArraysOfMeshArrays Wood) parts = trunk.Fell(DartList<TreeNotch>.Of(new TreeNotch[]
            {
                trunk.Bite(y, r, D.Also(Vector3.Create(1.0, 0.0, 0.3), o2_ => { o2_.Normalize(); }), 1.0),
            }), y);
            for (long i = 0; i < parts.Stump.VertexCount; i++)
            {
                double a = (double)parts.Stump.Colors[i * 4 + 3];
                Comprobar.Expect(a > 0.8 && a < 0.97, Comprobar.IsFalse, reason: "hoja en el tocón");
            }
            // Y hay hojas debajo del corte, en la copa.
            long below = 0;
            for (long i = 0; i < parts.Leaves.VertexCount; i++)
            {
                if (parts.Leaves.Position(i).Y < y - 1e-3)
                {
                    below++;
                }
            }
            Comprobar.Expect(leafTris, Comprobar.GreaterThan(0L));
            Comprobar.Expect(below, Comprobar.GreaterThan(0L));
        });
        bool isCut(MeshArraysOfMeshArrays m, long i)
        {
            return System.Math.Abs(((double)m.Colors[i * 4 + 3] - SurfaceMark.CutWood)) < 1e-4;
        }
        foreach (var v in trees)
        {
            Comprobar.Group($"{v.Kind.EnumName} {trees.IndexOf(v)}", () =>
            {
                var m = upright(v);
                double r = v.TrunkRadius * 1.3;
                const double y = 0.15;
                var trunk = new TreeTrunk(m);
                var side = Vector3.Create(1.0, 0.0, 0.3);
                side.Normalize();
                var notch = trunk.Bite(y, r, side, 0.8);
                Comprobar.Test("la mordida se lleva la madera de donde entró el filo", () =>
                {
                    var cut = trunk.Carve(DartList<TreeNotch>.Of(new TreeNotch[] { notch }));
                    long caps = 0;
                    for (long i = 0; i < cut.VertexCount; i++)
                    {
                        if ((double)cut.Colors[i * 4 + 3] >= 0.45 && (!isCut(cut, i)))
                        {
                            continue;
                        }
                        // Ni corteza ni madera adentro de lo quitado.
                        Comprobar.Expect(notch.Removes(cut.Position(i), 1e-4), Comprobar.IsFalse);
                        if (!isCut(cut, i))
                        {
                            continue;
                        }
                        caps++;
                        // Madera clara y tibia: la más oscura, en el fondo de la cara de
                        // arriba, es la madera × 0,74 × 0,58 (§5.11.6).
                        var rgb = Vector3.Create((double)cut.Colors[i * 4], (double)cut.Colors[i * 4 + 1], (double)cut.Colors[i * 4 + 2]);
                        Comprobar.Expect(rgb.X, Comprobar.GreaterThan(0.38));
                        Comprobar.Expect(rgb.X, Comprobar.GreaterThan(rgb.Y));
                        Comprobar.Expect(rgb.Y, Comprobar.GreaterThan(rgb.Z));
                        // Y pegada a la mordida: nada sale de ella.
                        Comprobar.Expect(notch.Removes(cut.Position(i), -1e-3), Comprobar.IsTrue);
                    }
                    Comprobar.Expect(caps, Comprobar.GreaterThanOrEqualTo(6L));
                    Comprobar.Expect(cut.TriangleCount, Comprobar.GreaterThan(m.TriangleCount * 0.95));
                });
                // §5.11.6: la V se lee por sus tonos aun en la sombra: la cara de
                // arriba (mira al suelo) más oscura que la de abajo, y las dos se
                // oscurecen hacia la arista del fondo hasta el borde.
                Comprobar.Test("la V se lee por sus tonos", () =>
                {
                    var far = notch.Entry;
                    var crease = notch.Apex;
                    Comprobar.Expect(notch.Tone(0L, far) / notch.Tone(1L, far), Comprobar.CloseTo(TreeCutter.UpperTone, 1e-9));
                    Comprobar.Expect(notch.Tone(2L, far), Comprobar.InExclusiveRange(notch.Tone(0L, far), notch.Tone(1L, far)));
                    Comprobar.Expect(notch.Tone(1L, far) / notch.Tone(1L, crease), Comprobar.GreaterThan(1.4));
                    // Y así sale en la malla: la cara de arriba más oscura.
                    var cut = trunk.Carve(DartList<TreeNotch>.Of(new TreeNotch[] { notch }));
                    var lum = new DartMap<bool, DartList<double>> { { true, new DartList<double>() }, { false, new DartList<double>() } };
                    for (long i = 0; i < cut.VertexCount; i++)
                    {
                        if (!isCut(cut, i))
                        {
                            continue;
                        }
                        double ny = cut.Normal(i).Y;
                        if (System.Math.Abs(ny) < 0.3)
                        {
                            continue;
                        }
                        lum[ny < 0L].Add((double)cut.Colors[i * 4]);
                    }
                    Comprobar.Expect(lum[true].Reduce(System.Math.Max), Comprobar.LessThan(lum[false].Reduce(System.Math.Max) * 0.9));
                });
                Comprobar.Test("al caer se parte a la altura del corte: tocón, madera y hojas", () =>
                {
                    (MeshArraysOfMeshArrays Leaves, MeshArraysOfMeshArrays Stump, MeshArraysOfMeshArrays Wood) parts = trunk.Fell(DartList<TreeNotch>.Of(new TreeNotch[] { notch }), y);
                    for (long i = 0; i < parts.Stump.VertexCount; i++)
                    {
                        Comprobar.Expect(parts.Stump.Position(i).Y, Comprobar.LessThan(y + 1e-4));
                        // Ninguna hoja en el tocón: se van todas con la copa.
                        double a = (double)parts.Stump.Colors[i * 4 + 3];
                        Comprobar.Expect(a > 0.8 && a < 0.97, Comprobar.IsFalse);
                    }
                    for (long i = 0; i < parts.Wood.VertexCount; i++)
                    {
                        Comprobar.Expect(parts.Wood.Position(i).Y, Comprobar.GreaterThan(y - 1e-4));
                    }
                    Comprobar.Expect(parts.Stump.TriangleCount, Comprobar.GreaterThan(4L));
                    Comprobar.Expect(parts.Wood.TriangleCount, Comprobar.GreaterThan(20L));
                    Comprobar.Expect(parts.Leaves.TriangleCount, Comprobar.GreaterThan(20L));
                    // La cara del tocón, clara.
                    long light = 0;
                    for (long i = 0; i < parts.Stump.VertexCount; i++)
                    {
                        if (isCut(parts.Stump, i) && System.Math.Abs((parts.Stump.Position(i).Y - y)) < 1e-3)
                        {
                            light++;
                        }
                    }
                    Comprobar.Expect(light, Comprobar.GreaterThan(3L));
                });
            });
        }
        // El dueño vio el árbol golpeado «plano» (2026-12-17): la copia de la
        // tala (matriz = marco, sin escala) dibujaba las hojas sueltas y las
        // frondas con la normal del plano del modelo sin girar, y las matas
        // que miran a la cámara sin la escala del árbol.
        Comprobar.Test("la copia de la tala ve las hojas igual que el árbol de pie", () =>
        {
            foreach (var k in DartList<PlantKind>.Of(new PlantKind[] { PlantKind.Oak, PlantKind.Pine }))
            {
                var p = PlantGeneratorLib.BuildPlant(k, 42L, 0L).Lod0;
                // Como el reparto: giro, escala y estirado a lo alto.
                Matrix3 lin = D.As<Matrix3>(Matrix3.RotationY(0.7) * Matrix3.Columns(Vector3.Create(1.15, 0.0, 0.0), Vector3.Create(0.0, 1.15 * 1.1, 0.0), Vector3.Create(0.0, 0.0, 1.15)));
                var x = lin.GetColumn(0L).Normalized();
                var up = lin.GetColumn(1L).Normalized();
                var z = x.Cross(up);
                z.Normalize();
                var basis = Matrix3.Columns(x, up, z);
                var c = TreeCutter.UprightTree(p, lin, basis);
                long cards = 0;
                long clumps = 0;
                long facets = 0;
                for (long i = 0; i < p.VertexCount; i++)
                {
                    double a = (double)p.Colors[i * 4 + 3];
                    double u0 = (double)p.Uvs[i * 2];
                    double v0 = (double)p.Uvs[i * 2 + 1];
                    double u1 = (double)c.Uvs[i * 2];
                    double v1 = (double)c.Uvs[i * 2 + 1];
                    if (System.Math.Abs((a - SurfaceMark.FacetLeaves)) < 1e-4)
                    {
                        // Pieza facetada (§3.16): la fase y el peso del vaivén, igual.
                        facets++;
                        Comprobar.Expect(u1, u0);
                        Comprobar.Expect(v1, v0);
                    }
                    else if (a > 0.8 && a < 0.845)
                    {
                        cards++;
                        var was = (lin.Transformed(LeafAtlasLib.UnpackCardNormal(u0, v0)));
                        was.Normalize();
                        var now = (basis.Transformed(LeafAtlasLib.UnpackCardNormal(u1, v1)));
                        now.Normalize();
                        Comprobar.Expect(was.Dot(now), Comprobar.GreaterThan(0.995), reason: k.EnumName);
                    }
                    else if (a > 0.845 && a < 0.875)
                    {
                        clumps++;
                        var (w0, r0) = LeafAtlasLib.UnpackBillboard(u0, v0);
                        var (w1, r1) = LeafAtlasLib.UnpackBillboard(u1, v1);
                        Comprobar.Expect(w1, Comprobar.CloseTo(w0 * 1.15, ((double)1L / 32L) + 1e-9), reason: k.EnumName);
                        Comprobar.Expect(r1, r0);
                    }
                    // El atlas no cambia.
                    Comprobar.Expect(u1 - System.Math.Floor((double)u1), Comprobar.CloseTo(u0 - System.Math.Floor((double)u0), 1e-6));
                }
                Comprobar.Expect(cards + clumps + facets, Comprobar.GreaterThan(0L), reason: k.EnumName);
            }
        });
        // recursos.md §5.11.2: los golpes rehacen solo la franja del corte, y
        // eso da los mismos triángulos que cortar el árbol entero.
        Comprobar.Test("la franja del corte da la misma muesca y la misma tala que el árbol entero", () =>
        {
            DartList<string> tris(IEnumerable<MeshArraysOfMeshArrays> ms)
            {
                DartList<string> @out = new DartList<string>();
                foreach (var m in ms)
                {
                    for (long tLoop = 0; tLoop < m.Indices.Length; tLoop += 3L)
                    {
                        long t = tLoop;
                        var vs = D.Build(new DartList<string>(), l3_ =>
                        {
                            for (long kLoop = 0; kLoop < 3; kLoop++)
                            {
                                long k = kLoop;
                                l3_.Add(((System.Func<string>)(() =>
                                {
                                    var p = m.Position((long)m.Indices[t + k]);
                                    return $"{D.Round((p.X * 2000L))},{D.Round((p.Y * 2000L))},{D.Round((p.Z * 2000L))}";
                                }))());
                            }
                        });
                        vs.Sort();
                        @out.Add(vs.Join("|"));
                    }
                }
                @out.Sort();
                return @out;
            }
            // Lo que cambia (triángulos que se van y que aparecen). Lo demás no se
            // toca; las tapas de las bocas abiertas de lejos solo van en el entero.
            DartSet<string> change(DartList<string> after, DartList<string> before)
            {
                var a = after.ToSet();
                var b = before.ToSet();
                return D.Build(new DartSet<string>(), l4_ =>
                {
                    foreach (var t in a)
                    {
                        if (!b.Contains(t))
                        {
                            l4_.Add($"+{t}");
                        }
                    }
                    foreach (var t in b)
                    {
                        if (!a.Contains(t))
                        {
                            l4_.Add($"-{t}");
                        }
                    }
                });
            }
            long cases = 0;
            foreach (var k in PlantKind.Values.Where((PlantKind k2) => k2.IsTree))
            {
                for (long v = 0; v < PlantGeneratorLib.PlantVariantsOf(k); v++)
                {
                    var p = PlantGeneratorLib.BuildPlant(k, 42L, v);
                    var m = upright(p);
                    double r = p.TrunkRadius * 1.3;
                    var s = TreeCutter.Split(m, 0.05, r, top: 0.5);
                    Comprobar.Expect(s.Covers(0.05) && s.Covers(0.5), Comprobar.IsTrue);
                    Comprobar.Expect(tris(DartList<MeshArraysOfMeshArrays>.Of(new MeshArraysOfMeshArrays[] { s.Band, s.Below, s.AboveWood, s.Leaves })), tris(DartList<MeshArraysOfMeshArrays>.Of(new MeshArraysOfMeshArrays[] { m })));
                    var all = new TreeTrunk(m);
                    var part = new TreeTrunk(s.Band);
                    var all0 = tris(DartList<MeshArraysOfMeshArrays>.Of(new MeshArraysOfMeshArrays[] { all.Carve(new DartList<TreeNotch>()) }));
                    var part0 = tris(DartList<MeshArraysOfMeshArrays>.Of(new MeshArraysOfMeshArrays[] { part.Carve(new DartList<TreeNotch>()) }));
                    foreach (double y in DartList<double>.Of(new double[] { 0.05, 0.25, 0.5 }))
                    {
                        foreach (double a in DartList<double>.Of(new double[] { 0.0, 2.1, 4.0 }))
                        {
                            var side = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
                            var n = all.Bite(y, r, side, 0.7);
                            Comprobar.Expect(part.Bite(y, r, side, 0.7).Apex.DistanceTo(n.Apex), Comprobar.LessThan(1e-5));
                            Comprobar.Expect(change(tris(DartList<MeshArraysOfMeshArrays>.Of(new MeshArraysOfMeshArrays[]
                            {
                                part.Carve(DartList<TreeNotch>.Of(new TreeNotch[] { n })),
                            })), part0), change(tris(DartList<MeshArraysOfMeshArrays>.Of(new MeshArraysOfMeshArrays[]
                            {
                                all.Carve(DartList<TreeNotch>.Of(new TreeNotch[] { n })),
                            })), all0), reason: $"{k.EnumName} v{v} y{D.S(y)} a{D.S(a)}: mordida");
                            (MeshArraysOfMeshArrays Leaves, MeshArraysOfMeshArrays Stump, MeshArraysOfMeshArrays Wood) f0 = all.Fell(DartList<TreeNotch>.Of(new TreeNotch[] { n }), y);
                            (MeshArraysOfMeshArrays Leaves, MeshArraysOfMeshArrays Stump, MeshArraysOfMeshArrays Wood) f1 = part.Fell(DartList<TreeNotch>.Of(new TreeNotch[] { n }), y);
                            Comprobar.Expect(f1.Leaves.Indices, Comprobar.IsEmpty);
                            Comprobar.Expect(tris(DartList<MeshArraysOfMeshArrays>.Of(new MeshArraysOfMeshArrays[] { s.Leaves })), tris(DartList<MeshArraysOfMeshArrays>.Of(new MeshArraysOfMeshArrays[] { f0.Leaves })), reason: $"{k.EnumName} v{v}: hojas");
                            // Entre el tocón y la madera de arriba, los mismos cortes.
                            Comprobar.Expect(change(tris(DartList<MeshArraysOfMeshArrays>.Of(new MeshArraysOfMeshArrays[] { f1.Stump, f1.Wood })), part0), change(tris(DartList<MeshArraysOfMeshArrays>.Of(new MeshArraysOfMeshArrays[] { f0.Stump, f0.Wood, f0.Leaves })), all0), reason: $"{k.EnumName} v{v}: caída");
                            // Lo que se rehace por golpe es una parte chica del árbol.
                            Comprobar.Expect(s.Band.TriangleCount, Comprobar.LessThan(D.DivInt(m.TriangleCount, 4)));
                            cases++;
                        }
                    }
                }
            }
            Comprobar.Expect(cases, Comprobar.GreaterThan(20L));
        });
    }
}
