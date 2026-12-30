#nullable disable
using V = System.Numerics.Vector3;
using Worldloom.Core.Skin;
namespace Worldloom.Features.Colossi.Data;

/// <summary>
/// La receta de los titanes (`colosales.md` §12.6.7): dioses viejos del bosque.
/// Cabeza angosta de hocico largo, ceño de piedra, máscara de hueso, pelo y
/// musgo que cuelgan, piel con surcos de corteza y colores gastados. Cada uno se
/// reconoce por la silueta.
/// </summary>
public partial class ColossusMesh
{
    /// <summary>Una cabeza: centro, ejes, radio y su articulación.</summary>
    sealed record Face(V At, V Side, V Up, V Out, float R);

    Face _face;
    float _snoutTip, _snoutR;
    static readonly V Cream = new(0.76f, 0.71f, 0.6f);

    /// <summary>
    /// Un gen de este titán, de [lo] a [hi]: sale de su nombre, que sale de la
    /// semilla. No gasta el azar de la malla.
    /// </summary>
    float _gene(int n, float lo, float hi)
    {
        uint h = 2166136261;
        foreach (var ch in _st is null ? "" : Kind.Form.Name) h = (h ^ ch) * 16777619;
        h = (h ^ (uint)n) * 16777619; h ^= h >> 15; h *= 0x85ebca6b; h ^= h >> 13; h *= 0xc2b2ae35; h ^= h >> 16;
        return lo + (hi - lo) * (h / 4294967296f);
    }
    // Qué dice cada gen.
    float EyeSize => _gene(1, 0.9f, 1.16f);
    float EyeApart => _gene(2, 0.6f, 0.8f);
    float EyeHigh => _gene(3, 0.02f, 0.2f);
    float SnoutLong => _gene(4, 0.86f, 1.18f);
    float EarBig => _gene(5, 0.8f, 1.3f);
    /// <summary>0 gota y lunas · 1 tres puntos · 2 espiral · 3 sol · 4 helecho.</summary>
    int MarkKind => (int)_gene(6, 0, 4.999f);
    /// <summary>0 liso · 1 lunares de cervatillo · 2 franjas suaves en el lomo.</summary>
    int CoatKind => (int)_gene(7, 0, 2.999f);

    /// <summary>El dibujo del pelaje: más claro que el resto, nunca con borde duro.</summary>
    V _pattern(V p, V n, V c)
    {
        if (_crab || _snail || CoatKind == 0) return c;
        float up = Ease(-0.1f, 0.5f, n.Y), on;
        if (CoatKind == 2) on = Ease(0.35f, 0.8f, System.MathF.Sin(p.Z * _gene(8, 0.1f, 0.16f) + 0.9f * System.MathF.Sin(p.X * 0.05f))) * 0.4f;
        else
        {
            // Un lunar por celda, corrido adentro de ella.
            const float cell = 24;
            float best = 9;
            int cx = (int)System.MathF.Floor(p.X / cell), cy = (int)System.MathF.Floor(p.Y / cell), cz = (int)System.MathF.Floor(p.Z / cell);
            for (var i = -1; i <= 1; i++) for (var j = -1; j <= 1; j++) for (var k = -1; k <= 1; k++)
            {
                int x = cx + i, y = cy + j, z = cz + k, id = x * 73 + y * 179 + z * 283;
                V at = new V(x + 0.5f + 0.35f * System.MathF.Sin(id), y + 0.5f + 0.35f * System.MathF.Sin(id * 1.7f), z + 0.5f + 0.35f * System.MathF.Sin(id * 2.3f)) * cell;
                best = System.Math.Min(best, (at - p).Length() / cell);
            }
            on = Ease(0.42f, 0.28f, best) * 0.6f;
        }
        return V.Lerp(c, Under, on * up);
    }

    /// <summary>El color de encima: el de su especie, viejo y apagado.</summary>
    V Coat { get { var c = N(_crab ? _crabShell : _skin); var g = (c.X + c.Y + c.Z) / 3; if (_st == TitanArchetype.ForestBearer) c = V.Lerp(c, new V(0.6f, 0.45f, 0.3f), _gene(9, 0.5f, 0.85f)); c = V.Clamp(V.Lerp(new V(g), c, 0.95f) * 0.8f, new V(0.05f), V.One);
            // Tope de color: gastado por los siglos, como corteza y piedra.
            float hi = System.Math.Max(c.X, System.Math.Max(c.Y, c.Z)), lo = System.Math.Min(c.X, System.Math.Min(c.Y, c.Z)), wide = hi - lo;
            return wide > 0.2f ? V.Lerp(new V((hi + lo) / 2), c, 0.2f / wide) : c; } }
    /// <summary>La panza: el mismo color, ceniciento.</summary>
    V Under => V.Lerp(Coat, Cream, 0.4f);

    /// <summary>El color de su luz (marcas, corona, brillo de los ojos).</summary>
    public V Glow { get { var g = _shiftHue(G(GlowOf), _gene(10, -0.06f, 0.06f), 1); return N(g); } }
    V GlowOf
    {
        get
        {
            // Claras y tenues: luz de luna y de luciérnaga, no neón.
            if (_st == TitanArchetype.ForestBearer) return new(0.86f, 0.98f, 0.66f);
            if (_st == TitanArchetype.MountainSerpent) return new(1, 0.88f, 0.6f);
            if (_st == TitanArchetype.Digger) return new(1, 0.83f, 0.66f);
            if (_st == TitanArchetype.Conch) return new(1, 0.84f, 0.92f);
            if (_st == TitanArchetype.CloudWhale) return new(0.74f, 0.91f, 1);
            if (_st == TitanArchetype.SkyRay) return new(0.88f, 0.84f, 1);
            return new(0.72f, 0.98f, 0.88f);
        }
    }

