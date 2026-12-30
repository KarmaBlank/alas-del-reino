// Traducido de features/creatures/data/creature_mesh.dart.
#nullable disable
using Worldloom.Core.Skin;
namespace Worldloom.Features.Creatures.Data;


/// <summary>
/// Malla facetada con pesos de skinning, como arreglos planos
/// (`criaturas.md` §4.6). Cada vértice va pegado a **una** articulación:
/// los anillos de cada eslabón se mueven rígidos y los triángulos entre
/// dos anillos se estiran, así que el cuerpo se dobla sin costuras.
/// </summary>
public partial class SkinnedArrays
{
    public readonly DartList<double> _p = new DartList<double>();
    public readonly DartList<double> _n = new DartList<double>();
    public readonly DartList<double> _c = new DartList<double>();
    public readonly DartList<long> _j = new DartList<long>();
    /// <summary>
    /// Los huesos de cada vértice cuando son más de uno (`criaturas.md`
    /// §4.6.1). Vacía: todos siguen a uno solo.
    /// </summary>
    public readonly System.Collections.Generic.Dictionary<long, BoneMix> Mixes = [];
    /// <summary>Los vértices que brillan: van a la segunda casilla de la paleta de luz.</summary>
    public readonly System.Collections.Generic.HashSet<long> Lit = [];
    /// <summary>Un triángulo con normal, color y huesos por punto.</summary>
    public void Skinned(in System.Numerics.Vector3 p, in System.Numerics.Vector3 n, in System.Numerics.Vector3 c, in BoneMix m)
    {
        Mixes[_j.Length] = m;
        _p.Add(p.X); _p.Add(p.Y); _p.Add(p.Z);
        _n.Add(n.X); _n.Add(n.Y); _n.Add(n.Z);
        _c.Add(c.X); _c.Add(c.Y); _c.Add(c.Z);
        _j.Add(m.Main);
    }

    public long VertexCount
    {
        get => _j.Length;
    }

    public long TriangleCount
    {
        get => D.DivInt(_j.Length, 3);
    }

    /// <summary>
    /// Un triángulo (antihorario visto desde afuera) con la articulación
    /// de cada vértice.
    /// </summary>
    public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 ca, Vector3 cb, Vector3 cc, long ja, long jb, long jc)
    {
        var n = (b - a).Cross(c - a);
        if (n.Length2 < 1e-16)
        {
            return;
        }
        n.Normalize();
        foreach (var it1_ in DartList<(Vector3, Vector3, long)>.Of(new (Vector3, Vector3, long)[]
        {
            (a, ca, ja),
            (b, cb, jb),
            (c, cc, jc),
        }))
        {
            var v = it1_.Item1;
            var col = it1_.Item2;
            long j = it1_.Item3;
            _p.AddAll(DartList<double>.Of(new double[] { v.X, v.Y, v.Z }));
            _n.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
            _c.AddAll(DartList<double>.Of(new double[] { col.X, col.Y, col.Z }));
            _j.Add(j);
        }
    }

    /// <summary>Como [tri], pero lo da vuelta si su cara mira hacia [inside].</summary>
    public void TriOut(Vector3 inside, Vector3 a, Vector3 b, Vector3 c, Vector3 col, long j, Vector3 colB = null)
    {
        var n = (b - a).Cross(c - a);
        var mid = (a + b + c) / 3.0;
        var cb = colB ?? col;
        if (n.Dot(mid - inside) >= 0L)
        {
            Tri(a, b, c, col, cb, cb, j, j, j);
        }
        else
        {
            Tri(a, c, b, col, cb, cb, j, j, j);
        }
    }

    /// <summary>Por las dos caras (aletas, orejas, alas de manta).</summary>
    public void Tri2(Vector3 a, Vector3 b, Vector3 c, Vector3 col, long ja, long jb, long jc)
    {
        Tri(a, b, c, col, col, col, ja, jb, jc);
        var back = col * 0.8;
        Tri(a, c, b, back, back, back, ja, jc, jb);
    }

    /// <summary>
    /// Vértices intercalados como los quiere `SkinnedGeometry` de
    /// `flutter_scene`: posición 3, normal 3, uv 2, uv1 2, color 4,
    /// tangente 4, articulaciones 4, pesos 4 (26 floats).
    /// </summary>
    public float[] Interleaved()
    {
        float[] @out = new float[VertexCount * 26];
        for (long v = 0; v < VertexCount; v++)
        {
            long o = v * 26;
            @out[o] = (float)(_p[v * 3]);
            @out[o + 1] = (float)(_p[v * 3 + 1]);
            @out[o + 2] = (float)(_p[v * 3 + 2]);
            @out[o + 3] = (float)(_n[v * 3]);
            @out[o + 4] = (float)(_n[v * 3 + 1]);
            @out[o + 5] = (float)(_n[v * 3 + 2]);
            // La casilla de luz; uv1 en 0.
            if (Lit.Count > 0) @out[o + 6] = Lit.Contains(v) ? 1.5f / 8 : 0.5f / 8;
            @out[o + 10] = (float)(_c[v * 3]);
            @out[o + 11] = (float)(_c[v * 3 + 1]);
            @out[o + 12] = (float)(_c[v * 3 + 2]);
            @out[o + 13] = (float)(1.0);
            @out[o + 14] = (float)(1.0);
            // tangente cualquiera (sin mapas de normales)
            @out[o + 17] = (float)(1.0);
            if (Mixes.TryGetValue(v, out var m))
            {
                (@out[o + 18], @out[o + 19], @out[o + 20], @out[o + 21]) = (m.A, m.B, m.C, m.D);
                (@out[o + 22], @out[o + 23], @out[o + 24], @out[o + 25]) = (m.Wa, m.Wb, m.Wc, m.Wd);
                continue;
            }
            @out[o + 18] = (float)((double)_j[v]);
            @out[o + 22] = (float)(1.0);
            // un solo peso
        }
        return @out;
    }

    /// <summary>Índices 0..n−1 (cada triángulo tiene sus vértices: facetado).</summary>
    public System.Array Indices()
    {
        return (VertexCount < 65536) ? (System.Array)(DartTyped.Uint16ListFromList(DartList<long>.Generate(VertexCount, (long i) => i))) : (System.Array)(DartTyped.Uint32ListFromList(DartList<long>.Generate(VertexCount, (long i) => i)));
    }

    /// <summary>Articulación de cada vértice (para los tests).</summary>
    public DartList<long> JointOfVertex
    {
        get => _j;
    }

    public DartList<double> Positions
    {
        get => _p;
    }
}

/// <summary>
/// La malla de una criatura, armada desde su genoma y la pose de reposo de
/// su cuerpo (`criaturas.md` §4.6). Sin motor gráfico: corre en un
/// isolate y se prueba con `flutter test`.
/// </summary>
public partial class CreatureMesh
{
    public static readonly Vector3 _white = Vector3.Create(1.0, 0.98, 0.94);
    public static readonly Vector3 _dark = Vector3.Create(0.07, 0.06, 0.06);
    /// <summary>Amarillo de pico y patas de ave.</summary>
    public static readonly Vector3 _horny = Vector3.Create(0.85, 0.62, 0.22);
    public readonly CreatureGenome Genome;
    public readonly bool Reduced;
    /// <summary>
    /// El cuerpo en reposo (en el origen, mirando a +Z): de él salen los
    /// marcos de reposo (las matrices de bind).
    /// </summary>
    public readonly CreatureBody Body;
    public readonly SkinnedArrays Main = new SkinnedArrays();
    /// <summary>Partes que brillan (faroles de las colas, marcas, ojos).</summary>
    public readonly SkinnedArrays Glow = new SkinnedArrays();
    public long _sides;
    private Vector3 _baseLate;
    private bool _baseLateSet;
    public Vector3 _base
    {
        get
        {
            if (!_baseLateSet) { _baseLate = _col(Genome.Palette.Base); _baseLateSet = true; }
            return _baseLate;
        }
        set { _baseLate = value; _baseLateSet = true; }
    }
    private Vector3 _bellyLate;
    private bool _bellyLateSet;
    public Vector3 _belly
    {
        get
        {
            if (!_bellyLateSet) { _bellyLate = _col(Genome.Palette.Belly); _bellyLateSet = true; }
            return _bellyLate;
        }
        set { _bellyLate = value; _bellyLateSet = true; }
    }
    private Vector3 _marksLate;
    private bool _marksLateSet;
    public Vector3 _marks
    {
        get
        {
            if (!_marksLateSet) { _marksLate = _col(Genome.Palette.Marks); _marksLateSet = true; }
            return _marksLate;
        }
        set { _marksLate = value; _marksLateSet = true; }
    }
    private Vector3 _eyeLate;
    private bool _eyeLateSet;
    public Vector3 _eye
    {
        get
        {
            if (!_eyeLateSet) { _eyeLate = _col(Genome.Palette.Eye); _eyeLateSet = true; }
            return _eyeLate;
        }
        set { _eyeLate = value; _eyeLateSet = true; }
    }
    private Vector3 _glowColLate;
    private bool _glowColLateSet;
    public Vector3 _glowCol
    {
        get
        {
            if (!_glowColLateSet) { _glowColLate = _col(Genome.Palette.Glow ?? Genome.Palette.Marks); _glowColLateSet = true; }
            return _glowColLate;
        }
        set { _glowColLate = value; _glowColLateSet = true; }
    }
    /// <summary>
    /// Silueta de animal de pezuña (`fauna_por_planeta.md` §6) a lo largo
    /// del lomo ([s] 0 cabeza → 1 cola): cuello que sale alto del pecho,
    /// pecho hondo y angosto con quilla, cruz, vientre recogido al flanco y
    /// grupa. Devuelve el ancho relativo y cuánto correr el punto en
    /// altura (u), según si es lomo ([up] &gt; 0) o vientre.
    /// </summary>
    private double _heavyLate;
    private bool _heavyLateSet;
    public double _heavy
    {
        get
        {
            if (!_heavyLateSet) { _heavyLate = BodyFit.Heaviness(Genome.Species); _heavyLateSet = true; }
            return _heavyLate;
        }
        set { _heavyLate = value; _heavyLateSet = true; }
    }
    /// <summary>Giba y papada (0–1): la de la especie o la de su pesadez.</summary>
    private double _humpLate;
    private bool _humpLateSet;
    public double _hump
    {
        get
        {
            if (!_humpLateSet) { _humpLate = Genome.Species.Hump ?? _heavy; _humpLateSet = true; }
            return _humpLate;
        }
        set { _humpLate = value; _humpLateSet = true; }
    }
    private bool _woolLate;
    private bool _woolLateSet;
    public bool _wool
    {
        get
        {
            if (!_woolLateSet) { _woolLate = (Genome.Species.Plan == BodyPlan.Quadruped) && (Genome.Species.Coat == CoatStyle.Wool); _woolLateSet = true; }
            return _woolLate;
        }
        set { _woolLate = value; _woolLateSet = true; }
    }

