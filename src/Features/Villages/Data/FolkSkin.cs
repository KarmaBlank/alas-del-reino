#nullable disable
using V = System.Numerics.Vector3;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Worldloom.Core.Skin;
using Worldloom.Features.Villages.Domain;
namespace Worldloom.Features.Villages.Data;

/// <summary>
/// El cuerpo de la gente (`aldeas_y_liga.md` §18.2): una sola piel por raza y
/// vestuario, en el marco de `PersonMesh` (pies en 0, +Z al frente). La placa
/// lo mueve: `uv.x` dice a qué parte sigue cada punto y `uv.y`, cuánto; el
/// alfa del color, si se tiñe con la ropa (1) o con el pelo (0,5).
/// </summary>
public sealed class FolkSkin
{
    /// <summary>Partes, como las lee `gente.gdshader`.</summary>
    public const int Torso = 0, ArmA = 1, ArmB = 2, LegA = 3, LegB = 4, Head = 5, Hem = 6, Tail = 7;
    /// <summary>Un punto del viajero (0,27 de alto) en unidades de `PersonMesh`.</summary>
    public const float Unit = (float)(PersonMesh.Height / 0.27);
    const float Fixed = 0, HairMask = 0.5f, Cloth = 1;

    public VillageMesh Mesh { get; private set; }
    /// <summary>Altos de hombro, codo, cadera y rodilla, y del cuello, ya en unidades del mundo.</summary>
    public float ShoulderY, ShoulderX, ElbowY, HipY, KneeY, NeckY, Forearm;

    static readonly ConcurrentDictionary<(FolkForm, FolkDress), Task<FolkSkin>> _made = new();
    /// <summary>El cuerpo pedido, o null mientras se arma en otro hilo.</summary>
    public static FolkSkin Ready(FolkForm form, FolkDress dress)
    {
        var t = _made.GetOrAdd((form, dress), k => Core.Workers.WorkerPool.Heavy.Run<(FolkForm, FolkDress), FolkSkin>(q => new FolkSkin(q.Item1, q.Item2), k));
        return t.IsCompletedSuccessfully ? t.Result : null;
    }

    readonly FolkForm _f;
    readonly FolkDress _dress;
    readonly List<float> _pos = [], _nor = [], _col = [], _uv = [];
    readonly V _tone, _hair, _accent;
    readonly float _w, _legs, _torso, _hd;
    /// <summary>Altos en unidades del viajero.</summary>
    readonly float _hip, _neck, _sh, _shx, _arm, _knee;
    readonly V _head;

    public FolkSkin(FolkForm f, FolkDress dress)
    {
        _f = f; _dress = dress;
        _tone = Rgb(f.Skin); _accent = Rgb(f.Accent);
        _hair = dress == FolkDress.Elder ? new V(0.78f, 0.76f, 0.72f) : Rgb(f.Hair);
        _w = 0.55f + 0.45f * (float)f.Wide; // el ancho de la raza, en parte: lo demás va al bulto
        _hd = (float)f.Head;
        var rest = 0.27f * (float)f.Tall - 0.056f * _hd;
        _legs = rest * (float)f.LegShare; _torso = rest - _legs;
        _hip = _legs; _neck = _hip + _torso; _knee = _hip * 0.52f;
        _sh = _neck - 0.021f; _shx = 0.021f + 0.017f * (float)f.Wide;
        _arm = System.Math.Min(_torso * 0.88f, _sh - 0.03f);
        _head = new(0, _neck, 0);
        ShoulderY = _sh * Unit; ShoulderX = _shx * Unit; ElbowY = (_sh - _arm * 0.5f) * Unit;
        Forearm = _arm * 0.44f * Unit;
        HipY = _hip * Unit; KneeY = _knee * Unit; NeckY = _neck * Unit;
        Legs(); Body(); Arms(); Face(); HairCut(); Crown(); Mantle(); TailPart();
        if (dress == FolkDress.Elder) Staff();
        var n = _pos.Count / 3;
        var idx = new uint[n];
        for (var i = 0; i < n; i++) idx[i] = (uint)i;
        Mesh = new VillageMesh([.. _pos], [.. _nor], [.. _col], [.. _uv], idx);
    }

    static V Rgb(long h)
    {
        static float L(long c) => System.MathF.Pow((c & 255) / 255f, 2.2f);
        return new(L(h >> 16), L(h >> 8), L(h));
    }

    static float Ease(float a, float b, float x)
    {
        x = System.Math.Clamp((x - a) / (b - a), 0, 1);
        return x * x * (3 - 2 * x);
    }

    static ConePart Cone(V a, V b, float ra, float rb, float blend, int part, System.Func<V, float, V> paint, float wide = 1, V? axis = null, System.Func<float, BoneMix> mix = null, int group = -1)
    {
        var one = BoneMix.One(part);
        return new() { A = a, B = b, Ra = ra, Rb = rb, Blend = blend, Weights = mix ?? (_ => one), Paint = paint, Axis = axis ?? V.UnitX, Wide = wide, Group = group };
    }
    static System.Func<V, float, V> Flat(V c) => (_, _) => c;

    // ── Piezas ──────────────────────────────────────────────────────────

    static readonly V Leather = new(0.13f, 0.065f, 0.032f);

    void Legs()
    {
        var bulk = 0.8f + 0.2f * (float)_f.Wide * (float)_f.Wide;
        if (_f.Barefoot) bulk *= 0.95f;
        foreach (var side in new[] { 0, 1 })
        {
            float x = side == 0 ? -1 : 1, hx = 0.0165f * _w;
            var part = LegA + side;
            V h = new(x * hx, _hip, 0), k = new(x * hx, _knee, 0.0015f), foot = new(x * hx, 0.0085f, -0.002f);
            var pants = new OneSkin { Shade = 0.012f };
            var gray = new V(0.55f, 0.5f, 0.46f);
            pants.Parts.Add(Cone(h + new V(0, -0.006f, 0), k, 0.0145f * bulk, 0.0126f * bulk, 0.008f, part, Flat(gray), 1, null, t => BoneMix.Two(part, Torso, 0.5f * (1 - Ease(0, 0.25f, t)))));
            pants.Parts.Add(Cone(k, foot + new V(0, _knee * 0.42f, 0), 0.0126f * bulk, 0.0118f * bulk, 0.008f, part, Flat(gray)));
            if (_dress == FolkDress.Tunic) Add(pants, 90, Cloth);
            var shoe = new OneSkin { Shade = 0.01f };
            var skin = _f.Barefoot ? Flat(_tone * 0.92f) : (p, _) => Leather * (p.Y < 0.004f ? 0.6f : p.Y > _knee * 0.44f ? 1.7f : 1.15f);
            shoe.Parts.Add(Cone(foot + new V(0, _knee * 0.45f, 0), foot, (_f.Barefoot ? 0.0085f : 0.0128f) * bulk, 0.0098f * bulk, 0.006f, part, skin));
            shoe.Parts.Add(Cone(foot + new V(0, 0.001f, 0), foot + new V(x * 0.002f, -0.001f, _f.Barefoot ? 0.022f : 0.017f), 0.0088f * bulk, 0.0076f * bulk, 0.006f, part, skin, _f.Barefoot ? 1.35f : 1.12f));
            Add(shoe, 100, Fixed);
        }
    }