    void _shape(OneSkin skin, System.Func<V, float, V> tone, System.Func<V, BoneMix> body)
    {
        const int nj = (int)ColossusShape.NeckJ, hj = (int)ColossusShape.HeadJ, tj = (int)ColossusShape.TailJ;
        V On(int j, double x, double y, double z) => N(_on(j, x, y, z));
        V Axis(int j, int a) => V.Normalize(N(_axis(j, a)));
        V top = Coat, under = Under;
        void Cone(V a, V b, double ra, double rb, double blend, System.Func<float, BoneMix> bones, System.Func<V, float, V> paint, V axis, double wide = 1, int group = -1) =>
            skin.Parts.Add(new ConePart { A = a, B = b, Ra = (float)ra, Rb = (float)rb, Blend = (float)blend, Weights = bones, Paint = paint, Axis = axis, Wide = (float)wide, Group = group });
        System.Func<float, BoneMix> From(V p, int j, float full = 0.85f)
        {
            var b = body(p);
            return t => { var m = new BoneMix(); var w = Ease(0, full, t); m.Add(b.A, 1 - w); m.Add(j, w); return m.Normalized(); };
        }

        if (_crab) { _crabSkin(skin); return; }
        if (_snail) { _snailSkin(skin); return; }
        V c = N(_torso.C);
        float wide = (float)_torso.X, deep = (float)_torso.Down, lon = (float)_torso.Z;

        if (_st == TitanArchetype.CloudWhale)
        {
            // Ballena: frente enorme y redonda, garganta crema, y el cuerpo se
            // afina hasta la cola.
            var w = wide / deep;
            V nose = new(0, c.Y - 0.1f * deep, lon * 1.12f);
            Cone(new(0, c.Y + 0.02f * deep, lon * 0.35f), new(0, c.Y - 0.02f * deep, lon * 0.88f), deep * 0.98f, deep * 0.84f, deep * 0.5f, _ => body(c), tone, V.UnitX, w * 1.02f);
            Cone(new(0, c.Y - 0.3f * deep, lon * 0.3f), new(0, c.Y - 0.27f * deep, lon * 0.98f), deep * 0.86f, deep * 0.68f, deep * 0.2f, _ => body(c), (_, _) => under, V.UnitX, w * 1.05f);
            V hip = new(0, c.Y + 0.05f * deep, -lon * 0.45f), stem = new(0, c.Y + 0.22f * deep, -lon * 1.25f), end = new(0, c.Y + 0.42f * deep, -lon * 1.72f);
            Cone(hip, stem, deep * 0.8f, deep * 0.33f, deep * 0.4f, From(hip, tj, 1), tone, V.UnitX, 1.05f);
            Cone(stem, end, deep * 0.33f, deep * 0.13f, deep * 0.2f, _ => BoneMix.One(tj), tone, V.UnitX, 0.9f);
            // Aletita del lomo.
            Cone(new(0, c.Y + 0.42f * deep, -lon * 1.02f), new(0, c.Y + 0.8f * deep, -lon * 1.2f), deep * 0.13f, deep * 0.03f, deep * 0.12f, _ => BoneMix.One(tj), (_, _) => top, V.UnitX, 0.45f);
            _face = new(new V(0, c.Y - 0.04f * deep, lon * 0.72f), V.UnitX, V.UnitY, V.UnitZ, deep * 0.62f);
            _legs(skin, 1, body);
            return;
        }
        if (_st == TitanArchetype.SkyRay)
        {
            var r = wide * 0.3f;
            V at = new(0, c.Y + 2, lon * 0.98f);
            Cone(new(0, c.Y, lon * 0.5f), at, r * 1.05f, r, r * 1.4f, _ => body(c), tone, V.UnitX, 1.5f);
            foreach (var x in new[] { -1f, 1f })
            {
                // Los cuernitos enrollados de la manta.
                V a = at + new V(x * r * 1.05f, -r * 0.1f, r * 0.55f), b = at + new V(x * r * 1.25f, 0, r * 1.45f), d = at + new V(x * r * 0.95f, r * 0.12f, r * 1.95f);
                Cone(a, b, r * 0.34f, r * 0.24f, r * 0.35f, _ => body(c), (_, _) => top, V.UnitX, 0.7f);
                Cone(b, d, r * 0.24f, r * 0.13f, r * 0.1f, _ => body(c), (_, _) => top, V.UnitX, 0.7f);
            }
            V t0 = new(0, c.Y + 2, -lon * 0.7f), t1 = On(tj, 0, 0, Kind.Dims.Tail * 0.4), t2 = On(tj, 0, 0, Kind.Dims.Tail);
            Cone(t0, t1, 15, 7, 18, From(t0, tj), tone, V.UnitX);
            Cone(t1, t2, 7, 4.5, 4, _ => BoneMix.One(tj), (_, _) => top, V.UnitX);
            _face = new(at, V.UnitX, V.UnitY, V.UnitZ, r);
            return;
        }

        // De tierra (y los clásicos): cabeza grande al final del cuello.
        var serpent = _st == TitanArchetype.MountainSerpent;
        var stag = _st == TitanArchetype.ForestBearer;
        var mole = _st == TitanArchetype.Digger;
        float R = stag ? 36 : serpent ? 41 : mole ? 44 : 38, thick = stag ? 0.74f : serpent ? 0.86f : mole ? 1.05f : 0.78f;
        V n0 = On(nj, 0, -4, -30), n2 = On(hj, 0, 0, 0), up = Axis(hj, 1), fwd = Axis(hj, 2), x0 = Axis(hj, 0);
        V n1 = V.Lerp(n0, n2, 0.5f);
        Cone(n0, n1, R * (thick + (stag ? 0.5f : 0.3f)), R * thick, R * 0.8f, From(n0, nj), tone, x0);
        Cone(n1, n2, R * thick, R * thick * 0.8f, R * 0.3f, t => BoneMix.Two(nj, hj, 0.5f * Ease(0.5f, 1, t)), (_, _) => top, x0);

        V at0 = n2 + fwd * (R * 0.35f) + up * (R * 0.16f);
        BoneMix Head(float t) => BoneMix.One(hj);
        // La cara es una máscara de hueso gastado que se pierde en la nuca.
        V mask = V.Lerp(Cream, top, 0.22f);
        V Mask(V p, float t) { var q = (p - at0) / R; return V.Lerp(top, mask, Ease(0.05f, 0.75f, V.Dot(q, fwd) + 0.12f * System.MathF.Sin(V.Dot(q, x0) * 9) - 0.25f * System.Math.Abs(V.Dot(q, x0)))); }
        float snout = (stag ? 1.72f : serpent ? 1.8f : mole ? 1.62f : 1.2f) * SnoutLong, tipR = stag ? 0.3f : serpent ? 0.36f : mole ? 0.42f : 0.4f;
        _snoutTip = snout; _snoutR = tipR;
        // Cráneo angosto, hocico largo que baja y quijada aparte.
        Cone(at0 - fwd * (R * 0.35f) + up * (R * 0.05f), at0 + fwd * (R * 0.12f), R * 0.72f, R * 0.78f, R * 0.35f, Head, Mask, x0, 0.98f);
        Cone(at0 + fwd * (R * 0.2f) - up * (R * 0.1f), at0 + fwd * (R * snout) - up * (R * 0.42f), R * 0.64f, R * tipR, R * 0.2f, Head, Mask, x0, 1.02f);
        Cone(at0 - fwd * (R * 0.1f) - up * (R * 0.5f), at0 + fwd * (R * (snout - 0.16f)) - up * (R * (0.42f + tipR * 0.95f)), R * 0.36f, R * tipR * 0.55f, R * 0.09f, Head, (_, _) => V.Lerp(mask, top, 0.45f), x0, 1.12f);
        foreach (var x in new[] { -1f, 1f })
        {
            // Ceño de piedra: el ojo queda hundido debajo.
            Cone(at0 + x0 * (x * R * 0.2f) + fwd * (R * 0.7f) + up * (R * 0.3f), at0 + x0 * (x * R * 0.78f) + fwd * (R * 0.12f) + up * (R * 0.46f), R * 0.15f, R * 0.2f, R * 0.12f, Head, (_, _) => V.Lerp(mask, top, 0.5f), up, 0.8f);
            // Pómulo.
            Cone(at0 + x0 * (x * R * 0.56f) + fwd * (R * 0.55f) - up * (R * 0.24f), at0 + x0 * (x * R * 0.7f) - up * (R * 0.2f), R * 0.17f, R * 0.22f, R * 0.18f, Head, Mask, x0);
            if (_shellBack) continue;
            // Orejas largas, caídas hacia atrás.
            V root = at0 + x0 * (x * R * 0.66f) + up * (R * 0.34f) - fwd * (R * 0.45f);
            V tip = root + (x0 * (x * R * (stag ? 0.95f : 0.6f)) + up * (R * (stag ? 0.05f : 0.12f)) - fwd * (R * 0.75f)) * EarBig;
            Cone(root, V.Lerp(root, tip, 0.5f), R * 0.15f, R * 0.24f, R * 0.12f, Head, (_, _) => top, fwd, 0.5f);
            Cone(V.Lerp(root, tip, 0.5f), tip, R * 0.24f, R * 0.04f, R * 0.05f, Head, (_, t) => V.Lerp(top, N(_plate), t * 0.6f), fwd, 0.5f);
        }
        _face = new(at0, x0, up, fwd, R);

        // Cola: corta y con gracia; la serpiente, larga.
        V a0 = On(tj, 0, 0, -20), a2 = On(tj, 0, 0, Kind.Dims.Tail), a1 = V.Lerp(On(tj, 0, 0, 0), a2, 0.4f);
        var tw = serpent ? 1.7f : mole ? 1.5f : stag ? 0.9f : 1.05f;
        Cone(a0, a1, 23 * tw, 16 * tw, 26 * tw, From(a0, tj), tone, Axis(tj, 0));
        Cone(a1, a2, 16 * tw, serpent ? 7 : 5, 8, _ => BoneMix.One(tj), tone, Axis(tj, 0));
        _legs(skin, stag ? 0.8f : 1, body);
    }

