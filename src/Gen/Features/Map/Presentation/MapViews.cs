// Traducido de features/map/presentation/map_views.dart.
#nullable disable
namespace Worldloom.Features.Map.Presentation;


/// <summary>
/// El minimapa de abajo a la derecha (`mapa_y_marcas.md` §2): lo
/// cartografiado, tu flecha, la N, tus marcas y (en el coop) los demás,
/// sin nombres ni distancias.
/// </summary>
public partial class MiniMap : StatelessWidget
{
    public readonly MapController Map;
    /// <summary>Los demás jugadores y la meta del tutorial (id −2) del radar.</summary>
    public readonly ValueListenable<DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>> Others;
    public readonly double Size;

    public MiniMap(MapController map, ValueListenable<DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>> others, Key key = null, double size = 150.0) : base(key: key)
    {
        this.Map = map;
        this.Others = others;
        this.Size = size;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new IgnorePointer(child: new SizedBox(width: Size * k, height: Size * k, child: new CustomPaint(painter: new MiniPainter(Map, Others, k))));
    }
}

public partial class MiniPainter : CustomPainter
{
    public readonly MapController Map;
    public readonly ValueListenable<DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>> Others;
    public readonly double K;

    public MiniPainter(MapController map, ValueListenable<DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>> others, double k) : base(repaint: Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { map, others })))
    {
        this.Map = map;
        this.Others = others;
        this.K = k;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        var c = size.Center(Offset.Zero);
        double r = size.ShortestSide / 2L;
        var circle = new Path();
        circle.AddOval(new Rect(default(Rect.CtorFromCircle), center: c, radius: r - 1L));
        canvas.DrawCircle(c + new Offset(0.0, 3L * K), r - 1L, D.Also(new global::Worldloom.Interfaz.Paint(), o1_ =>
        {
            o1_.Color = UiColors.Shadow;
            o1_.MaskFilter = new MaskFilter(default(MaskFilter.CtorBlur), BlurStyle.Normal, 5L * K);
        }));
        canvas.DrawCircle(c, r - 1L, D.Also(new global::Worldloom.Interfaz.Paint(), o2_ => { o2_.Color = UiColors.PaperSolid; }));
        double range = MapController.MiniRange;
        double pxPerU = (r - 1L) / range;
        var view = new MapProjection(Map.Me, Map.PlanetRadius, heading: Map.Heading);
        var img = ((MapImage)(object)Map.Mini.Value);
        var o3_ = canvas;
        o3_.Save();
        o3_.ClipPath(circle);
        o3_.Translate(c.Dx, c.Dy);
        if (img is not null)
        {
            MapViewsLib.PaintMapImage(canvas, img, view, pxPerU, Map.PlanetRadius);
        }
        canvas.Restore();
        canvas.DrawCircle(c, r - 1L, D.Also(new global::Worldloom.Interfaz.Paint(), o4_ =>
        {
            o4_.Style = PaintingStyle.Stroke;
            o4_.StrokeWidth = 1.6 * K;
            o4_.Color = UiColors.InkSoft;
        }));
        // La N, en el borde, hacia el norte.
        double nb = -view.BearingOf(Vector3.Create(0.0, 1.0, 0.0));
        var npos = c + (new Offset(System.Math.Sin(-nb), -System.Math.Cos(-nb)) * (r - 9L * K));
        var tp = new TextPainter(text: new TextSpan(text: "N", style: new TextStyle(color: UiColors.Ink, fontSize: UiFontSize.Tiny * K, fontWeight: FontWeight.W800, shadows: DartList<Shadow>.Unmodifiable(new Shadow[] { new Shadow(blurRadius: 3.0, color: UiColors.PaperSolid) }))), textDirection: TextDirection.Ltr);
        tp.Layout();
        tp.Paint(canvas, npos - new Offset(tp.Width / 2L, tp.Height / 2L));
        // Tus marcas: el ícono; fuera de alcance, más chico en el borde.
        double inner = r - 9L * K;
        foreach (var m in Map.Marks.All)
        {
            (double X, double Y) q = view.ToPlane(m.Dir);
            var v = new Offset(q.X * pxPerU, (-q.Y) * pxPerU);
            double s = 6.0 * K;
            if (v.Distance > inner)
            {
                v = (v / v.Distance) * inner;
                s = 4.0 * K;
            }
            MapViewsLib.PaintMarkIcon(canvas, m.Icon, c + v, s);
        }
        // Los demás (coop): un punto, sin texto.
        var stroke = new global::Worldloom.Interfaz.Paint();
        stroke.Style = PaintingStyle.Stroke;
        stroke.StrokeWidth = 1.2;
        stroke.Color = UiColors.Ink;
        foreach ((double Distance, bool Edge, long Height, long Id, string Name, double X, double Y) b in ((DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>)(object)Others.Value))
        {
            var p = c + new Offset(b.X * inner, (-b.Y) * inner);
            var color = CoopRadar.ColorOf(b.Id);
            if (b.Id >= 0)
            {
                var o5_ = canvas;
                o5_.DrawCircle(p, (b.Edge ? 3.5 : 4.5) * K, D.Also(new global::Worldloom.Interfaz.Paint(), o6_ => { o6_.Color = color; }));
                o5_.DrawCircle(p, (b.Edge ? 3.5 : 4.5) * K, stroke);
            }
        }
        MapViewsLib._paintArrow(canvas, c, K, 0.0);
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        MiniPainter old = (MiniPainter)old_;
        return (old.Map != Map) || (old.Others != Others) || (old.K != K);
    }
}

