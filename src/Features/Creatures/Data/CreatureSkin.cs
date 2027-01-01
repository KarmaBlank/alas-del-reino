#nullable disable
using V = System.Numerics.Vector3;
using System.Collections.Generic;
using Worldloom.Core.Skin;
namespace Worldloom.Features.Creatures.Data;

/// <summary>
/// El cuerpo de una criatura como una sola piel (`criaturas.md` §4.6.1):
/// tronco, cuello, cabeza y nacimiento de las patas se funden. De la rodilla
/// al pie va un tubo continuo que nace dentro del muslo.
/// </summary>
public partial class CreatureMesh
{
    /// <summary>Cuadros de la piel, de cerca y de lejos.</summary>
    public const int SkinQuads = 900, SkinQuadsFar = 260;
    /// <summary>0: cada cara plana; 1: redondo del todo.</summary>
    public const float Softness = 0.55f;

    static V N(Vector3 v) => new((float)v.X, (float)v.Y, (float)v.Z);
    static Vector3 G(V v) => Vector3.Create(v.X, v.Y, v.Z);
    static float Smooth(float a, float b, float x)
    {
        x = System.Math.Clamp((x - a) / (b - a), 0, 1);
        return x * x * (3 - 2 * x);
    }

    TrunkPart _trunk;

    void _oneSkin(DartList<CreatureMeshRing> rings, DartList<JointDef> joints, long headJ, long n)
    {
        var skin = new OneSkin();
        var trunk = _trunk = new TrunkPart { Last = (int)n - 1, Paint = (s, up, a) => N(_skinV(s, up, a)) };
        double flat = CreatureBack.Flat(Genome.Species.Plan);
        double deep = 0;
        for (long i = 0; i < n; i++)
        {
            var axisUp = N(_local(i, 0, 1, 0) - _framePos(i));
            var axisSide = N(_local(i, 1, 0, 0) - _framePos(i));
            if (i > 0)
                foreach (var f in new[] { 0.25, 0.5, 0.75 })
                {
                    var mid = _profiledMid(i - 1, i, f, flat, n);
                    var up0 = N(_local(i - 1, 0, 1, 0) - _framePos(i - 1));
                    var side0 = N(_local(i - 1, 1, 0, 0) - _framePos(i - 1));
                    trunk.Add(N(mid.Center), V.Normalize(up0 + (axisUp - up0) * (float)f), V.Normalize(side0 + (axisSide - side0) * (float)f),
                        i - 1 + (float)f, _points(mid.Pts));
                }
            var ring = _bodyRing(i, Body.Spine.Radii[i], flat, (double)i / (n - 1));
            trunk.Add(N(ring.Center), V.Normalize(axisUp), V.Normalize(axisSide), i, _points(ring.Pts));
            deep = System.Math.Max(deep, Body.Spine.Radii[i]);
        }
        skin.Parts.Add(trunk);
        _headParts(skin, (int)headJ, deep);
        _legParts(skin, joints);
        _fitHead(skin);
        skin.Shade = (float)(deep * 0.8);
        if (_wool && !Reduced) skin.Puff = (p, _) => _curls(p, (float)deep);
        skin.Build(Reduced ? SkinQuadsFar : Body.Tails.Length > 6 ? SkinQuads * 2 / 3 : SkinQuads);
        _brush(skin, (float)deep);
        _furOnSkin(skin, (int)headJ, (float)deep, n);
        if (_grown) _leafMane(skin, n);
        foreach (var (a, b, c) in skin.Triangles) _face(skin, a, b, c);
    }

    void _face(OneSkin skin, int a, int b, int c)
    {
        V pa = skin.Points[a], pb = skin.Points[b], pc = skin.Points[c];
        var flat = V.Cross(pb - pa, pc - pa);
        if (flat.LengthSquared() < 1e-16f) return;
        flat = V.Normalize(flat);
        V Mix(int i) => V.Normalize(flat + (skin.Normals[i] - flat) * Softness);
        Main.Skinned(pa, Mix(a), skin.Colors[a], skin.Mixes[a]);
        Main.Skinned(pb, Mix(b), skin.Colors[b], skin.Mixes[b]);
        Main.Skinned(pc, Mix(c), skin.Colors[c], skin.Mixes[c]);
    }