    /// <summary>Patas de tronco viejo, con dedos como raíces; en los de aletas, solo el hombro.</summary>
    void _legs(OneSkin skin, float k0, System.Func<V, BoneMix> body)
    {
        V top = Coat, sock = V.Lerp(Coat, N(_plate), 0.55f) * 0.92f, nail = V.Lerp(N(_plate), new V(0.12f, 0.1f, 0.09f), 0.6f), x = V.UnitX;
        void Cone(V a, V b, float ra, float rb, float blend, System.Func<float, BoneMix> bones, System.Func<V, float, V> paint, int g) =>
            skin.Parts.Add(new ConePart { A = a, B = b, Ra = ra, Rb = rb, Blend = blend, Weights = bones, Paint = paint, Axis = x, Group = g });
        for (long k = 0; k < 4 && !Kind.Dims.Legless; k++)
        {
            if (_st == TitanArchetype.CloudWhale && ColossusShape.Front(k) <= 0) continue;
            int th = (int)ColossusShape.Thigh(k), sh = th + 1, g = (int)k;
            V hip = N(_on(th, 0, 0, 0)), knee = N(_on(sh, 0, 0, 0)), foot = N(_on(sh, 0, Kind.Dims.Lower, 0)), up = V.Normalize(hip - knee);
            var root = body(hip).A;
            BoneMix Hip(float t) { var m = new BoneMix(); var w = 0.45f * (1 - Ease(0, 0.6f, t)); m.Add(root, w); m.Add(th, 1 - w); return m.Normalized(); }
            BoneMix ToKnee(float t) => BoneMix.Two(th, sh, 0.5f * Ease(0.6f, 1, t));
            BoneMix FromKnee(float t) => BoneMix.Two(sh, th, 0.5f * (1 - Ease(0, 0.4f, t)));
            V Skin(V p, float t) => top;
            if (Kind.Fins)
            {
                Cone(hip + up * 14, hip, 26, 22, 26, Hip, Skin, g);
                Cone(hip, knee, 22, 17, 10, ToKnee, Skin, g);
                continue;
            }
            var mid = V.Lerp(hip, knee, 0.45f);
            Cone(hip + up * 16, mid, 37 * k0, 33 * k0, 40, Hip, Skin, g);
            Cone(mid, knee, 33 * k0, 28 * k0, 16, ToKnee, Skin, g);
            var tall = System.Math.Max(knee.Y - foot.Y, 1);
            var shin = V.Lerp(knee, foot, System.Math.Clamp((tall - 29) / tall, 0.05f, 0.75f));
            Cone(knee, shin, 28 * k0, System.Math.Min(27 * k0, System.Math.Max(12, shin.Y - foot.Y - 2)), 14, FromKnee, (_, t) => V.Lerp(top, sock, Ease(0.35f, 0.9f, t)), g);
            var big = _st == TitanArchetype.Digger && ColossusShape.Front(k) > 0 ? 1.25f : 1;
            skin.Parts.Add(new SolePart { Foot = foot, Joint = sh, Blend = 14, Group = g, Tone = sock, Wide = 34 * k0 * big });
            if (Reduced) continue;
            // Tres dedos como raíces: nacen anchos y se afinan hasta el suelo.
            for (var i = -1; i <= 1; i++)
            {
                var a = i * 0.7f + 0.2f * (float)ColossusShape.Side(k);
                V d = new(System.MathF.Sin(a), 0, System.MathF.Cos(a));
                Cone(foot + d * (22 * k0 * big) + V.UnitY * 12, foot + d * (39 * k0 * big) + V.UnitY * 8.5f, 11 * big, 8 * big, 5, _ => BoneMix.One(sh), (_, t) => V.Lerp(sock, nail, Ease(0.6f, 1, t)), g);
                Cone(foot + d * (39 * k0 * big) + V.UnitY * 8.5f, foot + d * (54 * k0 * big) + V.UnitY * 3.5f, 8 * big, 3, 3, _ => BoneMix.One(sh), (_, _) => nail, g);
            }
        }
    }