/// <summary>
/// El mapa a pantalla completa (M): papel del cuaderno, norte arriba,
/// rueda para acercar, arrastrar para mover, clic para marcar o quitar,
/// clic derecho para el haz.
/// </summary>
public partial class MapScreen : StatefulWidget
{
    public readonly MapController Map;
    public readonly System.Action OnClose;

    public MapScreen(MapController map, System.Action onClose, Key key = null) : base(key: key)
    {
        this.Map = map;
        this.OnClose = onClose;
    }

    public override State<MapScreen> CreateState()
    {
        return new MapScreenState();
    }
}

public partial class MapScreenState : State<MapScreen>
{
    public Offset _down;
    public double _moved = 0.0;

    public MapController Map
    {
        get => ((MapScreen)(object)Widget).Map;
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new LayoutBuilder(builder: (BuildContext context2, BoxConstraints box) =>
        {
            double side = System.Math.Min(box.MaxWidth, box.MaxHeight - 150L * k) * 0.92;
            return new Container(color: UiColors.Scrim, alignment: Alignment.Center, child: new Column(mainAxisSize: MainAxisSize.Min, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                _title(k),
                new SizedBox(height: 8L * k),
                new Container(width: side, height: side, decoration: new BoxDecoration(color: UiColors.PaperSolid, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 10L * k), border: Border.All(color: UiColors.InkSoft, width: 2L * k), boxShadow: DartList<BoxShadow>.Of(new BoxShadow[]
                {
                    new BoxShadow(color: UiColors.Shadow, blurRadius: 18L * k, offset: new Offset(0.0, 6L * k)),
                })), clipBehavior: Clip.AntiAlias, child: new Listener(onPointerDown: (PointerDownEvent e) => { _pointerDown(e, side); }, onPointerMove: (PointerMoveEvent e) => { _pointerMove(e, side); }, onPointerUp: (PointerUpEvent e) => { _pointerUp(e, side); }, onPointerSignal: (PointerSignalEvent e) =>
                {
                    if (e is PointerScrollEvent)
                    {
                        Map.ZoomBig(((PointerScrollEvent)e).ScrollDelta.Dy / 100L);
                    }
                }, child: new CustomPaint(size: new Size(side, side), painter: new BigPainter(Map, k)))),
                new SizedBox(height: 10L * k),
                _palette(k),
            })));
        });
    }

    public global::Worldloom.Interfaz.Widget _title(double k)
    {
        return new Text("Mapa", style: UiText.Title(k, color: UiColors.OnWorld).CopyWith(shadows: UiShadows.Text));
    }

    public global::Worldloom.Interfaz.Widget _palette(double k)
    {
        return new ValueListenableBuilder<MarkIcon>(valueListenable: Map.Icon, builder: (BuildContext context, MarkIcon chosen, global::Worldloom.Interfaz.Widget _1) => new Container(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: 14L * k, vertical: 8L * k), decoration: new BoxDecoration(color: UiColors.PaperSolid, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 10L * k), border: Border.All(color: UiColors.InkSoft, width: 1.5 * k)), child: new Column(mainAxisSize: MainAxisSize.Min, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new Row(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l7_ =>
            {
                foreach (var it8_ in MarkIcon.Values.Indexed)
                {
                    long i = it8_.Item1;
                    var icon = it8_.Item2;
                    l7_.Add(new GestureDetector(onTap: () => { Map.Icon.Value = icon; }, child: new Container(margin: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: 4L * k), width: 44L * k, height: 44L * k, decoration: new BoxDecoration(color: (icon == chosen) ? (Color)(UiColors.Ink.WithValues(alpha: 0.12)) : (Color)(null), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 8L * k), border: Border.All(color: (icon == chosen) ? UiColors.Ink : UiColors.InkFaint, width: ((icon == chosen) ? 2L : 1L) * k)), child: new CustomPaint(painter: new MapViewsIconPainter(icon, $"{i + 1}", k)))));
                }
            })),
            new SizedBox(height: UiSpace.Sm * k),
            new UiKeyLegend(DartList<(string, string)>.Unmodifiable(new (string, string)[]
            {
                ("Clic", "Marcar o quitar"),
                ("Clic der.", "Haz de luz"),
                ("Arrastra", "Mover"),
                ("Rueda", "Acercar"),
                ("C", "Centrar"),
                ("M", "Cerrar"),
            })),
        }))));
    }

    public double _pxPerU(double side)
    {
        return (side / 2L) / Map.BigRange;
    }

    public Vector3 _dirAt(Offset local, double side)
    {
        double k = _pxPerU(side);
        double x = (local.Dx - (side / 2L)) / k;
        double y = ((side / 2L) - local.Dy) / k;
        return Map.BigProjection.ToSphere(x, y);
    }

    public double _pickAngle(double side)
    {
        return ((12L * UiScale.Of(Context)) / _pxPerU(side)) / Map.PlanetRadius;
    }

    public void _pointerDown(PointerDownEvent e, double side)
    {
        if ((e.Buttons & EventsLib.KSecondaryMouseButton) != 0)
        {
            Map.ToggleBeamAt(_dirAt(e.LocalPosition, side), _pickAngle(side));
            return;
        }
        _down = e.LocalPosition;
        _moved = 0.0;
    }

    public void _pointerMove(PointerMoveEvent e, double side)
    {
        if ((_down is null) || ((e.Buttons & EventsLib.KPrimaryMouseButton) == 0))
        {
            return;
        }
        _moved += e.Delta.Distance;
        double k = _pxPerU(side);
        Map.Pan(e.Delta.Dx / k, (-e.Delta.Dy) / k);
    }

    public void _pointerUp(PointerUpEvent e, double side)
    {
        var d = _down;
        _down = null;
        if ((d is null) || _moved > 5L)
        {
            return;
        }
        Map.ClickAt(_dirAt(e.LocalPosition, side), _pickAngle(side));
    }
}

