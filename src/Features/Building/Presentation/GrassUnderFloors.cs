#nullable disable
namespace Worldloom.Features.Building.Presentation;
using GrassTilesRenderer = global::Worldloom.Features.Vegetation.Presentation.GrassTilesRenderer;

/// <summary>
/// Le pasa a la hierba dónde hay pisos (`grass_v2.md`, «Bajo los pisos»). El
/// cuadro queda en el marco de la obra más cercana y solo se rehace cuando cambia
/// una pieza; el alto del suelo de cada una se mide una vez, de a pocas por cuadro.
/// </summary>
public class GrassUnderFloors
{
    const int PerFrame = 40;
    const double Keep = 25, Far = 140, Half = BaseRules.Cell / 2;
    readonly FloorMask _mask = new();
    readonly Dictionary<PieceRecord, double[]> _gaps = [];
    readonly List<(BaseFrame F, PieceRecord P)> _pieces = [];
    /// <summary>El asentamiento con calles más cercano (`aldeas_y_liga.md` §19.6).</summary>
    public System.Func<Vector3, FolkRoads> RoadsNear;
    FolkRoads _roads;
    BuildBase _anchor;
    GrassTilesRenderer _on;
    Texture2D _texture;
    long _revision = -1;
    int _next;
    bool _painted = true;

    public void Update(BuildState state, GrassTilesRenderer grass, Vector3 at, System.Func<BaseFrame, double, double, double> ground)
    {
        if (grass is null) return;
        var a = _anchor;
        if (a is null || !ReferenceEquals(state.Bases[a.Id], a) || a.Center.DistanceTo(at) > Keep)
        {
            a = null;
            double best = Far;
            foreach (var b in state.Bases.Values)
            {
                double d = b.Center.DistanceTo(at);
                if (b.Carrier is null && !b.Frame.Afloat && d < best) (a, best) = (b, d);
            }
        }
        var roads = RoadsNear?.Invoke(at);
        if (!ReferenceEquals(roads, _roads) || !ReferenceEquals(a, _anchor) || !ReferenceEquals(grass, _on) || _revision != state.Pieces.Revision)
        {
            if (!ReferenceEquals(a, _anchor)) _gaps.Clear();
            if (!ReferenceEquals(grass, _on)) _texture = null;
            (_anchor, _on, _revision, _next, _painted) = (a, grass, state.Pieces.Revision, 0, false);
            _roads = roads;
            _pieces.Clear();
            if (a is not null)
            {
                foreach (var b in state.Bases.Values)
                {
                    if (b.Carrier is not null || b.Frame.Afloat || b.Center.DistanceTo(a.Center) > Far) continue;
                    foreach (var p in state.PiecesOf(b.Id))
                    {
                        if (FloorMask.Covers(p.Def)) _pieces.Add((b.Frame, p));
                    }
                }
            }
        }
        if (_painted) return;
        for (int left = PerFrame; _next < _pieces.Count && left > 0; _next++)
        {
            var (f, p) = _pieces[_next];
            if (_gaps.ContainsKey(p)) continue;
            left--;
            double c = System.Math.Cos(p.Yaw) * Half, s = System.Math.Sin(p.Yaw) * Half;
            double Gap(double u, double v) => p.H - ground(f, p.X + u * c - v * s, p.Z + u * s + v * c);
            _gaps[p] = [Gap(-1, -1), Gap(1, -1), Gap(-1, 1), Gap(1, 1)];
        }
        if (_next < _pieces.Count) return;
        _painted = true;
        _paint();
    }

    static readonly double[] Flat = [0, 0, 0, 0];

    void _paint()
    {
        if (_anchor is null && _roads is null)
        {
            _on.SetFloors(null, null);
            return;
        }
        var o = _anchor?.Frame ?? _roads.Frame;
        _mask.Clear();
        if (_roads is not null)
        {
            foreach (var (mid, along, across) in _roads.Parts)
            {
                var c = o.ToLocal(mid);
                _mask.Paint(c.X, c.Z, (along.Dot(o.East), along.Dot(o.North)), (across.Dot(o.East), across.Dot(o.North)), Flat);
            }
        }
        foreach (var (f, p) in _pieces)
        {
            var c = o.ToLocal(f.ToWorld(p.X, p.Z, p.H));
            var a = f.Direction(p.Yaw) * Half;
            var b = f.Direction(p.Yaw + System.Math.PI / 2) * Half;
            _mask.Paint(c.X, c.Z, (a.Dot(o.East), a.Dot(o.North)), (b.Dot(o.East), b.Dot(o.North)), _gaps[p]);
        }
        if (_texture is null) _texture = Texture2D.FromData((byte[])_mask.Map.Clone(), FloorMask.Cells, FloorMask.Cells, format: DataTextureFormat.R8);
        else _texture.GpuTexture.Overwrite(DartByteData.SublistView(_mask.Map));
        _on.SetFloors(_texture, o);
    }
}

/// <summary>Las calles de un asentamiento, en pedazos: el centro y sus dos medios lados.</summary>
public sealed record FolkRoads(BaseFrame Frame, List<(Vector3 Mid, Vector3 Along, Vector3 Across)> Parts);
