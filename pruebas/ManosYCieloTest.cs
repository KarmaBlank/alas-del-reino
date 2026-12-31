#nullable disable
using System.Linq;
using Worldloom.Features.Stations.Domain;
using Worldloom.Features.Audio.Domain;
using Worldloom.Features.Flight.Domain;
using Worldloom.Features.Player.Domain;
using Worldloom.Features.Resources.Domain;
using Worldloom.Features.Vegetation.Data;
namespace Worldloom.Test;

/// <summary>Los ids largos, comer, la picada, la tormenta, el metal de las herramientas y la densidad de la hierba.</summary>
public static class ManosYCieloTestLib
{
    const int Rate = (int)SynthLib.MusicRate;
    static void True(bool ok, string why) => Comprobar.Expect(ok, true, reason: why);

    static (double Peak, double Rms) Storm(StormLevels levels, double seconds, double from, params (double Loud, double Far)[] strikes)
    {
        var s = new StormSynth { Volume = 1, Target = levels };
        foreach (var (loud, far) in strikes) s.Strike(loud, far);
        double peak = 0, sum = 0; var n = 0;
        double[] l = new double[1024], r = new double[1024];
        for (var t = 0.0; t < seconds; t += 1024.0 / Rate)
        {
            System.Array.Clear(l); System.Array.Clear(r);
            s.Render(l, r, 1024);
            foreach (var x in l.Concat(r))
            {
                True(double.IsFinite(x), "todo es un número");
                peak = System.Math.Max(peak, System.Math.Abs(x));
                if (t >= from) { sum += x * x; n++; }
            }
        }
        return (peak, System.Math.Sqrt(sum / System.Math.Max(n, 1)));
    }

