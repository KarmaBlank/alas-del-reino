// Traducido de test/features/scenery/scenery_keepout_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class SceneryKeepoutTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("la cápsula cubre su segmento y su radio, no más", () =>
        {
            var k = new SceneryKeepout(Vector3.Create(0.0, 0.0, 0.0), Vector3.Create(10.0, 0.0, 0.0), 2.0);
            Comprobar.Expect(k.Covers(Vector3.Create(5.0, 1.9, 0.0)), Comprobar.IsTrue);
            Comprobar.Expect(k.Covers(Vector3.Create(-1.5, 0.0, 0.0)), Comprobar.IsTrue);
            Comprobar.Expect(k.Covers(Vector3.Create(11.9, 0.0, 0.0)), Comprobar.IsTrue);
            Comprobar.Expect(k.Covers(Vector3.Create(5.0, 2.1, 0.0)), Comprobar.IsFalse);
            Comprobar.Expect(k.Covers(Vector3.Create(12.1, 0.0, 0.0)), Comprobar.IsFalse);
            Comprobar.Expect(SceneryKeepout.Any(new DartList<SceneryKeepout>(), new Vector3(default(Vector3.CtorZero))), Comprobar.IsFalse);
        });
    }
}
