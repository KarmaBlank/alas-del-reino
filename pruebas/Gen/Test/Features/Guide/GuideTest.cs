// Traducido de test/features/guide/guide_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Guide;
using Guide = global::Worldloom.Features.Guide.Domain.Guide;

public static partial class GuideTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("empieza en el primer paso y no avanza sin hacer nada", () =>
        {
            var g = new Guide();
            Comprobar.Expect(g.Update(new GuideSnapshot()), Comprobar.IsFalse);
            Comprobar.Expect(g.Index, 0L);
            Comprobar.Expect(g.Current.Title, "Camina y mira");
        });
        Comprobar.Test("el inicio son dos cosas y nada manda a un lugar", () =>
        {
            Comprobar.Expect(D.Build(new DartList<string>(), l1_ =>
            {
                foreach (var s in GuideLib.GuideSteps)
                {
                    l1_.Add(s.Id);
                }
            }), DartList<string>.Of(new string[] { "camina", "recoge" }));
            var g = new Guide();
            Comprobar.Expect(g.Update(new GuideSnapshot(walked: 20.0)), Comprobar.IsTrue);
            Comprobar.Expect(g.Current.Id, "recoge");
            // Recoger sin mirar la mochila no alcanza.
            Comprobar.Expect(g.Update(new GuideSnapshot(items: 5L)), Comprobar.IsFalse);
            Comprobar.Expect(g.Update(new GuideSnapshot(items: 3L, bagOpened: true)), Comprobar.IsTrue);
            Comprobar.Expect(g.Finished, Comprobar.IsTrue);
        });
        Comprobar.Test("quien ya fabricó algo no repite lo de recoger", () =>
        {
            var g = new Guide(index: 1L);
            Comprobar.Expect(g.Update(new GuideSnapshot(settled: true)), Comprobar.IsTrue);
        });
        Comprobar.Test("el circuito sale al acercarse al claro y vuelve donde iba", () =>
        {
            var g = new Guide();
            Comprobar.Expect(g.InCourse, Comprobar.IsFalse);
            Comprobar.Expect(g.Approach(20.0), Comprobar.IsFalse);
            Comprobar.Expect(g.Approach(8.0), Comprobar.IsTrue);
            Comprobar.Expect(g.InCourse, Comprobar.IsTrue);
            // Histéresis: no parpadea en el borde.
            Comprobar.Expect(g.Approach(12.0), Comprobar.IsFalse);
            g.Course.Pick(CourseStyle.Bow);
            // Con arma, la línea de tiro sigue dentro del claro.
            Comprobar.Expect(g.Approach(30.0), Comprobar.IsFalse);
            Comprobar.Expect(g.Approach(40.0), Comprobar.IsTrue);
            Comprobar.Expect(g.InCourse, Comprobar.IsFalse);
            Comprobar.Expect(g.Course.Step, CourseStep.Attack);
            g.Approach(5.0);
            g.Course.Skip();
            Comprobar.Expect(g.InCourse, Comprobar.IsFalse);
            // Montado o sin claro: afuera.
            Comprobar.Expect(g.Approach(null), Comprobar.IsTrue);
        });
        Comprobar.Test("se guarda por id, con los avisos vistos", () =>
        {
            var g = new Guide(index: 1L, hidden: true);
            g.Course.Pick(CourseStyle.Bow);
            g.Tips.Seen.Add("hacha");
            var back = Guide.FromJson(g.ToJson());
            Comprobar.Expect(back.Current.Id, "recoge");
            Comprobar.Expect(back.Hidden, Comprobar.IsTrue);
            Comprobar.Expect(back.Course.Style, CourseStyle.Bow);
            Comprobar.Expect(back.Tips.Seen, DartSet<string>.Of(new string[] { "hacha" }));
            Comprobar.Expect(back.Tips.Prime, Comprobar.IsFalse);
            var done = new Guide(index: GuideLib.GuideSteps.Length);
            Comprobar.Expect(Guide.FromJson(done.ToJson()).Finished, Comprobar.IsTrue);
        });
        Comprobar.Test("los guardados de antes no repiten el inicio", () =>
        {
            // Los 13 pasos: del circuito sigue recogiendo; lo de después, listo.
            Comprobar.Expect(Guide.FromJson(new DartMap<string, object> { { "id", "combate" } }).Current.Id, "recoge");
            foreach (var id in DartList<string>.Of(new string[] { "santuario", "criatura", "hacha", "volar", "base", "fin" }))
            {
                Comprobar.Expect(Guide.FromJson(new DartMap<string, object> { { "id", id } }).Finished, Comprobar.IsTrue, reason: id);
            }
            Comprobar.Expect(Guide.FromJson(new DartMap<string, object> { { "id", "santuario" } }).Course.Legacy, Comprobar.IsTrue);
            Comprobar.Expect(Guide.FromJson(new DartMap<string, object> { { "id", "camina" } }).Course.Legacy, Comprobar.IsFalse);
            Comprobar.Expect(Guide.FromJson(new DartMap<string, object> { { "id", "volar" } }).Tips.Prime, Comprobar.IsTrue);
            // Más viejo aún (solo el número).
            Comprobar.Expect(Guide.FromJson(new DartMap<string, object> { { "paso", 9L } }).Finished, Comprobar.IsTrue);
            Comprobar.Expect(Guide.FromJson(new DartMap<string, object> { { "paso", 4L } }).Index, 0L);
            Comprobar.Expect(Guide.FromJson(new DartMap<string, object>()).Index, 0L);
        });
        Comprobar.Test("el panel de controles no repite secciones y tiene F1", () =>
        {
            var titles = ControlsLib.ControlSections.Map((System.Func<(string, DartList<(string, string)>), string>)(((string, DartList<(string, string)>) s) => s.Item1)).ToList();
            Comprobar.Expect(titles.ToSet().Length, titles.Length);
            Comprobar.Expect(ControlsLib.ControlSections.Expand((System.Func<(string, DartList<(string, string)>), IEnumerable<(string, string)>>)(((string, DartList<(string, string)>) s) => s.Item2)).Any(((string, string) r) => r.Item1 == "F1"), Comprobar.IsTrue);
        });
    }
}
