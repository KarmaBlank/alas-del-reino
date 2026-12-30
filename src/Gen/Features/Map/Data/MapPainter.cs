// Traducido de features/map/data/map_painter.dart.
#nullable disable
namespace Worldloom.Features.Map.Data;


/// <summary>
/// El color de mapa de cada celda (`mapa_y_marcas.md` §3.3): el del
/// bioma, con relieve (luz del noroeste), el agua en azul de mapa y un
/// 20 % de papel. 0xAARRGGBB.
/// </summary>
public partial class MapColors
{
    /// <summary>Papel del cuaderno (`UiColors.paperSolid`).</summary>
    public static readonly (long B, long G, long R) Paper = (B: 0xD1L, G: 0xEBL, R: 0xF5L);
    /// <summary>El azul del agua en el mapa (bajita / honda).</summary>
    public static readonly (double B, double G, double R) _shallow = (B: 0.82, G: 0.76, R: 0.55);
    public static readonly (double B, double G, double R) _deep = (B: 0.68, G: 0.52, R: 0.30);
    public readonly TerrainSampler Sampler;

    public MapColors(TerrainSampler sampler)
    {
        this.Sampler = sampler;
    }

    public long ColorOf((long Face, long I, long J) c)
    {
        var d = MapGrid.CenterOf(c);
        double r = Sampler.Config.Radius;
        var s = Sampler.Sample(d.X, d.Y, d.Z);
        // Relieve: dos muestras a ~20 u al este y al norte.
        var up = d;
        var n = Vector3.Create(0.0, 1.0, 0.0) - (up * up.Y);
        if (n.Length2 < 1e-8)
        {
            n = Vector3.Create(1.0, 0.0, 0.0) - (up * up.X);
        }
        n.Normalize();
        var e = up.Cross(n);
        const double step = 20.0;
        double a = step / r;
        var pe = (up + (e * a));
        pe.Normalize();
        var pn = (up + (n * a));
        pn.Normalize();
        double h0 = s.Elevation;
        double he = Sampler.Sample(pe.X, pe.Y, pe.Z).Elevation;
        double hn = Sampler.Sample(pn.X, pn.Y, pn.Z).Elevation;
        double cr = default;
        double cg = default;
        double cb = default;
        bool water = h0 < 0L || DartString.Contains(s.Biome.EnumName, "Sea");
        if (water)
        {
            double t = D.Clamp((double)((-h0) / 11L), 0.0, 1.0);
            cr = _shallow.R + (_deep.R - _shallow.R) * t;
            cg = _shallow.G + (_deep.G - _shallow.G) * t;
            cb = _shallow.B + (_deep.B - _shallow.B) * t;
        }
        else
        {
            cr = _toSrgb(s.Color.R);
            cg = _toSrgb(s.Color.G);
            cb = _toSrgb(s.Color.B);
            // Pendiente exagerada ×3 para que el relieve se lea.
            double dx = ((he - h0) / step) * 3L;
            double dy = ((hn - h0) / step) * 3L;
            // n = (−dx, −dy, 1); luz desde el noroeste y arriba.
            const double lx = -0.5;
            const double ly = 0.5;
            const double lz = 0.707;
            double len = System.Math.Sqrt(dx * dx + dy * dy + 1L);
            double shade = D.Clamp((double)((((-dx) * lx - dy * ly + lz) / len) / lz), 0.55, 1.25);
            cr *= shade;
            cg *= shade;
            cb *= shade;
        }
        long ch(double v, long p)
        {
            return D.Clamp(D.Round(((D.Clamp((double)v, 0.0, 1.0) * 255L) * 0.8 + p * 0.2)), 0L, 255L);
        }
        return ((0xFF000000L | (D.Shl(ch(cr, Paper.R), 16))) | (D.Shl(ch(cg, Paper.G), 8))) | ch(cb, Paper.B);
    }

