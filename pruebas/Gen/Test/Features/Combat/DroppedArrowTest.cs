// Traducido de test/features/combat/dropped_arrow_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class DroppedArrowTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("la flecha tirada se dibuja como flecha acostada, no como guijarro", () =>
        {
            var b = ResourceMeshes.Item(CombatItems.Flecha).Bounds;
            double @long = b.Max.Z - b.Min.Z;
            Comprobar.Expect(@long, Comprobar.CloseTo(ArrowMesh.Length, 0.01));
            // Acostada: más larga que alta, apoyada sobre el suelo.
            Comprobar.Expect(b.Max.Y - b.Min.Y, Comprobar.LessThan(@long / 4L));
            Comprobar.Expect(b.Min.Y, Comprobar.GreaterThanOrEqualTo(-0.001));
            // Centrada: el objeto suelto gira sobre su centro.
            Comprobar.Expect(System.Math.Abs((b.Max.Z + b.Min.Z)), Comprobar.LessThan(0.01));
        });
    }
}