    public CreatureMesh(CreatureGenome genome, bool reduced = false)
    {
        this.Genome = genome;
        this.Reduced = reduced;
        this.Body = new CreatureBody(genome, reduced: reduced);
        // Los de pezuña, un lado más (y par): la grupa redonda (§6).
        _sides = Reduced ? 6L : (Body.Hoofed ? 16L : 14L);
        _build();
    }

    /// <summary>Marcos de reposo (12 floats por articulación).</summary>
    public double[] RestFrames
    {
        get => Body.Frames;
    }

    // ── Colores ─────────────────────────────────────────────────────────
    public Vector3 _col(long hex)
    {
        return _tint(Vector3.Create((double)((D.Shr(hex, 16)) & 255) / 255, (double)((D.Shr(hex, 8)) & 255) / 255, (double)(hex & 255) / 255));
    }

    public Vector3 _tint(Vector3 c)
    {
        // Rotación de tono alrededor del eje gris (como las aves).
        double a = Genome.HueShift * 2L * System.Math.PI;
        var k = Vector3.All(1L / System.Math.Sqrt(3L));
        double cos = System.Math.Cos(a);
        double sin = System.Math.Sin(a);
        var @out = (c * cos) + (k.Cross(c) * sin) + (k * (k.Dot(c) * (1L - cos)));
        return Vector3.Create(D.Clamp((double)@out.X, 0.0, 1.0), D.Clamp((double)@out.Y, 0.0, 1.0), D.Clamp((double)@out.Z, 0.0, 1.0));
    }

    // ── Armado ──────────────────────────────────────────────────────────
    public Vector3 _framePos(long j)
    {
        double[] f = RestFrames;
        return Vector3.Create(f[j * 12], f[j * 12 + 1], f[j * 12 + 2]);
    }

    /// <summary>Punto local (x, y, z) del marco [j] a coordenadas de reposo.</summary>
    public Vector3 _local(long j, double x, double y, double z)
    {
        double[] f = RestFrames;
        long o = j * 12;
        return Vector3.Create(f[o] + f[o + 3] * x + f[o + 6] * y + f[o + 9] * z, f[o + 1] + f[o + 4] * x + f[o + 7] * y + f[o + 10] * z, f[o + 2] + f[o + 5] * x + f[o + 8] * y + f[o + 11] * z);
    }

    /// <summary>
    /// Cómo va cubierta (§4.6): pelaje por capas, escamas, caparazón u
    /// hojas. Sale del plano y la familia (no hace falta un dato nuevo).
    /// </summary>
    public Cover _cover
    {
        get
        {
            var sp = Genome.Species;
            return ((Cover)(sp.Plan switch
            {
                var c2_ when ((c2_ == BodyPlan.Fish || c2_ == BodyPlan.Serpent) || c2_ == BodyPlan.Manta) => Cover.Scales,
                var c3_ when c3_ == BodyPlan.Quadruped && (sp.Family == CreatureFamilyId.Reef) => Cover.Shell,
                var c4_ when sp.Shell => Cover.Shell,
                var c5_ when (sp.Foot == FootStyle.Talon) => Cover.Feathers,
                var c6_ when c6_ == BodyPlan.Biped => Cover.Leaves,
                _ => Cover.Fur,
            }));
        }
    }

    public static Vector3 _mixC(Vector3 a, Vector3 b, double t)
    {
        return a + ((b - a) * t);
    }

    public void _build()
    {
        var joints = Body.Joints;
        long n = Body.Spine.Count;
        var sp = Genome.Species;
        long headJ = joints.IndexWhere((JointDef j) => j.Kind == JointKind.Head);
        double flat = (sp.Plan == BodyPlan.Manta) ? 0.45 : 0.9;
        // Columna: un anillo por eslabón y otro abombado entre cada par, así
        // el lomo se ve redondo (no un prisma) y la piel lleva degradé por
        // vértice.
        DartList<CreatureMeshRing> rings = new DartList<CreatureMeshRing>();
        for (long i = 0; i < n; i++)
        {
            var ring = _bodyRing(i, Body.Spine.Radii[i], flat, (double)i / (n - 1));
            if (rings.IsNotEmpty && Body.Hoofed)
            {
                // Los de pezuña: dos anillos intermedios con la silueta en su
                // lugar (vientre que sube a la ingle, pecho que baja entre las
                // manos, §6), no el promedio de los vecinos.
                foreach (double f in DartList<double>.Unmodifiable(new double[] { (double)1L / 3L, (double)2L / 3L }))
                {
                    rings.Add(_profiledMid(i - 1, i, f, flat, n));
                }
            }
            else if (rings.IsNotEmpty)
            {
                rings.Add(_midRing(((CreatureMeshRing)(object)rings.Last), ring, (i - 0.5) / (n - 1)));
            }
            rings.Add(ring);
        }
        _oneSkin(rings, joints, headJ, n);
        if (!Reduced)
        {
            switch (_cover)
            {
                case var c8_ when c8_ == Cover.Fur:
                    break;
                case var c9_ when c9_ == Cover.Feathers:
                    _foldedWings(n);
                    break;
                case var c10_ when c10_ == Cover.Leaves:
                    _furOn(rings, length: 0.75, tip: _marks);
                    break;
                case var c11_ when c11_ == Cover.Scales:
                    _scalesOn(rings);
                    break;
                case var c12_ when c12_ == Cover.Shell:
                    _shell();
                    break;
                default: throw new DartStateError("switch");
            }
        }
        else if (_cover == Cover.Shell)
        {
            _shell();
        }
        _head(headJ);
        _tails(joints, n);
        _legs(joints);
        // Silueta de la fase 10 (§16.3).
        if (sp.Horns != HornStyle.None)
        {
            _horns(headJ);
        }
        if (sp.Mane == ManeStyle.Mane)
        {
            // Cresta continua en todo cuadrúpedo (F3b): las lascas de la crin
            // vieja se leían como púas (`fauna_por_planeta.md` §6).
            if (sp.Plan == BodyPlan.Quadruped)
            {
                _crestMane(rings);
            }
            else
            {
                _mane(rings);
            }
        }
        if (sp.Mane == ManeStyle.Spikes)
        {
            _spikes(rings);
        }
        if (sp.Wings && (sp.Plan != BodyPlan.Manta))
        {
            _featherWings(joints);
        }
        if (sp.GlidePart == GlidePart.Membrane)
        {
            _membrane(joints);
        }
        if (sp.GlidePart == GlidePart.RibSail)
        {
            _ribSail(joints);
        }
        // Alas de manta: una hoja de la columna a cada articulación del ala,
        // con degradé (el centro como el lomo, la punta hacia las marcas).
        if (sp.Plan == BodyPlan.Manta)
        {
            foreach (long side in DartList<long>.Of(new long[] { -1L, 1L }))
            {
                var ids = D.Build(new DartList<long>(), l13_ =>
                {
                    for (long k = 0; k < joints.Length; k++)
                    {
                        if ((joints[k].Kind == JointKind.Wing) && (joints[k].Side == side))
                        {
                            l13_.Add(k);
                        }
                    }
                });
                _mantaWing((int)side, ids);
            }
        }
        if (sp.FinCount > 0) _fins(n);
        _followSkin(Main, n);
    }

    /// <summary>
    /// Un tubo fino de [pts] con radios [radii] pegado a [j] (cuernos,
    /// astas): se afina hasta la punta.
    /// </summary>
    public void _thinTube(DartList<Vector3> pts, DartList<double> radii, long j, Vector3 col, Vector3 tipCol)
    {
        long sides = Reduced ? 3L : 5L;
        DartList<DartList<Vector3>> rings = new DartList<DartList<Vector3>>();
        for (long q = 0; q < pts.Length; q++)
        {
            Vector3 along = (q + 1 < pts.Length) ? pts[q + 1] - pts[q] : pts[q] - pts[q - 1];
            along.Normalize();
            var @ref = Vector3.Create(0.0, 1.0, 0.0);
            if (System.Math.Abs(along.Dot(@ref)) > 0.9)
            {
                @ref = Vector3.Create(1.0, 0.0, 0.0);
            }
            var u = along.Cross(@ref);
            u.Normalize();
            var v = u.Cross(along);
            v.Normalize();
            rings.Add(D.Build(new DartList<Vector3>(), l14_ =>
            {
                for (long k = 0; k < sides; k++)
                {
                    l14_.Add(pts[q] + (u * (System.Math.Cos(((double)k / sides) * 2L * System.Math.PI) * radii[q])) + (v * (System.Math.Sin(((double)k / sides) * 2L * System.Math.PI) * radii[q])));
                }
            }));
        }
        for (long q = 0; q + 1 < rings.Length; q++)
        {
            var mid = (pts[q] + pts[q + 1]) * 0.5;
            double t0 = (double)q / (rings.Length - 1);
            double t1 = (double)(q + 1) / (rings.Length - 1);
            var c0 = _mixC(col, tipCol, t0);
            var c1 = _mixC(col, tipCol, t1);
            for (long k = 0; k < sides; k++)
            {
                long k1 = D.Mod((k + 1), sides);
                var a = rings[q][k];
                var b = rings[q][k1];
                var c = rings[q + 1][k];
                var d = rings[q + 1][k1];
                var @out = ((a + d) * 0.5) - mid;
                _triFacing(a, c, b, c0, c1, c0, j, @out);
                _triFacing(b, c, d, c0, c1, c1, j, @out);
            }
        }
        var tip = ((Vector3)(object)pts.Last) + ((((Vector3)(object)pts.Last) - pts[pts.Length - 2]).Normalized() * D.R(radii.Last) * 2.0);
        for (long k = 0; k < sides; k++)
        {
            var a = ((DartList<Vector3>)(object)rings.Last)[k];
            var b = ((DartList<Vector3>)(object)rings.Last)[D.Mod((k + 1), sides)];
            _triFacing(a, b, tip, tipCol, tipCol, tipCol, j, tip - ((Vector3)(object)pts.Last));
        }
    }