    public static void MainOf()
    {
        Comprobar.Test("un id de 62 bits no pierde ni un bit al viajar en un cambio", () =>
        {
            var id = NodeIds.Pack(5, 17, 0xABCDE, 0x54321, 0x155, 3);
            Comprobar.Expect(D.Whole((object)id), id);
            Comprobar.Expect(D.WholeOrNull(D.JsonDecode(D.JsonEncode(id))), id);
        });
        Comprobar.Test("el arbusto golpeado se mece hasta ~8° y queda quieto al segundo", () =>
        {
            var top = 0.0;
            for (var t = 0.0; t < 1.0; t += 0.005) top = System.Math.Max(top, System.Math.Abs(ChopTuning.BushSway(t)));
            True(top > 0.1 && top < 0.16, $"llega a {top}");
            True(System.Math.Abs(ChopTuning.BushSway(0.995)) < 0.001 && ChopTuning.BushSway(1.0) == 0 && ChopTuning.BushSway(0) == 0, "empieza y termina quieto");
        });
        Comprobar.Test("la piedra que recoges es la que desaparece", () =>
        {
            foreach (long cell in new[] { 0L, 7, 341, 1023 })
                for (long layer = 0; layer < 4; layer++)
                {
                    var w = new WorldChanges();
                    var a = new WorldAuthority(w);
                    var n = new ResourceNode(id: NodeIds.Pack(3, 17, 654321, 123457, cell, layer), kind: NodeKind.Pebble, @base: Vector3.Create(0.0, 1.0, 0.0), up: Vector3.Create(0.0, 1.0, 0.0));
                    foreach (var c in a.Handle(new DartMap<string, object> { { "k", "tomar" }, { "n", n.Id }, { "j", "yo" }, { "node", WorldAuthorityLib.NodeJson(n) } }, 1.0)) w.Apply(c, me: "yo");
                    Comprobar.Expect(w.PresenceOf(n.Id, 2.0).Show, NodeShow.Gone);
                    // Y guardado y cargado sigue sin estar.
                    var again = new WorldChanges();
                    again.LoadJson(D.AsMap<string, object>(D.JsonDecode(D.JsonEncode(w.ToJson(2.0)))));
                    Comprobar.Expect(again.PresenceOf(n.Id, 2.0).Show, NodeShow.Gone);
                }
        });
        Comprobar.Test("comer: la mano llega a la boca, la comida se achica y se acaba al tragar", () =>
        {
            Comprobar.Expect(EatGesture.Lift(0), 0.0);
            Comprobar.Expect(EatGesture.Lift(EatGesture.Duration), 0.0);
            double last = 1;
            for (var t = 0.0; t < EatGesture.Duration; t += 1 / 120.0)
            {
                True(EatGesture.Left(t) <= last + 1e-9, "nunca crece");
                last = EatGesture.Left(t);
            }
            Comprobar.Expect(last, Comprobar.CloseTo(0, 1e-6));
            Comprobar.Expect(EatGesture.Taken(EatGesture.Swallow), EatGesture.Bites);
            True(EatGesture.Lift(EatGesture.Swallow) > 0.95, "al tragar sigue en la boca");
        });
        Comprobar.Test("cada plato tiene su forma en la mano, no la del guijarro", () =>
        {
            foreach (var d in Worldloom.Features.Cooking.Domain.Dishes.All)
                foreach (var id in new[] { d.Id, d.FineId, d.BurntId })
                    foreach (var up in new[] { -1, 1 })
                        True(Worldloom.Features.Resources.Data.FoodMesh.Dish(id, up).TriangleCount > 60, id);
            True(Worldloom.Features.Resources.Data.FoodMesh.Dish("piedra", 1) is null, "una piedra no es comida");
        });
        Comprobar.Test("todo lo que se fabrica dice qué es o para qué sirve", () =>
        {
            var mute = new System.Collections.Generic.List<string>();
            foreach (var r in Worldloom.Features.Inventory.Domain.Recipes.All)
                if (Worldloom.Features.Inventory.Domain.ItemUse.Of(r.Result) == "Un material.") mute.Add(r.Result);
            True(mute.Count == 0, string.Join(", ", mute));
        });
        Comprobar.Test("picar mirando: el paisaje no pica, y derecho abajo es derecho abajo", () =>
        {
            Comprobar.Expect(DiveLook.Of(0.3), 0.0);
            Comprobar.Expect(DiveLook.Of(System.Math.PI / 2), Comprobar.CloseTo(System.Math.PI / 2, 1e-9));
            for (var d = 0.0; d < 1.5; d += 0.01) True(DiveLook.Of(d + 0.01) >= DiveLook.Of(d), "nunca va para atrás");
        });
        Comprobar.Test("la tormenta se oye, no satura, y con cielo limpio calla", () =>
        {
            var clear = Storm(new(0, 0, 0), 2, 0);
            var full = Storm(new(1, 1, 0), 9, 4, (1, 60));
            var roof = Storm(new(1, 1, 1), 9, 4);
            var open = Storm(new(1, 1, 0), 9, 4);
            Comprobar.Expect(clear.Peak, 0.0);
            True(open.Rms > 0.01, $"se oye: {open.Rms:0.0000}");
            True(full.Peak < 1, $"no satura: {full.Peak:0.00}");
            True(roof.Rms < open.Rms * 0.6, $"bajo techo queda afuera: {roof.Rms:0.0000} de {open.Rms:0.0000}");
        });
        Comprobar.Test("el trueno de cerca es más fuerte que el de lejos", () =>
        {
            var near = Storm(new(0, 0, 0), 5, 0, (1, 40));
            var far = Storm(new(0, 0, 0), 5, 0, (0.4, 1500));
            True(far.Rms > 1e-4, $"el de lejos se oye: {far.Rms:0.00000}");
            True(near.Peak > far.Peak * 2, $"{near.Peak:0.000} contra {far.Peak:0.000}");
        });
        Comprobar.Test("cada herramienta lleva el color de su metal", () =>
        {
            foreach (var t in ToolTiers.All)
                Comprobar.Expect(ToolTiers.MetalOf(t.Id) is not null, t.Tier >= ToolTiers.Copper);
            Comprobar.Expect(ToolTiers.MetalOf(null) is null, true);
        });
        Comprobar.Test("más densidad agrega matas sin mover las de siempre", () =>
        {
            GrassTileMesh Of(double k) => GrassTileMeshLib.BuildGrassTileMesh(quadSize: 1.0, amount: k);
            GrassTileMesh half = Of(0.5), usual = Of(1), twice = Of(2);
            Comprobar.Expect(half.Positions.SequenceEqual(usual.Positions.Take(half.Positions.Length)), true);
            Comprobar.Expect(usual.Positions.SequenceEqual(twice.Positions.Take(usual.Positions.Length)), true);
            Comprobar.Expect(twice.VertexCount / (double)usual.VertexCount, Comprobar.CloseTo(2, 0.15));
            Comprobar.Expect(GrassTileMeshLib.BuildGrassTileMesh(quadSize: 1.0).Positions.SequenceEqual(usual.Positions), true);
        });
    }
}