    // ── Lo que se apoya en la piel ─────────────────────────────────────

    V _slide(V from, V to)
    {
        var d = V.Normalize(to - from);
        for (var i = 0; i < 18; i++) from += d * (_whole.Distance(from) * 0.85f);
        return from;
    }

    readonly System.Collections.Generic.Dictionary<(float, float, float), V> _spots = [];
    V _onFace(float x, float y, float z)
    {
        if (_spots.TryGetValue((x, y, z), out var v)) return v;
        var f = _face;
        var d = V.Normalize(f.Side * x + f.Up * y + f.Out * z);
        return _spots[(x, y, z)] = _slide(f.At + d * (f.R * 3.2f), f.At);
    }

    V _normal(V p)
    {
        const float e = 1.5f;
        var d = _whole;
        return V.Normalize(new V(d.Distance(p + V.UnitX * e) - d.Distance(p - V.UnitX * e), d.Distance(p + V.UnitY * e) - d.Distance(p - V.UnitY * e), d.Distance(p + V.UnitZ * e) - d.Distance(p - V.UnitZ * e)));
    }

    /// <summary>Los huesos del punto de la piel más cercano.</summary>
    BoneMix _mixAt(V p)
    {
        var best = 0; var near = float.MaxValue;
        for (var i = 0; i < _whole.Points.Count; i++)
        {
            var q = (_whole.Points[i] - p).LengthSquared();
            if (q < near) (near, best) = (q, i);
        }
        return _whole.Mixes[best];
    }

    void _put(V p, V n, V c, in BoneMix m, bool glow)
    {
        if (glow) Arrays.Lit.Add(Arrays.VertexCount);
        Arrays.Skinned(p, n, c, m);
    }

    void _face3(V a, V b, V c, V na, V nb, V nc, V ca, V cb, V cc, in BoneMix m, bool glow)
    {
        if (V.Dot(V.Cross(b - a, c - a), na + nb + nc) < 0) { (b, c) = (c, b); (nb, nc) = (nc, nb); (cb, cc) = (cc, cb); }
        _put(a, na, ca, m, glow); _put(b, nb, cb, m, glow); _put(c, nc, cc, m, glow);
    }