    OneSkin _body;
    float _bellTop, _bellLow;

    // El punto del cuerpo en esa dirección (0: al frente) y altura.
    V Onto(float a, float y, float lift)
    {
        V d = new(System.MathF.Sin(a), 0, System.MathF.Cos(a));
        var r = 0.075f;
        for (var i = 0; i < 18; i++) r -= _body.Distance(new V(d.X * r, y, d.Z * r)) * 0.85f;
        return new V(d.X * (r + lift), y, d.Z * (r + lift));
    }

    BoneMix HemAt(V p) => BoneMix.Two(Torso, Hem, Ease(0.05f, 1, (_bellTop - p.Y) / (_bellTop - _bellLow)));

    void Sheet(V a, V b, V c, V d, V col)
    {
        var n = V.Cross(b - a, d - a);
        if (n.LengthSquared() < 1e-18f) return;
        if (V.Dot(n, new V(a.X + c.X, 0, a.Z + c.Z)) < 0) n = -n;
        n = V.Normalize(n);
        void T(V p, V q, V r)
        {
            if (V.Dot(V.Cross(q - p, r - p), n) < 0) (q, r) = (r, q);
            Put(p, n, col, Fixed, HemAt(p)); Put(q, n, col, Fixed, HemAt(q)); Put(r, n, col, Fixed, HemAt(r));
        }
        T(a, b, c); T(a, c, d);
    }

    void Band(System.Func<float, float> y, float half, float lift, V col)
    {
        const int n = 24;
        for (var i = 0; i < n; i++)
        {
            float a = i * 2 * System.MathF.PI / n, b = (i + 1) * 2 * System.MathF.PI / n, ya = y(a), yb = y(b);
            V p = Onto(a, ya - half, lift), q = Onto(b, yb - half, lift), r = Onto(b, yb + half, lift), t = Onto(a, ya + half, lift);
            Sheet(p, q, r, t, col);
            // El canto de arriba, para que se vea el grueso.
            Sheet(t, r, Onto(b, yb + half + 0.0008f, -0.001f), Onto(a, ya + half + 0.0008f, -0.001f), col * 1.15f);
        }
    }

    void Patch(float a0, float a1, float y0, float y1, float lift, V col, int na, int ny)
    {
        for (var i = 0; i < na; i++)
            for (var j = 0; j < ny; j++)
            {
                float a = a0 + (a1 - a0) * i / na, b = a0 + (a1 - a0) * (i + 1) / na, u = y0 + (y1 - y0) * j / ny, v = y0 + (y1 - y0) * (j + 1) / ny;
                Sheet(Onto(a, u, lift), Onto(b, u, lift), Onto(b, v, lift), Onto(a, v, lift), col * (i == 0 || i == na - 1 ? 0.8f : 1));
            }
    }

    void Body()
    {
        float w = (float)_f.Wide, deep = 0.019f + 0.005f * (w - 1);
        var belly = _f.Beard && w > 1.1f ? 1.2f : 1f;
        var gown = _dress != FolkDress.Tunic;
        V Weave(V p, float t) => V.One * (0.86f + 0.16f * Ease(_hip, _neck, p.Y));
        var skin = new OneSkin { Shade = 0.016f };
        skin.Parts.Add(Cone(new(0, _hip + _torso * 0.3f, 0.001f), new(0, _hip + _torso * 0.62f, 0), deep * 1.05f * belly, deep * 1.1f, 0.012f, Torso, Weave, 1.25f + 0.25f * w));
        skin.Parts.Add(Cone(new(0, _hip + _torso * 0.66f, 0), new(0, _neck - 0.012f, -0.001f), deep * 0.98f, 0.0105f, 0.012f, Torso, Weave, 1.35f + 0.25f * w));
        // El faldón: corto con la túnica, casi al suelo con el vestido y el hábito.
        var low = gown ? 0.017f : _hip - _legs * 0.2f;
        BoneMix HemMix(float t) => BoneMix.Two(Torso, Hem, Ease(0.05f, 1, t));
        var wide = gown ? 0.028f + 0.006f * w : 0.024f + 0.004f * w;
        skin.Parts.Add(new Bell
        {
            Top = _hip + _torso * 0.42f, Low = low, R0 = deep * 0.95f * belly, R1 = wide, Wide = 1.1f + 0.22f * w,
            Fold = gown ? 0.0018f : 0.001f, Mix = HemMix, Blend = 0.008f,
            Paint = (p, t) => V.One * (gown ? 0.98f - 0.2f * t : 0.94f - 0.1f * t) * (p.Y < low + 0.006f ? 0.62f : 1),
        });
        Add(skin, gown ? 620 : 430, Cloth);
        // Encima, bandas que siguen el cuerpo: cinto, ruedo y lo propio de la raza.
        _body = skin; _bellTop = _hip + _torso * 0.42f; _bellLow = low;
        var belt = _hip + _torso * 0.27f;
        V gold = new(0.62f, 0.38f, 0.09f);
        float brim = low + (gown ? 0.008f : 0.0065f);
        switch (_f.Mantle)
        {
            case FolkMantle.Stones: // delantal de herrero y cinto ancho
                Patch(-0.85f, 0.85f, _neck - _torso * 0.42f, belt, 0.0022f, Leather * 1.8f, 6, 3);
                Patch(-0.8f, 0.8f, belt, low + 0.012f, 0.0024f, Leather * 1.7f, 6, 5);
                Band(_ => belt, 0.0058f, 0.0036f, Leather * 0.8f);
                Band(_ => brim, 0.0032f, 0.0012f, _accent * 0.55f);
                break;
            case FolkMantle.Leaves: // faja cruzada y ruedo de hojas
                Band(q => belt + 0.021f + 0.03f * System.MathF.Cos(q - 2.35f), 0.0042f, 0.0018f, _accent * 0.45f);
                Band(_ => belt, 0.0034f, 0.0026f, new V(0.3f, 0.19f, 0.09f));
                Band(_ => brim, 0.0042f, 0.0012f, _accent * 0.6f);
                break;
            case FolkMantle.Shells: // red de cuerda y dos franjas de ola
                Band(_ => belt, 0.0026f, 0.0024f, new V(0.55f, 0.42f, 0.24f));
                Band(q => belt - 0.008f + 0.002f * System.MathF.Sin(q * 6), 0.0014f, 0.0022f, new V(0.55f, 0.42f, 0.24f));
                Band(q => brim + 0.0025f * System.MathF.Sin(q * 7), 0.0026f, 0.0012f, new V(0.7f, 0.78f, 0.74f));
                break;
            case FolkMantle.Feathers: // túnica recta con galones y estola
                Patch(-0.42f, -0.14f, _neck - 0.02f, low + 0.014f, 0.0018f, gold * 0.95f, 2, 8);
                Patch(0.14f, 0.42f, _neck - 0.02f, low + 0.014f, 0.0018f, gold * 0.95f, 2, 8);
                Band(_ => belt + 0.012f, 0.0046f, 0.0024f, _accent * 0.6f);
                Band(_ => brim, 0.0034f, 0.0012f, gold);
                break;
            default: // chaleco abierto
                Patch(0.42f, 5.86f, _neck - 0.027f, belt + 0.003f, 0.0016f, Leather * 2.3f, 16, 4);
                Band(_ => belt, 0.0038f, 0.0024f, Leather * 1.1f);
                Band(_ => brim, 0.0024f, 0.0012f, _accent * 0.6f);
                break;
        }
        var clasp = Onto(0, belt + (_f.Mantle == FolkMantle.Feathers ? 0.012f : 0), 0.0042f);
        Box(clasp, new(0.0052f, 0.0048f, 0.0014f), gold * 1.1f, Torso);
        // Cuello.
        var neck = new OneSkin();
        neck.Parts.Add(Cone(new(0, _neck - 0.02f, -0.002f), new(0, _neck + 0.008f, -0.002f), 0.0115f * System.MathF.Sqrt(w), 0.0105f, 0.004f, Torso, Flat(_tone * 0.9f), 1, null, t => BoneMix.Two(Torso, Head, 0.5f * t)));
        Add(neck, 40, Fixed);
    }