    /// <summary>
    /// Cuernos en la cabeza: botones, curvos (carnero), rectos (antílope)
    /// o astas ramificadas (ciervo).
    /// </summary>
    public void _horns(long j)
    {
        var sp = Genome.Species;
        double r = Body.HeadRadius;
        var ivory = _mixC(_white, _base, 0.25);
        var dark = _mixC(_base, _dark, 0.45);
        foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            Vector3 p(double x, double y, double z)
            {
                return _local(j, side * x, y, z);
            }
            switch (sp.Horns)
            {
                case var c15_ when c15_ == HornStyle.None:
                    break;
                case var c16_ when c16_ == HornStyle.Nubs:
                    _thinTube(DartList<Vector3>.Of(new Vector3[] { p(r * 0.4, r * 0.7, r * 0.15), p(r * 0.48, r * 1.15, r * 0.0) }), DartList<double>.Of(new double[] { r * 0.16, r * 0.07 }), j, dark, ivory);
                    break;
                case var c17_ when c17_ == HornStyle.Curved && (Body.Hoofed && _heavy > 0.3):
                    long steps = Reduced ? 3L : 6L;
                    _thinTube(D.Build(new DartList<Vector3>(), l18_ =>
                    {
                        for (long qLoop = 0; qLoop <= steps; qLoop++)
                        {
                            long q = qLoop;
                            l18_.Add(((System.Func<Vector3>)(() =>
                            {
                                double t = (double)q / steps;
                                return p(r * (0.5 + 0.95 * t), r * (0.55 + 0.6 * t * t), r * (0.1 + 0.4 * t * t));
                            }))());
                        }
                    }), D.Build(new DartList<double>(), l19_ =>
                    {
                        for (long q = 0; q <= steps; q++)
                        {
                            l19_.Add(r * (0.2 - ((0.16 * q) / steps)));
                        }
                    }), j, ivory, dark);
                    break;
                case var c20_ when c20_ == HornStyle.Curved:
                    // Espiral de carnero: atrás, abajo y adelante.
                    DartList<Vector3> pts = new DartList<Vector3>();
                    DartList<double> radii = new DartList<double>();
                    long steps2 = Reduced ? 3L : 6L;
                    for (long q = 0; q <= steps2; q++)
                    {
                        double t = (double)q / steps2;
                        double a = t * System.Math.PI * 1.25;
                        pts.Add(p(r * (0.45 + 0.45 * t), r * (0.7 + 0.55 * System.Math.Sin(a)), r * (0.1 - 0.75 * System.Math.Sin(a * 0.8) + 0.3 * t)));
                        radii.Add(r * (0.24 - 0.17 * t));
                    }
                    _thinTube(pts, radii, j, ivory, dark);
                    break;
                case var c21_ when c21_ == HornStyle.Straight:
                    // Se van para atrás en curva, con anillos marcados.
                    var stem = new DartList<Vector3>();
                    var thick = new DartList<double>();
                    long rungs = Reduced ? 3L : 9L;
                    for (long q = 0; q <= rungs; q++)
                    {
                        double t = (double)q / rungs;
                        stem.Add(p(r * (0.34 + 0.22 * t), r * (0.62 + 1.25 * t - 0.3 * t * t), r * (0.12 - 0.95 * t * t)));
                        thick.Add(r * (0.19 - 0.15 * t) * (q % 2 == 1 && q < rungs ? 1.14 : 1.0));
                    }
                    _thinTube(stem, thick, j, dark, ivory);
                    break;
                case var c22_ when c22_ == HornStyle.Antlers:
                    var antler = _mixC(_base, _white, 0.35);
                    var beam = DartList<Vector3>.Of(new Vector3[]
                    {
                        p(r * 0.35, r * 0.75, r * 0.05),
                        p(r * 0.75, r * 1.5, (-r) * 0.3),
                        p(r * 1.05, r * 2.3, (-r) * 0.55),
                        p(r * 1.1, r * 3.0, (-r) * 0.4),
                    });
                    _thinTube(beam, DartList<double>.Of(new double[] { r * 0.12, r * 0.09, r * 0.07, r * 0.04 }), j, antler * 0.8, antler);
                    if (!Reduced)
                    {
                        // Puntas hacia adelante y arriba.
                        for (long t = 0; t < 3; t++)
                        {
                            var b = beam[t + 1];
                            _thinTube(DartList<Vector3>.Of(new Vector3[] { b, b + _local(j, side * r * 0.1, r * 0.55, r * 0.45) - _framePos(j) }), DartList<double>.Of(new double[] { r * 0.06, r * 0.03 }), j, antler * 0.9, antler);
                        }
                    }
                    break;
                default: throw new DartStateError("switch");
            }
        }
    }

    /// <summary>Melena: mechones largos alrededor del cuello y el pecho, hacia atrás.</summary>
    public void _mane(DartList<CreatureMeshRing> rings)
    {
        long take = System.Math.Min(rings.Length, Reduced ? 2L : 3L);
        var col = _mixC(_marks, _base, 0.45);
        var tip = _mixC(col, _white, 0.2);
        for (long q = 0; q < take; q++)
        {
            var ring = rings[q];
            var back = (_framePos(System.Math.Min(ring.Joint + 1, Body.Spine.Count - 1)) - ring.Center);
            if (back.Length2 < 1e-12)
            {
                continue;
            }
            back.Normalize();
            long step = Reduced ? 2L : 1L;
            for (long k = 0; k < ring.Pts.Length; k += step)
            {
                if (ring.Ups[k] < (-0.35))
                {
                    continue;
                }
                // no por debajo del cuello
                var a = ring.Pts[k];
                var b = ring.Pts[D.Mod((k + 1), ring.Pts.Length)];
                var @out = (((a + b) * 0.5) - ring.Center);
                @out.Normalize();
                double len = ring.Radius * (1.1 - 0.25 * q);
                var c = ((a + b) * 0.5) + (@out * len * 0.7) + (back * len * 0.8);
                _triFacing(a, b, c, col, col, tip, ring.Joint, @out);
                Main.Tri(a, c, b, col * 0.8, tip * 0.8, col * 0.8, ring.Joint, ring.Joint, ring.Joint);
            }
        }
    }

    /// <summary>
    /// Crin de los de pezuña (`fauna_por_planeta.md` §6): una cresta
    /// continua y facetada sobre el cuello, de la nuca a la cruz, que cae
    /// un poco hacia atrás. Sin púas.
    /// </summary>
    public void _crestMane(DartList<CreatureMeshRing> rings)
    {
        double shoulder = Body.LegAnchors.IsEmpty ? 1.0 : D.R(Body.LegAnchors.First);
        var col = _mixC(_marks, _base, 0.35);
        var tip = _mixC(col, _dark, 0.25);
        DartList<(Vector3, Vector3, long, double)> tops = new DartList<(Vector3, Vector3, long, double)>();
        foreach (var ring in rings)
        {
            if (ring.Joint > shoulder + 0.5)
            {
                break;
            }
            long best = 0;
            for (long k = 1; k < ring.Pts.Length; k++)
            {
                if (ring.Ups[k] > ring.Ups[best])
                {
                    best = k;
                }
            }
            var p = ring.Pts[best];
            var @out = (p - ring.Center);
            @out.Normalize();
            tops.Add((p, @out, ring.Joint, ring.Radius));
        }
        for (long q = 0; q + 1 < tops.Length; q++)
        {
            var (a, oa, ja, ra) = tops[q];
            var (b, ob, _, rb) = tops[q + 1];
            // Alta en la nuca, se afina hacia la cruz.
            double f = q / System.Math.Max((double)1L, (double)(tops.Length - 1));
            double f1 = (q + 1) / System.Math.Max((double)1L, (double)(tops.Length - 1));
            double ha = ra * (0.55 - 0.25 * f);
            double hb = rb * (0.55 - 0.25 * f1);
            var back = (b - a);
            back.Normalize();
            var ea = a + (oa * ha) + (back * ha * 0.35);
            var eb = b + (ob * hb) + (back * hb * 0.35);
            var side = oa.Cross(back);
            side.Normalize();
            foreach (double s in DartList<double>.Of(new double[] { 1.0, -1.0 }))
            {
                _triFacing(a, b, eb, col, col, tip, ja, side * s);
                _triFacing(a, eb, ea, col, tip, tip, ja, side * s);
            }
        }
    }

    /// <summary>Púas en el lomo: conos hacia arriba y atrás.</summary>
    public void _spikes(DartList<CreatureMeshRing> rings)
    {
        var col = _mixC(_base, _dark, 0.3);
        var tip = _mixC(_white, _base, 0.2);
        for (long q = 1; q < rings.Length - 1; q += Reduced ? 3L : 1L)
        {
            var ring = rings[q];
            var back = (_framePos(System.Math.Min(ring.Joint + 1, Body.Spine.Count - 1)) - ring.Center);
            if (back.Length2 < 1e-12)
            {
                continue;
            }
            back.Normalize();
            for (long k = 0; k < ring.Pts.Length; k += 2L)
            {
                if (ring.Ups[k] < 0.6)
                {
                    continue;
                }
                var @base = ring.Pts[k];
                var @out = (@base - ring.Center);
                @out.Normalize();
                double len = ring.Radius * 0.42;
                double w = ring.Radius * 0.17;
                var side = @out.Cross(back);
                side.Normalize();
                var peak = @base + (@out * len) + (back * len * 0.5);
                var a = @base + (side * w);
                var b = @base - (side * w);
                var c = @base + (back * w * 1.5);
                _triFacing(a, b, peak, col, col, tip, ring.Joint, @out - back);
                _triFacing(b, c, peak, col, col, tip, ring.Joint, @out + side);
                _triFacing(c, a, peak, col, col, tip, ring.Joint, @out - side);
            }
        }
    }

    /// <summary>
    /// Alas de plumas: un panel de la raíz al codo y plumas largas del codo a
    /// la punta (las dos caras), pegados a las articulaciones del ala.
    /// Alas de volador (`criaturas.md` §17.13.1, portadas de 61528a68):
    /// coberteras en el brazo, secundarias a lo largo del antebrazo y
    /// primarias en abanico desde la muñeca, por las dos caras
    /// ([CreatureBody.wingLayout]). Del color del cuerpo hacia el de las
    /// marcas, las puntas con las marcas y las plumas largas alternando el
    /// tono: plegadas se distinguen del cuerpo.
    /// </summary>
    public void _flierWings(DartList<JointDef> joints)
    {
        var covert = _mixC(_base, _marks, 0.45);
        var second = _mixC(_base, _marks, 0.6);
        var primary = _mixC(_base, _marks, 0.8);
        var tipC = _mixC(_marks, _white, 0.1);
        var layout = CreatureBody.WingLayout(Body.WingSpan, reduced: Reduced);
        foreach (long side in DartList<long>.Of(new long[] { -1L, 1L }))
        {
            var ids = D.Build(new DartList<long>(), l23_ =>
            {
                for (long k = 0; k < joints.Length; k++)
                {
                    if ((joints[k].Kind == JointKind.Wing) && (joints[k].Side == side))
                    {
                        l23_.Add(k);
                    }
                }
            });
            if (ids.Length < 3)
            {
                continue;
            }
            Vector3 at((long, double, double) v)
            {
                return _local(ids[v.Item1], v.Item3 * side, 0.0, v.Item2);
            }
            foreach (var t in layout)
            {
                double alt = D.IsEven(t.Feather) ? 1.0 : 0.88;
                Vector3 col = ((Vector3)(t.Shade switch
                {
                    0 => covert,
                    1 => second * alt,
                    _ => _mixC(primary, tipC, 0.35 + ((0.4 * (D.Mod(t.Feather, 3))) / 2L)) * alt,
                }));
                Main.Tri2(at(t.V[0]), at(t.V[1]), at(t.V[2]), col, ids[t.V[0].Item1], ids[t.V[1].Item1], ids[t.V[2].Item1]);
            }
        }
    }

    /// <summary>
    /// Membrana de planeo (`criaturas.md` §20.4): piel del flanco a la
    /// mitad de la caña de la pata delantera y de la trasera, por las dos
    /// caras. Cada borde va pegado a su hueso, así que sigue a las patas
    /// (abiertas planeando, recogidas o caminando) sin despegarse. De su
    /// color, hacia el vientre.
    /// </summary>
    public void _membrane(DartList<JointDef> joints)
    {
        long n = Body.Spine.Count;
        var anchors = Body.LegAnchors;
        if (Body.Feet.Length < 4 || anchors.Length < 4)
        {
            return;
        }
        var skin = _mixC(_base, _belly, 0.35);
        var edge = _mixC(_base, _marks, 0.25);
        foreach (long side in DartList<long>.Of(new long[] { -1L, 1L }))
        {
            Vector3 legPoint(long l, double t)
            {
                long thigh = joints.IndexWhere((JointDef j) => (j.Kind == JointKind.Thigh) && (j.Chain == l));
                var knee = _framePos(thigh + 1);
                return knee + ((Body.Feet[l].Planted - knee) * t);
            }
            // Las patas: 0 y 1 delanteras, 2 y 3 traseras; par a la derecha.
            long fl = (side < 0) ? 0L : 1L;
            long hl = (side < 0) ? 2L : 3L;
            long shinOf(long l)
            {
                return joints.IndexWhere((JointDef j) => (j.Kind == JointKind.Thigh) && (j.Chain == l)) + 1;
            }
            var f = legPoint(fl, 0.55);
            var h = legPoint(hl, 0.45);
            long jf = shinOf(fl);
            long jh = shinOf(hl);
            long i0 = D.Clamp(D.Ceil(D.R(anchors.First)), 0L, n - 1);
            long i1 = System.Math.Max(i0, D.Clamp(D.Floor(D.R(anchors.Last)), 0L, n - 1));
            var inner = D.Build(new DartList<(Vector3, long)>(), l25_ =>
            {
                for (long iLoop = i0; iLoop <= i1; iLoop++)
                {
                    long i = iLoop;
                    l25_.Add(((System.Func<(Vector3, long)>)(() =>
                    {
                        double r = Body.Spine.Radii[i];
                        return (_local(i, side * r * 0.9, (-r) * 0.2, 0.0), i);
                    }))());
                }
            });
            long mid = D.DivInt(inner.Length, 2);
            for (long k = 0; k < inner.Length - 1; k++)
            {
                var (a, ja) = inner[k];
                var (b, jb) = inner[k + 1];
                if (k < mid)
                {
                    Main.Tri2(f, a, b, skin, jf, ja, jb);
                }
                else
                {
                    Main.Tri2(h, a, b, skin, jh, ja, jb);
                }
            }
            var (m, jm) = inner[mid];
            Main.Tri2(f, m, h, edge, jf, jm, jh);
        }
    }

    /// <summary>
    /// Vela de costillas (§20.4): un abanico de piel en cada costado con 5
    /// costillas largas, pegado a su articulación de vela. Plegada, la
    /// articulación lo cierra en una franja de color en el flanco.
    /// </summary>
    public void _ribSail(DartList<JointDef> joints)
    {
        double len = Body.SailLength;
        var skin = _mixC(_base, _marks, 0.55);
        var skin2 = skin * 0.9;
        var rib = _mixC(_base, _dark, 0.45);
        foreach (long side in DartList<long>.Of(new long[] { -1L, 1L }))
        {
            long id = joints.IndexWhere((JointDef j) => (j.Kind == JointKind.Sail) && (j.Side == side));
            if (id < 0)
            {
                continue;
            }
            const long ribs = 5;
            Vector3 tip(long k, double dx = 0.0, double lift = 0.0)
            {
                double a = (-0.95) + ((1.9 * k) / (ribs - 1));
                double l = len * (1L - 0.25 * (System.Math.Abs(a) / 0.95));
                return _local(id, (System.Math.Sin(a) * l + dx) * side, lift, System.Math.Cos(a) * l);
            }
            var o = _local(id, 0.0, 0.0, 0.0);
            for (long k = 0; k < ribs - 1; k++)
            {
                Main.Tri2(o, tip(k), tip(k + 1), D.IsEven(k) ? skin : skin2, id, id, id);
            }
            // Las costillas, un poco por encima de la piel.
            double w = len * 0.025;
            for (long k = 0; k < ribs; k++)
            {
                Main.Tri2(_local(id, (-w) * side, w * 0.4, 0.0), tip(k, (-w) * 0.4, w * 0.4), _local(id, w * side, w * 0.4, 0.0), rib, id, id, id);
            }
        }
    }

    public void _featherWings(DartList<JointDef> joints)
    {
        if (Body.Genome.Species.FliesMounted)
        {
            _flierWings(joints);
            return;
        }
        foreach (long side in DartList<long>.Of(new long[] { -1L, 1L }))
        {
            var ids = D.Build(new DartList<long>(), l26_ =>
            {
                for (long k = 0; k < joints.Length; k++)
                {
                    if ((joints[k].Kind == JointKind.Wing) && (joints[k].Side == side))
                    {
                        l26_.Add(k);
                    }
                }
            });
            if (ids.Length < 2)
            {
                continue;
            }
            long root = ids[0];
            long elbow = ids[1];
            _plumedWing((int)side, root, elbow);
        }
    }

    // ── Columna ─────────────────────────────────────────────────────────
    public CreatureMeshRing _bodyRing(long i, double r, double flat, double s)
    {
        DartList<Vector3> pts = new DartList<Vector3>();
        DartList<Vector3> cols = new DartList<Vector3>();
        DartList<double> ups = new DartList<double>();
        for (long k = 0; k < _sides; k++)
        {
            double a = ((double)k / _sides) * 2L * System.Math.PI;
            double up = System.Math.Cos(a);
            // Vientre un poco más chato y una cresta suave en el lomo.
            double y = up * r * flat * ((up < 0L) ? 0.9 : 1.0) + r * 0.07 * D.Pow(System.Math.Max(0.0, up), 6L);
            double x = System.Math.Sin(a) * r;
            if (Body.Hoofed)
            {
                var (sx, dy) = _ungulate(s, up, r, _heavy, _hump);
                x *= sx;
                y = y * 1.1 + dy;
            }
            // Lana: un volumen redondo sobre torso y cuello (§6), con pezuña o
            // no (las del frío por planeta).
            if (_wool)
            {
                double k2 = _woolPuff(s);
                x *= k2;
                y *= k2;
            }
            pts.Add(_local(i, x, y, 0.0));
            cols.Add(_skinV(s, up, a));
            ups.Add(up);
        }
        return new CreatureMeshRing(pts, cols, ups, i, _framePos(i), r);
    }

    /// <summary>
    /// Cuánto se infla la lana a lo largo del lomo: nada en la cabeza, todo
    /// del cuello a la grupa.
    /// </summary>
    public static double _woolPuff(double s)
    {
        return 1L + 0.35 * D.Clamp((double)((s - 0.05) / 0.15), 0.0, 1.0);
    }

    public static (double, double) _ungulate(double s, double up, double r, double heavy, double hump)
    {
        double bump(double c, double w)
        {
            double t = (s - c) / w;
            return System.Math.Exp((-t) * t);
        }
        double top = System.Math.Max(0.0, up);
        double low = System.Math.Max(0.0, -up);
        double neck = bump(0.16, 0.12);
        double chest = bump(0.4, 0.12);
        double flank = bump(0.72, 0.12);
        double rump = bump(0.9, 0.1);
        // El cuello es fino: el ancho y el alto se achican.
        // El pesado tiene cuello grueso: la papada es volumen, no lámina.
        double thin = 1L - 0.4 * neck * (1L - 0.8 * heavy);
        // El pesado, pecho ancho; el liviano, angosto.
        double width = (1L - (0.25 - 0.4 * heavy) * chest + 0.05 * rump) * thin;
        double dy = r * (top * ((0.1 + 0.16 * hump) * bump(0.36, 0.2) + 0.07 * rump - 0.4 * neck) + low * (0.4 * neck * (1L - hump) - 0.2 * chest * (1L - heavy) - 0.06 * hump * bump(0.28, 0.16) + 0.26 * flank));
        return (width, dy);
    }

    /// <summary>
    /// Anillo entre dos: el promedio, un poco hacia afuera (redondea).
    /// Anillo de pezuña entre los eslabones [i] y [k], a la fracción [f]:
    /// la silueta (`_ungulate`) evaluada ahí, con el radio interpolado.
    /// </summary>
    public CreatureMeshRing _profiledMid(long i, long k, double f, double flat, long n)
    {
        double[] radii = Body.Spine.Radii;
        double r = radii[i] + (radii[k] - radii[i]) * f;
        double s = (i + f) / (n - 1);
        var a = _bodyRing(i, r, flat, s);
        var b = _bodyRing(k, r, flat, s);
        var pts = D.Build(new DartList<Vector3>(), l27_ =>
        {
            for (long q = 0; q < a.Pts.Length; q++)
            {
                l27_.Add((a.Pts[q] * (1L - f)) + (b.Pts[q] * f));
            }
        });
        var c = (a.Center * (1L - f)) + (b.Center * f);
        return new CreatureMeshRing(pts, a.Cols, a.Ups, (f < 0.5) ? i : k, c, r);
    }

    public CreatureMeshRing _midRing(CreatureMeshRing a, CreatureMeshRing b, double s)
    {
        var c = (a.Center + b.Center) * 0.5;
        DartList<Vector3> pts = new DartList<Vector3>();
        DartList<Vector3> cols = new DartList<Vector3>();
        for (long k = 0; k < a.Pts.Length; k++)
        {
            var p = (a.Pts[k] + b.Pts[k]) * 0.5;
            pts.Add(c + ((p - c) * 1.05));
            cols.Add(_skinV(s, a.Ups[k], ((double)k / a.Pts.Length) * 2L * System.Math.PI));
        }
        return new CreatureMeshRing(pts, cols, a.Ups, a.Joint, c, (a.Radius + b.Radius) * 0.525);
    }

    /// <summary>
    /// Color de piel por vértice: degradé suave lomo → flancos → vientre,
    /// el lomo un poco más oscuro y el patrón de la especie (§2.3).
    /// </summary>
    public Vector3 _skinV(double s, double up, double around)
    {
        if (Body.ThreeBone)
        {
            return _zoneV(s, up, around);
        }
        double belly = D.Clamp((double)((0.25 - up) / 0.7), 0.0, 1.0);
        double soft = belly * belly * (3L - 2L * belly);
        var c = _mixC(_base, _belly, soft);
        c = c * (1L - 0.12 * D.Pow(System.Math.Max(0.0, up), 3L));
        // La cara y el pecho, un poco más claros.
        if (s < 0.2)
        {
            c = _mixC(c, _belly, (0.2 - s) * 0.6);
        }
        if (_marked(s, up, around))
        {
            c = _mixC(c, _marks, 0.9);
        }
        return c;
    }

    /// <summary>
    /// Color por zonas de los de pezuña, en tonos planos (estilo low-poly,
    /// `fauna_por_planeta.md` §6): lomo un poco más oscuro, flancos del
    /// color base, vientre y garganta claros. Sin degradés: cada zona es un
    /// tono, y el borde cae entre facetas.
    /// </summary>
    public Vector3 _zoneV(double s, double up, double around)
    {
        // La lana es de un tono (el claro); la cara, oscura.
        if (_wool)
        {
            return (s < 0.06) ? _marks : _mixC(_base, _belly, 0.3);
        }
        // Faisán (ave sin cresta): la cabeza y el cuello oscuros.
        if (Body.Taloned && (!Genome.Species.Comb) && s < 0.16)
        {
            return _marks;
        }
        // Jabalí: la línea del lomo oscura (en vez de crin de láminas).
        if (Genome.Species.Tusks && up > 0.8 && s > 0.1)
        {
            return _mixC(_base, _dark, 0.5);
        }
        Vector3 c = default;
        if (up < (-0.35) || (s < 0.3 && up < 0.05))
        {
            c = _belly;
        }
        else if (up > 0.7)
        {
            c = _base * 0.86;
        }
        else
        {
            c = _base;
        }
        if (_marked(s, up, around))
        {
            c = _mixC(c, _marks, 0.9);
        }
        return c;
    }

    /// <summary>Si en ese punto cae la marca de la especie.</summary>
    public bool _marked(double s, double up, double around)
    {
        double ph = Genome.PatternPhase;
        return ((bool)(Genome.Species.Pattern switch
        {
            var c28_ when c28_ == SkinPattern.Gradient => false,
            var c29_ when c29_ == SkinPattern.Stripes => up > (-0.2) && (D.Mod((s * 9L + ph), 1L)) < 0.35,
            var c30_ when c30_ == SkinPattern.Spots => up > 0L && System.Math.Sin(s * 23L + ph * 6L) * System.Math.Sin(around * 3L + ph * 4L) > 0.55,
            var c31_ when c31_ == SkinPattern.Rings => (D.Mod((s * 5L + ph), 1L)) < 0.22 && s > 0.6,
            var c32_ when c32_ == SkinPattern.ShrineMarks => up > 0.3 && (s < 0.12 || (s > 0.3 && s < 0.38)),
            var c33_ when c33_ == SkinPattern.ZigzagBands => up > 0.1 && (D.Mod(((s * 6L + (System.Math.Abs(around) * 0.3)) + ph), 1L)) < 0.25,
        }));
    }

    /// <summary>Un triángulo con la cara hacia [out] (una dirección).</summary>
    public void _triFacing(Vector3 a, Vector3 b, Vector3 c, Vector3 ca, Vector3 cb, Vector3 cc, long j, Vector3 @out, SkinnedArrays into = null)
    {
        var m = into ?? Main;
        var nrm = (b - a).Cross(c - a);
        if (nrm.Dot(@out) >= 0L)
        {
            m.Tri(a, b, c, ca, cb, cc, j, j, j);
        }
        else
        {
            m.Tri(a, c, b, ca, cc, cb, j, j, j);
        }
    }

    /// <summary>
    /// Mechones en capas: cada anillo (y el abombado entre dos) lleva una
    /// fila, alternada con la de al lado, que se monta sobre la de atrás.
    /// </summary>
    public void _furOn(DartList<CreatureMeshRing> rings, double length, Vector3 tip)
    {
        for (long q = 1; q < rings.Length - 1; q++)
        {
            var ring = rings[q];
            var toTail = rings[q + 1].Center - ring.Center;
            if (toTail.Length2 < 1e-12)
            {
                continue;
            }
            toTail.Normalize();
            long na = ring.Pts.Length;
            for (long k = 0; k < na; k++)
            {
                if (D.IsOdd((k + q)) || ring.Ups[k] < (-0.35))
                {
                    continue;
                }
                var p = ring.Pts[k];
                var @out = (p - ring.Center);
                @out.Normalize();
                var side = @out.Cross(toTail);
                if (side.Length2 < 1e-12)
                {
                    continue;
                }
                side.Normalize();
                double w = ring.Radius * 0.32;
                double len = ring.Radius * length * (0.8 + 0.4 * System.Math.Abs(ring.Ups[k]));
                var b0 = p + (side * w) - (@out * (w * 0.2));
                var b1 = p - (side * w) - (@out * (w * 0.2));
                var t = p + (toTail * len) + (@out * (len * 0.4));
                var root = ring.Cols[k] * 0.9;
                _triFacing(b0, b1, t, root, root, _mixC(ring.Cols[k], tip, 0.6), ring.Joint, @out);
            }
        }
    }

    /// <summary>
    /// Escamas: placas en rombo que se montan (el borde de atrás se alza y
    /// brilla un poco), en filas alternadas.
    /// </summary>
    public void _scalesOn(DartList<CreatureMeshRing> rings)
    {
        for (long q = 1; q < rings.Length - 1; q++)
        {
            var ring = rings[q];
            var toTail = rings[q + 1].Center - ring.Center;
            if (toTail.Length2 < 1e-12)
            {
                continue;
            }
            toTail.Normalize();
            long na = ring.Pts.Length;
            for (long k = 0; k < na; k++)
            {
                if (D.IsOdd((k + q)) || ring.Ups[k] < (-0.6))
                {
                    continue;
                }
                var p0 = ring.Pts[k];
                var @out = (p0 - ring.Center);
                @out.Normalize();
                var side = @out.Cross(toTail);
                if (side.Length2 < 1e-12)
                {
                    continue;
                }
                side.Normalize();
                _scale(N(p0), N(@out), N(toTail), (float)(ring.Radius * 0.27), ring.Cols[k], ring.Joint);
            }
        }
    }

    /// <summary>
    /// Caparazón de tortuga: un domo de placas sobre el lomo (rígido, en el
    /// eslabón del medio) con el borde oscuro. Su cima queda a la altura
    /// del lomo, donde va sentado el viajero (`MountTuning.saddleHeight`).
    /// </summary>
    public void _shell()
    {
        long n = Body.Spine.Count;
        long m = D.DivInt(n, 2);
        var front = _framePos(System.Math.Min(1L, n - 1));
        var back = _framePos(System.Math.Max(0L, n - 2));
        var c = (front + back) * 0.5;
        double rMax = 0.0;
        foreach (double r in Body.Spine.Radii)
        {
            rMax = System.Math.Max(rMax, r);
        }
        var along = back - front;
        double half = along.Length * 0.62 + rMax * 0.3;
        Vector3 fwd = (along.Length2 > 1e-12) ? (-along).Normalized() : Vector3.Create(0.0, 0.0, 1.0);
        var side = Vector3.Create(0.0, 1.0, 0.0).Cross(fwd);
        side.Normalize();
        var up = fwd.Cross(side);
        up.Normalize();
        double wide = rMax * 1.38;
        double high = Body.Spine.Radii[m] * 1.02 + 0.01;
        long segs = Reduced ? 8L : 14L;
        long rows = Reduced ? 3L : 5L;
        var plate = _mixC(_base, _marks, 0.35);
        var seam = _base * 0.55;
        Vector3 at(long s, long r)
        {
            // r = 0 en la cima, r = rows en el borde (un poco hacia afuera).
            double th = ((double)r / rows) * (System.Math.PI / 2L) * 1.04;
            double ph = ((double)s / segs) * 2L * System.Math.PI;
            return c + (fwd * (System.Math.Cos(ph) * System.Math.Sin(th) * half)) + (side * (System.Math.Sin(ph) * System.Math.Sin(th) * wide)) + (up * (System.Math.Cos(th) * high));
        }
        for (long r = 0; r < rows; r++)
        {
            for (long s = 0; s < segs; s++)
            {
                var a = at(s, r);
                var b = at(s + 1, r);
                var d = at(s, r + 1);
                var e = at(s + 1, r + 1);
                var @out = (((a + b + d + e) * 0.25) - c);
                @out.Normalize();
                // Placas: el centro claro y las juntas oscuras; el borde, más.
                bool rim = r == (rows - 1);
                Vector3 face = rim ? _base * 0.7 : plate * (0.92 + 0.08 * (D.Mod((s + r), 2)));
                Vector3 edge = rim ? seam : _mixC(face, seam, 0.5);
                if (r > 0)
                {
                    _triFacing(a, b, e, edge, edge, face, m, @out);
                }
                _triFacing(a, e, d, edge, face, face, m, @out);
            }
        }
    }

    /// <summary>
    /// Un elipsoide con color por vértice según su dirección. [place] lleva
    /// un punto local a reposo (el marco de la cabeza, o nada).
    /// </summary>
    public void _ellipsoid(Vector3 c, Vector3 r, System.Func<Vector3, Vector3> color, long j, System.Func<Vector3, Vector3> place = null, long segs = 8, long rows = 5, SkinnedArrays into = null)
    {
        System.Func<Vector3, Vector3> to = place ?? (System.Func<Vector3, Vector3>)((Vector3 p) => p);
        Vector3 dir(long s, long q)
        {
            double th = ((double)q / rows) * System.Math.PI;
            double ph = ((double)s / segs) * 2L * System.Math.PI;
            return Vector3.Create(System.Math.Sin(th) * System.Math.Sin(ph), System.Math.Cos(th), System.Math.Sin(th) * System.Math.Cos(ph));
        }
        Vector3 pos(Vector3 d)
        {
            return to(Vector3.Create(c.X + d.X * r.X, c.Y + d.Y * r.Y, c.Z + d.Z * r.Z));
        }
        var center = to(c);
        for (long q = 0; q < rows; q++)
        {
            for (long s = 0; s < segs; s++)
            {
                var d00 = dir(s, q);
                var d10 = dir(s + 1, q);
                var d01 = dir(s, q + 1);
                var d11 = dir(s + 1, q + 1);
                var p00 = pos(d00);
                var p10 = pos(d10);
                var p01 = pos(d01);
                var p11 = pos(d11);
                var @out = ((p00 + p10 + p01 + p11) * 0.25) - center;
                if (q > 0)
                {
                    _triFacing(p00, p10, p11, color(d00), color(d10), color(d11), j, @out, into: into);
                }
                if (q < rows - 1)
                {
                    _triFacing(p00, p11, p01, color(d00), color(d11), color(d01), j, @out, into: into);
                }
            }
        }
    }

    /// <summary>
    /// Cabeza (§2.2): cráneo redondo, hocico, nariz, boca, ojos con iris,
    /// pupila y brillo, cejas, orejas con volumen y bigotes; en el marco de
    /// la articulación de la cabeza (+Z adelante).
    /// </summary>
    public void _head(long j)
    {
        var sp = Genome.Species;
        double r = Body.HeadRadius;
        double s = Genome.Size;
        Vector3 place(Vector3 p)
        {
            return _local(j, p.X, p.Y, p.Z);
        }
        var skullC = Vector3.Create(0.0, r * 0.08, 0.0);
        // Herbívoro de pezuña: cráneo más chico y hocico largo, cuadrado y
        // que baja (`fauna_por_planeta.md` §6).
        bool graze = Body.Hoofed;
        bool bird = Body.Taloned;
        Vector3 skullR = graze ? Vector3.Create(r * 0.74, r * 0.8, r * 0.95) : Vector3.Create(r * 0.92, r * 0.86, r * 1.0);
        bool shrine = sp.Pattern == SkinPattern.ShrineMarks;
        if (bird)
        {
            _beak(j, r, place, skullC, skullR);
        }
        else
        {
            double tipZ = _muzzle(r);
            if (sp.SnoutTip == SnoutTip.Disc)
            {
                _snoutDisc((int)j, r, tipZ);
            }
            if (sp.Tusks)
            {
                // Colmillos: salen de la boca y se curvan hacia arriba y atrás.
                var ivory = _mixC(_white, _base, 0.15);
                foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                {
                    _thinTube(DartList<Vector3>.Of(new Vector3[]
                    {
                        _local(j, side * r * 0.3, (-r) * 0.5, tipZ - r * 0.35),
                        _local(j, side * r * 0.42, (-r) * 0.2, tipZ - r * 0.25),
                        _local(j, side * r * 0.45, r * 0.05, tipZ - r * 0.4),
                    }), DartList<double>.Of(new double[] { r * 0.07, r * 0.05, r * 0.015 }), j, ivory, _white);
                }
            }
            // Nariz: una almohadilla oscura con un brillo arriba.
            var noseCol = _mixC(_dark, _base, 0.15);
            if (sp.SnoutTip != SnoutTip.Disc)
            {
                _ellipsoid(Vector3.Create(0.0, graze ? (-r) * 0.27 : (-r) * 0.03, tipZ - r * 0.09), Vector3.Create(r * 0.18, r * 0.12, r * 0.12), (Vector3 d) => _mixC(noseCol, _white, (d.Y > 0.6 && d.Z > 0.2) ? 0.25 : 0.0), j, place: place, segs: Reduced ? 4L : 6L, rows: Reduced ? 2L : 4L);
            }
        }
        // Ojos sobre la superficie del cráneo: párpado, iris con degradé,
        // pupila y un brillo blanco. El iris, la pupila y el brillo van en la
        // articulación del ojo (parpadea y mira, §4.5.3); el párpado y la
        // ceja, en la cabeza.
        foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            (Vector3 Center, Vector3 Gaze, Vector3 Normal, Vector3 OnSkull, double Radius) spot = CreatureBody.EyeSpot(Genome, r, side);
            double er = spot.Radius;
            var onSkull = spot.OnSkull;
            var nL = spot.Normal;
            long ej = Body.Joints.IndexWhere((JointDef q) => (q.Kind == JointKind.Eye) && (q.Side == D.ToInt(side)));
            if (ej < 0)
            {
                ej = j;
            }
            _eyeOn(onSkull, nL, spot.Gaze, er * (sp.Plan == BodyPlan.Biped ? 0.9 : 1.05), (int)j, (int)ej);
        }
        // Orejas con volumen: pirámides de tres caras, el interior claro.
        if (sp.Ears != EarStyle.None)
        {
            double h = ((double)(sp.Ears switch
            {
                var c35_ when c35_ == EarStyle.Pointed => r * 1.5,
                var c36_ when c36_ == EarStyle.Round => r * 0.75,
                var c37_ when c37_ == EarStyle.Droopy => r * 0.95,
                var c38_ when c38_ == EarStyle.Flop => r * 0.9,
                var c39_ when c39_ == EarStyle.None => 0.0,
            })) * sp.EarSize;
            Vector3 onSkull(double x, double y, double z)
            {
                var d = Vector3.Create(x, y, z);
                d.Normalize();
                return Vector3.Create(skullC.X + d.X * skullR.X * 0.92, skullC.Y + d.Y * skullR.Y * 0.92, skullC.Z + d.Z * skullR.Z * 0.92);
            }
            Vector3 inner = shrine ? _marks : _mixC(_belly, _marks, 0.25);
            var outer = _skinV(0.02, 0.7, 0.0);
            var tipC = _mixC(outer, _marks, 0.6);
            foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
            {
                var f = onSkull(side * 0.35, 0.9, 0.15);
                var b = onSkull(side * 0.45, 0.8, -0.4);
                var o = onSkull(side * 0.75, 0.6, -0.1);
                var @base = (f + b + o) / 3.0;
                Vector3 tipL = ((Vector3)(sp.Ears switch
                {
                    var c40_ when c40_ == EarStyle.Droopy => @base + Vector3.Create(side * h * 0.9, (-h) * 0.55, (-h) * 0.1),
                    var c41_ when c41_ == EarStyle.Flop => @base + Vector3.Create(side * h * 0.6, h * 0.3, h * 0.8),
                    _ => @base + Vector3.Create(side * h * 0.3, h, (-h) * 0.25),
                }));
                // Cada oreja en su articulación (con resorte, `CreatureBody`).
                long ej = Body.Joints.IndexWhere((JointDef q) => (q.Kind == JointKind.Ear) && (q.Side == D.ToInt(side)));
                _ear(place(@base), place(tipL), place(@base + Vector3.Create(side * 0.55, 0.0, 1.0)) - place(@base),
                    h * (sp.Ears == EarStyle.Round ? 0.42 : sp.Ears == EarStyle.Pointed ? 0.24 : 0.3), (int)((ej < 0) ? j : ej), (int)j, inner, outer, tipC);
            }
        }
        // Bigotes: hilos finos desde el hocico.
        for (long w = 0; w < sp.Whiskers; w++)
        {
            double side = D.IsEven(w) ? -1.0 : 1.0;
            double row = (D.DivInt(w, 2)) * 0.15;
            var a = _local(j, side * r * 0.3, (-r) * 0.05 - row * r, r + (_muzzle(r) - r) * 0.7);
            var b = _local(j, side * r * 0.3, (-row) * r, r + (_muzzle(r) - r) * 0.75);
            var c = _local(j, side * r * 1.6, (-r) * 0.3 - row * r, r + (_muzzle(r) - r) * 0.2);
            Main.Tri2(a, b, c, _belly, j, j, j);
        }
        // Marcas que brillan (zorros de farol, guardián): una gota en la
        // frente, pegada al cráneo.
        if (bird)
        {
            // Ave de corral: sin brillo.
        }
        else if ((Genome.Palette.Glow is not null) && (sp.Plan != BodyPlan.Biped))
        {
            var d = Vector3.Create(0.0, 0.78, 0.62);
            d.Normalize();
            var p = Vector3.Create(skullC.X, skullC.Y + d.Y * skullR.Y * 0.97, skullC.Z + d.Z * skullR.Z * 0.97);
            _diamond(place(p), r * 0.15, _glowCol, j, into: Glow);
        }
        else if (sp.Plan == BodyPlan.Biped)
        {
            // Brote: la cabeza entera brilla un poco al atardecer.
            _diamond(_local(j, 0.0, r * 0.95, 0.0), r * 0.25, _glowCol, j, into: Glow);
        }
    }

    // ── Colas ───────────────────────────────────────────────────────────
    public void _tails(DartList<JointDef> joints, long n)
    {
        var sp = Genome.Species;
        for (long t = 0; t < sp.TailCount; t++)
        {
            var ids = D.Build(new DartList<long>(), l43_ =>
            {
                for (long k = 0; k < joints.Length; k++)
                {
                    if ((joints[k].Kind == JointKind.Tail) && (joints[k].Chain == t))
                    {
                        l43_.Add(k);
                    }
                }
            });
            if (ids.IsEmpty)
            {
                continue;
            }
            if (sp.TailTip == TailTip.Fan)
            {
                _fanTail(ids, n);
                continue;
            }
            _softTail(t, ids, n);
            if (sp.TailTip == TailTip.Lantern)
            {
                // Farol de fuego frío: brilla.
                long last = D.L(ids.Last);
                _octa(Glow, _framePos(last), D.R(Body.Tails[t].Radii.First) * 0.8, _glowCol, last);
            }
        }
    }

    public CreatureMeshRing _tailRing(long j, double r, long sides, double f)
    {
        DartList<Vector3> pts = new DartList<Vector3>();
        DartList<Vector3> cols = new DartList<Vector3>();
        DartList<double> ups = new DartList<double>();
        Vector3 toward = (Genome.Species.TailTip == TailTip.Tuft) ? _marks : _base;
        for (long k = 0; k < sides; k++)
        {
            double a = ((double)k / sides) * 2L * System.Math.PI;
            double up = System.Math.Cos(a);
            pts.Add(_local(j, System.Math.Sin(a) * r, up * r, 0.0));
            cols.Add(_mixC(_skinV(1.0, up, a), toward, f * f * 0.6));
            ups.Add(up);
        }
        return new CreatureMeshRing(pts, cols, ups, j, _framePos(j), r);
    }

    // ── Patas ───────────────────────────────────────────────────────────
    /// <summary>Hasta dónde del radio del torso nace el muslo (`criaturas.md` §5.2.8).</summary>
    public const double LegRootAt = 0.3;

    /// <summary>
    /// Donde nace el muslo: dentro del torso. En la cadera, que en las de
    /// garra queda en la piel, al inclinarse el cuerpo se abría un hueco.
    /// </summary>
    Vector3 _legRoot(long l, Vector3 hip)
    {
        double[] r = Body.Spine.Radii;
        double at = Body.LegAnchors[l];
        long i = D.Clamp(D.Floor(at), 0L, r.Length - 1);
        double torso = r[i] + (r[System.Math.Min(i + 1, r.Length - 1)] - r[i]) * (at - i);
        double most = torso * LegRootAt;
        return Vector3.Create(D.Clamp(hip.X, -most, most), hip.Y, hip.Z);
    }

    public void _legs(DartList<JointDef> joints)
    {
        var sock = _mixC(_base, _dark, 0.35);
        for (long lLoop = 0; lLoop < Body.Feet.Length; lLoop++)
        {
            long l = lLoop;
            long thigh = joints.IndexWhere((JointDef j) => (j.Kind == JointKind.Thigh) && (j.Chain == l));
            long shin = thigh + 1;
            var hip = _framePos(thigh);
            var knee = _framePos(shin);
            var foot = Body.Feet[l].Planted;
            double w = Genome.LegRadius;
            if (Body.ThreeBone)
            {
                _hoofLeg(l, thigh, hip, knee, sock);
                continue;
            }
            // Pata: almohadilla redonda y tres dedos gorditos, sin garras (§4.6.3).
            var paw = foot + Vector3.Create(0.0, w * 0.5, w * 0.2);
            Vector3 fluff = _mixC(sock, _belly, 0.35);
            _ellipsoid(paw, Vector3.Create(w * 1.12, w * 0.55, w * 1.15), (Vector3 d) => _mixC(sock, fluff, System.Math.Clamp(d.Z, 0.0, 1.0)), shin, segs: Reduced ? 5L : 8L, rows: Reduced ? 3L : 4L);
            if (Reduced)
            {
                continue;
            }
            foreach (double x in new double[] { -0.62, 0.0, 0.62 })
            {
                _sphere(foot + Vector3.Create(x * w, w * 0.38, w * (1.15 - 0.2 * System.Math.Abs(x))), w * 0.4, fluff, shin, segs: 7L, rows: 4L);
            }
        }
    }

    /// <summary>
    /// Pata de pezuña (`fauna_por_planeta.md` §6): muslo con músculo que
    /// nace del cuerpo, pierna que se afina hasta el corvejón, caña fina,
    /// menudillo y pezuña partida, oscura y facetada.
    /// </summary>
    public void _hoofLeg(long l, long thigh, Vector3 hip, Vector3 knee, Vector3 sock)
    {
        long shin = thigh + 1;
        long cannon = thigh + 2;
        var hock = _framePos(cannon);
        var hoof = Body.Feet[l].Planted;
        // Los pesados, patas gruesas (§6).
        double w = Genome.LegRadius * (1L + 0.6 * _heavy);
        bool front = (Body.Feet.Length == 4) && l < 2;
        Vector3 lower = _wool ? _marks : (Body.Taloned ? _base : _mixC(_base, sock, 0.5));
        if (Body.Taloned)
        {
            _birdFoot(hock, hoof, w, cannon);
            return;
        }
        // Pezuña: tronco de pirámide de 6 caras, más ancho abajo y adelante,
        // partida al medio (dos dedos) si no es reducida.
        var horn = _mixC(_dark, Vector3.Create(0.18, 0.14, 0.1), 0.5);
        DartList<double> halves = Reduced ? DartList<double>.Of(new double[] { 0.0 }) : DartList<double>.Of(new double[] { -0.5, 0.5 });
        foreach (double x in halves)
        {
            var c = hoof + Vector3.Create(x * w * 0.36, 0.0, w * 0.12);
            double s = Reduced ? 1.0 : 0.55;
            _frustum(c + Vector3.Create(0.0, w * 0.5, (-w) * 0.08), c + Vector3.Create(0.0, w * 0.02, w * 0.08), w * 0.38 * s + w * 0.1, w * 0.55 * s + w * 0.12, horn, cannon);
        }
    }

    /// <summary>
    /// Caña escamosa fina del corvejón al suelo y cuatro dedos: tres hacia
    /// adelante abiertos y uno atrás (`fauna_por_planeta.md` §6, (d)).
    /// </summary>
    public void _birdFoot(Vector3 hock, Vector3 foot, double w, long j)
    {
        var ankle = foot + Vector3.Create(0.0, w * 0.35, 0.0);
        // Nace dentro del muslo emplumado: no se ve el corte al doblar.
        _limbTube(DartList<Vector3>.Of(new Vector3[] { hock + Vector3.Create(0.0, w * 0.9, 0.0), hock - Vector3.Create(0.0, w * 0.2, 0.0), _mixC(hock, ankle, 0.5), ankle, ankle - Vector3.Create(0.0, w * 0.25, 0.0) }), DartList<double>.Of(new double[] { w * 0.16, w * 0.33, w * 0.3, w * 0.3, w * 0.12 }), DartList<Vector3>.Of(new Vector3[] { _horny, _horny, _horny, _horny, _horny }), j, j);
        double toe = w * 5.5;
        var dark = _mixC(_horny, _dark, 0.3);
        foreach (double a in DartList<double>.Of(new double[] { -0.6, 0.0, 0.6, System.Math.PI }))
        {
            double len = (a == System.Math.PI) ? toe * 0.5 : toe;
            var tip = ankle + Vector3.Create(System.Math.Sin(a) * len, (-w) * 0.3, System.Math.Cos(a) * len);
            _thinTube(DartList<Vector3>.Of(new Vector3[] { ankle + Vector3.Create(0.0, w * 0.3, 0.0), _mixC(ankle, tip, 0.5), tip }), DartList<double>.Of(new double[] { w * 0.22, w * 0.18, w * 0.08 }), j, _horny, dark);
        }
    }

    /// <summary>Pico (y la cresta y la barbilla de la gallina) en lugar de hocico.</summary>
    public void _beak(long j, double r, System.Func<Vector3, Vector3> place, Vector3 skullC, Vector3 skullR)
    {
        var sp = Genome.Species;
        double z0 = skullC.Z + skullR.Z * 0.8;
        var @base = Vector3.Create(0.0, (-r) * 0.12, z0);
        var tip = Vector3.Create(0.0, (-r) * 0.32, z0 + r * 0.75);
        // Dos mitades (arriba y abajo) para que de lado se lea el pico.
        _thinTube(DartList<Vector3>.Of(new Vector3[] { place(@base), place(_mixC(@base, tip, 0.5)), place(tip) }), DartList<double>.Of(new double[] { r * 0.3, r * 0.17, r * 0.02 }), j, _horny, _mixC(_horny, _dark, 0.35));
        if (!sp.Comb)
        {
            return;
        }
        var red = Vector3.Create(0.78, 0.12, 0.1);
        // Cresta: tres lóbulos en fila sobre el cráneo.
        for (long k = 0; k < 3; k++)
        {
            double z = skullC.Z + skullR.Z * (0.35 - 0.35 * k);
            double y = skullC.Y + skullR.Y * (0.95 + ((k == 1) ? 0.15 : 0.05));
            _ellipsoid(Vector3.Create(0.0, y, z), Vector3.Create(r * 0.1, r * 0.26, r * 0.2), (Vector3 d) => red * (0.85 + 0.15 * d.Y), j, place: place, segs: Reduced ? 4L : 6L, rows: 3L);
        }
        // Barbilla: cuelga bajo el pico.
        _ellipsoid(Vector3.Create(0.0, (-r) * 0.6, z0 + r * 0.05), Vector3.Create(r * 0.12, r * 0.24, r * 0.14), (Vector3 d) => red * (0.8 + 0.2 * d.Y), j, place: place, segs: Reduced ? 4L : 6L, rows: 3L);
    }

    /// <summary>
    /// Alas plegadas: un óvalo chato a cada lado del cuerpo, del hombro a
    /// la grupa, un tono más oscuro con la punta hacia atrás.
    /// </summary>
    public void _foldedWings(long n)
    {
        long m = D.DivInt((n - 1), 2);
        double R = Body.Spine.Radii[m];
        var edge = _mixC(_base, _marks, 0.55);
        foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            _ellipsoid(Vector3.Create(side * R * 0.78, R * 0.12, (-R) * 0.2), Vector3.Create(R * 0.28, R * 0.62, R * 1.25), (Vector3 d) => _mixC(_base, edge, D.Clamp((double)(0.5 - 0.5 * d.Z), 0.0, 1.0)), m, place: (Vector3 p) => _local(m, p.X, p.Y, p.Z), segs: 8L, rows: 5L);
        }
    }

    /// <summary>
    /// Cola de abanico: plumas planas que nacen del final del lomo. Corta,
    /// se para hacia arriba (gallina); larga, sigue el lomo (faisán).
    /// </summary>
    public void _fanTail(DartList<long> ids, long n)
    {
        var sp = Genome.Species;
        var @base = _framePos(n - 1);
        // En reposo el mundo es Y arriba: atrás es el lomo, aplanado.
        var up = Vector3.Create(0.0, 1.0, 0.0);
        var back = @base - _framePos(System.Math.Max(0L, n - 2));
        back.Y = 0.0;
        if (back.Length2 < 1e-12)
        {
            back.SetValues(0.0, 0.0, -1.0);
        }
        back.Normalize();
        var side = up.Cross(back);
        side.Normalize();
        double len = System.Math.Max(Genome.TailLength, Body.Spine.Radii[n - 1] * 3L);
        // Ángulo sobre el lomo: alto si la cola es corta.
        double a = D.Clamp((double)(1.4 - 0.6 * sp.TailLength), 0.15, 1.2);
        var dir = ((back * System.Math.Cos(a)) + (up * System.Math.Sin(a)));
        dir.Normalize();
        var perp = dir.Cross(side);
        perp.Normalize();
        long count = Reduced ? 3L : 7L;
        double spread = (sp.TailLength > 0.6) ? 0.08 : 0.32;
        var dark = _mixC(_marks, _dark, 0.2);
        var trail = sp.TailLength > 0.6;
        long jt = D.L(ids.First);
        // Nacen dentro de la grupa, para que la unión no se vea.
        var root = @base - back * (Body.Spine.Radii[n - 1] * 0.5);
        for (long k = 0; k < count; k++)
        {
            double o = (count == 1) ? 0.0 : ((double)k / (count - 1)) * 2L - 1L;
            double l = len * (1L - (trail ? 0.5 : 0.2) * System.Math.Abs(o));
            var way = dir + perp * (o * spread * 1.6) + side * (o * (trail ? 0.16 : 0.3));
            way.Normalize();
            _plume(root, way, trail ? up : side, l, l * (trail ? 0.085 : 0.15), trail ? 0.22 : 0.3, _mixC(_base, _marks, 0.3), _mixC(_marks, dark, 0.5), jt);
        }
    }

    /// <summary>
    /// Tronco de pirámide de 6 caras de [a] (arriba) a [b] (abajo), con tapa
    /// abajo y arriba.
    /// </summary>
    public void _frustum(Vector3 a, Vector3 b, double ra, double rb, Vector3 col, long j)
    {
        const long n = 6;
        Vector3 at(Vector3 c, double r, long k)
        {
            return c + Vector3.Create(System.Math.Cos(((double)k / n) * 2L * System.Math.PI) * r, 0.0, System.Math.Sin(((double)k / n) * 2L * System.Math.PI) * r);
        }
        for (long k = 0; k < n; k++)
        {
            long k1 = D.Mod((k + 1), n);
            double shade = 0.85 + 0.15 * System.Math.Cos(((double)k / n) * 2L * System.Math.PI);
            var c = col * shade;
            var p0 = at(a, ra, k);
            var p1 = at(a, ra, k1);
            var q0 = at(b, rb, k);
            var q1 = at(b, rb, k1);
            _triFacing(p0, q0, p1, c, c, c, j, ((p0 + p1 + q0 + q1) * 0.25) - ((a + b) * 0.5));
            _triFacing(p1, q0, q1, c, c, c, j, ((p0 + p1 + q0 + q1) * 0.25) - ((a + b) * 0.5));
            _triFacing(a, p0, p1, c, c, c, j, Vector3.Create(0.0, 1.0, 0.0));
            _triFacing(b, q1, q0, col * 0.6, col * 0.6, col * 0.6, j, Vector3.Create(0.0, -1.0, 0.0));
        }
    }

    /// <summary>
    /// Un tubo por varios centros (en reposo), con anillos perpendiculares
    /// al eje y color por anillo. Todo pegado a una articulación por tramo.
    /// </summary>
    public void _limbTube(DartList<Vector3> centers, DartList<double> radii, DartList<Vector3> cols, long j0, long j1)
    {
        var axis = ((Vector3)(object)centers.Last) - ((Vector3)(object)centers.First);
        if (axis.Length2 < 1e-10)
        {
            return;
        }
        var dir = axis.Normalized();
        var side = dir.Cross(Vector3.Create(0.0, 0.0, 1.0));
        if (side.Length2 < 1e-6)
        {
            side = dir.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        side.Normalize();
        var other = dir.Cross(side);
        other.Normalize();
        long sides = Reduced ? 5L : 7L;
        DartList<Vector3> ring(long q)
        {
            return D.Build(new DartList<Vector3>(), l44_ =>
            {
                for (long k = 0; k < sides; k++)
                {
                    l44_.Add(centers[q] + (side * (System.Math.Cos(((double)k / sides) * 2L * System.Math.PI) * radii[q])) + (other * (System.Math.Sin(((double)k / sides) * 2L * System.Math.PI) * radii[q])));
                }
            });
        }
        var prev = ring(0L);
        for (long q = 1; q < centers.Length; q++)
        {
            var next = ring(q);
            var mid = (centers[q - 1] + centers[q]) * 0.5;
            long ja = (q == 1) ? j0 : j1;
            long jb = j1;
            for (long k = 0; k < sides; k++)
            {
                long k1 = D.Mod((k + 1), sides);
                double shade = 0.94 + 0.06 * System.Math.Cos(((double)k / sides) * 2L * System.Math.PI);
                var ca = cols[q - 1] * shade;
                var cb = cols[q] * shade;
                var @out = ((prev[k] + prev[k1] + next[k] + next[k1]) * 0.25) - mid;
                var nrm = (prev[k1] - prev[k]).Cross(next[k] - prev[k]);
                if (nrm.Dot(@out) >= 0L)
                {
                    Main.Tri(prev[k], prev[k1], next[k], ca, ca, cb, ja, ja, jb);
                    Main.Tri(prev[k1], next[k1], next[k], ca, cb, cb, ja, jb, jb);
                }
                else
                {
                    Main.Tri(prev[k], next[k], prev[k1], ca, cb, ca, ja, jb, ja);
                    Main.Tri(prev[k1], next[k], next[k1], ca, cb, cb, ja, jb, jb);
                }
            }
            prev = next;
        }
    }

    public void _sphere(Vector3 c, double r, Vector3 col, long j, long segs = 7, long rows = 4)
    {
        _ellipsoid(c, Vector3.All(r), (Vector3 d) => col * (0.9 + 0.1 * d.Y), j, segs: segs, rows: rows);
    }

    public void _cap(DartList<Vector3> ring, long j, Vector3 center, bool back = false, SkinnedArrays into = null, Vector3 color = null)
    {
        var m = into ?? Main;
        var c = color ?? _base;
        var tip = center + ((_local(j, 0.0, 0.0, back ? -1.0 : 1.0) - center) * (D.R(Body.Spine.Radii.Last) * 0.3));
        // Centro un poco hacia adentro para orientar las caras.
        center = center + (center - tip);
        for (long k = 0; k < ring.Length; k++)
        {
            var a = ring[k];
            var b = ring[D.Mod((k + 1), ring.Length)];
            m.TriOut(center, a, b, tip, c, j);
        }
    }

    public void _octa(SkinnedArrays m, Vector3 c, double r, Vector3 col, long j)
    {
        var px = c + Vector3.Create(r, 0.0, 0.0);
        var nx = c - Vector3.Create(r, 0.0, 0.0);
        var py = c + Vector3.Create(0.0, r * 1.4, 0.0);
        var ny = c - Vector3.Create(0.0, r, 0.0);
        var pz = c + Vector3.Create(0.0, 0.0, r);
        var nz = c - Vector3.Create(0.0, 0.0, r);
        foreach (var it45_ in DartList<(Vector3, Vector3)>.Of(new (Vector3, Vector3)[] { (px, pz), (pz, nx), (nx, nz), (nz, px) }))
        {
            var a = it45_.Item1;
            var b = it45_.Item2;
            m.TriOut(c, a, b, py, col, j);
            m.TriOut(c, b, a, ny, col * 0.8, j);
        }
    }

    public void _diamond(Vector3 c, double r, Vector3 col, long j, SkinnedArrays into = null)
    {
        var m = into ?? Main;
        var pts = DartList<Vector3>.Of(new Vector3[]
        {
            c + Vector3.Create(r, 0.0, 0.0),
            c + Vector3.Create(0.0, r, 0.0),
            c + Vector3.Create(-r, 0.0, 0.0),
            c + Vector3.Create(0.0, -r, 0.0),
        });
        var f = c + Vector3.Create(0.0, 0.0, r * 0.8);
        var b = c - Vector3.Create(0.0, 0.0, r * 0.8);
        for (long k = 0; k < 4; k++)
        {
            var a = pts[k];
            var d = pts[D.Mod((k + 1), 4)];
            m.TriOut(c, a, d, f, col, j);
            m.TriOut(c, d, a, b, col * 0.7, j);
        }
    }
}