    /// <summary>
    /// Ojo de espíritu: una almendra serena, inclinada, con borde oscuro, y
    /// su luz saliendo de adentro. Sin pupila, sin blanco y sin brillos.
    /// </summary>
    void _eyeAt(V at, float r, V up, V forward)
    {
        var n = _normal(at);
        var m = _mixAt(at);
        V u = V.Normalize(up - n * V.Dot(up, n)), s = V.Normalize(forward - n * V.Dot(forward, n) - u * V.Dot(forward, u));
        (s, u) = (s * 0.995f - u * 0.09f, u * 0.995f + s * 0.09f);
        float ry = r * 0.68f;
        var seg = Reduced ? 8 : 20;
        V P(float a, float b, float l)
        {
            var q = at + s * a + u * b + n * r;
            var bulge = System.Math.Max(0, 1 - a * a / (r * r) - b * b / (ry * ry));
            return _slide(q, q - n * (r * 2)) + n * (r * (0.3f * System.MathF.Sqrt(bulge) + 0.03f + l));
        }
        void Patch(float ca, float cb, float rx, float rb, float l, V mid, V edge, bool glow)
        {
            var rings = Reduced ? 1 : 3;
            for (var q = 0; q < rings; q++)
                for (var k = 0; k < seg; k++)
                {
                    (V P, V N, V C) At(int ring, int kk)
                    {
                        float f = (float)ring / rings, w = kk * 2 * System.MathF.PI / seg, a = ca + rx * f * System.MathF.Cos(w), b = cb + rb * f * System.MathF.Sin(w) * (rx > r * 0.5f ? System.MathF.Pow(System.Math.Abs(System.MathF.Sin(w)) + 1e-6f, 0.4f) * (System.MathF.Sin(w) > 0 ? 0.82f : 1) : 1);
                        return (P(a, b, l), V.Normalize(n + (s * (a / r) + u * (b / ry)) * 0.75f), V.Lerp(mid, edge, f));
                    }
                    var (a0, b0, c0, d0) = (At(q, k), At(q, k + 1), At(q + 1, k), At(q + 1, k + 1));
                    _face3(a0.P, c0.P, d0.P, a0.N, c0.N, d0.N, a0.C, c0.C, d0.C, m, glow);
                    if (q > 0) _face3(a0.P, d0.P, b0.P, a0.N, d0.N, b0.N, a0.C, d0.C, b0.C, m, glow);
                }
        }
        V night = new(0.022f, 0.02f, 0.03f), iris = V.Lerp(new V((Glow.X + Glow.Y + Glow.Z) / 3), Glow, 0.8f);
        Patch(0, 0, r * 1.3f, ry * 1.3f, 0, night, V.Lerp(Coat, night, 0.75f), false);
        Patch(0, 0, r, ry, 0.05f, night, night, false);
        // Su color, más claro al centro; no usa la luz propia (se quemaba).
        Patch(r * 0.06f, 0, r * 0.72f, ry * 0.86f, 0.1f, iris * iris * 0.5f, iris * iris * 0.05f, false);
    }

    /// <summary>
    /// Una cinta apoyada en la piel: [at] da el punto de afuera y hacia dónde
    /// buscar la piel. Se afina en las puntas.
    /// </summary>
    void _ribbon(System.Func<float, (V From, V To)> at, float wide, V color, bool glow, int steps, bool closed = false)
    {
        if (Reduced) steps = System.Math.Max(4, steps / 3);
        var p = new V[steps + 1]; var n = new V[steps + 1];
        for (var i = 0; i <= steps; i++)
        {
            var (a, b) = at((float)i / steps);
            p[i] = _slide(a, b);
            n[i] = _normal(p[i]);
        }
        V[] l = new V[steps + 1], r = new V[steps + 1];
        for (var i = 0; i <= steps; i++)
        {
            V go = closed ? p[(i + 1) % steps] - p[(i + steps - 1) % steps] : p[System.Math.Min(i + 1, steps)] - p[System.Math.Max(i - 1, 0)];
            var t = (float)i / steps;
            var w = wide * (closed ? 1 : 0.12f + 0.88f * System.MathF.Pow(System.MathF.Sin(System.MathF.PI * System.Math.Clamp(t, 0.001f, 0.999f)), 0.6f));
            var side = V.Normalize(V.Cross(go, n[i])) * w;
            V Down(V q) => _slide(q + n[i] * (wide * 2), q - n[i] * 10) + n[i] * 0.9f;
            l[i] = Down(p[i] - side); r[i] = Down(p[i] + side);
            p[i] += n[i] * 1.5f;
        }
        // Donde la piel se une a otra parte el punto salta lejos: ese tramo, no.
        var usual = new float[steps];
        for (var i = 0; i < steps; i++) usual[i] = (p[i + 1] - p[i]).Length();
        var sorted = (float[])usual.Clone();
        System.Array.Sort(sorted);
        var far = sorted[steps / 2] * 2.2f + wide;
        for (var i = 0; i < steps; i++)
        {
            if (usual[i] > far || (l[i + 1] - l[i]).Length() > far * 1.4f || (r[i + 1] - r[i]).Length() > far * 1.4f || (l[i] - r[i]).Length() > wide * 5) continue;
            var m = _mixAt(p[i]); var m1 = m;
            _face3(l[i], p[i], p[i + 1], n[i], n[i], n[i + 1], color, color, color, m, glow);
            _face3(l[i], p[i + 1], l[i + 1], n[i], n[i + 1], n[i + 1], color, color, color, m, glow);
            _face3(p[i], r[i], r[i + 1], n[i], n[i], n[i + 1], color, color, color, m, glow);
            _face3(p[i], r[i + 1], p[i + 1], n[i], n[i + 1], n[i + 1], color, color, color, m1, glow);
        }
    }