    void Arms()
    {
        var bulk = 0.72f + 0.28f * (float)_f.Wide * (float)_f.Wide;
        foreach (var side in new[] { 0, 1 })
        {
            float x = side == 0 ? -1 : 1;
            var part = ArmA + side;
            V s = new(x * _shx, _sh, 0), e = s + new V(x * 0.003f, -_arm * 0.5f, 0), hand = e + new V(-x * 0.001f, -_arm * 0.42f, 0.001f);
            var sleeve = new OneSkin { Shade = 0.01f };
            var cloth = Flat(V.One * 0.96f);
            sleeve.Parts.Add(Cone(s + new V(-x * 0.007f, 0.001f, 0), s + new V(0, -0.012f, 0), 0.0122f * bulk, 0.0115f * bulk, 0.01f, part, cloth, 1, null, t => BoneMix.Two(part, Torso, 0.5f * (1 - Ease(0, 0.6f, t)))));
            sleeve.Parts.Add(Cone(s + new V(0, -0.012f, 0), e, 0.0115f * bulk, 0.0105f * bulk, 0.006f, part, cloth));
            // Manga larga y acampanada con el vestido y el hábito.
            if (_dress == FolkDress.Tunic) sleeve.Parts.Add(Cone(e, e + new V(0, -0.006f, 0), 0.0105f * bulk, 0.0122f * bulk, 0.004f, part, Flat(V.One * 0.8f)));
            else sleeve.Parts.Add(Cone(e, e + new V(0, -_arm * 0.26f, 0), 0.0105f * bulk, 0.0148f * bulk, 0.005f, part, (_, t) => V.One * (t > 0.8f ? 0.62f : 0.92f)));
            Add(sleeve, 130, Cloth);
            var arm = new OneSkin { Shade = 0.007f };
            var tan = Flat(_tone);
            arm.Parts.Add(Cone(e, hand + new V(0, 0.008f, 0), 0.0088f * bulk, 0.0066f * bulk, 0.004f, part, tan));
            arm.Parts.Add(Cone(hand + new V(0, 0.003f, 0), hand + new V(0, -0.006f, 0.001f), 0.0068f * bulk, 0.0072f * bulk, 0.004f, part, tan, 0.72f));
            arm.Parts.Add(Cone(hand + new V(0, -0.009f, 0.001f), hand + new V(-x * 0.003f, -0.0145f, 0.0015f), 0.0056f * bulk, 0.0036f * bulk, 0.003f, part, tan, 0.6f));
            arm.Parts.Add(Cone(hand + new V(0, 0.001f, 0.006f), hand + new V(-x * 0.002f, -0.007f, 0.0105f), 0.0029f * bulk, 0.0022f * bulk, 0.003f, part, tan));
            Add(arm, 130, Fixed);
        }
    }

    OneSkin _face;
    V H(float x, float y, float z) => _head + new V(x, y, z) * _hd;