    /// <summary>Los rulos: bultos redondos del tamaño de un puño, solo en el tronco.</summary>
    float _curls(V p, float deep)
    {
        var body = _trunk.Distance(p, out var t);
        var on = Smooth(0.6f, 1.4f, t) * (1 - Smooth(deep * 0.12f, deep * 0.3f, body));
        if (on <= 0) return 0;
        var q = p * (5.2f / deep);
        // Celdas: la distancia al centro más cercano de una grilla corrida.
        var near = 9f;
        V cell = new(System.MathF.Floor(q.X), System.MathF.Floor(q.Y), System.MathF.Floor(q.Z));
        for (var k = 0; k < 27; k++)
        {
            var g = cell + new V(k % 3 - 1, k / 3 % 3 - 1, k / 9 - 1);
            near = System.Math.Min(near, (g + new V(_dice(g, 1), _dice(g, 2), _dice(g, 3)) - q).LengthSquared());
        }
        return on * deep * 0.16f * (1 - System.Math.Min(1, near));
    }

    static float _dice(V p, int k)
    {
        var x = System.MathF.Sin(p.X * 12.99f + p.Y * 78.23f + p.Z * 37.72f + k * 19.19f) * 43758.55f;
        return x - System.MathF.Floor(x);
    }

    /// <summary>
    /// La mano del pincel: el lomo más hondo, el vientre más claro y manchas
    /// anchas y suaves de tono, para que no sea un color de balde.
    /// </summary>
    void _brush(OneSkin skin, float deep)
    {
        for (var i = 0; i < skin.Points.Count; i++)
        {
            var q = skin.Points[i] * (1.7f / deep);
            var w = System.MathF.Sin(q.X * 2.1f + 1.3f * System.MathF.Sin(q.Z * 1.7f)) * System.MathF.Sin(q.Y * 2.6f + q.Z * 1.1f);
            var up = skin.Normals[i].Y;
            if (_grown) skin.Colors[i] = _coatShade(skin.Colors[i], up);
            var tone = 1 + 0.07f * w - 0.13f * Smooth(0.35f, 1, up);
            // Más hondo es también más cálido; más claro, más frío.
            skin.Colors[i] *= new V(tone, tone * (1 - 0.03f * w), tone * (1 - 0.07f * w));
        }
    }

    /// <summary>
    /// Mechones: hojas de pelo que nacen de la piel y siguen su hueso. Rompen
    /// el contorno liso donde un animal tiene más pelo: cerdas del lomo
    /// (jabalí) y flequillo (uro).
    /// </summary>
    void _furOnSkin(OneSkin skin, int headJ, float deep, long n)
    {
        var sp = Genome.Species;
        if (Reduced || _wool || Body.Taloned || sp.Plan != BodyPlan.Quadruped) return;
        if (sp.Tusks) _bristles(deep, n);
        var r = (float)Body.HeadRadius;
        var bones = BoneMix.One(headJ);
        V head = N(_framePos(headJ)), hUp = V.Normalize(N(_local(headJ, 0, 1, 0)) - head), hSide = V.Normalize(N(_local(headJ, 1, 0, 0)) - head), hOut = V.Normalize(N(_local(headJ, 0, 0, 1)) - head);
        // Desde el centro de la cabeza hasta la piel, en esa dirección.
        void Lock(V dir, V flow, float len, float wide, V col)
        {
            dir = V.Normalize(dir);
            var p = head + dir * (r * 0.5f);
            for (var k = 0; k < 8; k++) p -= dir * (skin.Distance(p) * 0.9f);
            _tuft(p, V.Normalize(flow), dir, len, len * wide, col, 1.05f, bones);
        }
        foreach (var x in new[] { -1f, 1f })
        {
            if (Body.Hoofed && sp.Horns == HornStyle.Curved)
                for (var q = 0; q < 3; q++)
                    Lock(hUp + hSide * (x * (0.08f + 0.2f * q)) + hOut * (0.15f + 0.1f * q), hOut * 0.9f - hUp * 0.12f + hSide * (x * 0.2f * q), r * (0.75f - 0.1f * q), 0.27f, N(_mixC(_base, _dark, 0.25)));
        }
    }

    /// <summary>Las cerdas del lomo del jabalí: tres filas, más largas en la cruz.</summary>
    void _bristles(float deep, long n)
    {
        var col = N(_mixC(_base, _dark, 0.55));
        for (var q = 0; q * 0.11f < n - 2.2f; q++)
        {
            var t = 0.45f + q * 0.11f;
            var k = System.Math.Min((int)t, (int)n - 2);
            var f = t - k;
            var fit = Smooth(0.2f, 1.3f, t) * (1 - Smooth(n - 2.8f, n - 1.6f, t));
            foreach (var row in new[] { -1, 0, 1 })
            {
                V c = N(_framePos(k)) * (1 - f) + N(_framePos(k + 1)) * f;
                var probe = c + V.UnitY * (deep * 2) + V.UnitX * (row * deep * 0.16f);
                // Baja hasta la piel del tronco.
                for (var i = 0; i < 6; i++) probe.Y -= _trunk.Distance(probe, out _) * 0.95f;
                var die = _dice(new V(q, row, 0), 7);
                var len = deep * (0.16f + 0.4f * fit) * (0.7f + 0.6f * die) * (row == 0 ? 1.1f : 0.85f);
                _tuft(probe, V.Normalize(-V.UnitZ + V.UnitY * (0.35f + 0.6f * fit) + V.UnitX * (row * 0.18f)), V.Normalize(V.UnitY + V.UnitX * (row * 0.5f)), len, len * 0.22f, col, 0.8f, _trunk.BonesAt(probe));
            }
        }
    }