    /// <summary>Un punto de luz pintado en la piel.</summary>
    void _star(V at, float r)
    {
        var n = _normal(at); var m = _mixAt(at);
        V u = V.Normalize(V.Cross(n, System.Math.Abs(n.Y) < 0.9f ? V.UnitY : V.UnitX)), s = V.Cross(n, u);
        for (var k = 0; k < 6; k++)
        {
            V Q(int i) { var a = i * System.MathF.PI / 3; return _slide(at + (u * System.MathF.Cos(a) + s * System.MathF.Sin(a)) * r + n * r, at + (u * System.MathF.Cos(a) + s * System.MathF.Sin(a)) * r - n * r) + n * 0.8f; }
            _face3(at + n * 1.6f, Q(k), Q(k + 1), n, n, n, Glow, Glow, Glow, m, true);
        }
    }

    /// <summary>La cara, las marcas y el adorno de cada especie.</summary>
    void _mystic()
    {
        var f = _face;
        if (f is null) return;
        float R = f.R;
        bool whale = _st == TitanArchetype.CloudWhale, ray = _st == TitanArchetype.SkyRay, stag = _st == TitanArchetype.ForestBearer, serpent = _st == TitanArchetype.MountainSerpent, mole = _st == TitanArchetype.Digger;
        V dark = V.Lerp(Coat, new V(0.05f, 0.03f, 0.06f), 0.75f);
        var bone = _mixAt(f.At + f.Up * R);

        foreach (var x in new[] { -1f, 1f })
        {
            var eye = whale ? _onFace(x, -0.06f, 0.62f) : ray ? _onFace(x, 0.28f, 0.75f) : _crab || _snail ? _onFace(EyeApart * x, EyeHigh, 0.78f) : _onFace(0.8f * x, 0.1f + 0.5f * EyeHigh, 0.62f);
            _eyeAt(eye, R * EyeSize * (whale ? 0.15f : ray ? 0.17f : 0.15f), f.Up, f.Out);
        }
        // La boca: una línea quieta.
        var land = !whale && !ray && !_crab && !_snail;
        if (land)
            foreach (var x in new[] { -1f, 1f })
                _ribbon(t =>
                {
                    V to = f.At + f.Out * (R * (_snoutTip + 0.12f * _snoutR - t * (_snoutTip - 0.25f))) - f.Up * (R * (0.42f + _snoutR * 0.62f - 0.1f * t + 0.16f * t * t));
                    return (to + f.Side * (x * R * 2), to);
                }, R * 0.03f, dark, false, 16);
        else
        {
            var low = f.At - f.Up * (whale ? 0.05f * R : 0.3f * R);
            _ribbon(t =>
            {
                var a = (t * 2 - 1) * (whale ? 1.12f : 0.85f);
                var d = V.Normalize(f.Side * System.MathF.Sin(a) + f.Out * System.MathF.Cos(a) + f.Up * (-0.3f - (whale ? 0.06f : 0.12f) * System.MathF.Pow(System.Math.Abs(t * 2 - 1), 2.2f)));
                return (low + d * R * 3.2f, low);
            }, R * (whale ? 0.022f : 0.03f), dark, false, 24);
        }
        // Nariz: dos huecos en la punta.
        if (land && !Reduced)
            foreach (var x in new[] { -1f, 1f })
            {
                V to = f.At + f.Out * (R * _snoutTip) - f.Up * (R * 0.42f);
                V O(float t) => to + (f.Out * 0.9f + f.Side * (x * (0.35f + 0.35f * t)) + f.Up * (0.35f - 0.25f * t)) * (R * 1.6f);
                _ribbon(t => (O(t), to), R * 0.05f, dark, false, 5);
            }

        // Marca de la frente: una gota entre dos lunas.
        V Brow(float a, float b) => _onFace(a, 0.72f + b, 0.72f - b * 0.8f);
        void Mark(System.Func<float, V> at, float w, int n = 14) => _ribbon(t => { var p = at(t); return (p + V.Normalize(p - f.At) * 6, f.At); }, R * w * 0.62f, Glow, true, n);
        switch (MarkKind)
        {
            case 0:
                Mark(t => Brow(0, -0.14f + 0.36f * t), 0.075f, 8);
                foreach (var x in new[] { -1f, 1f })
                    Mark(t => Brow(x * (0.13f + 0.2f * System.MathF.Sin(t * System.MathF.PI)), -0.12f + 0.42f * t), 0.032f);
                break;
            case 1:
                _star(Brow(0, 0.14f), R * 0.085f);
                foreach (var x in new[] { -1f, 1f }) _star(Brow(x * 0.2f, -0.02f), R * 0.06f);
                break;
            case 2:
                Mark(t => { float a = t * 9.5f, r = 0.03f + 0.2f * t; return Brow(r * System.MathF.Sin(a), 0.06f + r * System.MathF.Cos(a)); }, 0.032f, 30);
                break;
            case 3:
                _star(Brow(0, 0.06f), R * 0.09f);
                for (var i = 0; i < 7; i++)
                {
                    float a = (i - 3) * 0.62f, sx = System.MathF.Sin(a), cx = System.MathF.Cos(a);
                    Mark(t => Brow(sx * (0.15f + 0.14f * t), 0.06f + cx * (0.15f + 0.14f * t)), 0.03f, 4);
                }
                break;
            default:
                Mark(t => Brow(0, -0.16f + 0.5f * t), 0.03f, 10);
                for (var i = 0; i < 3; i++)
                    foreach (var x in new[] { -1f, 1f })
                    {
                        var y = -0.08f + 0.13f * i;
                        Mark(t => Brow(x * (0.03f + (0.2f - 0.045f * i) * t), y + 0.1f * t), 0.034f, 5);
                    }
                break;
        }

        if (whale) _whaleMarks(f);
        else if (ray) _rayMarks(f);
        _old(f, bone);

        // Luces que flotan alrededor de la cabeza, sin orden, como luciérnagas.
        if (whale || ray) return;
        var count = Reduced ? 0 : (int)_gene(11, 3, 7.9f);
        for (var i = 0; i < count; i++)
        {
            float a = i * 2.39996f + _gene(12, 0, 6), h = (i + 0.5f) / count;
            var d = V.Normalize(f.Side * System.MathF.Sin(a) + f.Out * (System.MathF.Cos(a) * 0.7f - 0.35f) + f.Up * (0.25f + 1.1f * h));
            _orb(f.At + d * (R * (1.55f + 0.55f * System.MathF.Abs(System.MathF.Sin(i * 4.1f)))), R * (0.02f + 0.022f * System.MathF.Abs(System.MathF.Cos(i * 2.7f))), bone);
        }
        if (_snail)
        {
            foreach (var x in new[] { -1f, 1f }) _orb(f.At + new V(x * 28.5f, R * 2.0f + 4, 12), 6.5f, bone);
        }
        if (stag) _crown(f, bone);
    }