public partial class MapViewsIconPainter : CustomPainter
{
    public readonly MarkIcon Icon;
    public readonly string Key;
    public readonly double K;

    public MapViewsIconPainter(MarkIcon icon, string key, double k)
    {
        this.Icon = icon;
        this.Key = key;
        this.K = k;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        MapViewsLib.PaintMarkIcon(canvas, Icon, size.Center(Offset.Zero), 12L * K);
        var tp = new TextPainter(text: new TextSpan(text: Key, style: new TextStyle(color: UiColors.InkMuted, fontSize: UiFontSize.Tiny * K, fontWeight: FontWeight.W700)), textDirection: TextDirection.Ltr);
        tp.Layout();
        tp.Paint(canvas, new Offset(3L * K, 1L * K));
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        MapViewsIconPainter old = (MapViewsIconPainter)old_;
        return (old.Icon != Icon) || (old.K != K);
    }
}

public partial class BigPainter : CustomPainter
{
    public readonly MapController Map;
    public readonly double K;

    public BigPainter(MapController map, double k) : base(repaint: Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { map, map.Big, map.MarksVersion })))
    {
        this.Map = map;
        this.K = k;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        double side = size.Width;
        var c = new Offset(side / 2L, side / 2L);
        double pxPerU = (side / 2L) / Map.BigRange;
        var view = Map.BigProjection;
        var img = ((MapImage)(object)Map.Big.Value);
        var o9_ = canvas;
        o9_.Save();
        o9_.ClipRect(Offset.Zero & size);
        o9_.Translate(c.Dx, c.Dy);
        if (img is not null)
        {
            MapViewsLib.PaintMapImage(canvas, img, view, pxPerU, Map.PlanetRadius);
        }
        canvas.Restore();
        // Donde ya entraste, en tinta y debajo de tus marcas (§5.3).
        MapViewsLib.PaintPlaces(canvas, size, Map.Places, view, pxPerU, K);
        // Las marcas.
        foreach (var m in Map.Marks.All)
        {
            (double X, double Y) q = view.ToPlane(m.Dir);
            var p = c + new Offset(q.X * pxPerU, (-q.Y) * pxPerU);
            if (!(Offset.Zero & size).Inflate(20.0).Contains(p))
            {
                continue;
            }
            if (m.Beam)
            {
                // El haz: una raya de luz bajo el ícono.
                canvas.DrawLine(p, p + new Offset(0.0, (-26L) * K), D.Also(new global::Worldloom.Interfaz.Paint(), o10_ =>
                {
                    o10_.StrokeWidth = 3L * K;
                    o10_.StrokeCap = StrokeCap.Round;
                    o10_.Color = new Color(0xFF000000L | m.Icon.Rgb).WithValues(alpha: 0.6);
                }));
            }
            MapViewsLib.PaintMarkIcon(canvas, m.Icon, p, 9L * K);
        }
        // Tú.
        (double X, double Y) me = view.ToPlane(Map.Me);
        var mp = c + new Offset(me.X * pxPerU, (-me.Y) * pxPerU);
        if ((Offset.Zero & size).Contains(mp))
        {
            MapViewsLib._paintArrow(canvas, mp, K * 1.2, view.BearingOf(Map.Heading));
        }
        // La N y la escala.
        var tp = new TextPainter(text: new TextSpan(text: "N ↑", style: new TextStyle(color: UiColors.Ink, fontSize: UiFontSize.Body * K, fontWeight: FontWeight.W800)), textDirection: TextDirection.Ltr);
        tp.Layout();
        tp.Paint(canvas, new Offset(side - tp.Width - 12L * K, 10L * K));
        _scaleBar(canvas, size, pxPerU);
    }

    public void _scaleBar(Canvas canvas, Size size, double pxPerU)
    {
        // La más larga de 1-2-5 × 10^n m que quepa en ~22 % del ancho.
        double maxU = (size.Width * 0.22) / pxPerU;
        double maxM = maxU * Radar.MetersPerUnit;
        double step = D.Pow(10L, D.Floor((System.Math.Log(maxM) / D.Ln10)));
        foreach (double f in DartList<double>.Unmodifiable(new double[] { 5.0, 2.0, 1.0 }))
        {
            if (step * f <= maxM)
            {
                step *= f;
                break;
            }
        }
        double px = (step / Radar.MetersPerUnit) * pxPerU;
        double y = size.Height - 18L * K;
        double x = 16L * K;
        var ink = new global::Worldloom.Interfaz.Paint();
        ink.StrokeWidth = 2L * K;
        ink.Color = UiColors.Ink;
        var o11_ = canvas;
        o11_.DrawLine(new Offset(x, y), new Offset(x + px, y), ink);
        o11_.DrawLine(new Offset(x, y - 5L * K), new Offset(x, y + 1L), ink);
        o11_.DrawLine(new Offset(x + px, y - 5L * K), new Offset(x + px, y + 1L), ink);
        string label = (step >= 1000L) ? $"{D.ToStringAsFixed((step / 1000L), 0L)} km" : $"{D.ToStringAsFixed(step, 0L)} m";
        var tp = new TextPainter(text: new TextSpan(text: label, style: new TextStyle(color: UiColors.Ink, fontSize: UiFontSize.Tiny * K, fontWeight: FontWeight.W700)), textDirection: TextDirection.Ltr);
        tp.Layout();
        tp.Paint(canvas, new Offset(x + px + 6L * K, y - (tp.Height / 2L) - 2L * K));
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        BigPainter old = (BigPainter)old_;
        return (old.Map != Map) || (old.K != K);
    }
}