    void Face()
    {
        var skin = _face = new OneSkin { Shade = 0.012f };
        V Tan(V p, float t)
        {
            var q = (p - _head) / _hd;
            float dx = System.Math.Abs(q.X) - 0.0165f, dy = q.Y - 0.0165f;
            var cheek = System.MathF.Exp(-(dx * dx + dy * dy) / 0.000035f) * Ease(0.008f, 0.018f, q.Z);
            var c = _tone * (V.One - new V(0.02f, 0.24f, 0.22f) * cheek);
            // El hocico y la panza de la cara, más claros.
            if (_f.Muzzle) c = V.Lerp(c, V.Min(c * 1.7f, V.One * 0.9f), Ease(0.021f, 0.029f, q.Z) * Ease(0.024f, 0.017f, q.Y));
            if (_f.Gills && q.Y < 0.012f && q.Z < 0.012f && System.MathF.Sin(q.Y * 1900) > 0.35f) c *= 0.6f;
            return c;
        }
        ConePart P(V a, V b, float ra, float rb, float bl, float wide = 1) => Cone(a, b, ra * _hd, rb * _hd, bl * _hd, Head, Tan, wide);
        skin.Parts.Add(P(H(0, 0.0305f, -0.002f), H(0, 0.0245f, 0.0005f), 0.0278f, 0.0272f, 0.01f, 0.98f));
        var jaw = _f.Wide > 1.1 ? 1.25f : _f.Wide < 0.9 ? 0.92f : 1.08f;
        skin.Parts.Add(P(H(0, 0.017f, 0.004f), H(0, 0.0075f, 0.0115f), 0.0205f, 0.0095f, 0.012f, jaw));
        var nose = (float)_f.Nose;
        if (_f.Muzzle)
        {
            skin.Parts.Add(P(H(0, 0.0165f, 0.018f), H(0, 0.0135f, 0.0335f), 0.0125f, 0.0075f, 0.008f, 1.1f));
        }
        else
            skin.Parts.Add(P(H(0, 0.0235f, 0.0262f), H(0, 0.0178f - 0.0008f * nose, 0.0282f + 0.0014f * nose), 0.0013f + 0.0004f * nose, 0.0013f + 0.0012f * nose, 0.0045f, 0.9f + 0.15f * nose));
        // Orejas.
        foreach (var x in new[] { -1f, 1f })
        {
            if (_f.Ears == FolkEars.Round) skin.Parts.Add(P(H(x * 0.0268f, 0.018f, -0.002f), H(x * 0.0292f, 0.0265f, -0.0045f), 0.0032f, 0.0046f, 0.002f, 0.6f));
            if (_f.Ears == FolkEars.Long)
            {
                skin.Parts.Add(P(H(x * 0.026f, 0.021f, -0.001f), H(x * 0.036f, 0.029f, -0.007f), 0.0052f, 0.0045f, 0.003f, 0.7f));
                skin.Parts.Add(P(H(x * 0.036f, 0.029f, -0.007f), H(x * 0.056f, 0.044f, -0.016f), 0.0045f, 0.0006f, 0.002f, 0.7f));
            }
        }
        Add(skin, 420, Fixed, 0.8f);
        foreach (var x in new[] { -1f, 1f })
        {
            if (_f.Ears == FolkEars.Fluffy)
            {
                var ear = new OneSkin { Shade = 0.008f };
                V Fur(V p, float t) => V.Lerp(_tone * 0.85f, _accent * 0.5f + V.One * 0.2f, Ease(0.0005f, 0.004f, p.Z) * 0.7f);
                ear.Parts.Add(Cone(H(x * 0.017f, 0.046f, -0.004f), H(x * 0.0285f, 0.074f, -0.005f), 0.0105f * _hd, 0.0032f * _hd, 0.003f, Head, Fur, 0.55f, V.UnitZ));
                Add(ear, 60, Fixed);
            }
            // Aletas con radios: un abanico plegado.
            if (_f.Ears == FolkEars.Fin) Fan(H(x * 0.026f, 0.019f, -0.002f), new V(x * 0.8f, 0.25f, -0.55f), V.UnitY, 0.03f * _hd, 1.15f, 4, Head, 0.42f);
        }
        Eyes();
    }

    void Eyes()
    {
        V white = new(0.93f, 0.91f, 0.86f), iris = Rgb(_f.Eyes), dark = new(0.03f, 0.022f, 0.026f);
        var old = _dress == FolkDress.Elder;
        foreach (var x in new[] { -1f, 1f })
        {
            float ex = x * 0.0112f, ey = 0.0215f;
            Lens(ex, ey, 0.0045f, old ? 0.0032f : 0.0043f, 0.0004f, white);
            Lens(ex - x * 0.0004f, ey - 0.0002f, 0.0029f, old ? 0.003f : 0.0039f, 0.0009f, iris);
            Lens(ex - x * 0.0004f, ey, 0.0016f, 0.0023f, 0.0014f, dark);
            Stroke([(ex - x * 0.0049f, ey + 0.0021f, 0.0005f), (ex, ey + 0.0045f, 0.001f), (ex + x * 0.0057f, ey + 0.0022f, 0.0006f)], 0.0013f, dark);
            var brow = _f.Beard ? 0.0021f : 0.0011f;
            Stroke([(ex - x * 0.005f, ey + 0.0096f, brow * 0.7f), (ex, ey + 0.0112f, brow), (ex + x * 0.0064f, ey + 0.0092f, brow * 0.5f)], 0.0014f, _hair * 0.7f, HairMask);
            if (_f.Freckles)
                for (var i = 0; i < 3; i++) Lens(x * (0.0135f + 0.0035f * i), 0.0148f + 0.0016f * (i & 1), 0.0007f, 0.0007f, 0.0005f, _tone * 0.6f);
        }
        if (_f.Muzzle) Lens(0, 0.0172f, 0.0042f, 0.0028f, 0.0006f, dark);
        else Stroke([(-0.0044f, 0.0099f, 0.0003f), (0, 0.0089f, 0.0006f), (0.0046f, 0.0101f, 0.0003f)], 0.0006f, _tone * new V(0.5f, 0.32f, 0.3f));
    }

    void HairCut()
    {
        var skin = new OneSkin { Shade = 0.012f };
        V Lock1(V p, float t) => _hair * (0.8f + 0.4f * Ease(0.012f, 0.056f, (p.Y - _head.Y) / _hd) + 0.1f * System.MathF.Sin(System.MathF.Atan2(p.X, p.Z + 0.01f) * 14));
        void L(V a, V b, V c, float r, int part = Head)
        {
            skin.Parts.Add(Cone(a, b, r * _hd, r * 0.88f * _hd, 0.0045f, part, Lock1));
            skin.Parts.Add(Cone(b, c, r * 0.88f * _hd, 0.0009f, 0.0025f, part, Lock1));
        }
        var longHair = _dress != FolkDress.Tunic;
        skin.Parts.Add(Cone(H(0, 0.0355f, -0.0055f), H(0, 0.029f, -0.0085f), 0.0294f * _hd, 0.0287f * _hd, 0.006f, Head, Lock1, 1.03f));
        skin.Parts.Add(Cone(H(0, 0.02f, -0.012f), H(0, 0.006f, -0.0135f), 0.0225f * _hd, 0.011f * _hd, 0.008f, Head, Lock1, 1.1f));
        foreach (var x in new[] { -1f, 1f })
        {
            if (_dress != FolkDress.Elder) L(H(x * 0.003f, 0.059f, 0.004f), H(x * 0.013f, 0.052f, 0.0195f), H(x * 0.0225f, 0.036f, 0.0185f), 0.0072f);
            L(H(x * 0.02f, 0.045f, 0.005f), H(x * 0.0275f, 0.032f, 0.0075f), H(x * 0.0265f, longHair ? -0.004f : 0.011f, 0.0085f), 0.0062f);
        }
        if (longHair)
        {
            // Suelto por la espalda; la raza de barba lo lleva en dos trenzas.
            if (_f.Wide > 1.1)
                foreach (var x in new[] { -1f, 1f }) Braid(skin, new V(x * 0.024f * _hd, _neck + 0.006f, 0.008f), new V(x * 0.03f, _neck - _torso * 0.62f, 0.024f), 0.0072f, Lock1);
            else
            {
                skin.Parts.Add(Cone(H(0, 0.012f, -0.016f), new(0, _neck - 0.03f, -0.024f), 0.02f * _hd, 0.0125f, 0.008f, Head, Lock1, 1.25f, null, t => BoneMix.Two(Head, Torso, Ease(0.3f, 1, t))));
                skin.Parts.Add(Cone(new(0, _neck - 0.03f, -0.024f), new(0, _neck - _torso * 0.62f, -0.026f), 0.0125f, 0.004f, 0.006f, Torso, Lock1, 1.35f));
            }
        }
        Add(skin, longHair ? 420 : 300, HairMask, 0.45f);
        if (!_f.Beard && _dress != FolkDress.Elder) return;
        if (_dress == FolkDress.Gown) return;
        var beard = new OneSkin { Shade = 0.008f };
        beard.Parts.Add(Cone(H(-0.0125f, 0.0085f, 0.0125f), H(0.0125f, 0.0085f, 0.0125f), 0.0092f * _hd, 0.0092f * _hd, 0.006f, Head, Lock1));
        beard.Parts.Add(Cone(H(0, 0.004f, 0.017f), H(0, -0.016f, 0.0215f), 0.0125f * _hd, 0.0075f * _hd, 0.006f, Head, Lock1, 1.35f));
        foreach (var x in new[] { -1f, 1f }) // bigote
            beard.Parts.Add(Cone(H(x * 0.002f, 0.0138f, 0.0292f), H(x * 0.0125f, 0.0098f, 0.0235f), 0.0034f * _hd, 0.0014f * _hd, 0.002f, Head, Lock1));
        if (_f.Beard) foreach (var x in new[] { -1f, 1f }) Braid(beard, H(x * 0.007f, -0.012f, 0.022f), new V(x * 0.0085f, _neck - _torso * 0.5f, 0.03f), 0.0058f, Lock1);
        Add(beard, 280, HairMask, 0.5f);
        if (_f.Beard) foreach (var x in new[] { -1f, 1f }) Ball(new V(x * 0.0085f, _neck - _torso * 0.5f + 0.003f, 0.03f), 0.0048f, new(0.62f, 0.36f, 0.1f), Head);
    }

