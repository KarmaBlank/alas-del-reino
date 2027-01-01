#nullable disable
namespace Worldloom.Features.Creatures.Presentation;

/// <summary>
/// Cómo se doma, la primera vez (`criaturas.md` §17.10.1): tres imágenes de la
/// criatura que tienes delante, cada una con su tecla. Se va sola, con Enter o
/// con la X.
/// </summary>
public class TameIntroCard(ValueNotifier<bool> show, System.Func<CreatureControllerLive> of, System.Action onClose) : StatelessWidget
{
    static CreatureControllerLive _for;
    static readonly Image[] _scenes = new Image[3];
    static readonly ValueNotifier<long> _ready = new(0);

    static void Ask(CreatureControllerLive l, bool rides)
    {
        if (ReferenceEquals(l, _for)) return;
        _for = l;
        System.Array.Clear(_scenes);
        for (int n = 0; n < 3; n++)
        {
            int step = n;
            WorkerPool.Heavy.Run(((CreatureGenome G, int Step, bool Rides, double[] Food) q) => TamingScenes.Of(q.G, q.Step, q.Rides, q.Food), (l.Genome, step, rides, Meals.ColorOf(Meals.Of(l.Genome.Species, l.Genome.Growth >= 1).Best))).Then((byte[] px) =>
            {
                if (!ReferenceEquals(l, _for)) return;
                _scenes[step] = new Image(TamingScenes.Wide, TamingScenes.High, px);
                _ready.Value++;
            });
        }
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new ValueListenableBuilder<bool>(valueListenable: show, builder: (_, visible, _) =>
        {
            if (of() is not { } l) return new SizedBox(default(SizedBox.CtorShrink));
            bool rides = CreatureController.Live.WildRide._wants(l);
            Ask(l, rides);
            return new Align(alignment: new Alignment(0.0, -0.5), child: new IgnorePointer(ignoring: !visible, child: new UiFade(visible: visible, child: new UiCard(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Lg * k), child: new Stack(clipBehavior: Clip.None, children: DartList<Widget>.Of(
            [
                new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(
                [
                    Step(k, 0, new UiKey("C"), null),
                    new SizedBox(width: UiSpace.Xl * k),
                    Step(k, 1, new UiKey("Clic"), What(k, l)),
                    new SizedBox(width: UiSpace.Xl * k),
                    Step(k, 2, rides ? new UiKey("E") : new UiKeyHint(keyLabel: "H", action: "mantén"), new SizedBox(width: 3 * 26 * k, height: 26 * k, child: new CustomPaint(painter: new RowOfHearts(3, k)))),
                ])),
                new Positioned(top: (-UiSpace.Md) * k, right: (-UiSpace.Md) * k, child: new CloseX(k: k, onTap: onClose)),
            ]))))));
        });
    }

    static Widget What(double k, CreatureControllerLive l)
    {
        var (best, also) = Meals.Of(l.Genome.Species, l.Genome.Growth >= 1);
        return also is null ? DietHint.Food(k * 0.8, best, 2) : new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of([DietHint.Food(k * 0.8, best, 2), new SizedBox(width: UiSpace.Sm * k), DietHint.Food(k * 0.8, also, 1)]));
    }

    static Widget Step(double k, int n, Widget key, Widget with) => new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(
    [
        new ValueListenableBuilder<long>(valueListenable: _ready, builder: (_, _, _) => new SizedBox(width: 236 * k, height: 150 * k, child: _scenes[n] is { } i ? new CustomPaint(painter: new ScenePainter(i)) : new SizedBox(width: 236 * k, height: 150 * k))),
        new SizedBox(height: UiSpace.Sm * k),
        new SizedBox(height: 28 * k, child: new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(with is null ? [key] : [key, new SizedBox(width: UiSpace.Sm * k), with]))),
    ]));

    sealed class ScenePainter(Image image) : CustomPainter
    {
        readonly Image _image = image;
        public override void Paint(Canvas canvas, Size size) => canvas.DrawImageRect(_image, new Rect(0, 0, _image.Width, _image.Height), Offset.Zero & size, new global::Worldloom.Interfaz.Paint { FilterQuality = FilterQuality.Medium });
        public override bool ShouldRepaint(CustomPainter old) => ((ScenePainter)old)._image != _image;
    }
}