    /// <summary>Una lucecita redonda.</summary>
    void _orb(V at, float r, in BoneMix m)
    {
        int rows = Reduced ? 2 : 5, n = Reduced ? 4 : 8;
        V D(int i, int k) { float a = i * System.MathF.PI / rows, b = k * 2 * System.MathF.PI / n; return new(System.MathF.Sin(a) * System.MathF.Cos(b), System.MathF.Cos(a), System.MathF.Sin(a) * System.MathF.Sin(b)); }
        V c = Glow * 0.7f;
        for (var i = 0; i < rows; i++)
            for (var k = 0; k < n; k++)
            {
                V a = D(i, k), b = D(i, k + 1), e = D(i + 1, k), g = D(i + 1, k + 1);
                if (i > 0) _face3(at + a * r, at + b * r, at + e * r, a, b, e, c, c, c, m, true);
                if (i < rows - 1) _face3(at + b * r, at + g * r, at + e * r, b, g, e, c, c, c, m, true);
            }
    }

    /// <summary>
    /// La cornamenta del que carga el bosque: ramas que se abren y se
    /// bifurcan por la misma regla (cada una da dos, más cortas y finas), con
    /// musgo en la base, brotes y luces en las puntas.
    /// </summary>
    void _crown(Face f, BoneMix bone)
    {
        float R = f.R;
        V wood = V.Lerp(N(_plate), Cream, 0.3f) * 0.85f, moss = N(_grass);
        void Branch(V a, V dir, float len, float r, int level, float seed)
        {
            // Dos tramos con curva hacia arriba.
            V bend = V.Normalize(dir + f.Up * 0.35f), mid = a + dir * (len * 0.5f), end = mid + bend * (len * 0.5f);
            _twig(a, mid, r, r * 0.82f, level == 0 ? V.Lerp(moss, wood, 0.35f) : wood, wood, bone);
            _twig(mid, end, r * 0.82f, r * 0.6f, wood, V.Lerp(wood, Cream, 0.3f), bone);
            if (level == (Reduced ? 1 : 3))
            {
                var pick = System.MathF.Sin(seed * 12.7f);
                if (pick > 0.55f) _orb(end + bend * (r * 1.5f), R * 0.032f, bone);
                else if (pick < -0.2f) _lock(end, -f.Up, f.Side, R * (0.35f - 0.3f * pick), R * 0.05f, moss * 0.8f, moss, bone);
                return;
            }
            V n = V.Normalize(V.Cross(bend, f.Out + f.Side * (0.4f * System.MathF.Sin(seed * 5.1f))));
            foreach (var k in new[] { -1f, 1f })
            {
                var open = 0.5f + 0.18f * System.MathF.Sin(seed * 3.3f + k);
                Branch(end - bend * (r * 0.3f), V.Normalize(bend + n * (k * open) + f.Out * (0.22f * System.MathF.Sin(seed * 7 + k * 2))), len * (0.72f + 0.08f * System.MathF.Sin(seed + k)), r * 0.6f, level + 1, seed * 1.7f + k * 0.9f + 1);
            }
        }
        foreach (var x in new[] { -1f, 1f })
            Branch(f.At + f.Up * (R * 0.55f) + f.Side * (x * R * 0.36f) - f.Out * (R * 0.25f), V.Normalize(f.Side * (x * 0.85f) + f.Up * 0.62f - f.Out * 0.3f), R * 1.7f, R * 0.2f, 0, _gene(13, 1, 4));
    }