    // Una trenza: nudos que se achican hacia la punta.
    static void Braid(OneSkin to, V a, V b, float r, System.Func<V, float, V> paint)
    {
        const int n = 5;
        for (var i = 0; i < n; i++)
        {
            V p = V.Lerp(a, b, i / (float)n), q = V.Lerp(a, b, (i + 0.62f) / n);
            var k = r * (1 - 0.4f * i / n);
            to.Parts.Add(Cone(p, q, k, k * 0.62f, 0.0016f, Head, paint));
        }
    }

    void Crown()
    {
        var c = _f.Crown;
        if (c == FolkCrown.StrawHat && _dress != FolkDress.Elder)
        {
            // Paja: ala ancha ondulada y copa, con cinta.
            V straw = new(0.72f, 0.5f, 0.2f);
            (float R, float Y, V Col)[] ring = [(0.063f, 0.0385f, straw * 0.9f), (0.0485f, 0.0455f, straw), (0.0352f, 0.0475f, straw * 0.8f), (0.0348f, 0.0535f, _accent * new V(0.7f, 0.18f, 0.12f)), (0.0318f, 0.0665f, straw), (0.0195f, 0.0745f, straw * 1.05f), (0.0005f, 0.0765f, straw)];
            const int n = 18;
            for (var q = 0; q + 1 < ring.Length; q++)
                for (var i = 0; i < n; i++)
                {
                    V At(int k, int j)
                    {
                        var a = j * 2 * System.MathF.PI / n;
                        var wave = k == 0 ? 0.0028f * System.MathF.Sin(a * 3 + 0.7f) : 0;
                        return H(System.MathF.Sin(a) * ring[k].R, ring[k].Y + wave, System.MathF.Cos(a) * ring[k].R - 0.004f);
                    }
                    V a0 = At(q, i), a1 = At(q, i + 1), b0 = At(q + 1, i), b1 = At(q + 1, i + 1);
                    var shade = (i & 1) == 0 ? 1f : 0.9f;
                    var col = (q == 2 ? ring[3].Col : ring[q].Col) * shade;
                    Quad(a0, a1, b1, b0, V.UnitY + (a0 + a1) * 6 - H(0, 0, 0) * 12, col, Head);
                    if (q < 2) Quad(a0, a1, b1, b0, -V.UnitY, col * 0.6f, Head);
                }
        }
        if (c == FolkCrown.Branches)
        {
            var wood = new OneSkin { Shade = 0.006f };
            V Bark(V p, float t) => new V(0.2f, 0.12f, 0.06f) * (1 + 0.2f * System.MathF.Sin(p.Y * 900));
            List<(V, V)> leaves = [];
            foreach (var x in new[] { -1f, 1f })
            {
                V a = H(x * 0.014f, 0.055f, 0.002f), b = H(x * 0.024f, 0.076f, -0.004f), d = H(x * 0.021f, 0.099f, -0.002f), e = H(x * 0.04f, 0.09f, -0.01f);
                wood.Parts.Add(Cone(a, b, 0.0036f, 0.0027f, 0.002f, Head, Bark));
                wood.Parts.Add(Cone(b, d, 0.0027f, 0.0009f, 0.002f, Head, Bark));
                wood.Parts.Add(Cone(b, e, 0.0024f, 0.0009f, 0.002f, Head, Bark));
                leaves.Add((d, new V(x * 0.2f, 1, 0.1f))); leaves.Add((e, new V(x, 0.5f, 0))); leaves.Add((V.Lerp(b, d, 0.55f), new V(-x, 0.7f, 0.4f))); leaves.Add((V.Lerp(b, e, 0.5f), new V(x * 0.3f, 0.4f, 1)));
            }
            Add(wood, 130, Fixed);
            foreach (var (p, d) in leaves) Leaf(p, d, 0.014f, Head);
        }
        if (c == FolkCrown.Crest)
        {
            Fan(H(0, 0.03f, -0.006f), new V(0, 0.8f, -0.6f), V.UnitZ, 0.064f * _hd, 2.1f, 10, Head, 0.5f);
        }
        if (c == FolkCrown.Plumes)
            for (var i = 0; i < 6; i++)
            {
                float t = i / 5f, s = (i & 1) == 0 ? 1 : -1;
                Plume(H(s * 0.004f * (1 + t), 0.058f - 0.022f * t, 0.008f - 0.034f * t), V.Normalize(new V(s * 0.28f, 1.1f - 0.9f * t, -0.55f - 0.5f * t)), 0.044f - 0.008f * t, 0.0062f, Head);
            }
        if (c == FolkCrown.Horns)
        {
            var horn = new OneSkin { Shade = 0.006f };
            V Bone(V p, float t) => V.Lerp(new V(0.42f, 0.33f, 0.22f), new V(0.08f, 0.06f, 0.05f), Ease(0.052f, 0.085f, (p.Y - _head.Y) / _hd)) * (0.9f + 0.16f * System.MathF.Sin(p.Y * 1500));
            foreach (var x in new[] { -1f, 1f })
            {
                V a = H(x * 0.016f, 0.05f, 0.006f), b = H(x * 0.034f, 0.065f, -0.002f), d = H(x * 0.036f, 0.082f, 0.003f), e = H(x * 0.027f, 0.096f, 0.013f);
                horn.Parts.Add(Cone(a, b, 0.0066f, 0.0054f, 0.003f, Head, Bone));
                horn.Parts.Add(Cone(b, d, 0.0054f, 0.0036f, 0.003f, Head, Bone));
                horn.Parts.Add(Cone(d, e, 0.0036f, 0.0007f, 0.003f, Head, Bone));
            }
            Add(horn, 170, Fixed);
        }
        if (c == FolkCrown.Mushroom)
        {
            var cap = new OneSkin { Shade = 0.01f };
            V Spots(V p, float t)
            {
                var q = (p - _head) / _hd;
                if (q.Y < 0.0465f) return new V(0.7f, 0.6f, 0.46f) * (0.8f + 0.2f * System.MathF.Sin(System.MathF.Atan2(q.X, q.Z) * 26));
                var s = System.MathF.Sin(q.X * 190 + 1) * System.MathF.Sin(q.Z * 190 + 2) * System.MathF.Sin(q.Y * 160);
                return s > 0.42f ? new V(0.88f, 0.82f, 0.7f) : _accent;
            }
            cap.Parts.Add(Cone(H(0, 0.051f, -0.004f), H(0, 0.06f, -0.004f), 0.0125f * _hd, 0.0175f * _hd, 0.004f, Head, Spots, 3.6f, V.UnitX));
            cap.Parts[0] = new Dome { At = H(0, 0.046f, -0.004f), R = 0.05f * _hd, Tall = 0.036f * _hd, Paint = Spots, Mix = BoneMix.One(Head) };
            Add(cap, 260, Fixed);
        }
    }

