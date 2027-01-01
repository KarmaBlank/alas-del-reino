#nullable disable
namespace Worldloom.Test.Features.Guide;


/// <summary>El consejo que se pide (`guia.md` §2.1).</summary>
public static class ConsejoTestLib
{
    static string With(string[] items, long bases = 0, long bonded = 0, long stations = 0, double health = 1) =>
        Advice.For(new TipFacts(i => System.Array.IndexOf(items, i) >= 0, health: health, bases: bases, bonded: bonded, stations: stations));

    public static void MainOf()
    {
        Comprobar.Test("el consejo va de lo primero a lo último", () =>
        {
            Comprobar.Expect(With([]), Comprobar.Contains("primeras herramientas"));
            Comprobar.Expect(With(["hacha_piedra"]), Comprobar.Contains("pico"));
            Comprobar.Expect(With(["hacha_piedra", "pico_piedra"]), Comprobar.Contains("fogata"));
            Comprobar.Expect(With(["hacha_piedra", "pico_piedra", "martillo"]), Comprobar.Contains("mesa de trabajo"));
            Comprobar.Expect(With(["hacha_piedra", "pico_piedra"], bases: 1, stations: 1), Comprobar.Contains("criatura"));
            Comprobar.Expect(With(["hacha_piedra", "pico_piedra"], bases: 1, bonded: 1, stations: 1), Comprobar.Contains("cobre"));
            Comprobar.Expect(With([], health: 0.2), Comprobar.Contains("poca vida"));
        });
        Comprobar.Test("con todo hecho, invita a explorar", () =>
            Comprobar.Expect(Advice.For(new TipFacts(_ => true, bases: 1, bonded: 1, stations: 1, workers: 1, powers: new ThreadPowers(1L << 40 | 0xFF))), Advice.Free));
    }
}
