#nullable disable
using System.Text;
using System.Text.RegularExpressions;
namespace Worldloom.Dibujo;

using Godot;
using RD = Godot.RenderingDevice;

/// <summary>
/// Un paso de pantalla completa: un `.frag` de `assets/passes` que lee
/// imágenes y números y escribe otra imagen.
/// </summary>
public sealed class Pase
{
    readonly string _name;
    readonly RD _rd;
    readonly Rid _shader;
    readonly Dictionary<long, Rid> _pipelines = [];
    readonly List<string> _images = [], _blocks = [];
    /// <summary>Un juego de números por cada uso en el mismo cuadro.</summary>
    readonly List<Rid[]> _numbers = [];
    int _use;
    static Rid _linear, _nearest;

    const string Vertex = "#version 450\nlayout(location = 0) out vec2 v_uv;\nvoid main() {\n" +
        "  v_uv = vec2((gl_VertexIndex << 1) & 2, gl_VertexIndex & 2);\n  gl_Position = vec4(v_uv * 2.0 - 1.0, 0.0, 1.0);\n}\n";

    public Pase(RD rd, string name)
    {
        (_rd, _name) = (rd, name);
        var code = FileAccess.GetFileAsString($"res://assets/passes/{name}.frag");
        var slot = 0;
        code = Regex.Replace(code, @"^uniform (?:highp )?(sampler2D(?:MS)?) (\w+);", m =>
        { _images.Add(m.Groups[2].Value); return $"layout(set = 0, binding = {slot++}) uniform {m.Groups[1].Value} {m.Groups[2].Value};"; }, RegexOptions.Multiline);
        slot = 0;
        code = Regex.Replace(code, @"^uniform (\w+) \{", m =>
        { _blocks.Add(m.Groups[1].Value); return $"layout(set = 1, binding = {slot++}, std140) uniform {m.Groups[1].Value} {{"; }, RegexOptions.Multiline);
        code = code.Replace("in vec2 v_uv;", "layout(location = 0) in vec2 v_uv;").Replace("out vec4 frag_color;", "layout(location = 0) out vec4 frag_color;");
        using var source = new RDShaderSource { SourceVertex = Vertex, SourceFragment = "#version 450\n" + code };
        using var spirv = rd.ShaderCompileSpirVFromSource(source);
        if (spirv.CompileErrorFragment != "") GD.PrintErr($"{name}: {spirv.CompileErrorFragment}");
        _shader = rd.ShaderCreateFromSpirV(spirv, name);
        if (!_linear.IsValid)
        {
            _linear = rd.SamplerCreate(new RDSamplerState { MinFilter = RD.SamplerFilter.Linear, MagFilter = RD.SamplerFilter.Linear });
            _nearest = rd.SamplerCreate(new RDSamplerState());
        }
    }

    public void NewFrame() => _use = 0;

    Rid Pipeline(long format)
    {
        if (_pipelines.TryGetValue(format, out var p)) return p;
        var blend = new RDPipelineColorBlendState();
        blend.Attachments.Add(new RDPipelineColorBlendStateAttachment());
        return _pipelines[format] = _rd.RenderPipelineCreate(_shader, format, -1, RD.RenderPrimitive.Triangles,
            new RDPipelineRasterizationState(), new RDPipelineMultisampleState(), new RDPipelineDepthStencilState(), blend);
    }

    readonly List<(Rid[] Images, Godot.Collections.Array<RDUniform> Sets, Godot.Collections.Array<RDUniform> Blocks)> _given = [];

