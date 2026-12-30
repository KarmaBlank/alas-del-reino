#nullable disable
namespace Worldloom.Dibujo;

using Godot;
using RS = Godot.RenderingServer;

/// <summary>
/// Los rayos de sol en el aire (`GodRaysSettings`): varias capas que tapan
/// la pantalla y miran, cada una a otra distancia sobre la mirada, si ahí
/// llega el sol según el mapa de sombras. Van antes que las nubes.
/// </summary>
public sealed class Rayos
{
    // Con 4 y el ruido de siempre sale la misma imagen que con 8, a la mitad.
    const int Layers = 4;
    readonly Rid _mesh, _material, _item;
    readonly Godot.Shader _shader;
    bool _on = true;

    public Rayos(Rid scenario)
    {
        _mesh = RS.MeshCreate();
        var v = new Vector3[Layers * 3];
        for (var i = 0; i < Layers; i++)
            (v[i * 3], v[i * 3 + 1], v[i * 3 + 2]) = (new(-1, -1, i), new(3, -1, i), new(-1, 3, i));
        using var a = new Godot.Collections.Array();
        a.Resize((int)RS.ArrayType.Max);
        a[(int)RS.ArrayType.Vertex] = v;
        RS.MeshAddSurfaceFromArrays(_mesh, RS.PrimitiveType.Triangles, a);
        _shader = GD.Load<Godot.Shader>("res://assets/materials/rayos.gdshader");
        _material = RS.MaterialCreate();
        RS.MaterialSetShader(_material, _shader.GetRid());
        _item = RS.InstanceCreate2(_mesh, scenario);
        RS.InstanceGeometrySetMaterialOverride(_item, _material);
        RS.InstanceSetIgnoreCulling(_item, true);
        RS.InstanceGeometrySetCastShadowsSetting(_item, RS.ShadowCastingSetting.Off);
        // Solo para la cámara de verdad, no para los espejos.
        RS.InstanceSetLayerMask(_item, 1u << 17);
        RS.MaterialSetParam(_material, "layers", (float)Layers);
        // Lo primero de lo transparente: lo demás se dibuja encima.
        RS.MaterialSetRenderPriority(_material, -128);
    }

    public void Take(Motor.Scene s)
    {
        var g = s.GodRays;
        var on = g.Enabled && g.Intensity > 1e-3 && s.DirectionalLight != null;
        if (on != _on) RS.InstanceSetVisible(_item, _on = on);
        if (!on) return;
        var k = g.Intensity * g.Density;
        RS.MaterialSetParam(_material, "color", new Vector3((float)(g.Color.X * k), (float)(g.Color.Y * k), (float)(g.Color.Z * k)));
        RS.MaterialSetParam(_material, "bias", (float)g.Anisotropy);
        RS.MaterialSetParam(_material, "reach", (float)g.MaxDistance);
    }
}