    /// <summary>
    /// Una pluma: se ensancha y termina redonda, con el cálamo en relieve y la
    /// punta que se dobla [droop] hacia el lado de [up].
    /// </summary>
    void _plume(Vector3 from, Vector3 way, Vector3 up, double length, double half, double droop, Vector3 near, Vector3 far, long joint)
    {
        V a = N(from), d = N(way), u = N(up);
        u = V.Normalize(u - d * V.Dot(u, d));
        var s = V.Cross(d, u);
        var steps = Reduced ? 3 : 7;
        float len = (float)length, w = (float)half;
        V[] last = null;
        for (var q = 0; q <= steps; q++)
        {
            var t = (float)q / steps;
            var c = a + d * (len * t) - u * (len * (float)droop * t * t);
            var wide = w * System.MathF.Pow(System.MathF.Sin(System.MathF.PI * (0.1f + 0.88f * System.MathF.Pow(t, 1.3f))), 0.7f);
            V[] now = [c - s * wide, c + u * (wide * 0.3f), c + s * wide];
            if (last != null)
                for (var h = 0; h < 2; h++)
                    foreach (var face in new[] { 1f, -1f })
                    {
                        // Barras de color, como en las plumas de verdad.
                        var col = _mixC(near, far, t) * ((q % 2 == 0 ? 0.9 : 1.05) * (face > 0 ? 1 : 0.82));
                        var o = G(u * face);
                        _triFacing(G(last[h]), G(last[h + 1]), G(now[h + 1]), col, col, col, joint, o);
                        _triFacing(G(last[h]), G(now[h + 1]), G(now[h]), col, col, col, joint, o);
                    }
            last = now;
        }
    }

    // Una hoja de pelo de tres caras: el lomo del mechón mira afuera.
    void _tuft(V at, V dir, V outward, float len, float half, V col, float tip, BoneMix m)
    {
        var side = V.Normalize(V.Cross(dir, outward));
        V root = at - outward * (half * 0.35f) - dir * (len * 0.12f), end = at + dir * len;
        V a = root - side * half, b = root + side * half, ridge = at + dir * (len * 0.3f) + outward * (half * 0.55f);
        void One(V x, V y, V z, V cz)
        {
            var n = V.Cross(y - x, z - x);
            if (n.LengthSquared() < 1e-18f) return;
            if (V.Dot(n, outward) < 0) { (x, y) = (y, x); n = -n; }
            n = V.Normalize(V.Normalize(n) + outward * 1.2f);
            Main.Skinned(x, n, x == ridge ? col * 1.03f : col, m); Main.Skinned(y, n, y == ridge ? col * 1.03f : col, m); Main.Skinned(z, n, cz, m);
        }
        One(a, ridge, end, col * tip);
        One(ridge, b, end, col * tip);
        One(a, b, ridge, col);
        // El revés, para verlo a contraluz.
        var under = V.Normalize(-outward + dir * 0.3f);
        var k = V.Dot(V.Cross(b - a, end - a), under) >= 0;
        Main.Skinned(a, under, col * 0.8f, m); Main.Skinned(k ? b : end, under, col * 0.8f, m); Main.Skinned(k ? end : b, under, col * 0.8f, m);
    }

    static List<V> _points(DartList<Vector3> pts)
    {
        var o = new List<V>();
        foreach (var p in pts) o.Add(N(p));
        return o;
    }

