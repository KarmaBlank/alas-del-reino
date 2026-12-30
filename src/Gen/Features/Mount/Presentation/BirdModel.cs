// Traducido de features/mount/presentation/bird_model.dart.
#nullable disable
namespace Worldloom.Features.Mount.Presentation;


/// <summary>
/// Un ave mítica (`mount.md` §13.2) dibujada desde su genoma: plumas en
/// capas, facetadas, con color por vértice. Pocas mallas (una por parte
/// que se mueve), así que son pocas llamadas de dibujo.
///
/// Toda la animación sale del estado y de fórmulas: aleteo con la mano
/// retrasada al brazo, alas que el aire barre hacia atrás en picada,
/// alas plegadas de canto a los costados en el suelo, patas recogidas al
/// volar, cola que se abre e inclina, cabeza nivelada en vuelo; y en el
/// suelo respira, mira alrededor, se acicala y da pasitos.
///
/// Convención del motor: +Z adelante, +Y arriba, +X derecha.
/// </summary>
public partial class BirdModel
{
    public static readonly Vector3 _x = Vector3.Create(1.0, 0.0, 0.0);
    public static readonly Vector3 _y = Vector3.Create(0.0, 1.0, 0.0);
    public static readonly Vector3 _z = Vector3.Create(0.0, 0.0, 1.0);
    /// <summary>
    /// Cerca de la cámara (× tamaño del ave): por debajo de [tailHideNear]
    /// la cinta se recoge del todo; desde [tailHideFar], entera.
    /// </summary>
    public const double TailHideNear = 0.18;
    /// <summary>
    /// Cerca de la cámara (× tamaño del ave): por debajo de [tailHideNear]
    /// la cinta se recoge del todo; desde [tailHideFar], entera.
    /// </summary>
    public const double TailHideFar = 0.5;
    public readonly BirdGenome Genome;
    public Node Root;
    public Node _body;
    public Node _neck;
    public Node _head;
    public Node _tail;
    public double _headTop;
    public readonly DartList<Node> _arms = new DartList<Node>();
    public readonly DartList<Node> _hands = new DartList<Node>();
    public readonly DartList<Node> _legs = new DartList<Node>();
    public readonly DartList<DartList<Node>> _ribbons = new DartList<DartList<Node>>();
    public readonly DartList<Quaternion> _ribbonRest = new DartList<Quaternion>();
    public readonly DartRandom _random;
    /// <summary>0 en el suelo, 1 volando (suave).</summary>
    public double _air = 0.0;
    /// <summary>
    /// Altura sobre el suelo (u), si el mundo la da: bajando cerca del
    /// suelo las patas se estiran antes de tocar.
    /// </summary>
    public double? Altitude;
    /// <summary>1 recogidas hacia atrás, 0 abajo.</summary>
    public double _legTuck = 0.0;
    /// <summary>Balanceo de las patas por la inercia (resorte amortiguado).</summary>
    public readonly WingSpring _legSway = new WingSpring(stiffness: 60.0, damping: 0.5);
    public double _clock = 0.0;
    /// <summary>El aire barre las alas hacia atrás en picada (`mount.md` §4).</summary>
    public readonly WingSpring _sweep = new WingSpring(stiffness: 40.0, damping: 0.55);
    // Gestos en el suelo: a dónde quiere mirar la cabeza y cuánto falta.
    public double _gestureLeft = 1.5;
    public Gesture _gesture = Gesture.Idle;
    public double _headYaw = 0.0;
    public double _headPitch = 0.0;
    public double _wantYaw = 0.0;
    public double _wantPitch = 0.0;
    /// <summary>
    /// Dónde está la cámara (en el mundo), o null. Con la cámara pegada a
    /// la cola (girando en 3.ª persona), las cintas y la cola se recogen
    /// hacia su base con fundido, en vez de cruzar la pantalla como barras
    /// de colores (`mount.md` §14.3).
    /// </summary>
    public Vector3 Camera;
    /// <summary>0..1 por cinta y para la cola: 1 enteras, 0 recogidas.</summary>
    public readonly DartList<double> _ribbonFade = new DartList<double>();
    public double _tailFade = 1.0;
    // De trabajo (sin reservas por cuadro).
    public readonly Vector3 _a = new Vector3(default(Vector3.CtorZero));
    // De trabajo (sin reservas por cuadro).
    public readonly Vector3 _b = new Vector3(default(Vector3.CtorZero));

