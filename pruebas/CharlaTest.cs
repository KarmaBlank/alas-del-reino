#nullable disable
using System.Linq;
using Worldloom.Features.Villages.Domain;
namespace Worldloom.Test;

/// <summary>Hablar con alguien y los avisos de la granja (`ui.md` §12.5 y §12.6).</summary>
public static class CharlaTestLib
{
    public static void MainOf()
    {
        static TalkChoice[] Of(params string[] l) => System.Array.ConvertAll(l, x => new TalkChoice(x));
        Comprobar.Test("elegir da la vuelta y sigue en lo mismo al refrescar la página", () =>
        {
            var m = new TalkMenu();
            m.Show("a", Of("uno", "dos", "tres"));
            m.Move(-1); Comprobar.Expect((long)m.Selected, 2L);
            m.Move(1); Comprobar.Expect((long)m.Selected, 0L);
            m.Mark(1); m.Show("a", Of("cero", "uno", "dos")); Comprobar.Expect(m.Choices[m.Selected].Label, "dos");
            // Lo elegido ya no está: el que quedó en su lugar.
            m.Show("a", Of("cero", "uno")); Comprobar.Expect((long)m.Selected, 1L);
            m.Show("b", Of("x", "y")); Comprobar.Expect((long)m.Selected, 0L);
            m.Mark(1); m.Forget(); m.Show("b", Of("x", "y")); Comprobar.Expect((long)m.Selected, 0L, reason: "otra charla");
            m.Mark(9); Comprobar.Expect((long)m.Selected, 0L);
            m.Show("c", []); m.Move(1); Comprobar.Expect((long)m.Selected, 0L);
        });
        Comprobar.Test("una página nueva empieza en lo primero que se puede", () =>
        {
            var m = new TalkMenu();
            m.Show("a", [new TalkChoice("no", Ready: false), new TalkChoice("sí")]);
            Comprobar.Expect((long)m.Selected, 1L);
        });
        Comprobar.Test("letras y corazones", () =>
        {
            Comprobar.Expect((long)TalkMenu.Letters("hola", 0), 0L);
            Comprobar.Expect((long)TalkMenu.Letters("hola", 9), 4L);
            Comprobar.Expect(TalkMenu.Filled(50), 2.5);
            Comprobar.Expect(TalkMenu.Filled(900), 5.0);
        });
        Comprobar.Test("la cámara deja a la persona entera en el tercio izquierdo", () =>
        {
            foreach (double side in new[] { 0.28, -0.28, 0.0, 1.5 })
            {
                var up = Vector3.Create(0.2, 0.9, -0.3).Normalized();
                var feet = up * 12500.0;
                var me = feet + up.Cross(Vector3.Create(1, 0, 0)).Normalized() * 0.9;
                var (eye, view) = TalkCamera.Frame(feet, 0.49, me, 16.0 / 9, side);
                var right = up.Cross(view).Normalized(); // mundo espejado
                var high = view.Cross(right).Normalized();
                double t = System.Math.Tan(TalkCamera.Fov / 2);
                (double X, double Y) On(double h) { var d = feet + up * (0.49 * h) - eye; double z = d.Dot(view); return (d.Dot(right) / (z * t * 16 / 9), d.Dot(high) / (z * t)); }
                Comprobar.Expect(On(0.8).X, Comprobar.LessThan(-0.2));
                Comprobar.Expect(-On(0.8).X, Comprobar.LessThan(0.55));
                Comprobar.Expect(System.Math.Abs(On(1.0).Y), Comprobar.LessThan(0.9), reason: "la cabeza entra");
            }
        });
        Comprobar.Test("se le habla mirando cualquier parte de su cuerpo", () =>
        {
            var feet = Vector3.Create(0, 12500, 0);
            var eye = feet + Vector3.Create(0.8, 0.45, 0);
            foreach (double h in new[] { 0.1, 0.25, 0.42 })
            {
                var look = (feet + Vector3.Create(0, h, 0) - eye).Normalized();
                Comprobar.Expect((TalkMenu.Aimed(feet, 0.49, eye, look) - feet).Y, Comprobar.CloseTo(h, 1e-3));
            }
            Comprobar.Expect((TalkMenu.Aimed(feet, 0.49, eye, Vector3.Create(-0.7, 0.7, 0).Normalized()) - feet).Y, Comprobar.CloseTo(0.441, 1e-3));
        });
        Comprobar.Test("la barra de la granja solo dice acciones con su tecla", () =>
        {
            Comprobar.Expect(NoticeRules.Prompt("La huerta está llena") is null, Comprobar.IsTrue);
            Comprobar.Expect(NoticeRules.Prompt("Arado  ·  Clic derecho  Volver a pasto"), "Clic derecho  Volver a pasto");
        });
    }
}