    void _headParts(OneSkin skin, int j, double deep)
    {
        var sp = Genome.Species;
        double r = Body.HeadRadius, s = Genome.Size;
        bool graze = Body.Hoofed, bird = Body.Taloned;
        var up = N(_local(j, 0, 1, 0) - _framePos(j));
        var side = N(_local(j, 1, 0, 0) - _framePos(j));
        var center = N(_framePos(j));
        var bones = BoneMix.One(j);
        var shrine = sp.Pattern == SkinPattern.ShrineMarks;
        V Face(V p, float t)
        {
            var d = p - center;
            var l = System.Math.Max(d.Length(), 1e-6f);
            var y = V.Dot(d, up) / l;
            var c = _skinV(0.02, y, 0);
            return N(shrine && y > 0.35 ? _mixC(c, _marks, 0.9) : c);
        }
        void Skull(ConePart c) { _skull.Add(c); skin.Parts.Add(c); }
        // Cráneo: dos bolas, la frente y la nuca.
        double wide = graze ? 0.74 : 0.92, tall = graze ? 0.8 : 0.86, longer = graze ? 0.95 : 1.0;
        Skull(new ConePart
        {
            A = N(_local(j, 0, r * 0.08, -r * (longer - tall) - r * 0.06)), B = N(_local(j, 0, r * 0.08, r * (longer - tall) + r * 0.06)),
            Ra = (float)(r * tall), Rb = (float)(r * tall), Axis = side, Wide = (float)(wide / tall),
            Blend = (float)(r * 0.7), Weights = _ => bones, Paint = Face,
        });
        if (bird) return;
        double tip = _muzzle(r);
        double rb = r * (sp.SnoutTip == SnoutTip.Disc ? 0.42 : graze ? 0.4 + 0.1 * _heavy : 0.4);
        Skull(new ConePart
        {
            A = N(_local(j, 0, -r * 0.08, r * 0.45)), B = N(_local(j, 0, -r * (graze ? 0.42 : 0.17), tip - rb)),
            Ra = (float)(r * (graze ? 0.68 : 0.6)), Rb = (float)rb, Axis = side, Wide = graze ? 0.9f : 1.05f,
            Blend = (float)(r * 0.45), Weights = _ => bones,
            Paint = (p, t) => graze ? N(_mixC(_skinV(0.0, V.Dot(p - center, up) / r + 0.3, 0), _white, 0.35 * t)) : Face(p, t),
        });
    }

    /// <summary>Hasta dónde llega el hocico, desde el centro de la cabeza.</summary>
    double _muzzle(double r)
    {
        var sp = Genome.Species;
        var s = Genome.Size;
        if (sp.SnoutTip == SnoutTip.Disc) return r * (sp.Tusks ? 1.8 : 1.5);
        return Body.Hoofed ? r + System.Math.Clamp(sp.Snout * s * 0.5, r * 0.6, r * 0.82) : r + System.Math.Clamp(sp.Snout * s * 0.4, r * 0.25, r * 0.62);
    }

    readonly List<ConePart> _skull = [];

    /// <summary>
    /// Al fundirse, la cabeza engorda y tapaba los ojos: se afina hasta que la
    /// piel pasa justo por donde el ojo se apoya.
    /// </summary>
    void _fitHead(OneSkin skin)
    {
        var j = Body.Joints.IndexWhere((JointDef q) => q.Kind == JointKind.Head);
        var on = CreatureBody.EyeSpot(Genome, Body.HeadRadius, 1.0).OnSkull;
        var at = N(_local(j, on.X, on.Y, on.Z));
        for (var pass = 0; pass < 6; pass++)
        {
            var over = -skin.Distance(at);
            foreach (var c in _skull) { c.Ra -= over * 0.8f; if (c == _skull[0]) c.Rb -= over * 0.8f; }
        }
    }

