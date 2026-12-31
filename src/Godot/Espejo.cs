#nullable disable
namespace Worldloom.Dibujo;

using Godot;
using RS = Godot.RenderingServer;
using Node = Worldloom.Motor.Node;

/// <summary>
/// Un espejo de agua (`PlanarReflectorComponent`): la misma escena vista
/// desde el otro lado del plano, en una imagen aparte que leen los
/// materiales del agua que cuelgan de él. Lo que está bajo el plano se
/// recorta en el vértice (`WlMirrorClip`).
/// </summary>
public sealed class Espejo : System.IDisposable
{
    /// <summary>Las capas con que los materiales reconocen a cada espejo.</summary>
    public const uint First = 1u << 18, Second = 1u << 19;

    public readonly Vista Eye = new();
    readonly PlanarReflectorComponent _c;
    readonly Rid _viewport, _camera, _compositor, _image;
    readonly uint _mark;
    Vector2I _size;
    /// <summary>Los que hay (para medir).</summary>
    public static readonly List<Espejo> All = [];
    public override string ToString() => $"plano {_c.Slot}, {(_on ? $"{_size.X}×{_size.Y} en x {Eye.X0:0.00}…{Eye.X1:0.00}, y {Eye.Y0:0.00}…{Eye.Y1:0.00}, desde {Eye.Near:0}, {GpuMs:0.00} ms" : "apagado")}, cajas {(_c.Water == null ? "sin dato" : _c.WaterCount)}";
    bool _on = true;

    public Espejo(PlanarReflectorComponent c, Rid scenario, Rid parent, uint mark)
    {
        (_c, _mark) = (c, mark);
        All.Add(this);
        _camera = RS.CameraCreate();
        RS.CameraSetCullMask(_camera, (uint)c.LayerMask & 0x1FFFF | mark);
        // Sin los efectos de la imagen final.
        _compositor = RS.CompositorCreate();
        RS.CameraSetCompositor(_camera, _compositor);
        _viewport = RS.ViewportCreate();
        // Se pide una vez: preguntarle a Godot en cada cuadro lo hace esperar.
        _image = RS.ViewportGetTexture(_viewport);
        RS.ViewportSetScenario(_viewport, scenario);
        RS.ViewportAttachCamera(_viewport, _camera);
        RS.ViewportSetParentViewport(_viewport, parent);
        RS.ViewportSetUseHdr2D(_viewport, true);
        RS.ViewportSetActive(_viewport, true);
        if (Sonda.Splits) RS.ViewportSetMeasureRenderTime(_viewport, true);
        RS.ViewportSetUpdateMode(_viewport, RS.ViewportUpdateMode.Always);
    }

    /// <summary>Lo que tardó la placa en dibujarlo (solo midiendo).</summary>
    public double GpuMs => _on && Sonda.Splits ? _gpuMs : 0;
    double _gpuMs;