/// <summary>Cómo va cubierta una criatura (`criaturas.md` §4.6).</summary>
public sealed partial class Cover : DartEnum
{
    public static readonly Cover Fur = new("fur", 0);
    public static readonly Cover Scales = new("scales", 1);
    public static readonly Cover Shell = new("shell", 2);
    public static readonly Cover Leaves = new("leaves", 3);
    public static readonly Cover Feathers = new("feathers", 4);

    public static readonly DartList<Cover> Values = DartList<Cover>.Unmodifiable(new Cover[] { Fur, Scales, Shell, Leaves, Feathers });

    private Cover(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Un anillo de la malla: puntos, color por punto, «arriba» de cada uno
/// (−1 vientre, 1 lomo), su articulación, centro y radio.
/// </summary>
public partial class CreatureMeshRing
{
    public readonly DartList<Vector3> Pts;
    public readonly DartList<Vector3> Cols;
    public readonly DartList<double> Ups;
    public readonly long Joint;
    public readonly Vector3 Center;
    public readonly double Radius;

    public CreatureMeshRing(DartList<Vector3> pts, DartList<Vector3> cols, DartList<double> ups, long joint, Vector3 center, double radius)
    {
        this.Pts = pts;
        this.Cols = cols;
        this.Ups = ups;
        this.Joint = joint;
        this.Center = center;
        this.Radius = radius;
    }
}
