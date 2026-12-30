// Traducido de features/farm/presentation/farm_bodies.dart.
#nullable disable
namespace Worldloom.Features.Farm.Presentation;


/// <summary>
/// Los cuerpos de los animales de granja (salvajes y del corral), el
/// dardo y los productos: todo en **una** tanda de piezas con sombra
/// (`granja.md` §11). Cada cuadro se rellena desde cero.
/// </summary>
public partial class FarmBodies
{
    public readonly Node Root = new Node(name: "granja-animales");
    public PartBatch Batch;
    // Marco de trabajo del animal: derecha, arriba y adelante.
    public readonly Vector3 _r = new Vector3(default(Vector3.CtorZero));
    // Marco de trabajo del animal: derecha, arriba y adelante.
    public readonly Vector3 _u = new Vector3(default(Vector3.CtorZero));
    // Marco de trabajo del animal: derecha, arriba y adelante.
    public readonly Vector3 _f = new Vector3(default(Vector3.CtorZero));
    // Marco de trabajo del animal: derecha, arriba y adelante.
    public readonly Vector3 _tmp = new Vector3(default(Vector3.CtorZero));

    public FarmBodies(Scene scene)
    {
        var m = PartMesh.Ellipsoid();
        var geo = MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false);
        var mat = new PhysicallyBasedMaterial();
        mat.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        mat.VertexColorWeight = 1.0;
        mat.RoughnessFactor = 0.9;
        Batch = new PartBatch(geo, mat, shadow: true);
        Root.Add(Batch.Node);
        scene.Add(Root);
    }

    public void Begin()
    {
        Batch.Begin();
    }

    public void End()
    {
        Batch.End();
    }

    /// <summary>Arma el marco con «arriba» [up] y adelante [heading].</summary>
    public void Frame(Vector3 up, Vector3 heading)
    {
        var o1_ = _u;
        o1_.SetFrom(up);
        o1_.Normalize();
        var o2_ = _f;
        o2_.SetFrom(heading);
        o2_.AddScaled(_u, -heading.Dot(_u));
        if (_f.Length2 < 1e-12)
        {
            _f.SetValues(1.0, 0.0, 0.0);
            _f.AddScaled(_u, -_f.Dot(_u));
        }
        _f.Normalize();
        _f.CrossInto(_u, _r);
        // derecha = adelante × arriba (mano derecha)
        _r.Negate();
    }

    /// <summary>Inclina el cuerpo: [roll] en la curva y [pitch] al galopar.</summary>
    public void Tilt(double roll, double pitch)
    {
        if (roll != 0)
        {
            double c = System.Math.Cos(roll);
            double s = System.Math.Sin(roll);
            var o3_ = _tmp;
            o3_.SetFrom(_u);
            o3_.Scale(c);
            o3_.AddScaled(_r, s);
            var o4_ = _r;
            o4_.Scale(c);
            o4_.AddScaled(_u, -s);
            _u.SetFrom(_tmp);
        }
        if (pitch != 0)
        {
            double c = System.Math.Cos(pitch);
            double s = System.Math.Sin(pitch);
            var o5_ = _tmp;
            o5_.SetFrom(_u);
            o5_.Scale(c);
            o5_.AddScaled(_f, s);
            var o6_ = _f;
            o6_.Scale(c);
            o6_.AddScaled(_u, -s);
            _u.SetFrom(_tmp);
        }
    }

    /// <summary>Tumbado de lado (al morir o cargado): 0 de pie … 1 de lado.</summary>
    public void LieDown(double k)
    {
        if (k <= 0L)
        {
            return;
        }
        double ang = (D.Clamp((double)k, 0.0, 1.0) * System.Math.PI) / 2L;
        double c = System.Math.Cos(ang);
        double s = System.Math.Sin(ang);
        var o7_ = _tmp;
        o7_.SetFrom(_u);
        o7_.Scale(c);
        o7_.AddScaled(_r, s);
        var o8_ = _r;
        o8_.Scale(c);
        o8_.AddScaled(_u, -s);
        _u.SetFrom(_tmp);
    }

    /// <summary>
    /// Dibuja las piezas [poses] de [def] en [at] con fundido [k] (0..1).
    /// [shorn]: la oveja sin lana (las dos piezas del vellón, más chicas y
    /// del color de la piel).
    /// </summary>
    public void Body(DartList<PartPose> poses, Vector3 at, AnimalDef def, double k, double shade, bool shorn = false)
    {
        for (long i = 0; i < poses.Length; i++)
        {
            var p = poses[i];
            if (shorn && i < 2)
            {
                double sx = p.Sx;
                double sy = p.Sy;
                double sz = p.Sz;
                p.Sx = sx * 0.72;
                p.Sy = sy * 0.72;
                p.Sz = sz * 0.8;
                Batch.Part(p, at, _r, _u, _f, k, def.Colors[2], shade);
                p.Sx = sx;
                p.Sy = sy;
                p.Sz = sz;
                continue;
            }
            Batch.Part(p, at, _r, _u, _f, k, def.Colors[p.Slot], shade);
        }
    }

    /// <summary>Una bolita (huevo, trufa, corazón) de radio [rad].</summary>
    public void Ball(Vector3 at, double rad, long rgb)
    {
        Batch.Ball(at, rad, rgb);
    }

    /// <summary>Un palito de [a] a [b] (el dardo).</summary>
    public void Stick(Vector3 a, Vector3 b, double rad, long rgb)
    {
        Batch.Stretch(a, b, rad, rgb);
    }

    public void Dispose()
    {
        if (Root.Parent is { } t9_) t9_.Remove(Root);
    }
}
