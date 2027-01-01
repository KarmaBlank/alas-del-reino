#nullable disable
namespace Worldloom.Test.Features.Menu;
using Worldloom.Features.Menu.Domain;
using Worldloom.Features.Worlds.Domain;
using Worldloom.Features.Worlds.Presentation;

/// <summary>El menú principal (`menu_principal.md`).</summary>
public static class MenuPrincipalTestLib
{
    const double R = 12500;
    static double Ground(Vector3 d) => R + 6 * System.Math.Sin(d.X * R / 30) * System.Math.Cos(d.Z * R / 25) + 4 * System.Math.Sin(d.Z * R / 11);

    public static void MainOf() => Comprobar.Group("menú principal", () =>
    {
        Comprobar.Test("el paseo es una vuelta suave que nunca toca el suelo", () =>
        {
            var from = Vector3.Create(0.0, R, 0.0); var s = new MenuStroll(from, Ground, _ => false);
            const double dt = 1.0 / 60; var (last, lastView) = s.At(0); var lastSpeed = double.NaN;
            for (var t = dt; t < MenuStroll.Lap; t += dt)
            {
                var (eye, view) = s.At(t); var speed = eye.DistanceTo(last) / dt;
                Comprobar.Expect(eye.Length - Ground(eye.Normalized()), Comprobar.GreaterThan(2.5));
                Comprobar.Expect(eye.DistanceTo(from), Comprobar.LessThan(95.0));
                Comprobar.Expect(view.Length, Comprobar.CloseTo(1, 1e-6));
                Comprobar.Expect(speed, Comprobar.LessThan(3.0));
                Comprobar.Expect(view.AngleTo(lastView) / dt, Comprobar.LessThan(0.08));
                if (!double.IsNaN(lastSpeed)) Comprobar.Expect(System.Math.Abs(speed - lastSpeed), Comprobar.LessThan(0.05));
                last = eye; lastView = view; lastSpeed = speed;
            }
            var (a, _) = s.At(0); var (b, _) = s.At(MenuStroll.Lap);
            Comprobar.Expect(a.DistanceTo(b), Comprobar.LessThan(1e-6));
        });
        Comprobar.Test("al abrir, las opciones esperan a que se cierren las notas", () =>
        {
            var m = new Worldloom.Features.Menu.Presentation.MainMenuController { Opening = true }; var went = false;
            m.OnContinue = () => went = true;
            m.Key(LogicalKeyboardKey.Enter, null);
            Comprobar.Expect(went, Comprobar.IsFalse, reason: "con las notas a la vista no se entra al mundo");
            m.Opened();
            Comprobar.Expect(m.Opening, Comprobar.IsFalse);
            m.Key(LogicalKeyboardKey.Enter, null);
            Comprobar.Expect(went, Comprobar.IsTrue);
        });
        Comprobar.Test("mismo sitio, mismo paseo", () =>
        {
            var from = Vector3.Create(300.0, R, 40.0);
            var woods = new MenuStroll(from, Ground, _ => false, _ => R + 40); var low = double.PositiveInfinity;
            for (var i = 0; i < 60; i++) low = System.Math.Min(low, woods.At(i * MenuStroll.Lap / 60).Eye.Length);
            Comprobar.Expect(low >= R + 40 + MenuStroll.Over - 0.01, Comprobar.IsTrue, reason: "pasa sobre las copas");
            Comprobar.Expect(new MenuStroll(from, Ground, _ => false).At(12).Eye.DistanceTo(new MenuStroll(from, Ground, _ => false).At(12).Eye), 0.0);
        });
        Comprobar.Test("las flechas dan la vuelta; Mundos se queda en el menú", () =>
        {
            var m = new MainMenu(); m.Move(-1);
            Comprobar.Expect(m.Selected, (int)MainEntry.Quit);
            Comprobar.Expect(m.Choose(MainEntry.Worlds), Comprobar.IsFalse);
            Comprobar.Expect(m.Screen == MainScreen.Worlds, Comprobar.IsTrue);
            m.Move(1); Comprobar.Expect(m.Selected, (int)MainEntry.Worlds);
            m.Back(); Comprobar.Expect(m.Choose(MainEntry.Continue), Comprobar.IsTrue);
        });
        Comprobar.Test("el mundo de la raíz no se borra; los demás sí", () =>
        {
            var l = WorldList.Initial(); var w = l.Create("Otro", 7);
            Comprobar.Expect(Worlds.CanDelete(l.ById(WorldList.FirstId)), Comprobar.IsFalse);
            Comprobar.Expect(Worlds.CanDelete(w), Comprobar.IsTrue);
            Comprobar.Expect(System.Text.RegularExpressions.Regex.IsMatch(w.Folder, "^m[0-9a-z_]+$"), Comprobar.IsTrue);
        });
    });
}
