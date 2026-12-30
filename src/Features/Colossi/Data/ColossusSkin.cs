#nullable disable
using V = System.Numerics.Vector3;
using Worldloom.Core.Skin;
namespace Worldloom.Features.Colossi.Data;

/// <summary>
/// El titán como una sola piel (`colosales.md` §12.6.7, misma técnica que las
/// criaturas): torso, cuello, cabeza, cola y patas se funden y cada punto
/// sigue a las articulaciones que tiene cerca. El lomo, lo que crece en él y
/// las aletas siguen como estaban.
/// </summary>
public partial class ColossusMesh
{
    /// <summary>Cuadros de la piel, de cerca y de lejos.</summary>
    public const int SkinQuads = 3450, SkinQuadsFar = 360;
    /// <summary>Casi plana: la misma piedra facetada del terreno.</summary>
    const float SkinSoftness = 0.45f;

    /// <summary>
    /// Mientras es true, lo que se arma no se dibuja: solo gasta el mismo azar
    /// que antes, para que el lomo quede donde siempre en cada semilla.
    /// </summary>
    bool _silent;

    void _quietly(System.Action build) { _silent = true; build(); _silent = false; }

    static V N(Vector3 v) => new((float)v.X, (float)v.Y, (float)v.Z);
    static Vector3 G(V v) => Vector3.Create(v.X, v.Y, v.Z);
    static float Ease(float a, float b, float x)
    {
        x = System.Math.Clamp((x - a) / (b - a), 0, 1);
        return x * x * (3 - 2 * x);
    }

    OneSkin _whole;