    void Mantle()
    {
        var m = _f.Mantle;
        float w = (float)_f.Wide;
        if (m == FolkMantle.Kerchief)
        {
            var skin = new OneSkin { Shade = 0.008f };
            var red = V.Lerp(_accent, new V(0.55f, 0.12f, 0.08f), _f.Crown == FolkCrown.StrawHat ? 0.85f : 0.1f);
            const int n = 8;
            V On(int i) { var a = i * 2 * System.MathF.PI / n; return new(System.MathF.Sin(a) * 0.0185f * _w, _neck - 0.012f - 0.004f * System.MathF.Cos(a), System.MathF.Cos(a) * 0.0165f); }
            for (var i = 0; i < n; i++) skin.Parts.Add(Cone(On(i), On(i + 1), 0.0062f, 0.0062f, 0.003f, Torso, Flat(red)));
            skin.Parts.Add(Cone(new(0, _neck - 0.018f, 0.0185f), new(0, _neck - 0.036f, 0.0225f), 0.0075f, 0.002f, 0.003f, Torso, Flat(red * 0.9f), 1.6f));
            Add(skin, 150, Fixed);
        }
        if (m == FolkMantle.Stones)
        {
            // Piedras facetadas sobre los hombros, sin alisar.
            foreach (var x in new[] { -1f, 1f })
            {
                Rock(new(x * (_shx + 0.001f), _sh + 0.0125f, 0), 0.0165f, 3 + (int)x, ArmA + (x < 0 ? 0 : 1), 0.5f);
                Rock(new(x * (_shx + 0.0125f), _sh + 0.003f, 0.003f), 0.0115f, 7 + (int)x, ArmA + (x < 0 ? 0 : 1), 0.8f);
                Rock(new(x * (_shx - 0.014f), _sh + 0.0145f, -0.007f), 0.0105f, 11 + (int)x, Torso, 1);
            }
        }
        if (m == FolkMantle.Leaves)
            for (var row = 0; row < 3; row++)
            {
                var n = 11 + row * 2;
                for (var i = 0; i < n; i++)
                {
                    var a = (i + (row & 1) * 0.5f) * 2 * System.MathF.PI / n;
                    float r = 0.0165f + row * 0.0075f;
                    V p = new(System.MathF.Sin(a) * r * (1.25f + 0.2f * w), _neck - 0.0065f - row * 0.0085f, System.MathF.Cos(a) * r * 0.95f);
                    if (row == 2 && System.Math.Abs(System.MathF.Sin(a)) > 0.93f) continue;
                    Leaf(p, new V(System.MathF.Sin(a) * 0.75f, -0.9f, System.MathF.Cos(a) * 0.75f), 0.0215f, Torso, i * 7 + row);
                }
            }
        if (m == FolkMantle.Shells)
            for (var i = -4; i <= 4; i++)
            {
                var a = i * 0.27f;
                V p = new(System.MathF.Sin(a) * 0.0245f * _w, _neck - 0.0135f - 0.0135f * System.MathF.Cos(a * 1.3f), 0.0085f + System.MathF.Cos(a) * 0.0155f);
                Ball(p, i % 2 == 0 ? 0.0046f : 0.0032f, i % 2 == 0 ? new V(0.82f, 0.7f, 0.56f) : new V(0.75f, 0.36f, 0.26f), Torso);
            }
        if (m == FolkMantle.Feathers)
            for (var row = 0; row < 3; row++)
            {
                var n = 13 + row * 3;
                for (var i = 0; i < n; i++)
                {
                    var a = (i + (row & 1) * 0.5f) * 2 * System.MathF.PI / n;
                    float r = 0.015f + row * 0.0085f;
                    V p = new(System.MathF.Sin(a) * r * (1.25f + 0.2f * w), _neck - 0.005f - row * 0.0065f, System.MathF.Cos(a) * r * 0.95f);
                    Plume(p, V.Normalize(new V(System.MathF.Sin(a) * 0.85f, -0.75f, System.MathF.Cos(a) * 0.6f)), 0.021f + row * 0.006f, 0.0062f, Torso, row / 2f);
                }
            }
    }

    void TailPart()
    {
        if (_f.Tail == FolkTail.None) return;
        var fin = _f.Tail == FolkTail.Fin;
        var tail = new OneSkin { Shade = 0.008f };
        var end = fin ? new V(0, _hip * 0.5f, -0.062f) : new V(0, _hip * 0.75f, -0.088f);
        V a = new(0, _hip + 0.004f, -0.012f), b = new(0, _hip * 0.72f, -0.038f);
        BoneMix M1(float t) => BoneMix.Two(Torso, Tail, 0.5f * t);
        BoneMix M2(float t) => BoneMix.Two(Torso, Tail, 0.5f + 0.5f * t);
        V Hide(V p, float t) => fin ? V.Lerp(_tone, _accent, 0.35f) : _tone * (p.Z < -0.07f ? 1.5f : 0.9f);
        tail.Parts.Add(Cone(a, b, 0.0105f, 0.0082f, 0.004f, Torso, Hide, 1, null, M1));
        tail.Parts.Add(Cone(b, end, 0.0082f, fin ? 0.0035f : 0.0072f, 0.004f, Tail, Hide, 1, null, M2));
        Add(tail, 110, Fixed);
        if (fin) Fan(end, new V(0, -0.15f, -1), V.UnitX, 0.03f, 1.5f, 6, Tail, 1);
    }

