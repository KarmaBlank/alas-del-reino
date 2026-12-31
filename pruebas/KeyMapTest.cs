#nullable disable
namespace Worldloom.Test;
using K = Worldloom.Interfaz.LogicalKeyboardKey;

/// <summary>Las teclas que cambia el jugador y la distancia de dibujado.</summary>
public static class KeyMapTestLib
{
    static void Is(bool ok) => Comprobar.Expect(ok, Comprobar.IsTrue);

    public static void MainOf()
    {
        Comprobar.Test("cambiar una tecla intercambia: ninguna acción queda sin tecla ni dos con la misma", () =>
        {
            KeyMap.Load(null);
            Is(KeyMap.Bind(K.KeyE, K.KeyG));
            Is(KeyMap.To(K.KeyG) == K.KeyE && KeyMap.To(K.KeyE) == K.KeyG && KeyMap.KeyOf(K.KeyE) == K.KeyG);
            Is(KeyMap.Bind(K.KeyQ, K.KeyG));
            var used = new System.Collections.Generic.HashSet<long>();
            foreach (var (key, _) in KeyMap.Actions) Is(used.Add(KeyMap.KeyOf(key).KeyId) && KeyMap.To(KeyMap.KeyOf(key)) == key);
            var saved = KeyMap.Text;
            KeyMap.Reset(); Is(!KeyMap.Changed && KeyMap.To(K.KeyG) == K.KeyG);
            KeyMap.Load(saved); Is(KeyMap.KeyOf(K.KeyQ) == K.KeyG);
            Is(KeyMap.Bind(K.KeyQ, K.KeyQ) && KeyMap.KeyOf(K.KeyQ) == K.KeyQ);
            KeyMap.Load("97:98"); Is(!KeyMap.Changed);
            KeyMap.Load("basura 1:x"); Is(!KeyMap.Changed);
            Is(!KeyMap.Bind(K.KeyE, K.Escape) && !KeyMap.Bind(K.KeyE, K.Digit1) && !KeyMap.Changed);
        });
        Comprobar.Test("al soltar va la misma que al bajar, y esperando una tecla el juego no la oye", () =>
        {
            KeyMap.Load(null);
            Is(KeyMap.Event(K.KeyG, true) == K.KeyG);
            KeyMap.Bind(K.KeyE, K.KeyG);
            Is(KeyMap.Event(K.KeyG, false) == K.KeyG && KeyMap.Event(K.KeyG, true) == K.KeyE && KeyMap.Event(K.KeyG, false) == K.KeyE);
            K got = null;
            KeyMap.Waiting = x => { got = x; KeyMap.Waiting = null; };
            Is(KeyMap.Event(K.KeyT, true) is null && got == K.KeyT);
            KeyMap.Typing = () => true;
            Is(KeyMap.Event(K.KeyE, true) == K.KeyE); KeyMap.Event(K.KeyE, false);
            KeyMap.Typing = () => false;
            KeyMap.Load(null);
        });
        Comprobar.Test("los textos nombran la tecla nueva", () =>
        {
            KeyMap.Load(null); KeyMap.Bind(K.KeyQ, K.KeyN); KeyMap.Bind(K.KeyY, K.KeyU);
            Comprobar.Expect(KeyMap.Label("Mantener Q o el botón lateral"), "Mantener N o el botón lateral");
            Comprobar.Expect(KeyMap.Label("En el libro: Q / E"), "En el libro: N / E");
            Comprobar.Expect(KeyMap.InText("un punto de viaje rápido gratis (Y)"), "un punto de viaje rápido gratis (U)");
            Comprobar.Expect(KeyMap.InText("Y ahora vuela"), "Y ahora vuela");
            Comprobar.Expect(KeyMap.Label("WASD"), "WASD");
            KeyMap.Bind(K.KeyC, K.KeyO);
            Comprobar.Expect(KeyMap.Label("M · Ctrl+C / Ctrl+V"), "M · Ctrl+C / Ctrl+V");
            KeyMap.Load(null);
        });
        Comprobar.Test("más corta: más neblina y hierba más rala; de la media para arriba, igual que siempre", () =>
        {
            var was = DrawDistance.Current;
            double haze = 99, lush = 0;
            foreach (var d in DrawDistance.Ordered)
            {
                DrawDistance.Current = d;
                Is(DrawDistance.Haze <= haze && DrawDistance.Lush >= lush && DrawDistance.Values[d.Index] == d);
                (haze, lush) = (DrawDistance.Haze, DrawDistance.Lush);
                if (d.Factor >= 1) Is(haze == 1 && lush == 1);
            }
            DrawDistance.Current = was;
        });
    }
}
