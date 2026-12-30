// Traducido de test/features/menu/pause_menu_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Menu;

public static partial class PauseMenuTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("Menú de pausa (ui.md §13)", () =>
        {
            Comprobar.Test("las entradas, en orden", () =>
            {
                Comprobar.Expect(PauseEntry.Values.Map((System.Func<PauseEntry, string>)((PauseEntry e) => e.Label)), DartList<string>.Of(new string[]
                {
                    "Continuar",
                    "Mapa",
                    "Equipo",
                    "Inventario",
                    "Códice",
                    "Opciones",
                    "Jugar con amigos",
                    "Guardar y salir al menú",
                }));
                Comprobar.Expect(OptionsTab.Values.Map((System.Func<OptionsTab, string>)((OptionsTab t) => t.Label)), DartList<string>.Of(new string[]
                {
                    "Gráficos",
                    "Pantalla",
                    "Sonido",
                    "Controles",
                    "Accesibilidad",
                    "Idioma",
                }));
            });
            Comprobar.Test("pausa el mundo solo en solo y con el menú abierto", () =>
            {
                Comprobar.Expect(PauseMenu.PausesWorld(open: true, inRoom: false), Comprobar.IsTrue);
                Comprobar.Expect(PauseMenu.PausesWorld(open: true, inRoom: true), Comprobar.IsFalse);
                Comprobar.Expect(PauseMenu.PausesWorld(open: false, inRoom: false), Comprobar.IsFalse);
            });
            Comprobar.Test("Esc abre, desde Opciones vuelve y desde la principal cierra", () =>
            {
                var m = new PauseMenu();
                m.Escape();
                Comprobar.Expect(m.Open, Comprobar.IsTrue);
                Comprobar.Expect(m.Screen, PauseScreen.Main);
                Comprobar.Expect(m.Current, PauseEntry.Resume);
                Comprobar.Expect(m.Choose(PauseEntry.Options), Comprobar.IsNull);
                Comprobar.Expect(m.Screen, PauseScreen.Options);
                m.Escape();
                Comprobar.Expect(m.Open, Comprobar.IsTrue);
                Comprobar.Expect(m.Screen, PauseScreen.Main);
                Comprobar.Expect(m.Current, PauseEntry.Options);
                m.Escape();
                Comprobar.Expect(m.Open, Comprobar.IsFalse);
            });
            Comprobar.Test("abrir de nuevo empieza en Continuar", () =>
            {
                var m = new PauseMenu();
                m.Show();
                m.Move(3L);
                m.Close();
                m.Show();
                Comprobar.Expect(m.Current, PauseEntry.Resume);
            });
            Comprobar.Test("las flechas dan la vuelta", () =>
            {
                var m = new PauseMenu();
                m.Show();
                m.Move(-1L);
                Comprobar.Expect(m.Current, PauseEntry.SaveQuit);
                m.Move(1L);
                Comprobar.Expect(m.Current, PauseEntry.Resume);
                m.Choose(PauseEntry.Options);
                m.Move(-1L);
                Comprobar.Expect(m.Tab, OptionsTab.Language);
                m.Move(1L);
                Comprobar.Expect(m.Tab, OptionsTab.Graphics);
            });
            Comprobar.Test("lo que sale al juego cierra el menú; Guardar y salir no", () =>
            {
                foreach (var e in DartList<PauseEntry>.Of(new PauseEntry[]
                {
                    PauseEntry.Resume,
                    PauseEntry.Map,
                    PauseEntry.Inventory,
                    PauseEntry.Codex,
                    PauseEntry.Friends,
                }))
                {
                    var m2 = new PauseMenu();
                    m2.Show();
                    Comprobar.Expect(m2.Choose(e), e);
                    Comprobar.Expect(m2.Open, Comprobar.IsFalse, reason: e.Label);
                }
                var m = new PauseMenu();
                m.Show();
                Comprobar.Expect(m.Choose(PauseEntry.SaveQuit), PauseEntry.SaveQuit);
                Comprobar.Expect(m.Open, Comprobar.IsTrue);
            });
            Comprobar.Test("Equipo es una pantalla del menú; Esc vuelve con ella marcada", () =>
            {
                var m = new PauseMenu();
                m.Show();
                Comprobar.Expect(m.Choose(PauseEntry.Character), Comprobar.IsNull);
                Comprobar.Expect(m.Open, Comprobar.IsTrue);
                Comprobar.Expect(m.Screen, PauseScreen.Character);
                m.Move(1L);
                // las flechas cambian de pestaña: tú y tus criaturas
                Comprobar.Expect(m.Creatures, Comprobar.IsTrue);
                Comprobar.Expect(m.Tab, OptionsTab.Graphics);
                m.Escape();
                Comprobar.Expect(m.Screen, PauseScreen.Main);
                Comprobar.Expect(m.Current, PauseEntry.Character);
            });
            Comprobar.Test("Equipo abierto desde la mochila: Esc cierra", () =>
            {
                var m = new PauseMenu();
                m.ShowEquipment();
                Comprobar.Expect(m.Screen, PauseScreen.Character);
                m.Escape();
                Comprobar.Expect(m.Open, Comprobar.IsFalse);
                m.Escape();
                Comprobar.Expect(m.Screen, PauseScreen.Main);
            });
        });
    }
}
