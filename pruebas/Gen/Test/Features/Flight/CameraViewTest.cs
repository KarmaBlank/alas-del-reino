// Traducido de test/features/flight/camera_view_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Flight;

public static partial class CameraViewTestLib
{

    // F3 cambia la vista; la rueda es la barra (`primera_persona.md` §3.2).
    public static void MainOf()
    {
        Comprobar.Test("F3 recorre 1.ª → 3.ª detrás → 3.ª de frente → 1.ª", () =>
        {
            Comprobar.Expect(CameraView.First.Next, CameraView.Behind);
            Comprobar.Expect(CameraView.Behind.Next, CameraView.Front);
            Comprobar.Expect(CameraView.Front.Next, CameraView.First);
        });
        Comprobar.Test("la vista sale de lo que tiene la cámara", () =>
        {
            Comprobar.Expect(CameraView.Of(firstPerson: true, facing: false), CameraView.First);
            // En 1.ª, «de frente» no cuenta (queda para el paso a los ojos).
            Comprobar.Expect(CameraView.Of(firstPerson: true, facing: true), CameraView.First);
            Comprobar.Expect(CameraView.Of(firstPerson: false, facing: false), CameraView.Behind);
            Comprobar.Expect(CameraView.Of(firstPerson: false, facing: true), CameraView.Front);
            Comprobar.Expect(CameraView.Front.Facing, Comprobar.IsTrue);
            Comprobar.Expect(CameraView.Behind.FirstPerson, Comprobar.IsFalse);
        });
        Comprobar.Test("los controles (F1) dicen F3 y ya no hablan de zoom con la rueda", () =>
        {
            var keys = D.Build(new DartList<(string, string)>(), l1_ =>
            {
                foreach (var it2_ in ControlsLib.ControlSections)
                {
                    var rows = it2_.Item2;
                    l1_.AddAll(rows);
                }
            });
            Comprobar.Expect(keys.Any(((string, string) r) => (r.Item1 == "F3") && DartString.Contains(r.Item2, "vista")), Comprobar.IsTrue);
            foreach (var it3_ in keys)
            {
                var key = it3_.Item1;
                var action = it3_.Item2;
                if (DartString.Contains(DartString.ToLowerCase(key), "rueda"))
                {
                    Comprobar.Expect(DartString.ToLowerCase(action), Comprobar.IsNot(Comprobar.Contains("zoom")), reason: key);
                }
            }
        });
    }
}