    public BirdModel(BirdGenome genome)
    {
        this.Genome = genome;
        this._random = new DartRandom(genome.Seed);
        var mesh = new BirdMesh(Genome);
        var body = new PhysicallyBasedMaterial();
        body.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        body.VertexColorWeight = 1.0;
        // Un poco de luz propia: con solo PBR, a contraluz se veía gris.
        body.EmissiveFactor = Vector4.Create(0.03, 0.028, 0.025, 1.0);
        body.RoughnessFactor = 0.8;
        var tip = Genome.Tint(Genome.Palette.Tip);
        var glow = new PhysicallyBasedMaterial();
        glow.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        glow.VertexColorWeight = 1.0;
        glow.EmissiveFactor = Vector4.Create(tip.X * 0.55, tip.Y * 0.55, tip.Z * 0.55, 1.0);
        glow.RoughnessFactor = 0.6;
        // Cada parte es una articulación (un nodo sin malla que la animación
        // mueve como siempre); todas las partes van en una sola malla con
        // skinning, más otra para lo que brilla: 2 dibujos por pase en vez
        // de ~26 (`rendimiento.md` §4.5).
        DartList<(Node, BirdPart)> parts = new DartList<(Node, BirdPart)>();
        Node partNode(string name, BirdPart part)
        {
            var node = new Node(name: name);
            node.Position = part.Pivot;
            node.Rotation = part.Rest;
            parts.Add((node, part));
            return node;
        }
        _body = partNode("bird-body", mesh.Body);
        _neck = partNode("bird-neck", mesh.Neck);
        var o1_ = partNode("bird-head", mesh.Head);
        o1_.Position = mesh.HeadPivot;
        _head = o1_;
        _headTop = System.Math.Max(mesh.Head.Main.MaxY, mesh.Head.Glow.MaxY);
        _neck.Add(_head);
        _tail = partNode("bird-tail", mesh.Tail);
        // Cintas y llamas de la cola: cadenas de tramos (§14.3).
        foreach (var chain in mesh.Ribbons)
        {
            var parent = _tail;
            DartList<Node> nodes = new DartList<Node>();
            foreach (var part in chain)
            {
                var node = partNode("bird-ribbon", part);
                parent.Add(node);
                parent = node;
                nodes.Add(node);
                _ribbonRest.Add(part.Rest);
            }
            _ribbons.Add(nodes);
        }
        for (long i = 0; i < 2; i++)
        {
            var arm = partNode("bird-arm", mesh.Arms[i]);
            var hand = partNode("bird-hand", mesh.Hands[i]);
            arm.Add(hand);
            _arms.Add(arm);
            _hands.Add(hand);
            _legs.Add(partNode("bird-leg", mesh.Legs[i]));
        }
        var o2_ = new Node(name: "bird");
        o2_.Add(_body);
        o2_.Add(_neck);
        o2_.Add(_tail);
        Root = o2_;
        foreach (var n in D.Build(new DartList<Node>(), l3_ =>
        {
            l3_.AddAll(_arms);
            l3_.AddAll(_legs);
        }))
        {
            Root.Add(n);
        }
        // Reposo: cada articulación respecto de la raíz (todavía sin padre).
        var skin = new Skin();
        foreach (var it4_ in parts)
        {
            var node = it4_.Item1;
            var rest = node.GlobalTransform.Clone();
            skin.Joints.Add(node);
            skin.InverseBindMatrices.Add(Matrix4.Inverted(rest));
        }
        // El cuerpo da sombra; el brillo no (como antes).
        foreach (var it5_ in DartList<(bool, PhysicallyBasedMaterial, ShadowCastingMode)>.Of(new (bool, PhysicallyBasedMaterial, ShadowCastingMode)[]
        {
            (false, body, ShadowCastingMode.On),
            (true, glow, ShadowCastingMode.Off),
        }))
        {
            bool glowing = it5_.Item1;
            var material = it5_.Item2;
            var shadow = it5_.Item3;
            var geometry = _skinned(parts, skin, glowing);
            if (geometry is null)
            {
                continue;
            }
            Root.Add(D.Also(new Node(name: glowing ? "bird-glow" : "bird-skin"), o6_ =>
            {
                o6_.Mesh = new Mesh(geometry, material);
                o6_.Skin = skin;
                o6_.ShadowCastingMode = shadow;
            }));
        }
    }