    /// <summary>
    /// El ojo (§4.6.2): sereno, de espíritu del bosque. Una almendra chica e
    /// inclinada, con borde oscuro, un solo color apagado y la pupila chica.
    /// Sin blanco y sin brillos. Parpadea con su articulación.
    /// </summary>
    void _eyeOn(Vector3 at, Vector3 normal, Vector3 gaze, double er, int j, int eye)
    {
        V n = V.Normalize(N(_local(j, normal.X, normal.Y, normal.Z) - _framePos(j)));
        V up = N(_local(j, 0, 1, 0) - _framePos(j));
        up = V.Normalize(up - n * V.Dot(up, n));
        // [front]: hacia el hocico; la punta de atrás queda más alta.
        V front = V.Cross(up, n), o = N(_local(j, at.X, at.Y, at.Z)), look = N(_local(j, gaze.X, gaze.Y, gaze.Z) - _framePos(j));
        look -= n * V.Dot(look, n);
        if (V.Dot(front, look) < 0) front = -front;
        bool calm = Body.Hoofed || Body.Taloned || Genome.Species.Ears != EarStyle.Pointed;
        float r = (float)er, slant = calm ? 0.16f : 0.3f, tall = calm ? 0.78f : 0.6f;
        (front, up) = (front * System.MathF.Cos(slant) - up * System.MathF.Sin(slant), up * System.MathF.Cos(slant) + front * System.MathF.Sin(slant));
        // La cabeza es redonda: lejos del centro, la piel baja.
        float round = (float)Body.HeadRadius * 1.05f;
        // Una almendra: anillos desde el centro; [lift] es lo que asoma y
        // [point], cuánto se afinan las puntas. El párpado de arriba, más bajo.
        void Lens(V c, float rx, float ry, float lift, float point, V mid, V edge, int bone)
        {
            int seg = Reduced ? 6 : 12, rows = Reduced ? 1 : 2;
            V P(int q, int k)
            {
                float f = (float)q / rows, a = 2 * System.MathF.PI * k / seg, sin = System.MathF.Sin(a);
                float y = ry * f * sin * System.MathF.Pow(System.Math.Abs(sin) + 1e-6f, point) * (sin > 0 && point > 0 ? 0.82f : 1);
                V flat = c - o + front * (rx * f * System.MathF.Cos(a)) + up * y;
                flat -= n * V.Dot(flat, n);
                return o + n * (V.Dot(c - o, n) + lift * (1 - f * f) - flat.LengthSquared() / (2 * round)) + flat;
            }
            var m = BoneMix.One(bone);
            for (var q = 0; q < rows; q++)
                for (var k = 0; k < seg; k++)
                {
                    float f0 = (float)q / rows, f1 = (float)(q + 1) / rows;
                    V a = P(q, k), b = P(q + 1, k), d = P(q + 1, k + 1), e = P(q, k + 1);
                    if (V.Dot(V.Cross(b - a, d - a), n) < 0) (b, d, e) = (d, b, P(q, k));
                    V ca = mid + (edge - mid) * f0, cb = mid + (edge - mid) * f1;
                    V Nn(V p) => V.Normalize(n + (p - c) / System.Math.Max(rx, 1e-6f) * 0.5f);
                    Main.Skinned(a, Nn(a), ca, m); Main.Skinned(b, Nn(b), cb, m); Main.Skinned(d, Nn(d), cb, m);
                    if (q == 0) continue;
                    V g = P(q, k + 1), h = P(q, k), far = P(q + 1, k + 1);
                    Main.Skinned(h, Nn(h), ca, m);
                    if (V.Dot(V.Cross(far - h, g - h), n) >= 0) { Main.Skinned(far, Nn(far), cb, m); Main.Skinned(g, Nn(g), ca, m); }
                    else { Main.Skinned(g, Nn(g), ca, m); Main.Skinned(far, Nn(far), cb, m); }
                }
        }
        V skin = N(_skinV(0.02, 0.8, 0.0)), night = new(0.03f, 0.022f, 0.03f);
        // Los de pezuña y las aves, ojo casi negro; los demás, su color, apagado.
        V hue = N(_eye);
        var grey = (hue.X + hue.Y + hue.Z) / 3;
        hue = V.Lerp(new V(grey), hue, 0.8f) * 0.85f;
        // Los de ojo oscuro que no son de pezuña, un ámbar apagado.
        hue = V.Lerp(new V(0.72f, 0.42f, 0.12f), hue, Smooth(0.15f, 0.4f, grey));
        V iris = calm ? V.Lerp(night, hue, 0.3f) : hue * 0.8f, deep = V.Lerp(iris, night, calm ? 0.55f : 0.35f);
        Lens(o + front * (r * 0.05f), r * 1.42f, r * tall * 1.42f, r * 0.12f, 0.45f, night, V.Lerp(skin, night, 0.72f), j);
        Lens(o + n * (r * 0.07f), r * 1.08f, r * tall * 1.08f, r * 0.16f, 0.3f, iris, deep, eye);
        var pupil = calm ? 0.5f : 0.42f;
        Lens(o + look * (r * 0.1f) + n * (r * 0.15f), r * pupil, r * pupil, r * 0.12f, 0, night, night, eye);
    }

