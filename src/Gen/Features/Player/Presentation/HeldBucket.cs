// Traducido de features/player/presentation/held_bucket.dart.
#nullable disable
namespace Worldloom.Features.Player.Presentation;


/// <summary>
/// El balde colgado del asa (`combate.md` §18.28): lleva el reloj de la
/// inclinación al echar el agua (la vista la lee en [tilt]) y, en 3.ª
/// persona, cuelga el balde de la mano derecha del cuerpo con la boca
/// arriba en el mundo, como la antorcha que va siempre derecha.
/// </summary>
public partial class HeldBucket
{
    /// <summary>La mano está a esto bajo el codo (`TravelerModel`).</summary>
    public static readonly Vector3 _handAt = Vector3.Create(0.0, -0.044, 0.0);
    /// <summary>El modelo de lo que se empuña en el cuerpo (`CampView.bodyItem`).</summary>
    public readonly System.Func<string, Node> ItemFor;
    public double _t = -1.0;
    public Node _node;
    public Node _parent;

    public HeldBucket(System.Func<string, Node> itemFor)
    {
        this.ItemFor = itemFor;
    }

    /// <summary>Empieza a echar el agua: se inclina [HangPose.pourTime] s.</summary>
    public void Pour()
    {
        _t = 0.0;
    }

    public void Step(double dt)
    {
        if (_t < 0L)
        {
            return;
        }
        _t += dt;
        if (_t >= HangPose.PourTime)
        {
            _t = -1.0;
        }
    }

    /// <summary>La inclinación de ahora (rad).</summary>
    public double Tilt
    {
        get => HangPose.Tilt(_t);
    }

    /// <summary>
    /// En 3.ª persona: con [id] colgado (y [show]), el balde en la mano
    /// derecha de [t], nivelado con [up] e inclinado hacia [fwd] al echar
    /// (el brazo sube un poco al frente; [tilt] manda sobre el reloj). Si
    /// no, lo quita.
    /// </summary>
    public void Body(TravelerModel t, string id, bool show, Vector3 up, Vector3 fwd, double? tilt = default)
    {
        Node want = (show && HangPose.Hangs(id)) ? (Node)(ItemFor(id)) : (Node)(null);
        if ((!D.Identical(want, _node)) || (!D.Identical(_parent, t.Elbows[0])))
        {
            if (_node is not null)
            {
                if (_parent is { } t1_) t1_.Remove(_node);
            }
            _node = want;
            _parent = null;
            if (want is not null)
            {
                t.Elbows[0].Add(want);
                _parent = t.Elbows[0];
            }
        }
        var n = _node;
        if (n is null)
        {
            return;
        }
        n.Visible = true;
        double a = tilt ?? this.Tilt;
        double p = D.Clamp((double)(a / HangPose.PourAngle), 0.0, 1.0);
        if (p > 0L)
        {
            // El brazo al frente para echar (en el modelo, −X sube al frente).
            t.Shoulders[0].Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), (-0.9) * p) * t.Shoulders[0].Rotation;
        }
        var g = t.Elbows[0].GlobalTransform;
        var cx = Vector3.Create(g[0L], g[1L], g[2L]);
        var cy = Vector3.Create(g[4L], g[5L], g[6L]);
        var cz = Vector3.Create(g[8L], g[9L], g[10L]);
        if (cx.Length2 < 1e-12 || cy.Length2 < 1e-12 || cz.Length2 < 1e-12)
        {
            return;
        }
        var elbow = Quaternion.FromRotation(Matrix3.Columns(D.Also(cx, o2_ => { o2_.Normalize(); }), D.Also(cy, o3_ => { o3_.Normalize(); }), D.Also(cz, o4_ => { o4_.Normalize(); })));
        // El asa de adelante atrás (los dedos del brazo que cuelga al costado).
        var world = HangPose.Level(up, fwd, fwd, tiltAngle: a);
        n.Rotation = elbow.Conjugated() * world;
        n.Position = _handAt.Clone();
    }

    /// <summary>
    /// La boca del balde del cuerpo (mundo) y su radio (u), para el chorro
    /// (`water.md` §12.12); null si no cuelga del cuerpo.
    /// </summary>
    public (Vector3 At, double R)? MouthWorld()
    {
        var n = _node;
        if ((n is null) || (_parent is null))
        {
            return null;
        }
        var g = n.GlobalTransform;
        var at = g.Transformed3(Vector3.Create(0.0, -ResourceMeshes.BucketRim, 0.0));
        var rim = g.Transformed3(Vector3.Create(0.02, -ResourceMeshes.BucketRim, 0.0));
        return (At: at, R: rim.DistanceTo(at));
    }

    /// <summary>Lo quita del cuerpo (montado, 1.ª persona, otra cosa en la mano).</summary>
    public void Hide()
    {
        if (_node is not null)
        {
            if (_parent is { } t5_) t5_.Remove(_node);
        }
        _node = null;
        _parent = null;
    }
}