    /// <summary>
    /// Las partes ([glowing]: lo que brilla) en una malla con skinning: los
    /// vértices pasan al marco de la raíz (el reposo de su articulación) y
    /// cada uno va entero a la suya. Intercalados como los quiere
    /// `SkinnedGeometry` (26 floats: posición, normal, uv, uv1, color,
    /// tangente, articulaciones, pesos).
    /// </summary>
    public static SkinnedGeometry _skinned(DartList<(Node, BirdPart)> parts, Skin skin, bool glowing)
    {
        long count = 0;
        foreach (var it7_ in parts)
        {
            var part = it7_.Item2;
            count += D.DivInt((glowing ? part.Glow : part.Main).Positions.Length, 3);
        }
        if (count == 0)
        {
            return null;
        }
        float[] @out = new float[count * 26];
        DartList<long> idx = new DartList<long>();
        long @base = 0;
        for (long j = 0; j < parts.Length; j++)
        {
            MeshArrays arrays = glowing ? parts[j].Item2.Glow : parts[j].Item2.Main;
            float[] pos = arrays.Positions;
            float[] nor = arrays.Normals;
            float[] col = arrays.Colors;
            long n = D.DivInt(pos.Length, 3);
            if (n == 0)
            {
                continue;
            }
            var rest = Matrix4.Inverted(skin.InverseBindMatrices[j]);
            var normal = rest.GetNormalMatrix();
            var v = new Vector3(default(Vector3.CtorZero));
            for (long k = 0; k < n; k++)
            {
                long o = (@base + k) * 26;
                v.SetValues((double)pos[k * 3], (double)pos[k * 3 + 1], (double)pos[k * 3 + 2]);
                rest.Transform3(v);
                @out[o] = (float)(v.X);
                @out[o + 1] = (float)(v.Y);
                @out[o + 2] = (float)(v.Z);
                v.SetValues((double)nor[k * 3], (double)nor[k * 3 + 1], (double)nor[k * 3 + 2]);
                normal.Transform(v);
                v.Normalize();
                @out[o + 3] = (float)(v.X);
                @out[o + 4] = (float)(v.Y);
                @out[o + 5] = (float)(v.Z);
                @out[o + 10] = (float)((double)col[k * 4]);
                @out[o + 11] = (float)((double)col[k * 4 + 1]);
                @out[o + 12] = (float)((double)col[k * 4 + 2]);
                @out[o + 13] = (float)((double)col[k * 4 + 3]);
                @out[o + 14] = (float)(1.0);
                // tangente cualquiera (sin mapas de normales)
                @out[o + 17] = (float)(1.0);
                @out[o + 18] = (float)((double)j);
                @out[o + 22] = (float)(1.0);
                // un solo peso
            }
            foreach (long i in arrays.Indices)
            {
                idx.Add(@base + i);
            }
            @base += n;
        }
        var o8_ = new SkinnedGeometry();
        o8_.UploadVertexData(@out, count, (count < 65536) ? (System.Array)(DartTyped.Uint16ListFromList(idx)) : (System.Array)(DartTyped.Uint32ListFromList(idx)), indexType: (count < 65536) ? IndexType.Int16 : IndexType.Int32);
        return o8_;
    }

    /// <summary>
    /// Lo más alto de la cabeza (con la cresta), en el mundo: en primera
    /// persona montado, los ojos van por encima (`mount.md`).
    /// </summary>
    public Vector3 HeadTop(Vector3 up)
    {
        var m = _head.GlobalTransform;
        double scale = m.GetColumn(1L).Xyz.Length;
        return m.GetTranslation() + (up * (_headTop * scale));
    }