    /// <summary>Una hoja ahuecada: atrás la piel, adentro clara, y se dobla desde la base.</summary>
    void _ear(Vector3 baseAt, Vector3 tipAt, Vector3 face, double half, int ear, int head, Vector3 inner, Vector3 outer, Vector3 tipCol)
    {
        V a = N(baseAt), b = N(tipAt), along = V.Normalize(b - a);
        a -= along * (float)(half * 0.35);
        var len = (b - a).Length();
        var look = V.Normalize(N(face) - along * V.Dot(N(face), along));
        var side = V.Cross(along, look);
        var steps = Reduced ? 2 : 5;
        V[] prev = null;
        var prevT = 0f;
        for (var q = 0; q <= steps; q++)
        {
            var t = (float)q / steps;
            var w = (float)(half * System.Math.Pow(System.Math.Sin(System.Math.PI * System.Math.Min(1, 0.24 + 0.76 * t)), 0.8));
            var c = a + along * (len * t) - look * (float)(half * 0.35 * System.Math.Sin(System.Math.PI * t));
            V[] now = [c - side * w + look * (w * 0.35f), c - look * (w * 0.55f), c + side * w + look * (w * 0.35f), c - look * (w * 0.1f)];
            if (prev != null)
            {
                Strip(prev[0], prev[1], now[0], now[1], -look - side * 0.6f, outer, prevT, t);
                Strip(prev[1], prev[2], now[1], now[2], -look + side * 0.6f, outer, prevT, t);
                Strip(prev[0], prev[3], now[0], now[3], look + side * 0.4f, inner, prevT, t);
                Strip(prev[3], prev[2], now[3], now[2], look - side * 0.4f, inner, prevT, t);
            }
            prev = now;
            prevT = t;
        }
        void Strip(V p0, V p1, V n0, V n1, V dir, Vector3 col, float t0, float t1)
        {
            V c0 = N(_mixC(col, tipCol, t0 * t0 * 0.7)), c1 = N(_mixC(col, tipCol, t1 * t1 * 0.7));
            BoneMix m0 = BoneMix.Two(ear, head, 0.7f * (1 - Smooth(0, 0.35f, t0))), m1 = BoneMix.Two(ear, head, 0.7f * (1 - Smooth(0, 0.35f, t1)));
            One(p0, p1, n1, c0, c0, c1, m0, m0, m1);
            One(p0, n1, n0, c0, c1, c1, m0, m1, m1);
            void One(V x, V y, V z, V cx, V cy, V cz, BoneMix mx, BoneMix my, BoneMix mz)
            {
                var n = V.Cross(y - x, z - x);
                if (n.LengthSquared() < 1e-18f) return;
                n = V.Normalize(n);
                if (V.Dot(n, dir) < 0) { n = -n; (y, z, cy, cz, my, mz) = (z, y, cz, cy, mz, my); }
                Main.Skinned(x, n, cx, mx); Main.Skinned(y, n, cy, my); Main.Skinned(z, n, cz, mz);
            }
        }
    }

    /// <summary>La cola: un tubo que nace de la grupa y se dobla parejo; la borla es el mismo tubo que engorda.</summary>
    void _softTail(long chain, DartList<long> ids, long n)
    {
        var sp = Genome.Species;
        var tail = Body.Tails[chain];
        List<(V At, float R, V Col, BoneMix Mix)> ring = [];
        var root = Body.Spine.Radii[n - 1];
        // Pasa por el centro de cada eslabón con una curva.
        List<V> at = [N(_local(n - 1, 0, root * 0.25, root * 0.5)), N(_framePos(n - 1))];
        List<int> bone = [(int)n - 1, (int)n - 1];
        List<float> rad = [(float)(root * (Body.Hoofed ? 0.24 : 0.42)), (float)(root * (Body.Hoofed ? 0.24 : 0.45))];
        for (long k = 0; k < ids.Length; k++) { at.Add(N(_framePos(ids[k]))); bone.Add((int)ids[k]); rad.Add((float)tail.Radii[k + 1]); }
        // Con muchas colas, cada una va con menos: se ven todas juntas.
        var many = Body.Tails.Length > 2;
        var steps = Reduced || Body.Tails.Length > 6 ? 1 : many ? 2 : 3;
        var total = (at.Count - 1) * steps;
        for (var q = 0; q <= total; q++)
        {
            var i = System.Math.Min(q / steps, at.Count - 2);
            var f = (float)(q - i * steps) / steps;
            V p0 = at[System.Math.Max(i - 1, 0)], p1 = at[i], p2 = at[i + 1], p3 = at[System.Math.Min(i + 2, at.Count - 1)];
            var p = 0.5f * (2 * p1 + (p2 - p0) * f + (2 * p0 - 5 * p1 + 4 * p2 - p3) * f * f + (3 * p1 - p0 - 3 * p2 + p3) * f * f * f);
            var t = (float)q / total;
            var r = rad[i] + (rad[i + 1] - rad[i]) * f;
            // Peluda: panzona al medio y en punta; la de borla, fina y con mechón.
            if (sp.TailTip == TailTip.Tuft) r = System.Math.Min(r, (float)(Genome.TailLength * 0.05)) + (float)(Genome.TailLength * 0.055) * Smooth(0.62f, 0.8f, t) * (1 - Smooth(0.86f, 1f, t));
            else if (!Body.Hoofed) r *= 1 + 0.55f * System.MathF.Sin(System.MathF.PI * System.Math.Min(1, System.MathF.Pow(t, 1.5f) * 1.05f));
            r *= 1 - 0.92f * Smooth(0.82f, 1f, t);
            Vector3 toward = sp.TailTip == TailTip.Tuft ? _mixC(_marks, _dark, 0.2) : Body.Hoofed ? _base : _mixC(_belly, _white, 0.2);
            var start = sp.TailTip == TailTip.Tuft ? 0.66f : 0.7f;
            var col = _mixC(_base, toward, Smooth(start, start + 0.12f, t));
            ring.Add((p, System.Math.Max(r, 1e-4f), N(col), BoneMix.Two(bone[i], bone[i + 1], f)));
        }
        _tube(ring, Reduced ? 5 : many ? 5 : 9);
    }