    /// <summary>Lo pone en su lugar para este cuadro. Falso si está apagado.</summary>
    public bool Update(Vista eye, Vector2 screen)
    {
        var at = Mates.At(_c.Node.GlobalTransform);
        var n = (at.Basis * Mates.V(_c.LocalNormal)).Normalized();
        var d = -n.Dot(at.Origin);
        if (Sonda.Splits) RS.CallOnRenderThread(Callable.From(() => { _gpuMs = RS.ViewportGetMeasuredRenderTimeGpu(_viewport); }));
        var on = !Sonda.Hides("espejo") && _c.Enabled && Dibujante.ShownInTree(_c.Node) && n.Dot(eye.Position) + d > 0 && Frame(eye);
        if (on != _on)
        {
            RS.ViewportSetUpdateMode(_viewport, RS.ViewportUpdateMode.Disabled);
            _on = on;
            _taken = 0;
            if (!on) Tell(_c.Node, default, default, Vector4.Zero);
        }
        if (!on) return false;
        var part = (float)(_c.ResolutionScale * Features.Graphics.Domain.GraphicsOptions.Current.MirrorScale);
        var size = new Vector2I(System.Math.Max(1, (int)(screen.X * part)), System.Math.Max(1, (int)(screen.Y * part)));
        if (Keeps(eye, new Vector4(n.X, n.Y, n.Z, d), size)) return true;
        RS.ViewportSetUpdateMode(_viewport, RS.ViewportUpdateMode.Once);
        Eye.Mirror(eye, n, d);
        Eye.Near = _near;
        var crop = Crop(size);
        RS.CameraSetTransform(_camera, new Transform3D(new Basis(Eye.Right, Eye.Up, -Eye.Look), Eye.Position));
        // El recuadro del agua: el mismo dibujo, cortado (los píxeles son los de siempre).
        var tall = Eye.TanY * Eye.Near;
        RS.CameraSetFrustum(_camera, tall * (Eye.Y1 - Eye.Y0), new(Eye.TanX * Eye.Near * (Eye.X0 + Eye.X1) / 2, tall * (Eye.Y0 + Eye.Y1) / 2), Eye.Near, Eye.Far);
        // El plano hace de «cerca»: 0 en él y nunca más de 1 en lo visible.
        d -= (float)_c.ClipBias;
        var most = 1e-6f;
        for (var i = 0; i < 4; i++)
        {
            var corner = Eye.Position + (Eye.Look + Eye.Right * ((i & 1) * 2 - 1) * Eye.TanX + Eye.Up * ((i >> 1) * 2 - 1) * Eye.TanY) * Eye.Far;
            most = System.Math.Max(most, (n.Dot(corner) + d) / Eye.Far);
        }
        RS.GlobalShaderParameterSet(_mark == First ? "wl_mirror_a" : "wl_mirror_b", new Vector4(n.X, n.Y, n.Z, d) / most);
        Vector3 x = Eye.Right / Eye.TanX, y = Eye.Up / Eye.TanY, z = Eye.Look, p = Eye.Position;
        Tell(_c.Node, _image, new Projection(
            new Vector4(x.X, y.X, 0, z.X), new Vector4(x.Y, y.Y, 0, z.Y), new Vector4(x.Z, y.Z, 0, z.Z),
            new Vector4(-x.Dot(p), -y.Dot(p), 0, -z.Dot(p))), new Vector4(1, 0, 0, 0), crop);
        return true;
    }

    // La captura guardada: cuándo, desde dónde y de qué plano.
    ulong _taken;
    Vector3 _from, _toward;
    Vector4 _plane;
    Vector2I _full;
    static readonly bool Alternate = System.Environment.GetEnvironmentVariable("ALAS_ALTERNAR") != "0";

    /// <summary>
    /// Cuadro por medio sirve la captura de antes: el agua la lee con la cámara
    /// de esa captura, así que el reflejo no se corre (`rendimiento.md` §10.15).
    /// Se rehace igual si la vista giró o se movió, si es otro espejo o si el
    /// juego va tan lento que se notaría.
    /// </summary>
    bool Keeps(Vista eye, Vector4 plane, Vector2I full)
    {
        var now = Time.GetTicksUsec();
        if (Alternate && _taken != 0 && now - _taken < 19_000
            && eye.Position.DistanceSquaredTo(_from) < 1 && eye.Look.Dot(_toward) > 0.99939f
            && plane.IsEqualApprox(_plane) && full == _full && !_kept) return _kept = true;
        (_taken, _from, _toward, _plane, _full) = (now, eye.Position, eye.Look, plane, full);
        return _kept = false;
    }
    bool _kept;

    // Cuánto más allá del agua se dibuja: los rizos corren lo que se lee.
    const float Margin = 0.09f;
    float _x0, _x1, _y0, _y1, _near;