/// <summary>
/// Lo que se ve por el catalejo: el aro de latón, la cruz, la distancia
/// y las teclas. Entra y se va con fundido (`ui.md` R7); al irse sigue
/// mostrando la última vista.
/// </summary>
public partial class SpyglassView : StatefulWidget
{
    public readonly MapController Map;

    public SpyglassView(MapController map, Key key = null) : base(key: key)
    {
        this.Map = map;
    }

    public override State<SpyglassView> CreateState()
    {
        return new SpyglassViewState();
    }
}

public partial class SpyglassViewState : State<SpyglassView>
{
    public (double? Distance, bool OnMark, double Zoom)? _last;

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new IgnorePointer(child: new ValueListenableBuilder<(double? Distance, bool OnMark, double Zoom)?>(valueListenable: ((SpyglassView)(object)Widget).Map.Spy, builder: (BuildContext context2, (double? Distance, bool OnMark, double Zoom)? s, global::Worldloom.Interfaz.Widget _1) =>
        {
            if (s is not null)
            {
                _last = s.Value;
            }
            (double? Distance, bool OnMark, double Zoom)? v = s ?? _last;
            return new AnimatedOpacity(opacity: (s is null) ? 0.0 : 1.0, duration: (s is null) ? UiMotion.Exit : UiMotion.Enter, curve: (s is null) ? UiMotion.CurveOut : UiMotion.CurveIn, child: (v is null) ? (RenderObjectWidget)(new SizedBox(default(SizedBox.CtorExpand))) : (RenderObjectWidget)(new Stack(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                new Positioned(default(Positioned.CtorFill), child: new CustomPaint(painter: new SpyPainter(v.Value, k))),
                new Positioned(left: 0.0, right: 0.0, bottom: UiSpace.Lg * k, child: _readout(v.Value, k)),
            }))));
        }));
    }

    /// <summary>Distancia y aumento sobre el mundo; debajo, las teclas en papel.</summary>
    public global::Worldloom.Interfaz.Widget _readout((double? Distance, bool OnMark, double Zoom) s, double k)
    {
        double? dist = s.Distance;
        var text = D.Build(new DartList<string>(), l12_ =>
        {
            if (dist is not null)
            {
                l12_.Add(MapViewsLib.FormatMeters(dist.Value * Radar.MetersPerUnit));
            }
            else
            {
                l12_.Add("—");
            }
            l12_.Add($"×{(D.ToStringAsFixed(s.Zoom, ((D.Mod(s.Zoom, 1L)) == 0) ? 0L : 1L))}");
        }).Join("   ");
        return new Column(mainAxisSize: MainAxisSize.Min, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new Text(text, style: UiText.Body(k, color: UiColors.OnWorld).CopyWith(shadows: UiShadows.Text)),
            new SizedBox(height: UiSpace.Sm * k),
            new Container(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Md * k, vertical: UiSpace.Xs * k), decoration: new BoxDecoration(color: UiColors.Paper, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k)), child: new UiKeyLegend(DartList<(string, string)>.Of(new (string, string)[]
            {
                ("Clic", s.OnMark ? "Quitar la marca" : "Marcar aquí"),
                ("Clic der.", "Salir"),
                ("Rueda", "Aumento"),
            }))),
        }));
    }
}

