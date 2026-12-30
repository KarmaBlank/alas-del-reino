// Traducido de test/core/session/test_sandbox_test.dart.
#nullable disable
namespace Worldloom.Test.Core.Session;

public static partial class TestSandboxTestLib
{

    public static void MainOf()
    {
        var sep = DartPlatform.PathSeparator;
        Comprobar.Test("--prueba guarda junto al real, nunca en alas_del_reino", () =>
        {
            var root = TestSandbox.RootFor($"C:{sep}AD", DartList<string>.Of(new string[] { "--prueba" }));
            Comprobar.Expect(root, $"C:{sep}AD{sep}alas_del_reino_prueba");
            // Los sistemas escriben en <APPDATA>\alas_del_reino: con APPDATA en
            // la carpeta de prueba, eso queda dentro de ella.
            Comprobar.Expect(DartString.StartsWith($"{root}{sep}alas_del_reino", $"C:{sep}AD{sep}alas_del_reino{sep}"), Comprobar.IsFalse);
        });
        Comprobar.Test("--prueba con --jugador 2 usa otra carpeta", () =>
        {
            Comprobar.Expect(TestSandbox.RootFor("X", DartList<string>.Of(new string[] { "--prueba", "--jugador", "2" })), $"X{sep}alas_del_reino_prueba_2");
            Comprobar.Expect(TestSandbox.RootFor("X", DartList<string>.Of(new string[] { "--jugador", "1", "--prueba" })), $"X{sep}alas_del_reino_prueba");
        });
        Comprobar.Test("solo se copian los ajustes", () =>
        {
            Comprobar.Expect(TestSandbox.Copied, DartList<string>.Of(new string[] { "ajustes.json" }));
        });
    }
}