    public static double _toSrgb(double l)
    {
        double v = D.Clamp((double)l, 0.0, 1.0);
        return (v <= 0.0031308) ? v * 12.92 : 1.055 * D.Pow(v, 1L / 2.4) - 0.055;
    }
}

/// <summary>
/// El isolate de la cartografía (§3.3): dueño de la grilla con sus
/// colores y de un `TerrainSampler` propio. Revela discos, pinta las
/// celdas nuevas, dibuja el minimapa y el mapa grande ([raster]) y da el
/// guardado ([save]). No cuesta cuadros.
/// </summary>
public partial class MapPainterWorker
{
    public readonly DartIsolate _isolate;
    public readonly DartReceivePort _inbox;
    public DartSendPort _out;
    public readonly DartMap<long, DartCompleter<object>> _pending = new DartMap<long, DartCompleter<object>>();
    public long _id = 0;
    /// <summary>Cuántas celdas cartografiadas tiene (cambia al pintar).</summary>
    public System.Action<long> OnPainted;

    public struct CtorPrivate { }
    public MapPainterWorker(CtorPrivate _, DartIsolate _isolate, DartReceivePort _inbox)
    {
        this._isolate = _isolate;
        this._inbox = _inbox;
    }

    public static async Task<MapPainterWorker> Start(PlanetConfig config)
    {
        var inbox = new DartReceivePort();
        var ready = new DartCompleter<DartSendPort>();
        MapPainterWorker w = default;
        inbox.Listen((object m) =>
        {
            if (m is DartSendPort)
            {
                ready.Complete(((DartSendPort)m));
            }
            else if (m is (string, long))
            {
                if (w.OnPainted is { } t1_) t1_((((string, long))m).Item2);
            }
            else if (m is (long, object))
            {
                if (w._pending.Remove((((long, object))m).Item1) is { } t2_) t2_.Complete((((long, object))m).Item2);
            }
        });
        var iso = await DartIsolate.Spawn(_main, (inbox.SendPort, config), debugName: "mapa");
        w = new MapPainterWorker(default(MapPainterWorker.CtorPrivate), iso, inbox);
        w._out = await ready.Future;
        return w;
    }

    /// <summary>Revela el disco de [radius] u alrededor de [dir].</summary>
    public void Reveal(Vector3 dir, double radius)
    {
        if (_out is { } t3_) t3_.Send(("revelar", dir.X, dir.Y, dir.Z, radius));
    }

    /// <summary>Carga los trozos del guardado (y pinta todo lo cartografiado).</summary>
    public void Load(DartMap<string, string> chunks)
    {
        if (_out is { } t4_) t4_.Send(("cargar", chunks));
    }

    /// <summary>Píxeles RGBA de [a] ([MapRaster.render]).</summary>
    public async Task<byte[]> Raster((Vector3 Center, Vector3 North, double Range, long Size) a)
    {
        var r = await _ask((a.Center.X, a.Center.Y, a.Center.Z, a.North.X, a.North.Y, a.North.Z, a.Range, a.Size));
        return (r is DartTransferableTypedData) ? (byte[])(((DartTransferableTypedData)r).Materialize().AsUint8List()) : (byte[])(null);
    }

    /// <summary>Los trozos para el guardado ([MapGrid.toJson]).</summary>
    public async Task<DartMap<string, string>> Save()
    {
        var r = await _ask("guardar");
        return (D.IsMap(r)) ? (DartMap<string, string>)(D.AsMap<string, string>(r)) : (DartMap<string, string>)(null);
    }

    public Task<object> _ask(object q)
    {
        var @out = _out;
        if (@out is null)
        {
            return DartFuture.Value<object>();
        }
        long id = _id++;
        var c = new DartCompleter<object>();
        _pending[id] = c;
        @out.Send((id, q));
        return c.Future;
    }