public partial class SpyPainter : CustomPainter
{
    public readonly (double? Distance, bool OnMark, double Zoom) S;
    public readonly double K;

    public SpyPainter((double? Distance, bool OnMark, double Zoom) s, double k)
    {
        this.S = s;
        this.K = k;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        // Deja abajo sitio para la distancia y las teclas.
        double r = size.ShortestSide * 0.40;
        var c = size.Center(Offset.Zero) - new Offset(0.0, size.ShortestSide * 0.04);
        var outside = new Path();
        outside.FillType = PathFillType.EvenOdd;
        outside.AddRect(Offset.Zero & size);
        outside.AddOval(new Rect(default(Rect.CtorFromCircle), center: c, radius: r));
        canvas.DrawPath(outside, D.Also(new global::Worldloom.Interfaz.Paint(), o13_ => { o13_.Color = new Color(0xF0140F0AL); }));
        // Viñeta suave adentro.
        canvas.DrawCircle(c, r, D.Also(new global::Worldloom.Interfaz.Paint(), o14_ =>
        {
            o14_.Shader = new RadialGradient(colors: DartList<Color>.Unmodifiable(new Color[]
            {
                new Color(0x00000000L),
                new Color(0x00000000L),
                new Color(0x66000000L),
            }), stops: DartList<double>.Unmodifiable(new double[] { 0.0, 0.78, 1.0 })).CreateShader(new Rect(default(Rect.CtorFromCircle), center: c, radius: r));
        }));
        // El aro de latón.
        canvas.DrawCircle(c, r, D.Also(new global::Worldloom.Interfaz.Paint(), o15_ =>
        {
            o15_.Style = PaintingStyle.Stroke;
            o15_.StrokeWidth = 9L * K;
            o15_.Color = new Color(0xFF9C7A3AL);
        }));
        canvas.DrawCircle(c, r - 5L * K, D.Also(new global::Worldloom.Interfaz.Paint(), o16_ =>
        {
            o16_.Style = PaintingStyle.Stroke;
            o16_.StrokeWidth = 1.5 * K;
            o16_.Color = new Color(0xFFE2C27AL);
        }));
        // La cruz fina.
        var cross = new global::Worldloom.Interfaz.Paint();
        cross.StrokeWidth = 1.2 * K;
        cross.Color = (S.OnMark ? new Color(0xFFFFD36BL) : new Color(0xFFF5EBD1L)).WithValues(alpha: 0.85);
        double g = 6L * K;
        double l = 22L * K;
        var o17_ = canvas;
        o17_.DrawLine(c + new Offset(g, 0.0), c + new Offset(l, 0.0), cross);
        o17_.DrawLine(c - new Offset(g, 0.0), c - new Offset(l, 0.0), cross);
        o17_.DrawLine(c + new Offset(0.0, g), c + new Offset(0.0, l), cross);
        o17_.DrawLine(c - new Offset(0.0, g), c - new Offset(0.0, l), cross);
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        SpyPainter old = (SpyPainter)old_;
        return (!D.Eq(old.S, S)) || (old.K != K);
    }
}
public static partial class MapViewsLib
{

