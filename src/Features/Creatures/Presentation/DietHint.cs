#nullable disable
namespace Worldloom.Features.Creatures.Presentation;

/// <summary>
/// Lo que come la salvaje que miras (`criaturas.md` §17.10.10): sale abajo cuando
/// te acercas agachado o con comida en la mano. Dibujos, no texto.
/// </summary>
public class DietHint(ValueNotifier<CreatureControllerLive> of) : StatelessWidget
{
    /// <summary>Hasta dónde sale (u) y cuánto hay que apuntarle.</summary>
    public const double Reach = 10;
    public static double Aim = 0.94;
    static CreatureControllerLive _last;

    /// <summary>A quién miras, o null.</summary>
    public static CreatureControllerLive Find(CreatureController c)
    {
        var g = c.Game;
        if (g.LocalState.Mounted || c.TameIntro.Value || c.Fed is not null) return null;
        var held = c.InHand?.Invoke();
        if (!g.Crouch.Crouched && TameDiet.FoodOf(held) is null && Dishes.OfItem(held ?? "") is null) return null;
        CreatureControllerLive best = null;
        double most = Aim;
        foreach (var l in c._live.Values)
        {
            if (l.Leaving || l.Fade < 0.5 || l.Hold || l.Drive is not null || l.Trust.Ready || ReferenceEquals(l, c._companion)) continue;
            var to = l.Body.Center - g.CameraPosition;
            double d = to.Length;
            if (d < 1e-6 || l.Body.Center.DistanceTo(g.LocalState.Rider.Position) > Reach) continue;
            double a = to.Dot(g.CameraLook) / d;
            if (a > most) (best, most) = (l, a);
        }
        return best;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new RepaintBoundary(child: new ValueListenableBuilder<CreatureControllerLive>(valueListenable: of, builder: (_, l, _) =>
        {
            _last = l ?? _last;
            if (_last is not { } s) return new SizedBox(default(SizedBox.CtorShrink));
            var (best, also) = Meals.Of(s.Genome.Species, grown: s.Genome.Growth >= 1);
            return new Align(alignment: new Alignment(0.0, 0.56), child: new UiFade(visible: l is not null, child: new UiCard(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k), child: new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(also is null
                ? [Food(k, best, 2)]
                : [Food(k, best, 2), new SizedBox(width: UiSpace.Lg * k), Food(k, also, 1)])))));
        }));
    }

    /// <summary>Una comida y cuánto le gusta, en corazones.</summary>
    public static Widget Food(double k, string item, int hearts) => new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(
    [
        new ItemIcon(item, size: 34 * k),
        new SizedBox(width: UiSpace.Xs * k),
        new SizedBox(width: hearts * 20 * k, height: 20 * k, child: new CustomPaint(painter: new RowOfHearts(hearts, k))),
    ]));
}

/// <summary>[n] corazones llenos en fila.</summary>
public sealed class RowOfHearts(int n, double k) : CustomPainter
{
    public override void Paint(Canvas canvas, Size size)
    {
        double w = size.Width / n;
        for (int i = 0; i < n; i++) HeartsPainter.Full(canvas, w * (i + 0.5), size.Height / 2, w * 0.38, 1.4 * k);
    }
    public override bool ShouldRepaint(CustomPainter old) => false;
}