    /// <summary>Dibuja en [target]. Las imágenes y los números, en el orden del archivo.</summary>
    public void Draw(Rid target, Rid[] images, params float[][] numbers)
    {
        var frame = FramebufferCacheRD.GetCacheMultipass([target], [], 1);
        while (_numbers.Count <= _use) _numbers.Add(new Rid[_blocks.Count]);
        var mine = _numbers[_use++];
        var fresh = false;
        for (var i = 0; i < _blocks.Count; i++)
        {
            var data = System.Runtime.InteropServices.MemoryMarshal.AsBytes(System.MemoryExtensions.AsSpan(numbers[i]));
            if (!mine[i].IsValid) (mine[i], fresh) = (_rd.UniformBufferCreate((uint)data.Length, data), true);
            else _rd.BufferUpdate(mine[i], 0, (uint)data.Length, data);
        }
        // Lo que se le pasa a Godot se guarda: hacerlo cada cuadro deja basura
        // que el recolector limpia en otro hilo, y Godot se queja.
        while (_given.Count < _use) _given.Add(default);
        var (was, sets, blocks) = _given[_use - 1];
        if (fresh || was == null || !System.MemoryExtensions.SequenceEqual<Rid>(was, images))
        {
            sets = [];
            for (var i = 0; i < _images.Count; i++)
            {
                var u = new RDUniform { UniformType = RD.UniformType.SamplerWithTexture, Binding = i };
                u.AddId(_images[i] is "input_depth" or "cloud_color" ? _nearest : _linear);
                u.AddId(images[i]);
                sets.Add(u);
            }
            blocks = [];
            for (var i = 0; i < _blocks.Count; i++)
            {
                var u = new RDUniform { UniformType = RD.UniformType.UniformBuffer, Binding = i };
                u.AddId(mine[i]);
                blocks.Add(u);
            }
            _given[_use - 1] = ((Rid[])images.Clone(), sets, blocks);
        }
        _rd.DrawCommandBeginLabel(_name, Colors.White);
        var list = _rd.DrawListBegin(frame, RD.DrawFlags.IgnoreAll);
        _rd.DrawListBindRenderPipeline(list, Pipeline(_rd.FramebufferGetFormat(frame)));
        _rd.DrawListBindUniformSet(list, UniformSetCacheRD.GetCache(_shader, 0, sets), 0);
        if (blocks.Count > 0) _rd.DrawListBindUniformSet(list, UniformSetCacheRD.GetCache(_shader, 1, blocks), 1);
        _rd.DrawListDraw(list, false, 1, 3);
        _rd.DrawListEnd();
        _rd.DrawCommandEndLabel();
    }
}

/// <summary>
/// Lo que se hace con la imagen ya dibujada: nubes, rayos de sol, brillo y
/// color final. Todo en la placa.
/// </summary>
public partial class Efectos : CompositorEffect
{
    internal Vista Eye;
    Motor.Scene _scene;
    CloudPass _clouds;
    SunShaftPass _shafts;
    readonly Dictionary<string, Pase> _passes = [];
    RD _rd;
    RenderSceneBuffersRD _buffers;

    static readonly string Stage = System.Environment.GetEnvironmentVariable("WL_PASO");

    public Efectos()
    {
        EffectCallbackType = EffectCallbackTypeEnum.PostTransparent;
        AccessResolvedColor = AccessResolvedDepth = true;
    }

    /// <summary>Los datos de este cuadro.</summary>
    public void Take(Motor.Scene s)
    {
        _scene = s;
        _clouds = null;
        _shafts = null;
        foreach (var p in s.Passes)
        {
            if (!p.Enabled) continue;
            if (p is CloudPass c) _clouds = c;
            if (p is SunShaftPass { Draws: true } h) _shafts = h;
        }
    }

    Pase Pass(string name)
    {
        if (!_passes.TryGetValue(name, out var p)) _passes[name] = p = new Pase(_rd, name);
        return p;
    }

    Rid Image(string name, Vector2I size, RD.DataFormat format = RD.DataFormat.R16G16B16A16Sfloat)
    {
        if (_buffers.HasTexture("worldloom", name))
        {
            if (_buffers.GetTextureSliceSize("worldloom", name, 0) == size) return _buffers.GetTexture("worldloom", name);
            _buffers.ClearContext("worldloom");
        }
        return _buffers.CreateTexture("worldloom", name, format, (uint)(RD.TextureUsageBits.SamplingBit | RD.TextureUsageBits.ColorAttachmentBit),
            RD.TextureSamples.Samples1, size, 1, 1, true, false);
    }