    /// <summary>
    /// Dibuja [img] con el centro del lienzo en [view] (su `up`), [k]
    /// píxeles por u y girado para que [heading] quede arriba (null: el norte
    /// del mapa).
    /// </summary>
    public static void PaintMapImage(Canvas canvas, MapImage img, MapProjection view, double k, double radius)
    {
        var own = new MapProjection(img.Center, radius, heading: img.North);
        (double X, double Y) q = own.ToPlane(view.Up);
        // Rumbo del «arriba» de la vista en el marco de la imagen.
        double beta = own.BearingOf(view.North);
        var o18_ = canvas;
        o18_.Save();
        o18_.Rotate(-beta);
        o18_.Scale(k);
        o18_.Translate(-q.X, q.Y);
        double s = (double)img.Image.Width;
        canvas.DrawImageRect(img.Image, new Rect(default(Rect.CtorFromLTWH), 0.0, 0.0, s, s), new Rect(default(Rect.CtorFromLTRB), -img.Range, -img.Range, img.Range, img.Range), D.Also(new Paint(), o19_ => { o19_.FilterQuality = FilterQuality.Medium; }));
        canvas.Restore();
    }

    /// <summary>
    /// Un ícono de marca (§5.1) en [c], de [s] px de radio: trazos simples
    /// en tinta, rellenos con su color.
    /// </summary>
    public static void PaintMarkIcon(Canvas canvas, MarkIcon icon, Offset c, double s)
    {
        var fill = new Paint();
        fill.Color = new Color(0xFF000000L | icon.Rgb);
        var ink = new Paint();
        ink.Style = PaintingStyle.Stroke;
        ink.StrokeWidth = System.Math.Max(1.0, s * 0.18);
        ink.StrokeJoin = StrokeJoin.Round;
        ink.Color = UiColors.Ink;
        Path p = default;
        switch (icon)
        {
            case var c20_ when c20_ == MarkIcon.Estrella:
                p = new Path();
                for (long k = 0; k < 10; k++)
                {
                    double a = ((-System.Math.PI) / 2L) + ((k * System.Math.PI) / 5L);
                    double r = D.IsEven(k) ? s : s * 0.45;
                    var o = c + (new Offset(System.Math.Cos(a), System.Math.Sin(a)) * r);
                    if (k == 0)
                    {
                        p.MoveTo(o.Dx, o.Dy);
                    }
                    else
                    {
                        p.LineTo(o.Dx, o.Dy);
                    }
                }
                p.Close();
                break;
            case var c21_ when c21_ == MarkIcon.Bandera:
                var o22_ = new Path();
                o22_.MoveTo(c.Dx - s * 0.5, c.Dy + s);
                o22_.LineTo(c.Dx - s * 0.5, c.Dy - s);
                o22_.LineTo(c.Dx + s * 0.8, c.Dy - s * 0.55);
                o22_.LineTo(c.Dx - s * 0.5, c.Dy - s * 0.1);
                p = o22_;
                canvas.DrawPath(D.Also(p, o23_ => { o23_.Close(); }), fill);
                canvas.DrawPath(p, ink);
                return;
            case var c24_ when c24_ == MarkIcon.Casa:
                var o25_ = new Path();
                o25_.MoveTo(c.Dx, c.Dy - s);
                o25_.LineTo(c.Dx + s * 0.9, c.Dy - s * 0.1);
                o25_.LineTo(c.Dx + s * 0.65, c.Dy - s * 0.1);
                o25_.LineTo(c.Dx + s * 0.65, c.Dy + s * 0.8);
                o25_.LineTo(c.Dx - s * 0.65, c.Dy + s * 0.8);
                o25_.LineTo(c.Dx - s * 0.65, c.Dy - s * 0.1);
                o25_.LineTo(c.Dx - s * 0.9, c.Dy - s * 0.1);
                o25_.Close();
                p = o25_;
                break;
            case var c26_ when c26_ == MarkIcon.Gema:
                var o27_ = new Path();
                o27_.MoveTo(c.Dx, c.Dy - s);
                o27_.LineTo(c.Dx + s * 0.75, c.Dy - s * 0.2);
                o27_.LineTo(c.Dx, c.Dy + s);
                o27_.LineTo(c.Dx - s * 0.75, c.Dy - s * 0.2);
                o27_.Close();
                p = o27_;
                break;
            case var c28_ when c28_ == MarkIcon.Ojo:
                var o29_ = new Path();
                o29_.MoveTo(c.Dx - s, c.Dy);
                o29_.QuadraticBezierTo(c.Dx, c.Dy - s * 1.1, c.Dx + s, c.Dy);
                o29_.QuadraticBezierTo(c.Dx, c.Dy + s * 1.1, c.Dx - s, c.Dy);
                o29_.Close();
                p = o29_;
                var o30_ = canvas;
                o30_.DrawPath(p, D.Also(new Paint(), o31_ => { o31_.Color = UiColors.PaperSolid; }));
                o30_.DrawPath(p, ink);
                o30_.DrawCircle(c, s * 0.38, fill);
                o30_.DrawCircle(c, s * 0.38, ink);
                return;
            case var c32_ when c32_ == MarkIcon.Hoja:
                var o33_ = new Path();
                o33_.MoveTo(c.Dx - s * 0.7, c.Dy + s * 0.8);
                o33_.QuadraticBezierTo(c.Dx - s, c.Dy - s * 0.9, c.Dx + s * 0.8, c.Dy - s);
                o33_.QuadraticBezierTo(c.Dx + s * 0.9, c.Dy + s * 0.6, c.Dx - s * 0.7, c.Dy + s * 0.8);
                o33_.Close();
                p = o33_;
                break;
            default: throw new DartStateError("switch");
        }
        var o34_ = canvas;
        o34_.DrawPath(p, fill);
        o34_.DrawPath(p, ink);
    }

