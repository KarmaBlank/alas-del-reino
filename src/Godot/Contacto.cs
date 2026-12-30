#nullable disable
namespace Worldloom.Dibujo;

using Godot;
using RD = Godot.RenderingDevice;
using RS = Godot.RenderingServer;

/// <summary>
/// La sombra de contacto (solo en Alta): se calcula entre la pasada de
/// profundidad y la de color, y los materiales la leen en `wl_ao`. Solo
/// apaga la luz del cielo, nunca la del sol.
/// </summary>
public partial class Contacto : CompositorEffect
{
    internal Vista Eye;
    double _strength;
    RD _rd;
    readonly Dictionary<string, Pase> _passes = [];
    readonly Rid[] _images = new Rid[3];
    Vector2I _size;
    Texture2Drd _shown;
    Texture2D _none;
    bool _bound;

    public Contacto()
    {
        EffectCallbackType = EffectCallbackTypeEnum.PreOpaque;
        using var i = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        i.Fill(Colors.White);
        _none = ImageTexture.CreateFromImage(i);
        RS.GlobalShaderParameterAdd("wl_ao", RS.GlobalShaderParameterType.Sampler2D, _none.GetRid());
    }

    /// <summary>Si va y con cuánta fuerza, para el cuadro que viene.</summary>
    public void Take(Motor.Scene s)
    {
        _strength = s.AmbientOcclusionIntensity;
        if (Enabled != s.AmbientOcclusion) Enabled = s.AmbientOcclusion;
        var ready = Enabled && _shown != null;
        if (ready == _bound) return;
        _bound = ready;
        RS.GlobalShaderParameterSet("wl_ao", ready ? _shown.GetRid() : _none.GetRid());
    }

    Pase Pass(string name)
    {
        if (!_passes.TryGetValue(name, out var p)) _passes[name] = p = new Pase(_rd, name);
        return p;
    }

    void Fit(Vector2I size)
    {
        if (size == _size) return;
        _size = size;
        var old = (Rid[])_images.Clone();
        for (var i = 0; i < 3; i++)
            _images[i] = _rd.TextureCreate(new RDTextureFormat
            {
                Width = (uint)size.X, Height = (uint)size.Y, Format = i == 0 ? RD.DataFormat.R32Sfloat : RD.DataFormat.R8Unorm,
                UsageBits = RD.TextureUsageBits.SamplingBit | RD.TextureUsageBits.ColorAttachmentBit,
            }, new RDTextureView(), []);
        _shown ??= new Texture2Drd();
        _shown.TextureRdRid = _images[1];
        foreach (var r in old) if (r.IsValid) _rd.FreeRid(r);
    }

    public override void _RenderCallback(int effectCallbackType, RenderData data)
    {
        if (data.GetRenderSceneBuffers() is not RenderSceneBuffersRD b) return;
        _rd ??= RS.GetRenderingDevice();
        var full = b.GetInternalSize();
        var size = new Vector2I(System.Math.Max(1, full.X / 2), System.Math.Max(1, full.Y / 2));
        if (full.X == 0) return;
        Fit(size);
        foreach (var p in _passes.Values) p.NewFrame();
        const float radius = 0.33f;
        var many = b.GetMsaa3D() != RS.ViewportMsaa.Disabled;
        Pass(many ? "contacto_fondo" : "contacto_fondo1").Draw(_images[0], [b.GetDepthLayer(0, many)], [Eye.Near, Eye.Far, 0, 0]);
        float w = size.X, h = size.Y;
        Pass("contacto").Draw(_images[1], [_images[0]], [w, h, 1 / w, 1 / h, Eye.TanX, Eye.TanY, Eye.Near, Eye.Far,
            radius, (float)_strength, 1.5f, h / (2 * Eye.TanY), 3, 3, 1, 0.004f]);
        Pass("contacto_suave").Draw(_images[2], [_images[1], _images[0]], [1 / w, 1 / h, radius * 0.05f, 0, 1, 0, 0, 0]);
        Pass("contacto_suave").Draw(_images[1], [_images[2], _images[0]], [1 / w, 1 / h, radius * 0.05f, 1, 0, 1, 0, 0]);
    }
}
