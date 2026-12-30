// Traducido de test/features/liquid/liquid_sim_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Liquid;


/// <summary>Una loma de piedra que baja una capa cada 3 columnas hacia +i.</summary>
public partial class LiquidSimTestSlope : ToyTerrain
{

    public override long TopOf(long col)
    {
        return -(D.DivInt((VoxelGrid.IOf(col) - 5000), 3));
    }
}
public static partial class LiquidSimTestLib
{

    public static long Total(LiquidSim s)
    {
        long t = 0;
        foreach (long ch in s.Chunks.ToList())
        {
            foreach (long c in s.CellsIn(ch))
            {
                t += s.StoredAt(c);
            }
        }
        return t;
    }

    public static void MainOf()
    {
        Comprobar.Test("un balde en un hoyo picado se queda (se conserva)", () =>
        {
            var t = new ToyTerrain();
            for (long i = 0; i < 3; i++)
            {
                for (long j = 0; j < 3; j++)
                {
                    t.Dug.Add(ToyTerrainLib.CellOf(i, j, 0L));
                }
            }
            var s = new LiquidSim(t);
            Comprobar.Expect(s.Pour(ToyTerrainLib.CellOf(1L, 1L, 0L), 512L), 512L);
            s.RunTicks(200L);
            Comprobar.Expect(LiquidSimTestLib.Total(s), 512L);
            Comprobar.Expect(s.Settled, Comprobar.IsTrue);
            // El hoyo (9 celdas) quedó parejo: 512 / 9 ≈ 57 cada una.
            for (long i = 0; i < 3; i++)
            {
                for (long j = 0; j < 3; j++)
                {
                    Comprobar.Expect(s.LevelAt(ToyTerrainLib.CellOf(i, j, 0L)), Comprobar.InInclusiveRange(55L, 58L));
                }
            }
        });
        Comprobar.Test("en el suelo natural sin picar se escurre y se seca", () =>
        {
            var s = new LiquidSim(new ToyTerrain());
            s.Pour(ToyTerrainLib.CellOf(0L, 0L, 1L), 64L);
            s.RunTicks(300L);
            Comprobar.Expect(LiquidSimTestLib.Total(s), 0L);
        });
        Comprobar.Test("sobre piedra no se escurre: queda una película que se seca", () =>
        {
            var t = new ToyTerrain();
            t.Stone = true;
            var s = new LiquidSim(t);
            s.Pour(ToyTerrainLib.CellOf(0L, 0L, 1L), 32L);
            s.RunTicks(300L);
            // Se reparte hasta que nadie supera [spreadFrom]; lo fino se seca.
            Comprobar.Expect(LiquidSimTestLib.Total(s), Comprobar.LessThan(32L));
            Comprobar.Expect(s.Settled, Comprobar.IsTrue);
        });
        Comprobar.Test("un canal desde el lago se llena hasta su nivel", () =>
        {
            var t = new ToyTerrain();
            // El lago: columna i = −1 con fondo en −4 y agua hasta la capa 0.
            for (long j = -2; j <= 2; j++)
            {
                t.Wet[ToyTerrainLib.Col(-1L, j)] = (-4L, 0L);
            }
            // Canal de 12 celdas en la capa 0.
            for (long i = 0; i < 12; i++)
            {
                t.Dug.Add(ToyTerrainLib.CellOf(i, 0L, 0L));
            }
            var s = new LiquidSim(t);
            s.Wake(ToyTerrainLib.CellOf(0L, 0L, 0L));
            // el pico despierta lo de al lado
            s.RunTicks(400L);
            for (long i = 0; i < 12; i++)
            {
                Comprobar.Expect(s.LevelAt(ToyTerrainLib.CellOf(i, 0L, 0L)), Comprobar.GreaterThan(LiquidSim.Full - 4), reason: $"celda {i}");
            }
        });
        Comprobar.Test("cae por el borde: cascada hasta el suelo de abajo", () =>
        {
            var t = new ToyTerrain();
            t.Stone = true;
            // Un pilar de piedra puesto de 6 de alto con un hoyo arriba.
            for (long l = 1; l <= 6; l++)
            {
                t.Placed.Add(ToyTerrainLib.CellOf(0L, 0L, l));
            }
            t.Placed.Remove(ToyTerrainLib.CellOf(0L, 0L, 6L));
            var s = new LiquidSim(t);
            s.Pour(ToyTerrainLib.CellOf(0L, 0L, 6L), 64L * 5L);
            bool sawFall = false;
            // Lo que cayó llega al suelo (capa 1), al lado del pilar (después el
            // charco en la piedra se seca de a poco).
            long low = 0;
            for (long k = 0; k < 200; k++)
            {
                s.RunTicks(1L);
                for (long l = 2; l <= 5; l++)
                {
                    for (long q = 0; q < 4; q++)
                    {
                        long side = LiquidSim.SideOf(ToyTerrainLib.CellOf(0L, 0L, l), q).Value;
                        if (s.Falling(side))
                        {
                            sawFall = true;
                        }
                    }
                }
                long now = 0;
                for (long i = -3; i <= 3; i++)
                {
                    for (long j = -3; j <= 3; j++)
                    {
                        now += s.StoredAt(ToyTerrainLib.CellOf(i, j, 1L));
                    }
                }
                if (now > low)
                {
                    low = now;
                }
            }
            Comprobar.Expect(sawFall, Comprobar.IsTrue);
            Comprobar.Expect(low, Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("corriente: un canal del lago al mar corre hacia el mar", () =>
        {
            var t = new ToyTerrain();
            t.Stone = true;
            for (long j = -1; j <= 1; j++)
            {
                t.Wet[ToyTerrainLib.Col(-1L, j)] = (-4L, 0L);
                // lago
            }
            // El canal baja a un pozo que da al mar (fuente baja, desagüe).
            for (long i = 0; i < 8; i++)
            {
                t.Dug.Add(ToyTerrainLib.CellOf(i, 0L, 0L));
            }
            t.Wet[ToyTerrainLib.Col(8L, 0L)] = (-6L, -2L);
            var s = new LiquidSim(t);
            s.Wake(ToyTerrainLib.CellOf(0L, 0L, 0L));
            s.RunTicks(120L);
            var v = s.CurrentOf(ToyTerrainLib.CellOf(4L, 0L, 0L), 12500.0);
            // +i en la cara 0 (x = 1) apunta hacia −z… basta con que no sea cero y
            // vaya del lado del mar: comparar con la dirección de la columna 8.
            var from = VoxelGrid.ColumnDirection(ToyTerrainLib.Col(4L, 0L));
            var to = VoxelGrid.ColumnDirection(ToyTerrainLib.Col(8L, 0L));
            Comprobar.Expect(v.Length, Comprobar.GreaterThan(0.05));
            Comprobar.Expect(v.Dot(to - from), Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("determinista: mismo resultado con cuadros de distinto largo", () =>
        {
            LiquidSim make()
            {
                var t = new ToyTerrain();
                for (long i = 0; i < 6; i++)
                {
                    for (long j = 0; j < 4; j++)
                    {
                        t.Dug.Add(ToyTerrainLib.CellOf(i, j, 0L));
                        t.Dug.Add(ToyTerrainLib.CellOf(i, j, -1L));
                    }
                }
                var s = new LiquidSim(t);
                s.Pour(ToyTerrainLib.CellOf(0L, 0L, 0L), 700L);
                return s;
            }
            var a = make();
            var b = make();
            // a: un paso por vez, repartido en cuadros de 7 celdas.
            for (long t = 0; t < 40; t++)
            {
                a.Update(((double)1 / LiquidSim.Hz) + 1e-6, budget: 7L);
                while (a.Busy || a.TicksDue > 0)
                {
                    a.Update(0.0, budget: 7L);
                }
            }
            // b: los mismos 40 pasos de una.
            b.RunTicks(40L);
            Comprobar.Expect(a.Ticks, 40L);
            Comprobar.Expect(a.ToJson(), b.ToJson());
        });
        Comprobar.Test("guardar, cargar y reemplazar un trozo", () =>
        {
            var t = new ToyTerrain();
            t.Dug.Add(ToyTerrainLib.CellOf(0L, 0L, 0L));
            var s = new LiquidSim(t);
            s.Pour(ToyTerrainLib.CellOf(0L, 0L, 0L), 64L);
            var j = s.ToJson();
            var r = new LiquidSim(t);
            r.LoadJson(j);
            Comprobar.Expect(r.ToJson(), j);
            Comprobar.Expect(r.LevelAt(ToyTerrainLib.CellOf(0L, 0L, 0L)), 64L);
            long ch = LiquidSim.ChunkOf(ToyTerrainLib.CellOf(0L, 0L, 0L));
            var other = new LiquidSim(t);
            other.ApplyChunk(ch, s.ChunkCells(ch).Cast<object>());
            Comprobar.Expect(other.LevelAt(ToyTerrainLib.CellOf(0L, 0L, 0L)), 64L);
            other.ApplyChunk(ch, new DartList<object>());
            Comprobar.Expect(other.LevelAt(ToyTerrainLib.CellOf(0L, 0L, 0L)), 0L);
        });
        Comprobar.Test("el balde saca de las celdas y del lago no se acaba", () =>
        {
            var t = new ToyTerrain();
            for (long i = 0; i < 3; i++)
            {
                t.Dug.Add(ToyTerrainLib.CellOf(i, 0L, 0L));
            }
            t.Wet[ToyTerrainLib.Col(-5L, 0L)] = (-3L, 0L);
            var s = new LiquidSim(t);
            s.Pour(ToyTerrainLib.CellOf(0L, 0L, 0L), 150L);
            Comprobar.Expect(s.Take(ToyTerrainLib.CellOf(1L, 0L, 0L), 100L), 100L);
            Comprobar.Expect(LiquidSimTestLib.Total(s), 50L);
            Comprobar.Expect(s.Take(ToyTerrainLib.CellOf(-5L, 0L, -1L), 512L), 512L);
        });
        Comprobar.Test("el aviso del balde sabe cuánto alcanza sin sacarlo (§12.4)", () =>
        {
            var t = new ToyTerrain();
            for (long i = 0; i < 3; i++)
            {
                t.Dug.Add(ToyTerrainLib.CellOf(i, 0L, 0L));
            }
            t.Wet[ToyTerrainLib.Col(-5L, 0L)] = (-3L, 0L);
            var s = new LiquidSim(t);
            s.Pour(ToyTerrainLib.CellOf(0L, 0L, 0L), 150L);
            Comprobar.Expect(s.Reachable(ToyTerrainLib.CellOf(1L, 0L, 0L), 512L), 150L);
            Comprobar.Expect(s.Reachable(ToyTerrainLib.CellOf(1L, 0L, 0L), 100L), 100L);
            Comprobar.Expect(LiquidSimTestLib.Total(s), 150L, reason: "mirar no saca agua");
            Comprobar.Expect(s.Reachable(ToyTerrainLib.CellOf(-5L, 0L, -1L), 512L), 512L, reason: "el lago");
            Comprobar.Expect(s.Reachable(ToyTerrainLib.CellOf(9L, 0L, 0L), 512L), 0L);
        });
        Comprobar.Test("un cubito puesto sobre el agua la empuja arriba", () =>
        {
            var t = new ToyTerrain();
            t.Dug.Add(ToyTerrainLib.CellOf(0L, 0L, 0L));
            var s = new LiquidSim(t);
            s.Pour(ToyTerrainLib.CellOf(0L, 0L, 0L), 64L);
            t.Placed.Add(ToyTerrainLib.CellOf(0L, 0L, 0L));
            s.Wake(ToyTerrainLib.CellOf(0L, 0L, 0L));
            s.RunTicks(1L);
            Comprobar.Expect(s.StoredAt(ToyTerrainLib.CellOf(0L, 0L, 0L)), 0L);
            Comprobar.Expect(s.StoredAt(ToyTerrainLib.CellOf(0L, 0L, 1L)), Comprobar.GreaterThan(0L));
        });
        Comprobar.Group("un balde volcado se porta como líquido (§12.4)", () =>
        {
            // Pasos hasta que no queda agua (o [max]).
            long dries(LiquidSim s, long max = 600)
            {
                for (long k = 1; k <= max; k++)
                {
                    s.RunTicks(1L);
                    if (LiquidSimTestLib.Total(s) == 0)
                    {
                        return k;
                    }
                }
                return max + 1;
            }
            Comprobar.Test("en el pasto se extiende en charco y se escurre en segundos", () =>
            {
                var s = new LiquidSim(new ToyTerrain());
                Comprobar.Expect(s.Pour(ToyTerrainLib.CellOf(0L, 0L, 1L), 512L), 512L);
                s.RunTicks(10L);
                // Al segundo es un charco ancho que todavía se ve.
                Comprobar.Expect(s.Length, Comprobar.GreaterThan(20L));
                Comprobar.Expect(LiquidSimTestLib.Total(s), Comprobar.GreaterThan(200L));
                long k = dries(s);
                Comprobar.Expect(k + 10, Comprobar.InInclusiveRange(25L, 80L), reason: $"pasos: {k + 10}");
            });
            Comprobar.Test("en la piedra no se escurre pero se seca de a poco", () =>
            {
                var s = new LiquidSim(D.Also(new ToyTerrain(), o1_ => { o1_.Stone = true; }));
                s.Pour(ToyTerrainLib.CellOf(0L, 0L, 1L), 512L);
                s.RunTicks(20L);
                Comprobar.Expect(LiquidSimTestLib.Total(s), Comprobar.GreaterThan(300L));
                long k = dries(s);
                Comprobar.Expect(k + 20, Comprobar.InInclusiveRange(40L, 200L), reason: $"pasos: {k + 20}");
                s.RunTicks(3L);
                Comprobar.Expect(s.Settled, Comprobar.IsTrue);
            });
            Comprobar.Test("en pendiente escurre cuesta abajo", () =>
            {
                var s = new LiquidSim(D.Also(new LiquidSimTestSlope(), o2_ => { o2_.Stone = true; }));
                s.Pour(ToyTerrainLib.CellOf(0L, 0L, 1L), 512L);
                long down = 0;
                for (long k = 0; k < 60; k++)
                {
                    s.RunTicks(1L);
                    for (long i = 4; i <= 12; i++)
                    {
                        for (long j = -3; j <= 3; j++)
                        {
                            long c = ToyTerrainLib.Col(i, j);
                            for (long l = -5; l <= 1; l++)
                            {
                                if (s.StoredAt(VoxelGrid.CellKey(c, l)) > 0)
                                {
                                    down++;
                                }
                            }
                        }
                    }
                }
                Comprobar.Expect(down, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("echado dentro del suelo sube hasta el aire (nunca «no cabe»)", () =>
            {
                var s = new LiquidSim(D.Also(new ToyTerrain(), o3_ => { o3_.Stone = true; }));
                Comprobar.Expect(s.Pour(ToyTerrainLib.CellOf(0L, 0L, 0L), 512L), 512L);
                Comprobar.Expect(s.StoredAt(ToyTerrainLib.CellOf(0L, 0L, 0L)), 0L);
                Comprobar.Expect(s.StoredAt(ToyTerrainLib.CellOf(0L, 0L, 1L)), Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("los hoyos picados y el agua honda no se secan", () =>
            {
                var t = new ToyTerrain();
                t.Stone = true;
                t.Dug.Add(ToyTerrainLib.CellOf(0L, 0L, 0L));
                var s = new LiquidSim(t);
                s.Pour(ToyTerrainLib.CellOf(0L, 0L, 0L), 64L);
                s.RunTicks(300L);
                Comprobar.Expect(LiquidSimTestLib.Total(s), 64L);
            });
        });
    }
}