    /// <summary>
    /// Los lugares importantes donde ya entraste (§5.3): signo de tinta, sin
    /// color para no confundirlo con tus marcas, y su nombre si cabe sin
    /// tapar otro (primero los más importantes).
    /// </summary>
    public static void PaintPlaces(Canvas canvas, Size size, DartList<MapPlace> places, MapProjection view, double pxPerU, double k)
    {
        var c = size.Center(Offset.Zero);
        DartList<Rect> taken = new DartList<Rect>();
        DartList<(string, Offset)> names = new DartList<(string, Offset)>();
        foreach (var place in places)
        {
            (double X, double Y) q = view.ToPlane(place.Dir);
            var p = c + new Offset(q.X * pxPerU, (-q.Y) * pxPerU);
            if (!(Offset.Zero & size).Inflate(20.0).Contains(p))
            {
                continue;
            }
            MapViewsLib._paintPlace(canvas, place.Kind, p, 7L * k);
            taken.Add(new Rect(default(Rect.CtorFromCircle), center: p, radius: 8L * k));
            if (DartString.IsNotEmpty(place.Name))
            {
                names.Add((place.Name, p));
            }
        }
        foreach (var it35_ in names)
        {
            var name = it35_.Item1;
            var p = it35_.Item2;
            var tp = new TextPainter(text: new TextSpan(text: name, style: new TextStyle(color: UiColors.Ink, fontSize: UiFontSize.Tiny * k, fontWeight: FontWeight.W700, shadows: DartList<Shadow>.Unmodifiable(new Shadow[] { new Shadow(blurRadius: 3.0, color: UiColors.PaperSolid) }))), textDirection: TextDirection.Ltr);
            tp.Layout();
            var at = p + new Offset((-tp.Width) / 2L, 9L * k);
            var box = at & tp.Size;
            if (!taken.Any(box.Overlaps))
            {
                tp.Paint(canvas, at);
                taken.Add(box);
            }
            tp.Dispose();
        }
    }