    public void Update(BirdState bird, double dt)
    {
        var s = bird.Body;
        _clock += dt;
        bool grounded = s.IsGrounded;
        _air += ((grounded ? 0.0 : 1.0) - _air) * (1L - System.Math.Exp((-6L) * dt));
        _place(s, grounded);
        // Barrido: la presión del aire (∝ v²) empuja las alas hacia atrás, más
        // si va de picada; al salir, el resorte las vuelve a abrir.
        double v = System.Math.Abs(s.Speed);
        double pressure = D.Clamp((double)((v * v) / (22L * 22L)), 0.0, 1.0);
        double dive = D.Clamp((double)((-s.PitchAngle) / 1.1), 0.0, 1.0);
        _sweep.Step(1.0 * pressure * (0.25 + 0.75 * dive) * _air, dt);
        double sweep = _sweep.Value;
        double fold = 1L - _air;
        // Aleteo: amplitud según el empuje; ondulación suave al planear.
        double strength = D.Clamp((double)(s.Lift / 3.5), 0.0, 1.0);
        double amp = (0.1 + 0.75 * strength) * (1L - sweep * 0.7) * _air;
        double inner = System.Math.Sin(s.WingPhase) * amp + 0.08 * _air;
        double outer = System.Math.Sin(s.WingPhase - 0.8) * amp * 0.9 - 0.04 * _air;
        for (long i = 0; i < 2; i++)
        {
            double side = (i == 0) ? -1.0 : 1.0;
            // Plegada: el ala gira hacia atrás y queda de canto a los costados,
            // con las plumas hacia abajo y atrás.
            double back = sweep + fold * 1.4;
            _arms[i].Rotation = Quaternion.AxisAngle(_y, side * back) * Quaternion.AxisAngle(_x, (-1.3) * fold) * Quaternion.AxisAngle(_z, side * (inner - fold * 0.1));
            _hands[i].Rotation = Quaternion.AxisAngle(_y, side * (0.45 * sweep + fold * 0.2)) * Quaternion.AxisAngle(_z, side * outer);
            // Plegada, la mano se recoge contra el brazo (si no, las primarias
            // quedaban como un palo largo hasta el suelo).
            _hands[i].Scale = Vector3.Create(1L - 0.6 * fold, 1.0, 1L - 0.4 * fold);
        }
        // Respira (más lento y hondo en el suelo).
        double breath = System.Math.Sin(_clock * (grounded ? 1.6 : 3.2));
        _body.Scale = Vector3.Create(1.0, 1L + 0.02 * breath, 1.0);
        // Patas (`criaturas.md` §4.3.3): abajo en el suelo, con pasitos; al
        // despegar se recogen hacia atrás (~0,3 s) y en vuelo quedan quietas,
        // con un balanceo de pocos grados por la inercia del aleteo y del
        // alabeo. Bajando cerca del suelo se estiran hacia él antes de tocar.
        bool stepping = grounded && ((_gesture == Gesture.Step) || System.Math.Abs(s.Speed) > 0.2);
        double stride = stepping ? System.Math.Sin(_clock * 8L) * 0.3 : 0.0;
        double? alt = Altitude;
        double sink = System.Math.Max(0.0, -s.Velocity.Dot(s.Up));
        bool reach = (!grounded) && (alt is not null) && alt.Value < 0.6 + sink * 0.4;
        double tuckWant = (grounded || reach) ? 0.0 : 1.0;
        _legTuck += (tuckWant - _legTuck) * (1L - System.Math.Exp((-10L) * dt));
        _legSway.Step(D.Clamp((double)(s.Lift / 3.5), 0.0, 1.0) * 0.5 + s.Bank * 0.3, dt);
        double sway = D.Clamp((double)(_legSway.Value * 0.06 * _air), -0.04, 0.04);
        for (long i = 0; i < 2; i++)
        {
            double swing = (i == 0) ? stride : -stride;
            _legs[i].Rotation = Quaternion.AxisAngle(_x, 1.3 * _legTuck + (reach ? (double)(0.2) : (double)(0L)) * _air + swing + sway);
        }
        // Cola: se abre al subir o frenar, se inclina con el alabeo.
        double spread = 1L + 0.25 * ((s.Climb > 0L) ? 1L : 0L) * _air;
        _tail.Scale = Vector3.Create(spread, 1.0, 1.0);
        _tail.Rotation = Quaternion.AxisAngle(_z, (-s.Bank) * 0.4) * Quaternion.AxisAngle(_x, (-0.1) + 0.15 * breath * (1L - _air) + s.PitchAngle * 0.25);
        _animateRibbons(s, v);
        _keepTailFromCamera(dt, spread);
        _animateHead(s, grounded, dt);
    }