    void Staff()
    {
        // El bastón va en la mano derecha y sigue a ese brazo.
        var rod = new OneSkin();
        var x = _shx + 0.011f; var z = 0.0165f;
        var top = _sh + 0.055f;
        V Wood(V p, float t) => new V(0.24f, 0.14f, 0.065f) * (1 + 0.15f * System.MathF.Sin(p.Y * 700));
        rod.Parts.Add(Cone(new(x, 0.006f, z), new(x + 0.002f, top, z), 0.0026f, 0.0032f, 0.001f, ArmB, Wood));
        rod.Parts.Add(Cone(new(x + 0.002f, top, z), new(x - 0.007f, top + 0.013f, z), 0.0032f, 0.0024f, 0.002f, ArmB, Wood));
        rod.Parts.Add(Cone(new(x - 0.007f, top + 0.013f, z), new(x - 0.013f, top + 0.004f, z), 0.0024f, 0.0014f, 0.002f, ArmB, Wood));
        Add(rod, 90, Fixed);
        Ball(new(x - 0.0055f, top + 0.002f, z), 0.0045f, _accent * 1.6f, ArmB);
    }

    // ── Volúmenes propios ───────────────────────────────────────────────

    /// <summary>Un faldón: campana con pliegues que crecen hacia el ruedo.</summary>
    sealed class Bell : SkinPart
    {
        public float Top, Low, R0, R1, Wide, Fold;
        public System.Func<float, BoneMix> Mix;
        public System.Func<V, float, V> Paint;
        public override float Distance(V p, out float t)
        {
            t = System.Math.Clamp((Top - p.Y) / (Top - Low), 0, 1);
            float x = p.X / Wide, r = R0 + (R1 - R0) * System.MathF.Pow(t, 0.8f) + Fold * t * System.MathF.Sin(System.MathF.Atan2(p.Z, x) * 8);
            return System.Math.Max(System.MathF.Sqrt(x * x + p.Z * p.Z) - r, System.Math.Max(Low - p.Y, p.Y - Top));
        }
        public override BoneMix Bones(V p, float t) => Mix(t);
        public override V Color(V p, float t) => Paint(p, t);
        public override void Bounds(ref V min, ref V max)
        {
            var r = System.Math.Max(R0, R1) + Fold;
            min = V.Min(min, new(-r * Wide, Low, -r)); max = V.Max(max, new(r * Wide, Top, r));
        }
        public override float Area => 2 * System.MathF.PI * R1 * (Top - Low);
    }

    /// <summary>Media esfera chata: la copa de un hongo.</summary>
    sealed class Dome : SkinPart
    {
        public V At; public float R, Tall; public System.Func<V, float, V> Paint; public BoneMix Mix;
        public override float Distance(V p, out float t)
        {
            t = 0;
            var q = (p - At) / new V(R, Tall, R);
            var d = (q.Length() - 1) * Tall;
            return System.Math.Max(d, At.Y - 0.002f - p.Y);
        }
        public override BoneMix Bones(V p, float t) => Mix;
        public override V Color(V p, float t) => Paint(p, t);
        public override void Bounds(ref V min, ref V max) { min = V.Min(min, At - new V(R, 0.003f, R)); max = V.Max(max, At + new V(R, Tall, R)); }
        public override float Area => 5 * R * R;
    }

    // ── Mallas ──────────────────────────────────────────────────────────

    void Add(OneSkin skin, int quads, float mask, float soft = 0.7f)
    {
        skin.Build(quads * 7 / 20);
        foreach (var (a, b, c) in skin.Triangles)
        {
            V pa = skin.Points[a], pb = skin.Points[b], pc = skin.Points[c], flat = V.Cross(pb - pa, pc - pa);
            if (flat.LengthSquared() < 1e-20f) continue;
            flat = V.Normalize(flat);
            foreach (var i in new[] { a, b, c }) Put(skin.Points[i], V.Normalize(flat + (skin.Normals[i] - flat) * soft), skin.Colors[i], mask, skin.Mixes[i]);
        }
    }

    void Put(V p, V n, V c, float mask, in BoneMix m)
    {
        // Una parte y cuánto la sigue; lo demás queda con el tronco.
        int part = Torso; float w = 0;
        foreach (var (j, k) in new[] { (m.A, m.Wa), (m.B, m.Wb), (m.C, m.Wc), (m.D, m.Wd) }) if (j != Torso && k > w) (part, w) = (j, k);
        p *= Unit;
        _pos.AddRange([p.X, p.Y, p.Z]); _nor.AddRange([n.X, n.Y, n.Z]); _col.AddRange([c.X, c.Y, c.Z, mask]); _uv.AddRange([part, System.Math.Min(w, 1)]);
    }

    void Tri(V a, V b, V c, V n, V col, int part, float mask = Fixed, float w = 1)
    {
        if (V.Dot(V.Cross(b - a, c - a), n) < 0) (b, c) = (c, b);
        var m = part == Torso ? BoneMix.One(Torso) : BoneMix.Two(Torso, part, w);
        n = V.Normalize(n);
        Put(a, n, col, mask, m); Put(b, n, col, mask, m); Put(c, n, col, mask, m);
    }

    void Quad(V a, V b, V c, V d, V n, V col, int part)
    {
        var flat = V.Cross(b - a, d - a);
        if (flat.LengthSquared() < 1e-18f) flat = V.Cross(c - b, d - b);
        if (V.Dot(flat, n) < 0) flat = -flat;
        Tri(a, b, c, flat, col, part); Tri(a, c, d, flat, col, part);
    }

    void Both(V a, V b, V c, V col, int part, float w = 1)
    {
        var n = V.Cross(b - a, c - a);
        if (n.LengthSquared() < 1e-18f) return;
        Tri(a, b, c, n, col, part, Fixed, w); Tri(a, b, c, -n, col * 0.8f, part, Fixed, w);
    }