    void _legParts(OneSkin skin, DartList<JointDef> joints)
    {
        var sock = _mixC(_base, _dark, 0.35);
        double[] radii = Body.Spine.Radii;
        for (long lLoop = 0; lLoop < Body.Feet.Length; lLoop++)
        {
            long l = lLoop;
            var thigh = (int)joints.IndexWhere((JointDef d) => d.Kind == JointKind.Thigh && d.Chain == l);
            int shin = thigh + 1, cannon = thigh + 2;
            Vector3 hip = _framePos(thigh), knee = _framePos(shin), foot = Body.Feet[l].Planted;
            var three = Body.ThreeBone;
            double w = Genome.LegRadius * (three ? 1 + 0.6 * _heavy : 1);
            bool front = Body.Feet.Length == 4 && l < 2;
            double torso = radii[D.Clamp(D.Round(Body.LegAnchors[l]), 0L, radii.Length - 1)];
            double top = System.Math.Max(w * 1.25, System.Math.Min(w * (front ? 1.7 : 2.1), torso * (front ? 0.42 : 0.52)));
            double kneeR = w * (three ? 0.74 : 0.9);
            Vector3 upper = _wool ? _mixC(_marks, _base, 0.25) : _base;
            Vector3 lower = three ? (_wool ? _marks : Body.Taloned ? _base : _mixC(_base, sock, 0.5)) : _mixC(_base, sock, 0.6);
            V cu = N(upper), cl = N(lower), cs = N(sock), ck = N(_mixC(upper, lower, 0.4));
            BoneMix Bend(float t) => BoneMix.Two(thigh, shin, 0.5f * Smooth(0.72f, 1f, t));
            // El anca o la paleta: ancha contra el tronco, se afina a la rodilla.
            var root = _mixC(_legRoot(l, hip), hip, 0.55) + Vector3.Create(0.0, -top * 0.15, 0.0);
            var belly = _mixC(hip, knee, 0.5);
            skin.Parts.Add(new ConePart
            {
                Group = (int)l, A = N(root), B = N(belly), Ra = (float)top, Rb = (float)(top * 0.55 + kneeR * 0.5),
                Axis = V.UnitX, Wide = 0.8f, Blend = (float)(top * (1.0 - 0.45 * _heavy)), Weights = _ => BoneMix.One(thigh), Paint = (_, _) => cu,
            });
            skin.Parts.Add(new ConePart
            {
                Group = (int)l, A = N(belly), B = N(knee), Ra = (float)(top * 0.55 + kneeR * 0.5), Rb = (float)kneeR,
                Axis = V.UnitX, Wide = 0.88f, Blend = (float)(top * 0.6), Weights = Bend, Paint = (_, t) => cu + (ck - cu) * t,
            });
            // De la rodilla abajo, un tubo de una pieza que nace dentro del muslo.
            BoneMix AtKnee(float t) => BoneMix.Two(shin, thigh, 0.5f * (1 - Smooth(0, 0.3f, t)));
            List<(V, float, V, BoneMix)> tube = [];
            void Along(Vector3 a, Vector3 b, double ra, double rb, double bulge, V ca, V cb, System.Func<float, BoneMix> bones, bool first)
            {
                foreach (var t in first ? new[] { 0f, 0.15f, 0.4f, 0.75f, 1f } : new[] { 0.2f, 0.6f, 1f })
                {
                    var rad = ra + (rb - ra) * t + bulge * System.Math.Sin(System.Math.PI * System.Math.Min(1, t * 1.4));
                    tube.Add((N(_mixC(a, b, t)), (float)rad, ca + (cb - ca) * t, bones(t)));
                }
            }
            // Nace bien adentro del muslo: no se ve el corte al doblar.
            tube.Add((N(_mixC(knee, hip, 0.85)), (float)(kneeR * 0.6), ck, BoneMix.One(thigh)));
            if (three)
            {
                var hock = _framePos(cannon);
                Along(knee, hock, kneeR * 0.97, w * 0.42, w * 0.08, ck, cl,
                    t => t < 0.7f ? AtKnee(t) : BoneMix.Two(shin, cannon, 0.5f * Smooth(0.75f, 1, t)), true);
                if (!Body.Taloned)
                {
                    var fet = foot + Vector3.Create(0.0, w * 0.62, w * 0.05);
                    Along(hock, fet, w * 0.42, w * 0.37, -w * 0.09, cl, cs, t => BoneMix.Two(cannon, shin, 0.5f * (1 - Smooth(0, 0.3f, t))), false);
                    tube.Add((N(foot + Vector3.Create(0.0, w * 0.34, w * 0.08)), (float)(w * 0.4), cs, BoneMix.One(cannon)));
                }
            }
            else
            {
                Along(knee, foot + Vector3.Create(0.0, w * 0.35, 0.0), kneeR * 0.97, w * 0.62, w * 0.04, ck, cs, AtKnee, true);
            }
            _tube(tube, Reduced ? 5 : 7);
        }
    }