    void _oneSkin()
    {
        var skin = _whole = new OneSkin { Shade = 34 };
        V top = Coat, under = Under, moss = N(_grass);
        BoneMix Body(V p) => BoneMix.One((int)_jz(G(p), ColossusShape.Body));
        var low = N(_torso.C).Y;
        V Tone(V p, float t) => V.Lerp(top, under, Ease(low + 4, low - 26, p.Y));
        skin.Parts.Add(new TorsoPart { Mesh = this, Weights = Body, Paint = Tone, Blend = 30 });

        _shape(skin, Tone, Body);
        skin.Build(Reduced ? SkinQuadsFar : SkinQuads);

        // El lomo se camina: ahí la piel queda siempre por debajo del piso. En
        // el borde el tope se suelta de a poco, para el cuello y la cola.
        for (var i = 0; i < skin.Points.Count; i++)
        {
            var p = skin.Points[i];
            var out01 = (float)Kind.Radial(p.X, p.Z);
            if (out01 > Kind.Form.Walkable + 0.1 || Kind.ShellTop(p.X, p.Z) is not double floor) continue;
            var most = (float)floor - 3 + 60 * Ease((float)Kind.Form.Walkable + 0.02f, (float)Kind.Form.Walkable + 0.1f, out01);
            if (p.Y > most && p.Y < floor + 14) skin.Points[i] = p with { Y = most };
        }

        // Surcos de corteza: corren de arriba abajo por patas, cuello y flancos.
        var groove = new float[skin.Points.Count];
        for (var i = 0; i < groove.Length; i++)
        {
            V p = skin.Points[i], n = skin.Normals[i];
            var bend = 1.4f * System.MathF.Sin(p.Y * 0.045f + p.Z * 0.02f);
            var line = System.MathF.Pow(System.Math.Abs(System.MathF.Sin(p.X * 0.13f + bend) * 0.5f + System.MathF.Sin(p.Z * 0.15f - bend) * 0.5f), 0.7f);
            var on = Ease(0.75f, 0.3f, System.Math.Abs(n.Y));
            if (_face is not null) on *= Ease(0.9f, 1.7f, (p - _face.At).Length() / _face.R);
            groove[i] = (1 - Ease(0, 0.55f, line)) * on;
            if (!Reduced && p.Y > 24 && Kind.ShellTop(p.X, p.Z) is null or 0) skin.Points[i] = p - n * (3.2f * groove[i]);
        }

        // Musgo donde se junta el agua: lo que mira al cielo, a manchas.
        for (var i = 0; i < skin.Points.Count; i++)
        {
            V p = skin.Points[i];
            var patch = System.MathF.Sin(p.X * 0.061f + 1.7f * System.MathF.Sin(p.Z * 0.047f)) * System.MathF.Sin(p.Y * 0.052f + p.Z * 0.038f);
            // Los viejos del bosque lo llevan hasta en la nuca; en la cara, no.
            var on = Ease(0.4f, 0.85f, skin.Normals[i].Y) * Ease(-0.3f, 0.4f, patch) * (Kind.Fins ? 0.25f : 0.75f);
            if (_face is not null) on *= Ease(0.35f, -0.35f, V.Dot(p - _face.At, _face.Out) / _face.R);
            skin.Colors[i] = V.Lerp(_pattern(p, skin.Normals[i], skin.Colors[i]), moss * 0.75f, on) * (1 + 0.06f * patch) * (1 - 0.34f * groove[i]);
        }
        // La cuenca del ojo, oscura, que baja por la cara.
        if (_face is { } f && _st != TitanArchetype.CloudWhale && _st != TitanArchetype.SkyRay)
            foreach (var x in new[] { -1f, 1f })
            {
                var eye = _onFace(0.8f * x, 0.05f, 0.62f);
                for (var i = 0; i < skin.Points.Count; i++)
                {
                    var q = (skin.Points[i] - eye) / f.R;
                    float y = V.Dot(q, f.Up), z = V.Dot(q, f.Out);
                    var far = System.MathF.Sqrt((q - f.Up * (y < 0 ? y * 0.45f : 0)).LengthSquared());
                    skin.Colors[i] = V.Lerp(skin.Colors[i], skin.Colors[i] * 0.3f, Ease(0.42f, 0.12f, far));
                }
            }
        foreach (var (a, b, c) in skin.Triangles)
        {
            V pa = skin.Points[a], pb = skin.Points[b], pc = skin.Points[c];
            var flat = V.Cross(pb - pa, pc - pa);
            if (flat.LengthSquared() < 1e-6f) continue;
            flat = V.Normalize(flat);
            // Una cara, un tono: como el terreno.
            var col = (skin.Colors[a] + skin.Colors[b] + skin.Colors[c]) / 3;
            void Put(int i) => Arrays.Skinned(skin.Points[i], V.Normalize(V.Lerp(flat, skin.Normals[i], SkinSoftness)), V.Lerp(skin.Colors[i], col, 0.6f), skin.Mixes[i]);
            Put(a); Put(b); Put(c);
        }
        _mystic();
    }

    bool _crab => _st == TitanArchetype.IslandCrab;
    /// <summary>El caracol tiene cabeza y tentáculos propios: sin cuello, cola ni aletas de tortuga.</summary>
    bool _snail => _st == TitanArchetype.Conch;