    public void Dispose()
    {
        foreach (var c in _pending.Values)
        {
            c.Complete(null);
        }
        _pending.Clear();
        _isolate.Kill(priority: DartIsolate.Immediate);
        _inbox.Close();
    }

    public static void _main((DartSendPort, PlanetConfig) args)
    {
        var (@out, config) = args;
        var inbox = new DartReceivePort();
        @out.Send(inbox.SendPort);
        var colors = new MapColors(new TerrainSampler(config));
        var grid = new MapGrid();
        void paint(DartList<(long Face, long I, long J)> cells)
        {
            for (long k = 0; k < cells.Length; k++)
            {
                grid.SetColor(cells[k], colors.ColorOf(cells[k]));
                if ((D.Mod(k, 256)) == 255)
                {
                    @out.Send(("pintadas", grid.ExploredCount));
                }
            }
            @out.Send(("pintadas", grid.ExploredCount));
        }
        inbox.Listen((object m) =>
        {
            if (m is (string, double, double, double, double))
            {
                var c = Vector3.Create((((string, double, double, double, double))m).Item2, (((string, double, double, double, double))m).Item3, (((string, double, double, double, double))m).Item4);
                c.Normalize();
                var cells = grid.RevealDisc(c, (((string, double, double, double, double))m).Item5, config.Radius);
                // Del centro hacia afuera: lo cercano se pinta primero.
                var near = D.Build(new DartList<((long Face, long I, long J), double)>(), l5_ =>
                {
                    foreach ((long Face, long I, long J) x in cells)
                    {
                        l5_.Add((x, MapGrid.CenterOf(x).Dot(c)));
                    }
                });
                near.Sort((((long Face, long I, long J), double) a, ((long Face, long I, long J), double) b) => D.Compare(b.Item2, a.Item2));
                paint(D.Build(new DartList<(long Face, long I, long J)>(), l6_ =>
                {
                    foreach (((long Face, long I, long J), double) x in near)
                    {
                        l6_.Add(x.Item1);
                    }
                }));
            }
            else if (m is (string, DartMap<string, string>))
            {
                paint(grid.Load((((string, DartMap<string, string>))m).Item2.Cast<string, object>()));
            }
            else if (m is (long, object))
            {
                var q = (((long, object))m).Item2;
                if (D.Eq(q, "guardar"))
                {
                    @out.Send(((((long, object))m).Item1, (object)grid.ToJson()));
                }
                else if (q is (double, double, double, double, double, double, double, long))
                {
                    var center = Vector3.Create((((double, double, double, double, double, double, double, long))q).Item1, (((double, double, double, double, double, double, double, long))q).Item2, (((double, double, double, double, double, double, double, long))q).Item3);
                    var p = new MapProjection(center, config.Radius, heading: Vector3.Create((((double, double, double, double, double, double, double, long))q).Item4, (((double, double, double, double, double, double, double, long))q).Item5, (((double, double, double, double, double, double, double, long))q).Item6));
                    byte[] px = MapRaster.Render(grid, p, (((double, double, double, double, double, double, double, long))q).Item8, (((double, double, double, double, double, double, double, long))q).Item7);
                    @out.Send(((((long, object))m).Item1, (object)DartTransferableTypedData.FromList(DartList<System.Array>.Of(new System.Array[] { px }))));
                }
                else
                {
                    @out.Send(((((long, object))m).Item1, (object)null));
                }
            }
        });
    }
}
public static partial class MapPainterLib
{

    /// <summary>Una celda en un entero: cara · n² + j · n + i.</summary>
    public static long PackCell((long Face, long I, long J) c)
    {
        return (c.Face * MapGrid.N + c.J) * MapGrid.N + c.I;
    }

    public static (long Face, long I, long J) UnpackCell(long p)
    {
        return (Face: D.DivInt(p, (MapGrid.N * MapGrid.N)), I: D.Mod(p, MapGrid.N), J: D.Mod((D.DivInt(p, MapGrid.N)), MapGrid.N));
    }
}
