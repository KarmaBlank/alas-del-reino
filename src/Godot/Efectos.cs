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
    static Rid _linear, _nearest, _tile;

    const string Vertex = "#version 450\nlayout(location = 0) out vec2 v_uv;\nvoid main() {\n" +
        "  v_uv = vec2((gl_VertexIndex << 1) & 2, gl_VertexIndex & 2);\n  gl_Position = vec4(v_uv * 2.0 - 1.0, 0.0, 1.0);\n}\n";

    public Pase(RD rd, string name)
    {
        (_rd, _name) = (rd, name);
        var code = FileAccess.GetFileAsString($"res://assets/passes/{name}.frag");
        var slot = 0;
        code = Regex.Replace(code, @"^uniform (?:highp )?(sampler2D(?:MS)?|sampler3D) (\w+);", m =>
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
            _tile = rd.SamplerCreate(new RDSamplerState
            {
                MinFilter = RD.SamplerFilter.Linear, MagFilter = RD.SamplerFilter.Linear,
                RepeatU = RD.SamplerRepeatMode.Repeat, RepeatV = RD.SamplerRepeatMode.Repeat, RepeatW = RD.SamplerRepeatMode.Repeat,
            });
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
                u.AddId(_images[i] is "input_depth" or "cloud_color" ? _nearest : _images[i] == "cloud_puffs" ? _tile : _linear);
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
/// Lo que los efectos necesitan de un cuadro, copiado: Godot dibuja en su
/// hilo mientras el juego ya mueve el cuadro que sigue.
/// </summary>
sealed class Toma
{
    public float Near, Far, TanX, TanY;
    public float[] Camera, Clouds, Buns, Shafts, ShaftBlur, ShaftMix, Final;
    public double CloudScale, Contact;
    public float[] Weather;
    public int WeatherSize;
    public long WeatherVersion;
    public bool HasShafts, Fxaa;
    public BloomNumbers Bloom;
}

/// <summary>Los números del brillo.</summary>
readonly record struct BloomNumbers(bool On, double Threshold, double Scatter, float[] Flare);

/// <summary>
/// Lo que se hace con la imagen ya dibujada: nubes, rayos de sol, brillo y
/// color final. Todo en la placa.
/// </summary>
public partial class Efectos : CompositorEffect
{
    internal Vista Eye;
    readonly System.Collections.Concurrent.ConcurrentQueue<Toma> _next = new();
    /// <summary>Lo del cuadro que se está dibujando (solo en el hilo que dibuja).</summary>
    internal Toma Now { get; private set; }
    /// <summary>Cuánto tardó la placa en el último cuadro, y Godot en armarlo (ms).</summary>
    public double GpuMs { get; private set; }
    public double ArmMs { get; private set; }
    readonly Rid _viewport;
    readonly Callable _turn;
    readonly Dictionary<string, Pase> _passes = [];
    RD _rd;
    RenderSceneBuffersRD _buffers;

    static readonly string Stage = System.Environment.GetEnvironmentVariable("WL_PASO");

    public Efectos(Rid viewport)
    {
        _viewport = viewport;
        _turn = Callable.From(Turn);
        EffectCallbackType = EffectCallbackTypeEnum.PostTransparent;
        AccessResolvedColor = AccessResolvedDepth = true;
    }

    // Corre en el hilo que dibuja, en orden con lo demás que se le pide a Godot.
    // Preguntarle el tiempo de la placa desde el juego lo haría esperar.
    void Turn()
    {
        if (_next.TryDequeue(out var t)) Now = t;
        GpuMs = RenderingServer.ViewportGetMeasuredRenderTimeGpu(_viewport);
        ArmMs = RenderingServer.ViewportGetMeasuredRenderTimeCpu(_viewport) + RenderingServer.GetFrameSetupTimeCpu();
    }

    /// <summary>Los datos de este cuadro.</summary>
    public void Take(Motor.Scene s)
    {
        Vector3 r = Eye.Right, u = Eye.Up, f = Eye.Look, e = Eye.Position;
        var post = s.PostProcess;
        var g = post.ColorGrading;
        var v = post.Vignette;
        var b = post.Bloom;
        var smooth = s.AntiAliasingMode == AntiAliasingMode.Fxaa;
        var t = new Toma
        {
            Near = Eye.Near, Far = Eye.Far, TanX = Eye.TanX, TanY = Eye.TanY, Contact = s.AmbientOcclusionIntensity, Fxaa = smooth,
            Camera = [Eye.TanX, Eye.TanY, Eye.Near, Eye.Far, r.X, r.Y, r.Z, 0, u.X, u.Y, u.Z, 0, f.X, f.Y, f.Z, 0, e.X, e.Y, e.Z, 1],
            Bloom = new(b.Enabled, b.Threshold, b.Scatter, b.LensFlare is not { Enabled: true } l ? null :
                [(float)l.Intensity * 4, l.GhostCount, (float)l.GhostSpacing, (float)l.ChromaticAberration, (float)l.HaloRadius, (float)l.HaloIntensity]),
            Final = [
                (float)s.Exposure, g.Enabled ? (float)g.Brightness : 1, g.Enabled ? (float)g.Contrast : 1, g.Enabled ? (float)g.Saturation : 1,
                v.Enabled ? (float)v.Intensity : 0, (float)v.Radius, (float)v.Smoothness, smooth ? 1 : 0,
                b.Enabled ? (float)b.Intensity : 0, 0, 0, 0,
                .. g.Enabled
                    ? (float[])[1 + (float)g.Temperature * 0.2f, 1 + (float)g.Tint * 0.2f, 1 - (float)g.Temperature * 0.2f, 0, .. Four(g.Lift), .. Four(g.Gamma), .. Four(g.Gain)]
                    : [1, 1, 1, 0, 0, 0, 0, 0, 1, 1, 1, 0, 1, 1, 1, 0]],
        };
        foreach (var p in s.Passes)
        {
            if (!p.Enabled) continue;
            if (p is CloudPass c) (t.Clouds, t.Buns, t.CloudScale) = ((float[])c.Info.Clone(), (float[])c.Clouds.Clone(), c.ResolutionScale);
            if (p is CloudPass w) (t.Weather, t.WeatherSize, t.WeatherVersion) = (w.Weather, w.WeatherSize, w.WeatherVersion);
            if (p is SunShaftPass { Draws: true } h)
                (t.Shafts, t.ShaftBlur, t.ShaftMix, t.HasShafts) = ((float[])h.Info.Clone(), (float[])h.BlurInfo.Clone(), (float[])h.Composite.Clone(), h.HasShafts);
        }
        // Para medir: cada efecto, por turnos (`WL_TURNOS`).
        if (Sonda.Hides("nubes")) t.Clouds = null;
        // Los rayos salen de los huecos entre las nubes: sin ellas, no hay.
        if (t.Clouds == null) t.HasShafts = false;
        if (Sonda.Hides("rayos")) t.Shafts = null;
        if (Sonda.Hides("brillo")) t.Bloom = default;
        if (Sonda.Hides("bordes")) t.Fxaa = false;
        _next.Enqueue(t);
        RenderingServer.CallOnRenderThread(_turn);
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

    Rid _weather;
    long _weatherVersion = -1;

    /// <summary>El clima alrededor, en la placa: se sube solo cuando cambia.</summary>
    Rid Weather(Toma t)
    {
        if (_weather.IsValid && (t.Weather == null || _weatherVersion == t.WeatherVersion)) return _weather;
        var n = t.Weather == null ? 1 : t.WeatherSize;
        var half = new System.Half[n * n * 2];
        if (t.Weather != null) for (var i = 0; i < half.Length; i++) half[i] = (System.Half)t.Weather[i];
        var data = System.Runtime.InteropServices.MemoryMarshal.AsBytes(System.MemoryExtensions.AsSpan(half)).ToArray();
        _weatherVersion = t.Weather == null ? -1 : t.WeatherVersion;
        if (_weather.IsValid && _weatherSize == n) { _rd.TextureUpdate(_weather, 0, data); return _weather; }
        if (_weather.IsValid) _rd.FreeRid(_weather);
        _weatherSize = n;
        return _weather = _rd.TextureCreate(new RDTextureFormat
        {
            Width = (uint)n, Height = (uint)n, Format = RD.DataFormat.R16G16Sfloat,
            UsageBits = RD.TextureUsageBits.SamplingBit | RD.TextureUsageBits.CanUpdateBit,
        }, new RDTextureView(), [data]);
    }
    int _weatherSize;

    Rid _puffs, _shapes;
    bool _shaped;

    /// <summary>Los bollitos que las nubes muestran de cerca, subidos una vez.</summary>
    Rid Puffs()
    {
        if (_puffs.IsValid) return _puffs;
        const uint n = Features.Sky.Domain.CloudPuffs.Size;
        return _puffs = _rd.TextureCreate(new RDTextureFormat
        {
            TextureType = RD.TextureType.Type3D, Width = n, Height = n, Depth = n, Format = RD.DataFormat.R8G8Unorm, UsageBits = RD.TextureUsageBits.SamplingBit | RD.TextureUsageBits.CanUpdateBit,
        }, new RDTextureView(), [Features.Sky.Domain.CloudPuffs.Data]);
    }

    /// <summary>Las formas de las nubes, subidas una vez. Mientras se calculan, un punto vacío.</summary>
    Rid Shapes()
    {
        if (_shaped) return _shapes;
        var ready = Features.Sky.Domain.CloudShapes.Ready;
        if (ready == null && _shapes.IsValid) return _shapes;
        if (_shapes.IsValid) _rd.FreeRid(_shapes);
        _shaped = ready != null;
        var (w, h, d) = _shaped ? (Features.Sky.Domain.CloudShapes.Nx, Features.Sky.Domain.CloudShapes.Ny, Features.Sky.Domain.CloudShapes.Nz * Features.Sky.Domain.CloudShapes.Shapes) : (1, 1, 1);
        var data = System.Runtime.InteropServices.MemoryMarshal.AsBytes(System.MemoryExtensions.AsSpan(ready?.Data ?? new System.Half[4])).ToArray();
        return _shapes = _rd.TextureCreate(new RDTextureFormat
        {
            TextureType = RD.TextureType.Type3D, Width = (uint)w, Height = (uint)h, Depth = (uint)d, Format = RD.DataFormat.R16G16B16A16Sfloat, UsageBits = RD.TextureUsageBits.SamplingBit | RD.TextureUsageBits.CanUpdateBit,
        }, new RDTextureView(), [data]);
    }

    static Vector2I Part(Vector2I s, double k) => new(System.Math.Max(1, (int)(s.X * k)), System.Math.Max(1, (int)(s.Y * k)));

    public override void _RenderCallback(int effectCallbackType, RenderData data)
    {
        if (Now is not { } t || data.GetRenderSceneBuffers() is not RenderSceneBuffersRD b) return;
        _rd ??= RenderingServer.GetRenderingDevice();
        _buffers = b;
        var size = b.GetInternalSize();
        if (size.X == 0 || size.Y == 0) return;
        foreach (var p in _passes.Values) p.NewFrame();
        // El segundo dato, siempre: sin él, con suavizado de bordes Godot da
        // la imagen de las cuatro muestras y no se puede leer ni escribir.
        Rid screen = b.GetColorLayer(0, false), color = Image("a", size), spare = Image("b", size), depth = Image("profundidad", size, RD.DataFormat.R32Sfloat);
        Pass("profundidad").Draw(depth, [b.GetDepthLayer(0, false)], [t.Near, t.Far, 0, 0]);
        var camera = t.Camera;

        if (t.Clouds != null)
        {
            var half = Part(size, t.CloudScale);
            var cloud = Image("nubes", half);
            Pass("clouds_raymarch").Draw(cloud, [depth, Weather(t), Puffs(), Shapes()], camera, t.Clouds, t.Buns);
            if (Stage == "nubes") { Pass("copia").Draw(screen, [cloud]); return; }
            if (Stage == "fondo") { Pass("copia").Draw(screen, [depth]); return; }
            // Cuánto se ven las estrellas (`moon_dir.w` y `sky_fx.y`): son puntos y no se suavizan.
            var stars = t.Clouds[8 * 4 + 3] * t.Clouds[43 * 4 + 1];
            Pass("clouds_composite").Draw(color, [screen, depth, cloud], [half.X, half.Y, 1f / half.X, 1f / half.Y, stars, 0, 0, 0]);
        }
        else Pass("copia").Draw(color, [screen]);
        if (t.Shafts != null)
        {
            var quarter = Part(size, SunShaftPass.ResolutionScale);
            Rid mask = Image("rayos", quarter), blur = Image("rayos2", quarter);
            if (t.HasShafts)
            {
                Pass("sun_shafts_mask").Draw(mask, [depth, Image("nubes", Part(size, t.CloudScale))], camera, t.Shafts);
                Pass("sun_shafts_blur").Draw(blur, [mask], camera, t.ShaftBlur);
            }
            Pass("sun_shafts_composite").Draw(spare, [color, depth, blur], t.ShaftMix);
            (color, spare) = (spare, color);
        }
        // `WL_PASO`: ver la imagen tal como está antes de un paso (para buscar fallas).
        if (Stage == "crudo") return;
        if (Stage == "lineal") { Pass("copia").Draw(screen, [color]); return; }
        var glow = t.Bloom.On ? Bloom(color, size, t.Bloom) : color;
        var smooth = t.Fxaa;
        Pass("final").Draw(smooth ? spare : screen, [color, glow], t.Final);
        if (smooth) Pass("bordes").Draw(screen, [spare], [1f / size.X, 1f / size.Y, 0, 0]);
    }

    static float[] Four(global::Worldloom.Engine.VectorMath.Vector3 v) => [(float)v.X, (float)v.Y, (float)v.Z, 0];

    /// <summary>Lo que brilla se desparrama: seis tamaños cada vez más chicos y de vuelta.</summary>
    Rid Bloom(Rid color, Vector2I size, BloomNumbers s)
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
        if (s.Flare is not { } l) return up[0];
        var flare = Image("destello", sizes[0]);
        Pass("lens_flare").Draw(flare, [up[2], up[0]], [.. l, sizes[0].X / (float)sizes[0].Y, 0]);
        return flare;
    }
}