    /// <summary>
    /// El cangrejo isla: cara redonda al frente, patas cortas y gorditas
    /// recogidas al costado y dos pinzas enormes como guantes.
    /// </summary>
    void _crabSkin(OneSkin skin)
    {
        double pl = Kind.Plaza, y = _crabWater + 4, w = Kind.ShellW;
        V shell = Coat, tip = V.Lerp(shell, Under, 0.75f);
        BoneMix Bone(float t) => BoneMix.One((int)ColossusShape.Body);
        var g = 0;
        void Cone(V a, V b, float ra, float rb, float blend, V from, V to, float wide = 1, V axis = default) =>
            skin.Parts.Add(new ConePart { A = a, B = b, Ra = ra, Rb = rb, Blend = blend, Weights = Bone, Paint = (_, t) => V.Lerp(from, to, t), Axis = axis == default ? V.UnitY : axis, Wide = wide, Group = g });
        V At(double x, double up, double z) => new((float)x, (float)(y + up), (float)z);
        // El reborde del caparazón y la cara.
        const float R = 40;
        V face = At(0, 8, _crabRz * 0.9);
        Cone(face - V.UnitZ * 40, face, R * 0.95f, R, 34, shell, shell, 1.35f, V.UnitX);
        Cone(face - V.UnitY * 14 + V.UnitZ * 4, face - V.UnitY * 14 + V.UnitZ * 12, R * 0.72f, R * 0.7f, 12, tip, tip, 1.35f, V.UnitX);
        _face = new(face, V.UnitX, V.UnitY, V.UnitZ, R);
        g++;
        foreach (var sd in new[] { -1f, 1f })
        {
            for (var k = 0; k < 3; k++)
            {
                double zf = 0.3 - 0.42 * k, z = _crabRz * zf, rx = _crabRx * 0.9 * System.Math.Sqrt(1 - zf * zf);
                V root = At(sd * (rx - 20), 0, z), knee = At(sd * (rx + 34), 16 - k * 3, z + 16 * zf), foot = At(sd * (rx + 62), -44, z + 40 * zf);
                Cone(root, knee, 21, 16, 18, shell, shell);
                Cone(knee, foot, 16, 9, 6, shell, tip);
                g++;
            }
            // Brazo corto y pinza grande, levantada como saludando.
            V shoulder = At(sd * w * pl * 1.15, 2, _crabRz * 0.72), elbow = At(sd * (w * pl * 1.5 + 22), 12, _crabRz * 0.95 + 18), hand = elbow + new V(-sd * 6, 34, 30);
            V open = V.Normalize(new V(-sd * 0.25f, 0.75f, 0.6f)), side = V.Normalize(V.Cross(open, new V(0, -0.6f, 0.75f))) * -sd;
            Cone(shoulder, elbow, 20, 16, 20, shell, shell);
            Cone(elbow, hand, 16, 20, 10, shell, shell);
            Cone(hand, hand + open * 26, 30, 32, 12, shell, shell, 0.7f, V.UnitZ);
            V palm = hand + open * 38;
            Cone(palm + side * 15, palm + open * 34 + side * 22, 20, 14, 8, shell, V.Lerp(shell, tip, 0.5f), 0.75f, V.UnitZ);
            Cone(palm + open * 34 + side * 22, palm + open * 60 + side * 6, 14, 7, 4, V.Lerp(shell, tip, 0.5f), Cream, 0.75f, V.UnitZ);
            Cone(palm - side * 18, palm + open * 26 - side * 23, 14, 11, 8, shell, V.Lerp(shell, tip, 0.5f), 0.75f, V.UnitZ);
            Cone(palm + open * 26 - side * 23, palm + open * 48 - side * 10, 11, 6, 4, V.Lerp(shell, tip, 0.5f), Cream, 0.75f, V.UnitZ);
            g++;
        }
    }

    /// <summary>
    /// El caracol de mar: pie ancho y blando alrededor de la isla, cabeza
    /// redonda y dos antenas con una luz en la punta.
    /// </summary>
    void _snailSkin(OneSkin skin)
    {
        double pl = Kind.Plaza, y = Kind.PlazaY - 20, front = Kind.ShellL * pl;
        V flesh = Coat, pale = Under;
        BoneMix Bone(float t) => BoneMix.One((int)ColossusShape.Body);
        void Cone(V a, V b, float ra, float rb, float blend, V from, V to, float wide = 1) =>
            skin.Parts.Add(new ConePart { A = a, B = b, Ra = ra, Rb = rb, Blend = blend, Weights = Bone, Paint = (_, t) => V.Lerp(from, to, t), Axis = V.UnitX, Wide = wide });
        V At(double x, double up, double z) => new((float)x, (float)(y + up), (float)z);
        const float R = 38;
        V face = At(0, 26, front + 48);
        // El cuello y la cola salen de abajo del caparazón, donde está el pie.
        float low = N(_torso.C).Y, rim = (float)Kind.ShellL;
        Cone(new V(0, low - 4, -rim * 0.8f), new V(0, low - 14, -rim - 80), 24, 7, 34, flesh, pale, 2.4f);
        Cone(new V(0, low, rim * 0.72f), new V(0, low + 22, rim * 1.02f), 34, 32, 34, flesh, flesh, 1.35f);
        Cone(new V(0, low + 22, rim * 1.02f), face, 32, 30, 24, flesh, flesh, 1.15f);
        Cone(face - V.UnitZ * 6, face + V.UnitZ * 2, R, R, 16, flesh, flesh, 1.08f);
        Cone(face + new V(0, -15, 14), face + new V(0, -15, 20), R * 0.6f, R * 0.56f, 10, pale, pale, 1.25f);
        foreach (var x in new[] { -1f, 1f })
        {
            Cone(face + new V(x * 15, R * 0.75f, -4), face + new V(x * 24, R * 1.5f, 0), 8, 6.5f, 8, flesh, flesh);
            Cone(face + new V(x * 24, R * 1.5f, 0), face + new V(x * 28, R * 2.0f, 10), 6.5f, 6, 4, flesh, pale);
        }
        _face = new(face, V.UnitX, V.UnitY, V.UnitZ, R);
    }

