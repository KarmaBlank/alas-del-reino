// Traducido de test/features/player/hand_pose_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class HandPoseTestLib
{

    /// <summary>
    /// Las poses de la vista en 1.ª persona (`primera_persona.md` §4), en el
    /// espacio de la vista: x a la derecha de la pantalla, y arriba, z
    /// adelante.
    /// </summary>
    public static void MainOf()
    {
        var (arm, item, torch) = HandView.GuardPoses;
        // applyQuaternion es la rotación de verdad (como la del nodo);
        // Quaternion.rotated gira al revés.
        Vector3 rot(Quaternion q, Vector3 v)
        {
            var o1_ = v.Clone();
            o1_.ApplyQuaternion(q);
            return o1_;
        }
        Comprobar.Test("el antebrazo sale hacia la esquina de abajo a la derecha", () =>
        {
            var elbow = rot(arm, Vector3.Create(0.0, 0.0, -1.0));
            Comprobar.Expect(elbow.X, Comprobar.GreaterThan(0.2), reason: "hacia la derecha");
            Comprobar.Expect(elbow.Y, Comprobar.LessThan(-0.2), reason: "hacia abajo");
            Comprobar.Expect(elbow.Z, Comprobar.LessThan(-0.5), reason: "hacia la cámara");
        });
        Comprobar.Test("la herramienta: cabeza arriba y adelante, filo hacia adentro", () =>
        {
            var q = arm * item;
            var head = rot(q, Vector3.Create(0.0, -1.0, 0.0));
            Comprobar.Expect(head.Y, Comprobar.GreaterThan(0.6));
            Comprobar.Expect(head.Z, Comprobar.GreaterThan(0.3));
            Comprobar.Expect(head.X, Comprobar.LessThan(0L), reason: "apenas hacia el centro");
            var edge = rot(q, Vector3.Create(1.0, 0.0, 0.0));
            Comprobar.Expect(edge.X, Comprobar.LessThan(-0.7), reason: "de perfil, hacia adentro");
        });
        Comprobar.Test("la antorcha: llama arriba, sin cruzar al centro", () =>
        {
            var flame = rot(arm * torch, Vector3.Create(0.0, -1.0, 0.0));
            Comprobar.Expect(flame.Y, Comprobar.GreaterThan(0.7));
            Comprobar.Expect(flame.X, Comprobar.GreaterThanOrEqualTo(0L));
        });
        Comprobar.Test("tajo: mango adelante y filo a la izquierda; pico: cabeza abajo", () =>
        {
            var (strike, down) = HandView.StrikePoses;
            var head = rot(strike * item, Vector3.Create(0.0, -1.0, 0.0));
            Comprobar.Expect(head.Z, Comprobar.GreaterThan(0.99));
            Comprobar.Expect(rot(strike * item, Vector3.Create(1.0, 0.0, 0.0)).X, Comprobar.LessThan(-0.99));
            Comprobar.Expect(rot(down * item, Vector3.Create(1.0, 0.0, 0.0)).Y, Comprobar.LessThan(-0.99));
        });
        Comprobar.Test("la manga sale de la pantalla antes del plano cercano (0,1 u)", () =>
        {
            // Con el campo de visión más abierto: 100° + 16° de velocidad.
            double tanY = System.Math.Tan((58L * System.Math.PI) / 180L);
            var fist = Vector3.Create(HandView.HoldX, HandView.HoldY, HandView.HoldZ);
            var elbow = rot(arm, Vector3.Create(0.0, 0.0, -1.0));
            double t = (fist.Z - 0.1) / (-elbow.Z);
            var cut = fist + (elbow * t);
            Comprobar.Expect(cut.Y / cut.Z, Comprobar.LessThan(-tanY), reason: "el corte queda bajo el borde de abajo");
            double sleeveEnd = (0.04 + HandView.SleeveLength) * TravelerBody.Scale * HandView.HandScale;
            Comprobar.Expect(sleeveEnd, Comprobar.GreaterThan(t), reason: "la manga llega hasta el borde");
        });
        Comprobar.Test("la piel y la manga se leen sin luz del mundo (§18.24)", () =>
        {
            var r2_ = HandView.ArmColors;
            var skin = r2_[0];
            var fingers = r2_[1];
            var sleeve = r2_[2];
            var cuff = r2_[3];
            // Colores lineales enteros (la vista no recibe la luz del mundo): un
            // tostado claro, nunca blanco ni oscuro.
            Comprobar.Expect(skin.X, Comprobar.InInclusiveRange(0.5, 0.85));
            Comprobar.Expect(skin.Y, Comprobar.InInclusiveRange(0.25, 0.5));
            Comprobar.Expect(skin.X, Comprobar.GreaterThan(skin.Y));
            Comprobar.Expect(skin.Y, Comprobar.GreaterThan(skin.Z));
            Comprobar.Expect(fingers.X, Comprobar.LessThan(skin.X));
            Comprobar.Expect(sleeve.Z, Comprobar.GreaterThan(sleeve.X), reason: "la manga es azul");
            Comprobar.Expect(sleeve.Z, Comprobar.GreaterThan(0.4), reason: "clara, no un tubo oscuro");
            Comprobar.Expect(cuff.Z, Comprobar.LessThan(sleeve.Z));
        });
    }
}