    public void _keepTailFromCamera(double dt, double spread)
    {
        var cam = Camera;
        if (cam is null)
        {
            return;
        }
        double k = Genome.Size;
        double follow = 1L - System.Math.Exp((-12L) * dt);
        double fadeFor(double d)
        {
            return D.Clamp((double)(((d / k) - TailHideNear) / (TailHideFar - TailHideNear)), 0.0, 1.0);
        }
        // La base de la cola (de este cuadro de la pose anterior: basta).
        _at(_tail, _a);
        double tailTarget = fadeFor(_a.DistanceTo(cam));
        while (_ribbonFade.Length < _ribbons.Length)
        {
            _ribbonFade.Add(1.0);
        }
        for (long j = 0; j < _ribbons.Length; j++)
        {
            var chain = _ribbons[j];
            // Lo más cerca de la cámara de la cinta: el tramo de su base a la
            // punta.
            _at(((Node)(object)chain.First), _a);
            _at(((Node)(object)chain.Last), _b);
            double target = fadeFor(_segmentDistance(cam, _a, _b));
            tailTarget = System.Math.Min(tailTarget, 0.4 + 0.6 * target);
            double f = _ribbonFade[j] += (target - _ribbonFade[j]) * follow;
            var first = ((Node)(object)chain.First);
            // Con skinning el nodo escondido no esconde la malla: la cinta se
            // achica hasta casi nada.
            first.Scale = Vector3.All((f > 0.02) ? f : 1e-4);
        }
        // La cola se acorta (no desaparece): hasta un 40 % de su largo.
        _tailFade += (tailTarget - _tailFade) * follow;
        double len = 0.4 + 0.6 * _tailFade;
        _tail.Scale = Vector3.Create(spread * len, len, len);
    }

    public static void _at(Node n, Vector3 @out)
    {
        var m = n.GlobalTransform;
        @out.SetValues(m[12L], m[13L], m[14L]);
    }

    /// <summary>Distancia de [p] al tramo [a]–[b].</summary>
    public static double _segmentDistance(Vector3 p, Vector3 a, Vector3 b)
    {
        double abx = b.X - a.X;
        double aby = b.Y - a.Y;
        double abz = b.Z - a.Z;
        double apx = p.X - a.X;
        double apy = p.Y - a.Y;
        double apz = p.Z - a.Z;
        double len2 = abx * abx + aby * aby + abz * abz;
        double t = (len2 < 1e-12) ? 0.0 : D.Clamp((double)((apx * abx + apy * aby + apz * abz) / len2), 0.0, 1.0);
        double dx = apx - abx * t;
        double dy = apy - aby * t;
        double dz = apz - abz * t;
        return System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }

    /// <summary>
    /// Las cintas ondean (`mount.md` §14.3): una onda de la base a la punta,
    /// más fuerte y rápida cuanto más rápido vuela; al subir se arquean
    /// hacia abajo y al bajar hacia arriba; al girar se abren hacia afuera.
    /// En el suelo apenas se mecen y caen un poco.
    /// </summary>
    public void _animateRibbons(FlightState s, double speed)
    {
        if (_ribbons.IsEmpty)
        {
            return;
        }
        double fast = D.Clamp((double)(speed / 15L), 0.0, 1.0) * _air;
        double freq = 1.6 + 4.5 * fast;
        double amp = 0.05 + 0.2 * fast;
        double ground = 1L - _air;
        long r = 0;
        for (long j = 0; j < _ribbons.Length; j++)
        {
            var chain = _ribbons[j];
            for (long k = 0; k < chain.Length; k++)
            {
                double phase = _clock * freq - k * 0.9 - j * 1.7;
                double grow = 0.6 + ((0.4 * k) / (chain.Length - 1));
                double pitch = amp * grow * System.Math.Sin(phase) - s.PitchAngle * 0.12 * _air + ground * ((k == 0) ? -0.18 : 0.04);
                double yaw = amp * 0.5 * grow * System.Math.Cos(phase * 0.8 + j) + s.Bank * 0.12 * _air;
                chain[k].Rotation = _ribbonRest[r++] * Quaternion.AxisAngle(_y, yaw) * Quaternion.AxisAngle(_x, pitch);
            }
        }
    }