    /// <summary>
    /// Una hoja con volumen (aleta, cola de ballena, ala de raya): elipses a lo
    /// largo, cada una con su centro, su medio ancho y su medio grueso.
    /// </summary>
    void _blade(System.Func<float, (V At, V Wide, V Thick)> at, V top, V under, int joint)
    {
        int rows = Reduced ? 5 : 14, n = Reduced ? 6 : 14;
        var bone = BoneMix.One(joint);
        (V P, V N, V C) Point(int r, int k)
        {
            var (o, w, h) = at((float)r / rows);
            var a = k * 2 * System.MathF.PI / n;
            var (sin, cos) = System.MathF.SinCos(a);
            // Filo de adelante lleno y de atrás fino.
            var p = o + w * cos + h * (sin * (0.62f + 0.38f * cos));
            var normal = V.Normalize(w * (cos / System.Math.Max(w.LengthSquared(), 1e-3f)) + h * (sin / System.Math.Max(h.LengthSquared(), 1e-3f)));
            var up = V.Dot(normal, V.Normalize(h));
            return (p, normal, V.Lerp(under, top, Ease(-0.4f, 0.3f, up)) * (1 - 0.12f * (float)r / rows));
        }
        for (var r = 0; r < rows; r++)
            for (var k = 0; k < n; k++)
            {
                var a = Point(r, k); var b = Point(r, k + 1); var c = Point(r + 1, k); var d = Point(r + 1, k + 1);
                void Tri((V P, V N, V C) x, (V P, V N, V C) y, (V P, V N, V C) z)
                {
                    var f = V.Cross(y.P - x.P, z.P - x.P);
                    if (f.LengthSquared() < 1e-6f) return;
                    if (V.Dot(f, x.N + y.N + z.N) < 0) { f = -f; (y, z) = (z, y); }
                    f = V.Normalize(f);
                    var tone = (x.C + y.C + z.C) / 3;
                    foreach (var q in new[] { x, y, z }) Arrays.Skinned(q.P, V.Normalize(V.Lerp(f, q.N, SkinSoftness)), tone, bone);
                }
                Tri(a, b, c); Tri(b, d, c);
            }
    }

    /// <summary>El valor en [t] de una lista de estaciones, suave.</summary>
    static float Along(float t, params (float T, float V)[] s)
    {
        for (var i = 1; i < s.Length; i++)
            if (t <= s[i].T) return s[i - 1].V + (s[i].V - s[i - 1].V) * Ease(s[i - 1].T, s[i].T, t);
        return s[^1].V;
    }

    /// <summary>La paleta de la aleta: barrida hacia atrás, de borde redondo.</summary>
    void _paddle(Vector3 knee, Vector3 along, double len, double wide, int joint)
    {
        V k = N(knee), a = N(along), fwd = V.UnitZ, h = V.Normalize(V.Cross(a, fwd));
        if (h.Y < 0) h = -h;
        var w = (float)wide;
        _blade(t =>
        {
            var chord = Along(t, (0, 24), (0.4f, 56 * w), (0.75f, 48 * w), (0.93f, 26 * w), (1, 2));
            var sweep = -chord * 0.35f * t - 22 * w * t * t;
            return (k + a * ((float)len * (t * 1.03f - 0.03f)) + fwd * sweep, fwd * (chord * 0.5f), h * (Along(t, (0, 14), (0.35f, 8), (1, 1.5f))));
        }, Coat, Under, joint);
    }