    static Vector2I Part(Vector2I s, double k) => new(System.Math.Max(1, (int)(s.X * k)), System.Math.Max(1, (int)(s.Y * k)));

    public override void _RenderCallback(int effectCallbackType, RenderData data)
    {
        if (_scene == null || data.GetRenderSceneBuffers() is not RenderSceneBuffersRD b) return;
        _rd ??= RenderingServer.GetRenderingDevice();
        _buffers = b;
        var size = b.GetInternalSize();
        if (size.X == 0 || size.Y == 0) return;
        foreach (var p in _passes.Values) p.NewFrame();
        // El segundo dato, siempre: sin él, con suavizado de bordes Godot da
        // la imagen de las cuatro muestras y no se puede leer ni escribir.
        Rid screen = b.GetColorLayer(0, false), color = Image("a", size), spare = Image("b", size), depth = Image("profundidad", size, RD.DataFormat.R32Sfloat);
        Pass("profundidad").Draw(depth, [b.GetDepthLayer(0, false)], [Eye.Near, Eye.Far, 0, 0]);
        Vector3 r = Eye.Right, u = Eye.Up, f = Eye.Look, e = Eye.Position;
        float[] camera = [Eye.TanX, Eye.TanY, Eye.Near, Eye.Far, r.X, r.Y, r.Z, 0, u.X, u.Y, u.Z, 0, f.X, f.Y, f.Z, 0, e.X, e.Y, e.Z, 1];

        if (_clouds != null)
        {
            var half = Part(size, _clouds.ResolutionScale);
            var cloud = Image("nubes", half);
            Pass("clouds_raymarch").Draw(cloud, [depth], camera, _clouds.Info);
            if (Stage == "nubes") { Pass("copia").Draw(screen, [cloud]); return; }
            if (Stage == "fondo") { Pass("copia").Draw(screen, [depth]); return; }
            Pass("clouds_composite").Draw(color, [screen, depth, cloud], [half.X, half.Y, 1f / half.X, 1f / half.Y]);
        }
        else Pass("copia").Draw(color, [screen]);
        if (_shafts != null)
        {
            var quarter = Part(size, SunShaftPass.ResolutionScale);
            Rid mask = Image("rayos", quarter), blur = Image("rayos2", quarter);
            if (_shafts.HasShafts)
            {
                Pass("sun_shafts_mask").Draw(mask, [depth], camera, _shafts.Info);
                Pass("sun_shafts_blur").Draw(blur, [mask], camera, _shafts.BlurInfo);
            }
            Pass("sun_shafts_composite").Draw(spare, [color, depth, blur], _shafts.Composite);
            (color, spare) = (spare, color);
        }
        // `WL_PASO`: ver la imagen tal como está antes de un paso (para buscar fallas).
        if (Stage == "crudo") return;
        if (Stage == "lineal") { Pass("copia").Draw(screen, [color]); return; }
        var post = _scene.PostProcess;
        var glow = post.Bloom.Enabled ? Bloom(color, size, post.Bloom) : color;
        var g = post.ColorGrading;
        var v = post.Vignette;
        var smooth = _scene.AntiAliasingMode == AntiAliasingMode.Fxaa;
        Pass("final").Draw(smooth ? spare : screen, [color, glow], [
            (float)_scene.Exposure, g.Enabled ? (float)g.Brightness : 1, g.Enabled ? (float)g.Contrast : 1, g.Enabled ? (float)g.Saturation : 1,
            v.Enabled ? (float)v.Intensity : 0, (float)v.Radius, (float)v.Smoothness, smooth ? 1 : 0,
            post.Bloom.Enabled ? (float)post.Bloom.Intensity : 0, 0, 0, 0,
            .. g.Enabled
                ? (float[])[1 + (float)g.Temperature * 0.2f, 1 + (float)g.Tint * 0.2f, 1 - (float)g.Temperature * 0.2f, 0, .. Four(g.Lift), .. Four(g.Gamma), .. Four(g.Gain)]
                : [1, 1, 1, 0, 0, 0, 0, 0, 1, 1, 1, 0, 1, 1, 1, 0]]);
        if (smooth) Pass("bordes").Draw(screen, [spare], [1f / size.X, 1f / size.Y, 0, 0]);
    }