    /// <summary>
    /// Cuánto se ve (0–1): lejísimos, al irse a descansar o al volver, termina de
    /// achicarse o de crecer.
    /// </summary>
    public double Shown = 1.0;

    public void _place(FlightState s, bool grounded)
    {
        var up = s.Up;
        var right = s.Right;
        double pitch = grounded ? 0.0 : s.PitchAngle;
        double cp = System.Math.Cos(pitch);
        double sp = System.Math.Sin(pitch);
        var fwd = (s.Forward * cp) + (up * sp);
        var pitchedUp = (up * cp) - (s.Forward * sp);
        double cb = System.Math.Cos(s.Bank);
        double sb = System.Math.Sin(s.Bank);
        double k = Genome.Size * System.Math.Max(0.001, Shown);
        var r = ((right * cb) - (pitchedUp * sb)) * k;
        var u = ((pitchedUp * cb) + (right * sb)) * k;
        var f = fwd * k;
        // Un saltito al dar pasos.
        double hop = (grounded && (_gesture == Gesture.Step)) ? System.Math.Abs(System.Math.Sin(_clock * 8L)) * 0.03 * k : 0.0;
        var p = s.Position + (up * hop);
        Root.LocalTransform = Matrix4.Create(r.X, r.Y, r.Z, 0.0, u.X, u.Y, u.Z, 0.0, f.X, f.Y, f.Z, 0.0, p.X, p.Y, p.Z, 1.0);
    }

    public void _animateHead(FlightState s, bool grounded, double dt)
    {
        if (grounded)
        {
            _gestureLeft -= dt;
            if (_gestureLeft <= 0L)
            {
                _nextGesture();
            }
            if (_gesture == Gesture.Preen)
            {
                // Picotea el ala: pequeños toques.
                _wantPitch = 0.6 + 0.12 * System.Math.Sin(_clock * 14L);
            }
        }
        else
        {
            // Volando: mira hacia donde gira y mantiene la cabeza nivelada.
            _gesture = Gesture.Idle;
            _wantYaw = s.Bank * 0.6;
            _wantPitch = s.PitchAngle * 0.6;
        }
        double k = 1L - System.Math.Exp((-(grounded ? 5L : 8L)) * dt);
        _headYaw += (_wantYaw - _headYaw) * k;
        _headPitch += (_wantPitch - _headPitch) * k;
        _neck.Rotation = Quaternion.AxisAngle(_y, _headYaw * 0.5) * Quaternion.AxisAngle(_x, _headPitch * 0.4);
        _head.Rotation = Quaternion.AxisAngle(_y, _headYaw * 0.5) * Quaternion.AxisAngle(_x, _headPitch * 0.6);
    }

    public void _nextGesture()
    {
        double roll = _random.NextDouble();
        if (roll < 0.5)
        {
            _gesture = Gesture.Idle;
            _wantYaw = (_random.NextDouble() * 2L - 1L) * 0.9;
            _wantPitch = (_random.NextDouble() * 2L - 1L) * 0.3;
            _gestureLeft = 1.5 + _random.NextDouble() * 2.5;
        }
        else if (roll < 0.75)
        {
            _gesture = Gesture.Preen;
            _wantYaw = (_random.NextBool() ? 1L : -1L) * 2.0;
            _gestureLeft = 1.2 + _random.NextDouble();
        }
        else
        {
            _gesture = Gesture.Step;
            _wantYaw = 0.0;
            _wantPitch = 0.1;
            _gestureLeft = 0.7;
        }
    }
}

public sealed partial class Gesture : DartEnum
{
    public static readonly Gesture Idle = new("idle", 0);
    public static readonly Gesture Preen = new("preen", 1);
    public static readonly Gesture Step = new("step", 2);

    public static readonly DartList<Gesture> Values = DartList<Gesture>.Unmodifiable(new Gesture[] { Idle, Preen, Step });

    private Gesture(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}