    /// <summary>El ala de la raya: gruesa en el cuerpo, fina y curva en la punta.</summary>
    void _wingBlade(double sd)
    {
        double l = Kind.ShellL, w = Kind.ShellW, span = w * 1.15, y = _rimY - 6;
        _blade(t =>
        {
            float front = Along(t, (0, 0.95f), (0.35f, 0.72f), (0.75f, 0.12f), (1, -0.27f)), rear = Along(t, (0, -0.95f), (0.4f, -0.68f), (0.8f, -0.44f), (1, -0.3f));
            var mid = (front + rear) / 2;
            return (new V((float)(sd * (w * 0.4 + (w * 0.6 + span) * t)), (float)(y - 10 * t * t), (float)(l * mid)), V.UnitZ * (float)(l * (front - rear) / 2), V.UnitY * Along(t, (0, 15), (0.4f, 8), (1, 1.2f)));
        }, N(_plate), N(_belly), (int)ColossusShape.Body);
    }

    /// <summary>El torso de siempre, como volumen.</summary>
    sealed class TorsoPart : SkinPart
    {
        public ColossusMesh Mesh;
        public System.Func<V, BoneMix> Weights;
        public System.Func<V, float, V> Paint;
        public override float Distance(V p, out float t)
        {
            t = 0;
            var o = Mesh._torso;
            var d = p - N(o.C);
            V r = new((float)(o.X * System.Math.Max(0.05, Mesh.Kind.Form.WidthAt(p.Z))), (float)(d.Y > 0 ? o.Up : o.Down), (float)o.Z);
            V q = d / r;
            var k = q.Length();
            return k < 1e-4f ? -System.Math.Min(r.X, r.Y) : k * (k - 1) / (q / r).Length();
        }
        public override BoneMix Bones(V p, float t) => Weights(p);
        public override V Color(V p, float t) => Paint(p, t);
        V Half => new((float)Mesh._torso.X * 1.35f, (float)System.Math.Max(Mesh._torso.Up, Mesh._torso.Down), (float)Mesh._torso.Z);
        public override void Bounds(ref V min, ref V max) { min = V.Min(min, N(Mesh._torso.C) - Half); max = V.Max(max, N(Mesh._torso.C) + Half); }
        public override float Area { get { var h = Half / new V(1.35f, 1, 1); return 4.2f * (h.X * h.Y + h.X * h.Z + h.Y * h.Z); } }
    }

    /// <summary>La planta: un disco ancho y plano, como de elefante, justo en el suelo.</summary>
    sealed class SolePart : SkinPart
    {
        public V Foot, Tone;
        public int Joint;
        public float Wide = 34;
        const float High = 19, Round = 8;
        public override float Distance(V p, out float t)
        {
            var q = p - Foot;
            t = System.Math.Clamp(q.Y / High, 0, 1);
            var side = System.MathF.Sqrt(q.X * q.X + q.Z * q.Z) - (Wide - 5 * t) + Round;
            var tall = System.Math.Abs(q.Y - High / 2) - High / 2 + Round;
            return System.MathF.Sqrt(System.MathF.Pow(System.Math.Max(side, 0), 2) + System.MathF.Pow(System.Math.Max(tall, 0), 2)) + System.Math.Min(System.Math.Max(side, tall), 0) - Round;
        }
        public override BoneMix Bones(V p, float t) => BoneMix.One(Joint);
        public override V Color(V p, float t) => Tone;
        public override void Bounds(ref V min, ref V max) { min = V.Min(min, Foot - new V(35, 1, 35)); max = V.Max(max, Foot + new V(35, High, 35)); }
        public override float Area => 9000;
    }
}