    static float[] Four(global::Worldloom.Engine.VectorMath.Vector3 v) => [(float)v.X, (float)v.Y, (float)v.Z, 0];

    /// <summary>Lo que brilla se desparrama: seis tamaños cada vez más chicos y de vuelta.</summary>
    Rid Bloom(Rid color, Vector2I size, BloomSettings s)
    {
        const int levels = 6;
        var k = System.Math.Min(0.5, 256.0 / System.Math.Max(size.X, size.Y));
        var sizes = new Vector2I[levels];
        var down = new Rid[levels];
        for (var i = 0; i < levels; i++)
        {
            sizes[i] = i == 0 ? Part(size, k) : Part(sizes[i - 1], 0.5);
            down[i] = Image("brillo" + i, sizes[i]);
        }
        // Lo que pasa del umbral. Si la pantalla es muy grande, en dos veces.
        var scale = System.Math.Max(1, (int)System.Math.Ceiling(System.Math.Max(size.X / (double)sizes[0].X, size.Y / (double)sizes[0].Y) / 15));
        var from = color;
        var fromSize = size;
        for (var step = scale == 1 ? 1 : 0; step < 2; step++)
        {
            var to = step == 1 ? sizes[0] : sizes[0] * scale;
            var target = step == 1 ? down[0] : Image("brillo", to);
            Pass("bloom_threshold").Draw(target, [from], [(float)s.Threshold, (float)(s.Threshold * 0.5 + 1e-4), step == 1 && scale > 1 ? 0 : 1, 4,
                fromSize.X / (float)to.X, fromSize.Y / (float)to.Y, fromSize.X, fromSize.Y, 0, 0, 0, 0]);
            (from, fromSize) = (target, to);
        }
        for (var i = 1; i < levels; i++)
            Pass("bloom_downsample").Draw(down[i], [down[i - 1]], [1f / sizes[i - 1].X, 1f / sizes[i - 1].Y, 0, 0]);
        var weight = System.Math.Pow(2, (System.Math.Clamp(s.Scatter, 0, 1) - 0.7) * 2.5);
        var up = new Rid[levels];
        up[^1] = down[^1];
        for (var i = levels - 2; i >= 0; i--)
        {
            var coarser = 0.0;
            for (var j = levels - i - 2; j >= 0; j--) coarser = 1 + weight * coarser;
            coarser *= weight;
            var whole = i == 0 ? levels / (1 + coarser) : 1 / (1 + coarser);
            up[i] = Image("brilloSube" + i, sizes[i]);
            Pass("bloom_upsample").Draw(up[i], [up[i + 1], down[i]], [1f / sizes[i + 1].X, 1f / sizes[i + 1].Y, (float)(coarser * whole), (float)whole]);
        }
        if (s.LensFlare is not { Enabled: true } l) return up[0];
        var flare = Image("destello", sizes[0]);
        Pass("lens_flare").Draw(flare, [up[2], up[0]], [(float)l.Intensity * (levels - 2), l.GhostCount, (float)l.GhostSpacing, (float)l.ChromaticAberration,
            (float)l.HaloRadius, (float)l.HaloIntensity, sizes[0].X / (float)sizes[0].Y, 0]);
        return flare;
    }
}
