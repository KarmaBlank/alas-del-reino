#nullable disable
using Worldloom.Features.Graphics.Domain;

namespace Worldloom.Test.Features.Graphics;

/// <summary>Las opciones gráficas y la búsqueda de lo mejor (`opciones_graficas.md`).</summary>
public static class OpcionesGraficasTestLib
{
    // Una PC de mentira: lo que tarda la placa y lo que tarda el procesador.
    static double Frame(GraphicsOptions o, double gpu, double cpu)
    {
        var pixels = o.Scale * o.Scale / 1e4;
        var ms = gpu * (0.35 + 0.35 * pixels + (o.Contact ? 0.03 : 0) + 0.05 * o.Shadows + (o.SunRays ? 0.08 : 0) + 0.04 * o.Clouds + (o.FineEdges ? 0.05 : 0) + 0.04 * o.Grass * o.GrassDensity / 100.0);
        return System.Math.Max(ms, cpu);
    }

    static GraphicsSearch Run(double target, double gpu, double cpu)
    {
        var s = new GraphicsSearch(target);
        for (var i = 0; i < 100 && !s.Done; i++) { var ms = Frame(s.Now, gpu, cpu); s.Report(ms, ms * 1.3); }
        return s;
    }

    public static void MainOf()
    {
        Comprobar.Test("Los perfiles se reconocen; tocar algo es Personalizada", () =>
        {
            Comprobar.Expect(GraphicsOptions.High.Profile, "high");
            Comprobar.Expect((GraphicsOptions.Medium with { Distance = 0 }).Profile, "medium");
            Comprobar.Expect((GraphicsOptions.Low with { SunRays = true }).Profile, "custom");
        });
        Comprobar.Test("Lo guardado vuelve igual, y lo roto sale del perfil", () =>
        {
            var o = GraphicsOptions.Medium with { Scale = 85, Clouds = 0, Mirrors = false, GrassDensity = 150, Distance = 2 };
            Comprobar.Expect(GraphicsOptions.FromMap(D.AsMap<string, object>(D.JsonDecode(D.JsonEncode(o.ToMap()))), GraphicsOptions.High), o);
            var bad = new DartMap<string, object>();
            bad["resolucion"] = 900L;
            bad["sombras"] = "muchas";
            Comprobar.Expect(GraphicsOptions.FromMap(bad, GraphicsOptions.Low), GraphicsOptions.Low with { Scale = 100 });
        });
        Comprobar.Test("Una PC que ya llega se queda en Alta", () =>
        {
            var s = Run(60, 9, 4);
            Comprobar.Expect(s.Met, true);
            Comprobar.Expect(s.Now, GraphicsOptions.High);
            Comprobar.Expect(s.Lowered.Count, 0);
        });
        Comprobar.Test("Una PC justa baja solo lo que hace falta y llega con margen", () =>
        {
            var s = Run(60, 14, 6);
            Comprobar.Expect(s.Met, true);
            Comprobar.Expect(s.Best.Mean <= 1000.0 / 60 * GraphicsSearch.Room, true);
            Comprobar.Expect(s.Now.Scale, 100);
        });
        Comprobar.Test("Si manda el procesador, no se empeora la imagen por nada", () =>
        {
            var s = Run(60, 10, 25);
            Comprobar.Expect(s.Met, false);
            Comprobar.Expect(s.Now, GraphicsOptions.High);
        });
        Comprobar.Test("Una PC que no llega ni así lo dice", () =>
        {
            var s = Run(60, 90, 5);
            Comprobar.Expect(s.Done, true);
            Comprobar.Expect(s.Met, false);
            Comprobar.Expect(s.Now.Scale, 50);
        });
    }
}
