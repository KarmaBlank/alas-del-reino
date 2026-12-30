// Traducido de features/creatures/presentation/air_bubble_view.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// Dibuja la [AirBubble] (`criaturas.md` §18.6): una esfera de radio 1
/// escalada, con `bubble.fmat`. Un solo nodo; oculto cuando no se ve (sin
/// costo de dibujo fuera del agua).
/// </summary>
public partial class AirBubbleView
{
    /// <summary>Solo `--foto-doma`: la oculta para medir cuánto cuesta.</summary>
    public static bool DebugHidden = false;
    /// <summary>Solo `--foto-doma`: dibujada pero con alfa 0 (foto de control).</summary>
    public static bool DebugZeroAlpha = false;
    public readonly WorldGame Game;
    public PreprocessedMaterial _mat;
    public Node _node;
    public Node _warm;
    public bool _disposed = false;
    public double _time = 0.0;

    public AirBubbleView(WorldGame game)
    {
        this.Game = game;
        MaterialRegistryLib.LoadFmatMaterial("assets/materials/bubble.fmat").Then((PreprocessedMaterial m) =>
        {
            if (_disposed)
            {
                return;
            }
            _mat = m;
            var node = _node = D.Also(new Node(name: "burbuja-montura", mesh: new Mesh(new SphereGeometry(radius: 1.0, segments: 32L, rings: 18L), m)), o1_ =>
            {
                o1_.ShadowCastingMode = ShadowCastingMode.Off;
                o1_.Visible = false;
            });
            Game.Scene.Add(node);
            // Que el shader se compile al cargar, no al primer buceo.
            _warm = new Node(name: "burbuja-montura-warm", mesh: new Mesh(new SphereGeometry(radius: 1.0, segments: 32L, rings: 18L), m));
            Game.WarmUpExtras.Add(_warm);
        });
    }

    public void Update(double dt, AirBubble b)
    {
        var node = _node;
        var mat = _mat;
        if ((node is null) || (mat is null))
        {
            return;
        }
        if ((!b.Visible) || DebugHidden)
        {
            node.Visible = false;
            return;
        }
        _time += dt;
        var up = b.Center.Normalized();
        var o2_ = mat.Parameters;
        o2_.SetFloat("time", _time);
        o2_.SetFloat("fade", DebugZeroAlpha ? 0.0 : b.Shown);
        o2_.SetVec3("camera", Game.CameraPosition);
        o2_.SetVec3("light", up);
        o2_.SetFloat("inside", _inside(b));
        node.Visible = true;
        node.Position = b.Center;
        node.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), up);
        node.Scale = Vector3.All(b.Radius);
    }

    /// <summary>
    /// 0 afuera – 1 con la cámara bien adentro (suave en el último 15 %
    /// del radio, para que no salte al cruzar el borde).
    /// </summary>
    public double _inside(AirBubble b)
    {
        double d = Game.CameraPosition.DistanceTo(b.Center) / b.Radius;
        return D.Clamp((double)((1L - d) / 0.15), 0.0, 1.0);
    }

    public void Dispose()
    {
        _disposed = true;
        var n = _node;
        if (n is not null)
        {
            Game.Scene.Remove(n);
        }
        var w = _warm;
        if (w is not null)
        {
            Game.WarmUpExtras.Remove(w);
        }
        _node = _warm = null;
    }
}
