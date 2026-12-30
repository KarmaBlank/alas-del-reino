#nullable disable
using System.Linq;
using Worldloom.Features.Guide.Domain;
using Worldloom.Features.Guide.Presentation;
namespace Worldloom.Test.Features.Guide;

public static class ControlesTestLib
{
    public static void MainOf()
    {
        Comprobar.Test("F1: lo que haces va primero y no se pierde ninguna sección", () =>
        {
            var titles = ControlsLib.ControlSections.Select(s => s.Item1).ToList();
            var order = ControlsList.Order(DartList<string>.Of(["Construir (martillo)", "A pie"])).Select(s => s.Title).ToList();
            Comprobar.Expect(order[0], "Construir (martillo)");
            Comprobar.Expect(order[1], "A pie");
            Comprobar.Expect(order.Count, titles.Count);
            Comprobar.Expect(titles.All(order.Contains), Comprobar.IsTrue);
        });
        Comprobar.Test("las secciones que se abren solas existen", () =>
        {
            var titles = ControlsLib.ControlSections.Select(s => s.Item1).ToList();
            foreach (var t in new[] { "Pelea (tiempo real)", "Construir (martillo)", "Volando", "Criaturas", "A pie", "Control" })
                Comprobar.Expect(titles.Contains(t), Comprobar.IsTrue, reason: t);
        });
        Comprobar.Test("nada de carreras ni teclas de prueba en la lista", () =>
        {
            foreach (var (_, rows) in ControlsLib.ControlSections)
                foreach (var (keys, what) in rows)
                {
                    Comprobar.Expect(what.Contains("carrera"), Comprobar.IsFalse, reason: what);
                    Comprobar.Expect(keys is "F9" or "Shift+T" or "Shift+R" or "Shift+B", Comprobar.IsFalse, reason: keys);
                }
        });
    }
}