    void Leaf(V at, V dir, float size, int part, int k = 0)
    {
        dir = V.Normalize(dir);
        var side = V.Normalize(V.Cross(dir, System.Math.Abs(dir.Y) > 0.95f ? V.UnitZ : V.UnitY));
        var up = V.Cross(side, dir);
        var col = _accent * (0.78f + 0.13f * (k % 4));
        V mid = at + dir * size * 0.5f + up * size * 0.12f, tip = at + dir * size;
        Both(at, mid + side * size * 0.3f, tip, col, part); Both(at, tip, mid - side * size * 0.3f, col * 0.88f, part);
    }

    void Plume(V at, V dir, float size, float half, int part, float pale = 0)
    {
        var side = V.Normalize(V.Cross(dir, System.Math.Abs(dir.Y) > 0.95f ? V.UnitZ : V.UnitY));
        var up = V.Cross(side, dir);
        V m1 = at + dir * size * 0.45f + up * size * 0.05f, m2 = at + dir * size * 0.82f, tip = at + dir * size - up * size * 0.06f;
        V light = V.Lerp(_accent, new V(0.86f, 0.84f, 0.8f), 0.75f - 0.5f * pale), dark = _accent * 0.75f;
        Both(at, m1 + side * half, m1 - side * half, light, part);
        Both(m1 - side * half, m1 + side * half, m2 + side * half * 0.8f, light, part); Both(m1 - side * half, m2 + side * half * 0.8f, m2 - side * half * 0.8f, light * 0.95f, part);
        Both(m2 - side * half * 0.8f, m2 + side * half * 0.8f, tip, dark, part);
    }

    // Un abanico con radios: aletas y cresta.
    void Fan(V at, V dir, V open, float size, float spread, int rays, int part, float w)
    {
        dir = V.Normalize(dir); open = V.Normalize(open - dir * V.Dot(open, dir));
        V R(int i, float k)
        {
            var a = spread * (i / (float)rays - 0.5f);
            return at + (dir * System.MathF.Cos(a) + open * System.MathF.Sin(a)) * size * k * (i % 2 == 0 ? 1 : 0.8f) * (1 - 0.25f * System.Math.Abs(i / (float)rays - 0.5f));
        }
        for (var i = 0; i < rays; i++)
        {
            var col = V.Lerp(_accent, _tone, 0.2f) * (i % 2 == 0 ? 1.15f : 0.85f);
            Both(at, R(i, 0.6f), R(i + 1, 0.6f), V.Lerp(col, _tone, 0.5f), part); Both(R(i, 0.6f), R(i, 1), R(i + 1, 1), col, part); Both(R(i, 0.6f), R(i + 1, 1), R(i + 1, 0.6f), col, part);
        }
    }

    void Ball(V at, float r, V col, int part)
    {
        // Octaedro con las aristas partidas: 32 caras.
        V[] ax = [V.UnitX, V.UnitY, V.UnitZ];
        for (var o = 0; o < 8; o++)
        {
            V a = ax[0] * ((o & 1) == 0 ? 1 : -1), b = ax[1] * ((o & 2) == 0 ? 1 : -1), c = ax[2] * ((o & 4) == 0 ? 1 : -1);
            V ab = V.Normalize(a + b), bc = V.Normalize(b + c), ca = V.Normalize(c + a);
            foreach (var (p, q, s) in new[] { (a, ab, ca), (ab, b, bc), (ca, bc, c), (ab, bc, ca) }) Tri(at + p * r, at + q * r, at + s * r, p + q + s, col, part);
        }
    }

    void Rock(V at, float r, int seed, int part, float w)
    {
        var rng = new DartRandom(seed);
        V[] pts = new V[14];
        const int n = 6;
        for (var i = 0; i < 12; i++)
        {
            float a = (i % n + (i / n) * 0.5f) * 2 * System.MathF.PI / n, k = r * (0.85f + 0.3f * (float)rng.NextDouble());
            pts[i] = at + new V(System.MathF.Sin(a) * k, i < n ? -r * 0.3f : r * 0.35f, System.MathF.Cos(a) * k * 0.95f) * (i < n ? 1 : 0.86f);
        }
        pts[12] = at + new V(0, r * 0.72f, 0); pts[13] = at - new V(0, r * 0.6f, 0);
        void F(int a, int b, int c)
        {
            var nn = V.Cross(pts[b] - pts[a], pts[c] - pts[a]);
            if (V.Dot(nn, pts[a] + pts[b] + pts[c] - at * 3) < 0) nn = -nn;
            Tri(pts[a], pts[b], pts[c], nn, _accent * (0.82f + 0.3f * (float)rng.NextDouble()), part, Fixed, w);
        }
        for (var i = 0; i < n; i++)
        {
            var j = (i + 1) % n;
            F(i, j, n + i); F(j, n + j, n + i); F(n + i, n + j, 12); F(i, j, 13);
        }
    }

    void Box(V at, V half, V col, int part)
    {
        foreach (var n in new[] { V.UnitX, -V.UnitX, V.UnitY, -V.UnitY, V.UnitZ })
        {
            V u = System.Math.Abs(n.Y) > 0.5f ? V.UnitX : V.UnitY, w = V.Cross(n, u), c = at + n * half;
            Quad(c + (u + w) * half, c + (u - w) * half, c - (u + w) * half, c - (u - w) * half, n, col, part);
        }
    }

    V OnFace(float x, float y, float lift)
    {
        var p = H(x, y, 0.056f);
        for (var i = 0; i < 14; i++) p.Z -= _face.Distance(p) * 0.9f;
        return p + new V(0, 0, lift);
    }

    void Lens(float x, float y, float rx, float ry, float lift, V col, float mask = Fixed)
    {
        const int n = 10;
        V P(int i) { var a = i * 2 * System.MathF.PI / n; return OnFace(x + rx * System.MathF.Cos(a), y + ry * System.MathF.Sin(a), lift); }
        var mid = OnFace(x, y, lift + 0.0002f);
        for (var i = 0; i < n; i++) Tri(mid, P(i), P(i + 1), new(x * 14, 0, 1), col, Head, mask);
    }

    void Stroke((float X, float Y, float W)[] at, float lift, V col, float mask = Fixed)
    {
        for (var i = 0; i + 1 < at.Length; i++)
            for (var s = 0; s < 2; s++)
            {
                var (p, q) = (at[i], at[i + 1]);
                (float X, float Y, float W) L(float f) => (p.X + (q.X - p.X) * f, p.Y + (q.Y - p.Y) * f, p.W + (q.W - p.W) * f);
                var (u, v) = (L(s / 2f), L((s + 1) / 2f));
                V a = OnFace(u.X, u.Y - u.W, lift), b = OnFace(v.X, v.Y - v.W, lift), c = OnFace(v.X, v.Y + v.W, lift), d = OnFace(u.X, u.Y + u.W, lift);
                Tri(a, b, c, V.UnitZ, col, Head, mask); Tri(a, c, d, V.UnitZ, col, Head, mask);
            }
    }
}
