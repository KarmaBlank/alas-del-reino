#nullable disable
namespace Worldloom.Features.Creatures.Presentation;

/// <summary>El retrato de una criatura (`inventario.md` §2.3); mientras se pinta, su color.</summary>
public class PortraitView(CreatureGenome pal, BirdGenome bird, long color, double size) : StatelessWidget
{
    static readonly System.Collections.Generic.Dictionary<string, Image> _done = [];
    static readonly System.Collections.Generic.HashSet<string> _asked = [];
    static readonly ValueNotifier<long> _ready = new(0);

    static string KeyOf(CreatureGenome p, BirdGenome b) => p is null ? $"ave-{b.Seed}" : $"{p.Species.Number}-{p.Seed}-{System.Math.Round(p.Growth, 1)}-{p.Rare}-{p.Coat}";

    static void Ask(string key, CreatureGenome p, BirdGenome b)
    {
        if (!_asked.Add(key)) return;
        WorkerPool.Heavy.Run((object _) => p is null ? Portrait.Of(b) : Portrait.Of(p), null).Then((byte[] px) =>
        {
            _done[key] = new Image(Portrait.Side, Portrait.Side, px);
            _ready.Value++;
        });
    }

    public override Widget Build(BuildContext context)
    {
        var key = KeyOf(pal, bird);
        Ask(key, pal, bird);
        return new ValueListenableBuilder<long>(valueListenable: _ready, builder: (_, _, _) => _done.TryGetValue(key, out var image)
            ? new CustomPaint(size: new Size(size, size), painter: new P(image))
            : new SizedBox(width: size, height: size, child: new Center(child: new Dot(color, size / 40))));
    }

    sealed class P(Image image) : CustomPainter
    {
        readonly Image _image = image;
        public override void Paint(Canvas canvas, Size size) =>
            canvas.DrawImageRect(_image, new Rect(0, 0, _image.Width, _image.Height), Offset.Zero & size, new global::Worldloom.Interfaz.Paint { FilterQuality = FilterQuality.Medium });
        public override bool ShouldRepaint(CustomPainter old) => ((P)old)._image != _image;
    }
}

/// <summary>Su color en un punto, mientras se pinta el retrato.</summary>
public class Dot(long color, double k) : StatelessWidget
{
    public override Widget Build(BuildContext context) => new Container(width: 16 * k, height: 16 * k, decoration: new BoxDecoration(shape: BoxShape.Circle, color: new global::Worldloom.Interfaz.Color(0xff000000L | color), border: Border.All(color: UiColors.Ink, width: k)));
}