    /// <summary>
    /// Ciudad: tres torres; pueblo: una casa; ruina: dos columnas rotas;
    /// santuario: sus dos anillos.
    /// </summary>
    public static void _paintPlace(Canvas canvas, MapPlaceKind kind, Offset c, double s)
    {
        var paper = new Paint();
        paper.Color = UiColors.PaperSolid;
        var ink = new Paint();
        ink.Style = PaintingStyle.Stroke;
        ink.StrokeWidth = System.Math.Max(1.0, s * 0.2);
        ink.StrokeJoin = StrokeJoin.Round;
        ink.Color = UiColors.Ink;
        void shape(DartList<(double, double)> pts)
        {
            var p = new Path();
            p.AddPolygon(D.Build(new DartList<Offset>(), l36_ =>
            {
                foreach (var it37_ in pts)
                {
                    double x = it37_.Item1;
                    double y = it37_.Item2;
                    l36_.Add(c + new Offset(x * s, y * s));
                }
            }), true);
            var o38_ = canvas;
            o38_.DrawPath(p, paper);
            o38_.DrawPath(p, ink);
        }
        void house(double x, double w, double top)
        {
            shape(DartList<(double, double)>.Of(new (double, double)[]
            {
                (x - w, 0.8),
                (x - w, top + w),
                (x, top),
                (x + w, top + w),
                (x + w, 0.8),
            }));
        }
        switch (kind)
        {
            case var c39_ when c39_ == MapPlaceKind.Ciudad:
                house(-0.75, 0.35, -0.5);
                house(0.75, 0.35, -0.5);
                house(0.0, 0.42, -1.2);
                break;
            case var c40_ when c40_ == MapPlaceKind.Pueblo:
                house(0.0, 0.8, -0.9);
                break;
            case var c41_ when c41_ == MapPlaceKind.Ruina:
                shape(DartList<(double, double)>.Of(new (double, double)[]
                {
                    (-0.8, 0.8),
                    (-0.8, -0.9),
                    (-0.2, -0.4),
                    (-0.2, 0.8),
                }));
                shape(DartList<(double, double)>.Of(new (double, double)[] { (0.2, 0.8), (0.2, 0.2), (0.8, -0.2), (0.8, 0.8) }));
                break;
            case var c42_ when c42_ == MapPlaceKind.Santuario:
                var o43_ = canvas;
                o43_.DrawCircle(c, s, paper);
                o43_.DrawCircle(c, s, ink);
                o43_.DrawCircle(c, s * 0.5, ink);
                break;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>La flecha del viajero (arriba = hacia donde miras).</summary>
    public static void _paintArrow(Canvas canvas, Offset c, double k, double angle)
    {
        var o44_ = canvas;
        o44_.Save();
        o44_.Translate(c.Dx, c.Dy);
        o44_.Rotate(angle);
        var me = new Path();
        me.MoveTo(0.0, (-8L) * k);
        me.LineTo(6L * k, 6L * k);
        me.LineTo(0.0, 2.5 * k);
        me.LineTo((-6L) * k, 6L * k);
        me.Close();
        var o45_ = canvas;
        o45_.DrawPath(me, D.Also(new Paint(), o46_ => { o46_.Color = UiColors.PaperSolid; }));
        o45_.DrawPath(me, D.Also(new Paint(), o47_ =>
        {
            o47_.Style = PaintingStyle.Stroke;
            o47_.StrokeWidth = 2.4 * k;
            o47_.StrokeJoin = StrokeJoin.Round;
            o47_.Color = UiColors.Ink;
        }));
        o45_.DrawPath(me, D.Also(new Paint(), o48_ => { o48_.Color = UiColors.Ink.WithValues(alpha: 0.85); }));
        o45_.Restore();
    }

    /// <summary>«340 m», «1,2 km».</summary>
    public static string FormatMeters(double m)
    {
        if (m < 1000L)
        {
            return $"{D.Round((m / 10L)) * 10} m";
        }
        double km = m / 1000L;
        return $"{(DartString.ReplaceAll(((km < 10L) ? D.ToStringAsFixed(km, 1L) : D.ToStringAsFixed(km, 0L)), ".", ","))} km";
    }
}
