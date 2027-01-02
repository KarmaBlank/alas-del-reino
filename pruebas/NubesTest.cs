#nullable disable
using Worldloom.Features.Sky.Domain;
using V = System.Numerics.Vector3;
namespace Worldloom.Test.Features.Sky;

/// <summary>Las nubes del planeta (`clouds.md` §19).</summary>
public static class NubesTestLib
{
    const double Sea = 12500;

    public static void MainOf()
    {
        Comprobar.Test("el cubo de bollitos se repite sin costura", () =>
        {
            var worst = 0.0;
            for (var i = 0; i < 400; i++)
            {
                double y = i * 0.137, z = i * 0.0713;
                for (var c = 0; c < 2; c++)
                {
                    worst = System.Math.Max(worst, System.Math.Abs(CloudPuffs.Read(-1e-4, y, z, c) - CloudPuffs.Read(1e-4, y, z, c)));
                    worst = System.Math.Max(worst, System.Math.Abs(CloudPuffs.Read(0.31, y, z, c) - CloudPuffs.Read(5.31, y - 3, z + 2, c)));
                }
            }
            Comprobar.Expect(worst < 0.01, true, reason: $"{worst}");
        });

        Comprobar.Test("no hay nubes de fondo: la que se ve lejos está ahí, y volando se llega adentro", () =>
        {
            var sky = new SkyClouds(5, Sea);
            var put = new List<SkyClouds.Put>();
            var shapes = CloudShapes.Wait();
            var eye = new V(0, 12600, 0);
            double time = 500;
            sky.Place(sky.Around(eye, time, _ => 0), time, put);
            var goal = put[System.Linq.Enumerable.First(System.Linq.Enumerable.Range(0, put.Count), i => V.Distance(put[i].At, eye) > 2500 && put[i].Cloud.Grown > 0.9)].Cloud;
            // Un ave a 22 u/s, con el viento moviéndola.
            for (; time < 1400; time += 0.5)
            {
                var now = sky.Around(eye, time, _ => 0);
                sky.Place(now, time, put);
                var i = put.FindIndex(p => p.Cloud.Spot == goal.Spot);
                Comprobar.Expect(i >= 0, true, reason: $"desapareció a los {time} s");
                var heart = put[i].At + V.Normalize(put[i].At) * (put[i].Cloud.Size * .25f);
                if (SkyClouds.Edge(shapes, put, eye) < -4) return;
                eye += V.Normalize(heart - eye) * System.Math.Min(11, V.Distance(heart, eye));
            }
            Comprobar.Expect(false, true, reason: "no se llegó");
        });

        Comprobar.Test("crecen y se van de a poco, y son las mismas para todos", () =>
        {
            SkyClouds sky = new(77, Sea), other = new(77, Sea);
            var eye = new V(300, 12510, -40);
            var was = new Dictionary<int, float>();
            for (double t = 0; t < 2500; t += 0.5)
            {
                var list = sky.Around(eye, t, _ => 0.1);
                if (t % 50 == 0) Comprobar.Expect(System.Linq.Enumerable.SequenceEqual(list, other.Around(eye, t, _ => 0.1)), true);
                var now = System.Linq.Enumerable.ToDictionary(list, c => c.Spot, c => c.Grown);
                if (t > 0)
                {
                    foreach (var (k, v) in now) Comprobar.Expect(System.Math.Abs(v - was.GetValueOrDefault(k)) < 0.03, true, reason: $"lugar {k} a los {t} s");
                    foreach (var (k, v) in was) if (!now.ContainsKey(k)) Comprobar.Expect(v < 0.03, true, reason: $"se fue la {k} a los {t} s");
                }
                was = now;
            }
        });

        Comprobar.Test("cielo limpio con claros, tormenta cerrada y abierto sobre las montañas", () =>
        {
            var shapes = CloudShapes.Wait();
            double Covered(double charge)
            {
                var sky = new SkyClouds(9, Sea);
                var put = new List<SkyClouds.Put>();
                int hit = 0, all = 0;
                for (var place = 0; place < 12; place++)
                {
                    var up = V.Normalize(new V(System.MathF.Sin(place * 1.7f), System.MathF.Cos(place * .9f), System.MathF.Sin(place * 2.9f + 1)));
                    sky.Place(sky.Around(up * (float)Sea, place * 300, _ => charge), place * 300, put);
                    var side = V.Normalize(V.Cross(up, new V(.3f, .9f, .2f))); var ahead = V.Cross(up, side);
                    for (var i = -6; i <= 6; i++) for (var j = -6; j <= 6; j++)
                    {
                        var d = V.Normalize(up * (float)Sea + side * (i * 130) + ahead * (j * 130));
                        all++;
                        for (var h = 100; h < 1100; h += 40) if (SkyClouds.Edge(shapes, put, d * (float)(Sea + h)) < 0) { hit++; break; }
                    }
                }
                return hit / (double)all;
            }
            double clear = Covered(0), storm = Covered(1), peak = Covered(-1);
            Comprobar.Expect(clear is > 0.12 and < 0.5 && storm > 0.93 && peak < clear * 0.5, true, reason: $"limpio {clear:0.00}, tormenta {storm:0.00}, montaña {peak:0.00}");
        });

        Comprobar.Test("cada forma: adentro llena, panza casi plana y sin tocar su caja", () =>
        {
            var b = CloudShapes.Wait();
            // `WL_NUBES_A=archivo`: las formas tal cual, para mirarlas fuera del juego.
            if (System.Environment.GetEnvironmentVariable("WL_NUBES_A") is { } file) System.IO.File.WriteAllBytes(file, System.Runtime.InteropServices.MemoryMarshal.AsBytes(System.MemoryExtensions.AsSpan(b.Data)).ToArray());
            if (System.Environment.GetEnvironmentVariable("WL_BOLLOS_A") is { } puffs) System.IO.File.WriteAllBytes(puffs, CloudPuffs.Data);
            for (var s = 0; s < CloudShapes.Shapes; s++)
            {
                var full = 0;
                for (var k = 0; k < CloudShapes.Nz; k++) for (var j = 0; j < CloudShapes.Ny; j++) for (var i = 0; i < CloudShapes.Nx; i++)
                {
                    var d = b.Distance[((s * CloudShapes.Nz + k) * CloudShapes.Ny + j) * CloudShapes.Nx + i];
                    if (d < 0) full++;
                    if (i == 0 || k == 0 || j == 0 || i == CloudShapes.Nx - 1 || j == CloudShapes.Ny - 1 || k == CloudShapes.Nz - 1) Comprobar.Expect(d > 0, true, reason: $"forma {s} toca el borde en {i},{j},{k}");
                }
                var share = full / (double)(CloudShapes.Nx * CloudShapes.Ny * CloudShapes.Nz);
                Comprobar.Expect(share is > 0.035 and < 0.5, true, reason: $"forma {s}: {share:0.00}");
            }
        });

        Comprobar.Test("la sombra cae bajo la nube, hacia donde la manda el sol", () =>
        {
            var up = V.UnitY; V x = V.UnitX, y = V.UnitZ, at = new(0, (float)Sea, 0);
            var cloud = new SkyClouds.Put(new(0, (float)Sea + 200, 0), V.UnitX, new(0, up, x, 200, 400, 0, 1, 0));
            CloudShade.Plane Draw(V sun) => CloudShade.Draw(new(CloudShapes.Wait(), [cloud], at, x, y, V.Normalize(sun), 1));
            static int Cell(CloudShade.Plane p, double u, double v, int c) => p.Cells[((int)((v / CloudShade.Half / 2 + .5) * CloudShade.Size) * CloudShade.Size + (int)((u / CloudShade.Half / 2 + .5) * CloudShade.Size)) * 2 + c];
            var noon = Draw(up);
            Comprobar.Expect(Cell(noon, 0, 0, 0) > 200 && Cell(noon, 1200, 0, 0) == 0, true);
            var low = Draw(new V(1, .4f, 0));
            Comprobar.Expect(Cell(low, -700, 0, 0) > 200 && Cell(low, 700, 0, 0) == 0 && Cell(low, 0, 0, 1) > 200, true);
        });
    }
}
