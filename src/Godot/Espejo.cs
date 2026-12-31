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
    bool _on = true;

    public Espejo(PlanarReflectorComponent c, Rid scenario, Rid parent, uint mark)
    {
        (_c, _mark) = (c, mark);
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
        RS.ViewportSetUpdateMode(_viewport, RS.ViewportUpdateMode.Always);
    }

    /// <summary>Lo pone en su lugar para este cuadro. Falso si está apagado.</summary>
    public bool Update(Vista eye, Vector2 screen)
    {
        var at = Mates.At(_c.Node.GlobalTransform);
        var n = (at.Basis * Mates.V(_c.LocalNormal)).Normalized();
        var d = -n.Dot(at.Origin);
        var on = _c.Enabled && Dibujante.ShownInTree(_c.Node) && n.Dot(eye.Position) + d > 0;
        if (on != _on)
        {
            RS.ViewportSetUpdateMode(_viewport, on ? RS.ViewportUpdateMode.Always : RS.ViewportUpdateMode.Disabled);
            _on = on;
            if (!on) Tell(_c.Node, default, default, Vector4.Zero);
        }
        if (!on) return false;
        var part = (float)(_c.ResolutionScale * Features.Graphics.Domain.GraphicsOptions.Current.MirrorScale);
        var size = new Vector2I(System.Math.Max(1, (int)(screen.X * part)), System.Math.Max(1, (int)(screen.Y * part)));
        if (size != _size) { _size = size; RS.ViewportSetSize(_viewport, size.X, size.Y); }
        Eye.Mirror(eye, n, d);
        RS.CameraSetTransform(_camera, new Transform3D(new Basis(Eye.Right, Eye.Up, -Eye.Look), Eye.Position));
        RS.CameraSetPerspective(_camera, Mathf.RadToDeg(2 * System.MathF.Atan(Eye.TanY)), Eye.Near, Eye.Far);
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
            new Vector4(-x.Dot(p), -y.Dot(p), 0, -z.Dot(p))), new Vector4(1, 0, 0, 0));
        return true;
    }

    // A los materiales de agua que cuelgan del espejo.
    static void Tell(Node n, Rid image, Projection matrix, Vector4 on)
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
                }
        foreach (var c in n.Children) Tell(c, image, matrix, on);
    }

    public void Dispose()
    {
        RS.FreeRid(_viewport); RS.FreeRid(_camera); RS.FreeRid(_compositor);
    }
}
