// Traducido de test/features/guide/first_tips_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Guide;

public static partial class FirstTipsTestLib
{

    public static TipFacts Facts(DartSet<string> bag, string held = null, bool fighting = false)
    {
        return new TipFacts(has: ((a0) => bag.Contains(a0)), held: held, fighting: fighting);
    }

    /// <summary>Los avisos de primera vez (`guia.md` §2.1).</summary>
    public static void MainOf()
    {
        Comprobar.Test("los objetos existen, los ids no se repiten y el texto es corto", () =>
        {
            Comprobar.Expect(D.Build(new DartSet<string>(), l1_ =>
            {
                foreach (var t in FirstTipsLib.FirstTipsOf)
                {
                    l1_.Add(t.Id);
                }
            }).Length, FirstTipsLib.FirstTipsOf.Length);
            var known = D.Build(new DartSet<string>(), l2_ =>
            {
                foreach (var d in Items.All)
                {
                    l2_.Add(d.Id);
                }
            });
            foreach (var t in FirstTipsLib.FirstTipsOf)
            {
                Comprobar.Expect(known.ContainsAll(t.Items), Comprobar.IsTrue, reason: $"{t.Id} {D.S(t.Items)}");
                Comprobar.Expect(t.Items.IsNotEmpty || (t.When is not null), Comprobar.IsTrue, reason: t.Id);
                Comprobar.Expect(DartString.Length(t.Body), Comprobar.LessThanOrEqualTo(170L), reason: t.Id);
                Comprobar.Expect(t.Keys, Comprobar.IsNotEmpty, reason: t.Id);
            }
        });
        Comprobar.Test("al tomar el hacha en la mano, avisa enseguida y una sola vez", () =>
        {
            var q = new FirstTips();
            var f = FirstTipsTestLib.Facts(DartSet<string>.Of(new string[] { "hacha_piedra" }), held: "hacha_piedra");
            Comprobar.Expect(q.Update(f, 0.25), Comprobar.IsTrue);
            Comprobar.Expect(q.Current.Id, "hacha");
            for (double t = 0.0; t < 60L; t += 0.25)
            {
                q.Update(f, 0.25);
            }
            Comprobar.Expect(q.Current, Comprobar.IsNull);
            // La de hierro no lo repite.
            q.Update(FirstTipsTestLib.Facts(DartSet<string>.Of(new string[] { "hacha_hierro" }), held: "hacha_hierro"), 0.25);
            Comprobar.Expect(q.Current, Comprobar.IsNull);
        });
        Comprobar.Test("en la mochila avisa a los 5 s, de a uno y con pausa", () =>
        {
            var q = new FirstTips();
            var f = FirstTipsTestLib.Facts(DartSet<string>.Of(new string[] { "pico_piedra", "espada" }));
            q.Update(f, 4.0);
            Comprobar.Expect(q.Current, Comprobar.IsNull);
            q.Update(f, 1.0);
            Comprobar.Expect(q.Current.Id, "espada");
            q.Update(f, FirstTips.ShowFor);
            Comprobar.Expect(q.Current, Comprobar.IsNull);
            q.Update(f, FirstTips.Pause - 0.5);
            Comprobar.Expect(q.Current, Comprobar.IsNull);
            q.Update(f, 0.5);
            Comprobar.Expect(q.Current.Id, "pico");
        });
        Comprobar.Test("en una pelea solo salen los de pelear", () =>
        {
            var q = new FirstTips();
            q.Update(FirstTipsTestLib.Facts(DartSet<string>.Of(new string[] { "hacha_piedra" }), held: "hacha_piedra"), 0.25);
            Comprobar.Expect(q.Current.Id, "hacha");
            var f = FirstTipsTestLib.Facts(DartSet<string>.Of(new string[] { "pico_piedra" }), held: "pico_piedra", fighting: true);
            q.Update(f, 0.25);
            Comprobar.Expect(q.Current, Comprobar.IsNull);
            q.Update(f, 0.25);
            Comprobar.Expect(q.Current.Id, "pelea");
            q.Update(f, FirstTips.ShowFor);
            q.Update(f, 30.0);
            Comprobar.Expect(q.Current, Comprobar.IsNull);
        });
        Comprobar.Test("oculta o de una partida vieja: lo que hay cuenta como visto", () =>
        {
            var old = new FirstTips(prime: true);
            Comprobar.Expect(old.Update(FirstTipsTestLib.Facts(DartSet<string>.Of(new string[] { "espada" })), 0.25), Comprobar.IsTrue);
            Comprobar.Expect(old.Seen, DartSet<string>.Of(new string[] { "espada" }));
            Comprobar.Expect(old.Current, Comprobar.IsNull);
            // Lo nuevo de después sí avisa.
            old.Update(FirstTipsTestLib.Facts(DartSet<string>.Of(new string[] { "espada", "cana" }), held: "cana"), 0.25);
            Comprobar.Expect(old.Current.Id, "cana");
            var hidden = new FirstTips();
            hidden.Update(FirstTipsTestLib.Facts(DartSet<string>.Of(new string[] { "cana" })), 1.0, silent: true);
            Comprobar.Expect(hidden.Seen, DartSet<string>.Of(new string[] { "cana" }));
        });
        Comprobar.Test("con otra tarjeta en su lugar, espera", () =>
        {
            var q = new FirstTips();
            var f = FirstTipsTestLib.Facts(DartSet<string>.Of(new string[] { "cana" }), held: "cana");
            Comprobar.Expect(q.Update(f, 10.0, blocked: true), Comprobar.IsFalse);
            q.Update(f, 0.25);
            Comprobar.Expect(q.Current.Id, "cana");
        });
    }
}
