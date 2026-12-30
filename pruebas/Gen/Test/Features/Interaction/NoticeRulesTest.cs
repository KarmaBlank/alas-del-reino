// Traducido de test/features/interaction/notice_rules_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Interaction;

public static partial class NoticeRulesTestLib
{

    // Solo avisos que sirven (`ui.md` R11, §12).
    public static void MainOf()
    {
        Comprobar.Group("bajo la mira solo acciones con su tecla", () =>
        {
            Comprobar.Test("las acciones quedan", () =>
            {
                foreach (var t in DartList<string>.Of(new string[]
                {
                    "Clic  Talar  ▮▮▯",
                    "E  Montar",
                    "Mantén E  Arrancar hierba",
                    "Clic  Colocar Fogata  ·  Rueda  Girar",
                    "Clic derecho  Cancelar",
                    "F  Aletazo",
                    "Tab  Abrir",
                    "1–5  Elegir",
                    "H  Enlazar",
                    "Mantén H  Soltar",
                    "K  Depositar",
                    "Esc  Salir",
                    "RT  Golpe",
                }))
                {
                    Comprobar.Expect(NoticeRules.Prompt(t), t, reason: t);
                }
            });
            Comprobar.Test("fuera «acércate» y los estados", () =>
            {
                foreach (var t in DartList<string>.Of(new string[]
                {
                    "Arbusto  ·  acércate",
                    "Arbusto (ya sacudido)",
                    "Tocón",
                    "Tronco",
                    "Necesitas un hacha (Tab: armarla)",
                    "Balde lleno: mira el suelo para vaciarlo o la huerta para regar",
                    "Balde vacío: mira el agua de cerca para llenarlo",
                    "Acércate al agua para llenar el balde",
                    "Hay muy poca agua para llenarlo",
                    "No se puede colocar aquí",
                    "Estación de trabajo",
                }))
                {
                    Comprobar.Expect(NoticeRules.Prompt(t), Comprobar.IsNull, reason: t);
                }
                Comprobar.Expect(NoticeRules.Prompt(null), Comprobar.IsNull);
            });
            Comprobar.Test("de un aviso compuesto queda solo la parte de acción", () =>
            {
                Comprobar.Expect(NoticeRules.Prompt("Pozo  ·  E  Sacar agua"), "E  Sacar agua");
                Comprobar.Expect(NoticeRules.Prompt("Clic  Picar  ·  Mantener  Zanja o túnel"), "Clic  Picar  ·  Mantener  Zanja o túnel");
                Comprobar.Expect(NoticeRules.Prompt("Elefante  ·  E  Montar  ·  lejos"), "E  Montar");
            });
            Comprobar.Test("sin los dos espacios de la tecla es texto suelto", () =>
            {
                Comprobar.Expect(NoticeRules.IsAction("Entra al claro"), Comprobar.IsFalse);
                Comprobar.Expect(NoticeRules.IsAction("Clicar no"), Comprobar.IsFalse);
                Comprobar.Expect(NoticeRules.IsAction("Tabla"), Comprobar.IsFalse);
                // Una «tecla» de más de 14 letras no es tecla (`parseKeyHints`).
                Comprobar.Expect(NoticeRules.IsAction("Muchísimaspalabras  x"), Comprobar.IsFalse);
                // Solo la tecla, sin acción.
                Comprobar.Expect(NoticeRules.IsAction("E  "), Comprobar.IsFalse);
                Comprobar.Expect(NoticeRules.IsAction("  ●●●"), Comprobar.IsFalse);
            });
        });
        Comprobar.Group("nada de repetir arriba", () =>
        {
            Comprobar.Test("el mismo texto no vuelve mientras sigues intentando", () =>
            {
                var log = new NoticeLog();
                Comprobar.Expect(log.Admit("Necesitas un pico", 0.0), Comprobar.IsTrue);
                // Clic, clic, clic sobre la misma roca: callado.
                for (double t = 1.0; t < 20L; t += 1L)
                {
                    Comprobar.Expect(log.Admit("Necesitas un pico", t), Comprobar.IsFalse, reason: $"{D.S(t)}");
                }
                // Dejas de intentar más que la ventana: vuelve a salir una vez.
                Comprobar.Expect(log.Admit("Necesitas un pico", 19L + NoticeRules.RepeatWindow + 0.1), Comprobar.IsTrue);
            });
            Comprobar.Test("textos distintos salen cada uno", () =>
            {
                var log = new NoticeLog();
                Comprobar.Expect(log.Admit("Necesitas un pico", 0.0), Comprobar.IsTrue);
                Comprobar.Expect(log.Admit("Necesitas un hacha", 0.5), Comprobar.IsTrue);
                Comprobar.Expect(log.Admit("Mochila llena", 0.6), Comprobar.IsTrue);
            });
        });
    }
}