    /// <summary>El disco del cerdo: la punta chata del hocico, con dos narinas.</summary>
    void _snoutDisc(int j, double r, double tipZ)
    {
        var pink = _mixC(_belly, Vector3.Create(0.9, 0.55, 0.55), 0.4);
        double y = -r * 0.42;
        var m = BoneMix.One(j);
        V At(double x, double dy, double z) => N(_local(j, x, y + dy, z));
        _tube([(At(0, 0, tipZ - r * 0.3), (float)(r * 0.36), N(pink) * 0.85f, m), (At(0, 0, tipZ), (float)(r * 0.41), N(pink), m),
            (At(0, 0, tipZ + r * 0.05), (float)(r * 0.36), N(pink), m), (At(0, 0, tipZ + r * 0.055), 1e-4f, N(pink), m)], Reduced ? 6 : 12);
        if (Reduced) return;
        foreach (var x in new[] { -0.14, 0.14 })
            _tube([(At(x * r, 0, tipZ + r * 0.03), (float)(r * 0.08), N(_dark), m), (At(x * r, 0, tipZ + r * 0.07), (float)(r * 0.07), N(_dark), m), (At(x * r, 0, tipZ + r * 0.072), 1e-4f, N(_dark), m)], 6);
    }

    /// <summary>Un tubo continuo: cada anillo con su radio, color y huesos.</summary>
    void _tube(List<(V At, float R, V Col, BoneMix Mix)> rings, int sides)
    {
        var prev = new V[sides];
        var next = new V[sides];
        // Un mismo eje para todo el tubo: los anillos no se tuercen.
        var whole = V.Normalize(rings[^1].At - rings[0].At);
        var along = System.Math.Abs(whole.Z) < 0.8f ? V.UnitZ : V.UnitY;
        for (var q = 0; q < rings.Count; q++)
        {
            var dir = V.Normalize(rings[System.Math.Min(q + 1, rings.Count - 1)].At - rings[System.Math.Max(q - 1, 0)].At);
            var side = V.Normalize(V.Cross(dir, along) is var c && c.LengthSquared() > 1e-6f ? c : V.UnitX);
            var other = V.Cross(dir, side);
            for (var k = 0; k < sides; k++)
            {
                var a = (k + 0.5f) / sides * 2 * System.MathF.PI;
                next[k] = rings[q].At + (side * System.MathF.Cos(a) + other * System.MathF.Sin(a)) * rings[q].R;
            }
            if (q > 0)
                for (var k = 0; k < sides; k++)
                {
                    var k1 = (k + 1) % sides;
                    var (r0, r1) = (rings[q - 1], rings[q]);
                    Quad(prev[k], prev[k1], next[k1], next[k], r0, r1);
                }
            (prev, next) = (next, prev);
        }
        void Quad(V a, V b, V c, V d, (V At, float R, V Col, BoneMix Mix) r0, (V At, float R, V Col, BoneMix Mix) r1)
        {
            var mid = (a + b + c + d) / 4 - (r0.At + r1.At) / 2;
            var n = V.Cross(b - a, d - a);
            var flip = V.Dot(n, mid) < 0;
            if (n.LengthSquared() < 1e-18f) return;
            n = V.Normalize(flip ? -n : n);
            V Soft(V p, V at) => V.Normalize(n + (V.Normalize(p - at) - n) * Softness);
            void Put(V p, bool low) => Main.Skinned(p, Soft(p, low ? r0.At : r1.At), low ? r0.Col : r1.Col, low ? r0.Mix : r1.Mix);
            if (!flip) { Put(a, true); Put(b, true); Put(c, false); Put(a, true); Put(c, false); Put(d, false); }
            else { Put(a, true); Put(c, false); Put(b, true); Put(a, true); Put(d, false); Put(c, false); }
        }
    }

    /// <summary>
    /// Lo que va pegado al lomo (crin, escamas, hojas, aletas) se dobla con
    /// la piel que tiene debajo, no con un solo eslabón.
    /// </summary>
    void _followSkin(SkinnedArrays m, long n)
    {
        for (long v = 0; v < m.VertexCount; v++)
        {
            if (m._j[v] >= n || m.Mixes.ContainsKey(v)) continue;
            m.Mixes[v] = _trunk.BonesAt(new V((float)m._p[v * 3], (float)m._p[v * 3 + 1], (float)m._p[v * 3 + 2]));
        }
    }
}