    /// <summary>El recuadro de pantalla (−1 a 1) donde está el agua. Falso si no se ve.</summary>
    bool Frame(Vista eye)
    {
        (_x0, _x1, _y0, _y1, _near) = (-1, 1, -1, 1, eye.Near);
        if (_c.Water is not { } w) return true;
        (_x0, _x1, _y0, _y1) = (9, -9, 9, -9);
        var close = float.MaxValue;
        System.Span<Vector3> p = stackalloc Vector3[8];
        for (var b = 0; b < _c.WaterCount; b++)
        {
            Vector3 V(int i) => new((float)w[b * 12 + i], (float)w[b * 12 + i + 1], (float)w[b * 12 + i + 2]);
            Vector3 mid = V(0) - eye.Position, a = V(3), u = V(6), c = V(9);
            float x0 = 9, x1 = -9, y0 = 9, y1 = -9, z0 = float.MaxValue;
            void Add(Vector3 q) { float x = q.X / q.Z, y = q.Y / q.Z; (x0, x1, y0, y1) = (System.Math.Min(x0, x), System.Math.Max(x1, x), System.Math.Min(y0, y), System.Math.Max(y1, y)); z0 = System.Math.Min(z0, q.Z); }
            for (var i = 0; i < 8; i++)
            {
                var q = mid + ((i & 1) == 0 ? a : -a) + ((i & 2) == 0 ? u : -u) + ((i & 4) == 0 ? c : -c);
                p[i] = new(q.Dot(eye.Right) / eye.TanX, q.Dot(eye.Up) / eye.TanY, q.Dot(eye.Look));
                if (p[i].Z >= eye.Near) Add(p[i]);
            }
            // Las aristas que cruzan el plano de cerca.
            for (var i = 0; i < 8; i++)
                for (var k = 1; k < 8; k <<= 1)
                {
                    var j = i | k;
                    if (j == i || p[i].Z >= eye.Near == p[j].Z >= eye.Near) continue;
                    Add(p[i].Lerp(p[j], (eye.Near - p[i].Z) / (p[j].Z - p[i].Z)) with { Z = eye.Near });
                }
            if (x1 < -1 || x0 > 1 || y1 < -1 || y0 > 1 || x0 > x1) continue;
            (_x0, _x1, _y0, _y1) = (System.Math.Min(_x0, x0), System.Math.Max(_x1, x1), System.Math.Min(_y0, y0), System.Math.Max(_y1, y1));
            close = System.Math.Min(close, z0);
        }
        // Nada más cerca que el agua puede salir en ella: el espejo empieza ahí.
        if (close < float.MaxValue) _near = System.Math.Max(eye.Near, close * 0.95f - 1);
        return _x1 >= _x0;
    }

    int _spare;
    /// <summary>
    /// Ajusta la imagen a ese recuadro, en octavos de pantalla para no rehacerla
    /// a cada rato: crece enseguida y se achica con calma. Devuelve dónde cae
    /// (esquina y tamaño, de 0 a 1).
    /// </summary>
    Vector4 Crop(Vector2I full)
    {
        (int At, int Size) Side(float lo, float hi, int all, int was)
        {
            float a = System.Math.Clamp((lo + 1) / 2 - Margin, 0, 1) * all, b = System.Math.Clamp((hi + 1) / 2 + Margin, 0, 1) * all;
            var step = System.Math.Max(1, (all + 7) / 8);
            var size = System.Math.Min(all, ((int)System.Math.Ceiling(b - a) + step) / step * step);
            if (was > size && was <= all && _spare < 60) size = was;
            return ((int)System.Math.Clamp((a + b - size) / 2, 0, all - size), size);
        }
        var x = Side(_x0, _x1, full.X, _size.X);
        var y = Side(-_y1, -_y0, full.Y, _size.Y);
        var size = new Vector2I(x.Size, y.Size);
        var tight = _spare >= 60 || size != _size;
        _spare = tight ? 0 : _spare + 1;
        if (size != _size) { _size = size; RS.ViewportSetSize(_viewport, size.X, size.Y); }
        var c = new Vector4(x.At / (float)full.X, y.At / (float)full.Y, size.X / (float)full.X, size.Y / (float)full.Y);
        (Eye.X0, Eye.X1, Eye.Y0, Eye.Y1) = (2 * c.X - 1, 2 * (c.X + c.Z) - 1, 1 - 2 * (c.Y + c.W), 1 - 2 * c.Y);
        return c;
    }

    // A los materiales de agua que cuelgan del espejo.
    static void Tell(Node n, Rid image, Projection matrix, Vector4 on, Vector4 crop = default)
    {
        if (n == null) return;
        if (n.Mesh != null)
            foreach (var g in n.Mesh.Primitives)
                if (g.Material is PreprocessedMaterial { Info.Reflects: true } m)
                {
                    var r = Acabado.Of(m).Rid;
                    RS.MaterialSetParam(r, "reflection_params", on);
                    if (on.X == 0) continue;
                    RS.MaterialSetParam(r, "planar_reflection", image);
                    RS.MaterialSetParam(r, "reflection_matrix", matrix);
                    RS.MaterialSetParam(r, "reflection_crop", crop);
                }
        foreach (var c in n.Children) Tell(c, image, matrix, on, crop);
    }

    public void Dispose()
    {
        All.Remove(this);
        RS.FreeRid(_viewport); RS.FreeRid(_camera); RS.FreeRid(_compositor);
    }
}