    /// <summary>
    /// El color del lomo: prado viejo en el que carga el bosque, placas
    /// grandes en el caparazón, y en los demás el pelaje que se aclara. Sin
    /// azar por cara: nada de ladrillos.
    /// </summary>
    Vector3 _backTone(long r, long rings, long s, long segs, Vector3 at)
    {
        V p = N(at), plate = N(_plate), moss = N(_moss);
        var low = (float)r / rings;
        var patch = System.MathF.Sin(p.X * 0.045f + 1.6f * System.MathF.Sin(p.Z * 0.031f)) * System.MathF.Sin(p.Z * 0.04f + 1.1f * System.MathF.Sin(p.X * 0.027f));
        V c;
        if (_shellBack)
        {
            // Escudos de 4 anillos × 6 gajos, corridos en filas alternas.
            long row = r / 4, col = s + (row % 2 == 0 ? 0 : 3), one = row * 31 + D.DivInt(D.Mod(col, segs), 6) * 17;
            var edge = !Reduced && (r % 4 == 3 || D.Mod(col, 6) == 5);
            c = plate * (1.02f + 0.1f * System.MathF.Sin(one * 2.1f));
            if (edge) c = V.Lerp(c, N(_groove), 0.6f);
            c *= 1.08f - 0.22f * low;
        }
        else if (_st == TitanArchetype.ForestBearer) c = V.Lerp(moss, plate, Ease(0.6f, 1, low) * 0.7f);
        else if (_st == TitanArchetype.CloudWhale || _st == TitanArchetype.SkyRay) c = V.Lerp(V.Lerp(Coat, moss, 0.55f), Coat, Ease(0.45f, 0.95f, low));
        else c = V.Lerp(V.Lerp(plate, Coat, 0.35f), Coat, Ease(0.6f, 1, low));
        var green = Ease(0.95f, 0.35f, low + 0.35f * patch) * (Kind.Realm == TitanRealm.Cielo ? 0.35f : _st == TitanArchetype.Digger ? 0.25f : 0.8f);
        // Lomo de cerro viejo: el que cava lo lleva en barro seco, a manchas hondas.
        if (_st == TitanArchetype.Digger) c *= 0.72f + 0.16f * patch;
        return G(V.Lerp(c, moss, green) * (1 + 0.07f * patch));
    }

    /// <summary>Un tramo de rama.</summary>
    void _twig(V a, V b, float ra, float rb, V ca, V cb, in BoneMix m)
    {
        V d = V.Normalize(b - a), u = V.Normalize(V.Cross(d, System.Math.Abs(d.Z) < 0.9f ? V.UnitZ : V.UnitX)), s = V.Cross(d, u);
        var n = Reduced ? 3 : 6;
        V O(int k) { var w = k * 2 * System.MathF.PI / n; return u * System.MathF.Cos(w) + s * System.MathF.Sin(w); }
        for (var k = 0; k < n; k++)
        {
            V p = O(k), q = O(k + 1);
            _face3(a + p * ra, b + p * rb, b + q * rb, p, p, q, ca, cb, cb, m, false);
            _face3(a + p * ra, b + q * rb, a + q * ra, p, q, q, ca, cb, ca, m, false);
        }
    }

    /// <summary>Surcos de la garganta, constelación en el costado y luna en la cola.</summary>
    void _whaleMarks(Face f)
    {
        V c = N(_torso.C);
        float w = (float)_torso.X, h = (float)_torso.Down, l = (float)_torso.Z;
        for (var i = -3; i <= 3; i++)
        {
            var a = i * 0.24f;
            _ribbon(t => { V to = new(0, c.Y - 0.25f * h, l * (1.0f - 0.95f * t)); return (to + new V(System.MathF.Sin(a) * w * 2.4f, -System.MathF.Cos(a) * h * 2.4f, 0), to); }, h * 0.012f, V.Lerp(Under, Coat, 0.45f), false, 16);
        }
        foreach (var x in new[] { -1f, 1f })
        {
            // Una corriente de estrellas a lo largo del cuerpo.
            V Side(float z, float y) { V to = new(0, c.Y + y * h * 0.5f, z * l); return _slide(to + new V(x * w * 2.6f, y * h * 0.6f, 0), to); }
            var n = Reduced ? 7 : 22;
            for (var i = 0; i < n; i++)
            {
                var t = (float)i / (n - 1);
                _star(Side(0.5f - 1.75f * t, 0.12f + 0.16f * System.MathF.Sin(t * 7.5f) + 0.1f * System.MathF.Sin(i * 2.4f)), h * (0.022f + 0.024f * System.Math.Abs(System.MathF.Sin(i * 1.9f))));
            }
        }
    }

    /// <summary>La luz en la punta de la cola de la raya.</summary>
    void _rayMarks(Face f)
    {
        V c = N(_torso.C);
        // Dos hileras de lunares claros que siguen el ala.
        foreach (var x in new[] { -1f, 1f })
            for (var i = 0; i < (Reduced ? 3 : 9); i++)
            {
                var t = i / 8f;
                V at = new(x * (float)_torso.X * (0.35f + 0.5f * t), c.Y, (float)_torso.Z * (0.72f - 0.25f * t));
                _star(_slide(at + V.UnitY * 200, at), 5.5f - 3 * t);
            }
        V tail = N(_on(ColossusShape.TailJ, 0, 0, Kind.Dims.Tail)), back = V.Normalize(N(_axis(ColossusShape.TailJ, 2)));
        _orb(tail + back * 8, 10, BoneMix.One((int)ColossusShape.TailJ));
    }

    /// <summary>La cola de la ballena: dos lóbulos grandes, en corazón.</summary>
    void _tailBlades()
    {
        const int tj = (int)ColossusShape.TailJ;
        V c = N(_torso.C);
        float w = (float)_torso.X, h = (float)_torso.Down, l = (float)_torso.Z;
        foreach (var sd in new[] { -1f, 1f })
            _blade(t => (new V(sd * w * 1.0f * t, c.Y + h * (0.42f + 0.16f * t * t), -l * (1.66f + 0.24f * t * t)),
                V.UnitZ * (l * Along(t, (0, 0.12f), (0.35f, 0.17f), (0.8f, 0.09f), (1, 0.01f))), V.UnitY * Along(t, (0, h * 0.09f), (1, 2))), Coat, Under, tj);
    }
}
