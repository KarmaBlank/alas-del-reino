// Traducido de features/flight/presentation/traveler_model.dart.
#nullable disable
namespace Worldloom.Features.Flight.Presentation;


/// <summary>
/// El viajero: una persona con piernas, brazos y coleta, armada con
/// primitivas (`mount.md` §13.1). Mide ~0,28 u. No tiene alas.
///
/// Toda la animación es procedural, desde el estado de la física:
/// caminar y correr (zancada según la rapidez), salto y caída normal
/// (brazos un poco abiertos, piernas que se preparan, aterrizaje con las
/// rodillas), caída libre como paracaidista solo desde más de 3 u
/// (`loop_criaturas.md` §14), rodada y paso atrás de la esquiva, picada con los brazos que el
/// aire lleva hacia atrás (resorte ∝ v²), agachado sobre el ave, voltereta,
/// nadar y bucear. La coleta es un resorte que el viento empuja.
///
/// Convención: +Z hacia donde mira el pecho, +Y hacia la cabeza.
/// </summary>
public partial class TravelerModel
{
    public static readonly double _dodgeTime = new FlightTuning().DodgeTime;
    public static readonly Vector3 _x = Vector3.Create(1.0, 0.0, 0.0);
    public static readonly Vector3 _y = Vector3.Create(0.0, 1.0, 0.0);
    public static readonly Vector3 _z = Vector3.Create(0.0, 0.0, 1.0);
    public PhysicallyBasedMaterial _gearMat;
    public PhysicallyBasedMaterial _trimMat;
    public Node _shell;
    public Node _belt;
    public Node _cape;
    public Node _pendant;
    public readonly DartList<Node> _pauldrons = new DartList<Node>();
    public GearLook _gear = GearLook.None;
    public Node Root;
    public Node _torso;
    public Node _head;
    public readonly DartList<Node> _ponytail = new DartList<Node>();
    public readonly DartList<Node> _shoulders = new DartList<Node>();
    public readonly DartList<Node> _elbows = new DartList<Node>();
    public readonly DartList<Node> _hips = new DartList<Node>();
    public readonly DartList<Node> _knees = new DartList<Node>();
    public double _clock = 0.0;
    /// <summary>Cuánto lleva el aire los brazos hacia atrás en picada.</summary>
    public readonly WingSpring _sweep = new WingSpring(stiffness: 45.0, damping: 0.5);
    /// <summary>Mezcla de cada pose (0..1), suavizadas.</summary>
    public double _fall = 0.0;
    /// <summary>Mezcla de cada pose (0..1), suavizadas.</summary>
    public double _ride = 0.0;
    /// <summary>Mezcla de cada pose (0..1), suavizadas.</summary>
    public double _swim = 0.0;
    /// <summary>Mezcla de cada pose (0..1), suavizadas.</summary>
    public double _under = 0.0;
    /// <summary>Mezcla de cada pose (0..1), suavizadas.</summary>
    public double _tuck = 0.0;
    /// <summary>
    /// Buceando a pie: inclinación de la velocidad (+ sube, − baja),
    /// suavizada (`pesca_y_cocina.md` §5.5).
    /// </summary>
    public double _diveTilt = 0.0;
    /// <summary>
    /// Nadar (`pesca_y_cocina.md` §5.4.1): fase de la brazada (rad), y
    /// cuánto avanza (0..1) en la superficie y bajo el agua, suavizados.
    /// </summary>
    public double _swimPhase = 0.0;
    /// <summary>
    /// Nadar (`pesca_y_cocina.md` §5.4.1): fase de la brazada (rad), y
    /// cuánto avanza (0..1) en la superficie y bajo el agua, suavizados.
    /// </summary>
    public double _swimMove = 0.0;
    /// <summary>
    /// Nadar (`pesca_y_cocina.md` §5.4.1): fase de la brazada (rad), y
    /// cuánto avanza (0..1) en la superficie y bajo el agua, suavizados.
    /// </summary>
    public double _underMove = 0.0;
    /// <summary>
    /// Las manos del crol al entrar al agua (puntos del mundo) desde el
    /// último cuadro: el juego las vacía y hace una salpicadura en cada una.
    /// </summary>
    public readonly DartList<Vector3> HandSplashes = new DartList<Vector3>();
    /// <summary>Caída normal (salto, bajar una loma) y paso atrás de la esquiva.</summary>
    public double _hop = 0.0;
    /// <summary>Caída normal (salto, bajar una loma) y paso atrás de la esquiva.</summary>
    public double _back = 0.0;
    /// <summary>Flexión de rodillas al aterrizar: 1 al tocar el suelo, se apaga sola.</summary>
    public double _land = 0.0;
    public bool _wasFalling = false;
    /// <summary>
    /// Agachado 0..1 (`primera_persona.md` §10): rodillas dobladas, el
    /// torso adelante y la raíz más baja. Lo pone el juego cada cuadro.
    /// </summary>
    public double Crouch = 0.0;
    /// <summary>
    /// Los hilos (`santuarios_y_mazmorras.md` §3): brazos arriba sosteniendo
    /// la tela, y el izquierdo hacia donde tira el gancho.
    /// </summary>
    public double _cloth = 0.0;
    /// <summary>
    /// Los hilos (`santuarios_y_mazmorras.md` §3): brazos arriba sosteniendo
    /// la tela, y el izquierdo hacia donde tira el gancho.
    /// </summary>
    public double _hang = 0.0;
    /// <summary>
    /// Hacia dónde tira el hilo (mundo, unitario); null sin gancho. Lo pone
    /// el telar cada cuadro.
    /// </summary>
    public Vector3 ThreadPull;
    /// <summary>
    /// Deslizándose (`flight.md` «Deslizarse con C»): cuerpo bajo y echado
    /// atrás, una pierna adelante. Mientras, no se dibuja agachado.
    /// </summary>
    public double _slide = 0.0;
    /// <summary>
    /// Deslizándose (`flight.md` «Deslizarse con C»): cuerpo bajo y echado
    /// atrás, una pierna adelante. Mientras, no se dibuja agachado.
    /// </summary>
    public double _crouchShown = 0.0;
    /// <summary>Paracaídas o caída normal, según cuánto lleva cayendo.</summary>
    public readonly FallPose _fallPose = new FallPose();
    /// <summary>La coleta: ángulo hacia atrás (resorte) y vaivén.</summary>
    public readonly WingSpring _hair = new WingSpring(stiffness: 30.0, damping: 0.35);
    /// <summary>
    /// Rumbo que se dibuja a pie: sigue al de la física con un resorte, para
    /// que el cuerpo gire en curva y no de golpe (`flight.md`, «Caminar con
    /// peso»).
    /// </summary>
    public readonly Vector3 _fwd = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// Fase del paso (una vuelta = dos pasos), inclinación en las curvas y
    /// al acelerar, y la rapidez anterior.
    /// </summary>
    public double _gait = 0.0;
    /// <summary>
    /// Fase del paso (una vuelta = dos pasos), inclinación en las curvas y
    /// al acelerar, y la rapidez anterior.
    /// </summary>
    public double _turnLean = 0.0;
    /// <summary>
    /// Fase del paso (una vuelta = dos pasos), inclinación en las curvas y
    /// al acelerar, y la rapidez anterior.
    /// </summary>
    public double _accLean = 0.0;
    /// <summary>
    /// Fase del paso (una vuelta = dos pasos), inclinación en las curvas y
    /// al acelerar, y la rapidez anterior.
    /// </summary>
    public double _lastSpeed = 0.0;
    /// <summary>Grosor del lomo de la criatura montada (u; 0 en el ave o a pie).</summary>
    public double RideGirth = 0.0;
    /// <summary>
    /// El corte del cuerpo bajo la silla (vacío en el ave o a pie): con él,
    /// las piernas a horcajadas salen por geometría (`criaturas.md` §7.3.7).
    /// </summary>
    public DartList<(double, double, double)> RideSection = new DartList<(double, double, double)>();
    public DartList<(double, double, double)> _legsFor;
    public DartList<RideLeg> _rideLegs;
    public double _walkAmt = 0.0;
    public double _runAmt = 0.0;

    /// <summary>
    /// La cámara va en su cabeza (`primera_persona_v2.md`): se ve el cuerpo sin
    /// cabeza ni brazos (los brazos los pone la vista, hasta sus manos) y la
    /// sombra sigue siendo la del cuerpo entero.
    /// </summary>
    public bool OwnEyes = false;
    /// <summary>Hacia dónde mira la cámara (mundo), con [OwnEyes].</summary>
    public readonly Vector3 LookAt = Vector3.Create(0.0, 0.0, 1.0);
    /// <summary>
    /// Los ojos van adelante del cuello: el cuerpo se dibuja esto más atrás (u)
    /// para que el pecho no tape al mirar abajo.
    /// </summary>
    public const double EyesAhead = 0.09;
    readonly OwnBody _own = new();
    double _eyesK = 0.0, _turnStep = 0.0;
    Node _whole, _headless;
    readonly Node[] _ownArms = new Node[2];
    /// <summary>
    /// Los ojos (mundo), con [OwnEyes]: acostado (nadando, cayendo) el cuerpo
    /// cuelga de ellos y no de los pies.
    /// </summary>
    public readonly Vector3 EyeAt = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// Qué brazos (0 y 1, como [Shoulders]) pone la vista porque llevan algo;
    /// los otros cuelgan del cuerpo y se mueven con él.
    /// </summary>
    public readonly bool[] ArmTaken = new bool[2];

    /// <summary>El cuerpo entero o el que ve su propia cámara.</summary>
    void _showOwn()
    {
        // Hecho una bolita daría vueltas delante de los ojos.
        bool shown = OwnEyes && _tuck < 0.25;
        _headless.Visible = shown;
        for (var i = 0; i < 2; i++) _ownArms[i].Visible = shown && !ArmTaken[i];
        _whole.ShadowCastingMode = OwnEyes ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        // Lo que llevan las manos y las hombreras es de los brazos.
        foreach (var e in _elbows) e.Visible = !OwnEyes;
        foreach (var p in _pauldrons) p.Visible = _gear.Pauldrons && !OwnEyes;
        _pendant.Visible = _gear.Pendant && !OwnEyes;
    }

    public TravelerModel()
    {
        PhysicallyBasedMaterial mat(double r, double g, double b)
        {
            var o1_ = new PhysicallyBasedMaterial();
            o1_.BaseColorFactor = Vector4.Create(r, g, b, 1.0);
            o1_.EmissiveFactor = Vector4.Create(r * 0.12, g * 0.12, b * 0.12, 1.0);
            o1_.RoughnessFactor = 0.85;
            return o1_;
        }
        var skin = mat(0.96, 0.78, 0.62);
        var hair = mat(0.42, 0.22, 0.12);
        var tunic = mat(0.16, 0.3, 0.58);
        var pants = mat(0.26, 0.24, 0.32);
        var boots = mat(0.36, 0.22, 0.12);
        var scarf = mat(0.86, 0.3, 0.22);
        // La ropa y el cuerpo se hornean en una malla con skinning (ver el
        // final); lo puesto, que cambia de color, queda en mallas aparte.
        var arraysOf = new DartMap<Mesh, (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords)>();
        Mesh capsule(double r, double h, Material m)
        {
            var mesh = new Mesh(new CapsuleGeometry(radius: r, height: h, radialSegments: 8L, capRings: 3L), m);
            arraysOf[mesh] = PrimitiveArraysLib.BuildCapsuleArrays(radius: r, height: h, radialSegments: 8L, capRings: 3L);
            return mesh;
        }
        Mesh sphere(double r, Material m)
        {
            var mesh = new Mesh(new SphereGeometry(radius: r, segments: 10L, rings: 7L), m);
            arraysOf[mesh] = PrimitiveArraysLib.BuildSphereArrays(radius: r, segments: 10L, rings: 7L);
            return mesh;
        }
        Mesh torus(double r, double t, long radial, long tubular, Material m)
        {
            var mesh = new Mesh(new TorusGeometry(radius: r, tubeRadius: t, radialSegments: radial, tubularSegments: tubular), m);
            arraysOf[mesh] = PrimitiveArraysLib.BuildTorusArrays(radius: r, tubeRadius: t, radialSegments: radial, tubularSegments: tubular);
            return mesh;
        }
        Mesh box(double x, double y, double z, Material m)
        {
            var mesh = new Mesh(new CuboidGeometry(Vector3.Create(x, y, z)), m);
            arraysOf[mesh] = PrimitiveArraysLib.BuildCuboidArrays(Vector3.Create(x, y, z));
            return mesh;
        }
        // Tronco: pelvis, pecho, bufanda.
        var o2_ = new Node(name: "torso");
        o2_.Add(D.Also(new Node(mesh: box(0.062, 0.03, 0.04, pants)), o3_ => { o3_.Position = Vector3.Create(0.0, -0.004, 0.0); }));
        o2_.Add(D.Also(new Node(mesh: capsule(0.03, 0.04, tunic)), o4_ =>
        {
            o4_.Position = Vector3.Create(0.0, 0.045, 0.0);
            o4_.Scale = Vector3.Create(1.1, 1.0, 0.8);
        }));
        o2_.Add(D.Also(new Node(mesh: torus(0.022, 0.008, 6L, 10L, scarf)), o5_ =>
        {
            o5_.Position = Vector3.Create(0.0, 0.086, 0.0);
            o5_.Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), System.Math.PI / 2L);
        }));
        _torso = o2_;
        // Cabeza, pelo y coleta.
        var o6_ = new Node(name: "head");
        o6_.Position = Vector3.Create(0.0, 0.098, 0.0);
        _head = o6_;
        var o7_ = _head;
        o7_.Add(D.Also(new Node(mesh: sphere(0.03, skin)), o8_ => { o8_.Position = Vector3.Create(0.0, 0.024, 0.0); }));
        o7_.Add(D.Also(new Node(mesh: sphere(0.032, hair)), o9_ =>
        {
            o9_.Position = Vector3.Create(0.0, 0.03, -0.006);
            o9_.Scale = Vector3.Create(1.0, 0.92, 1.0);
        }));
        var parent = _head;
        var at = Vector3.Create(0.0, 0.045, -0.028);
        for (long k = 0; k < 3; k++)
        {
            var seg = new Node(name: $"tail{k}");
            seg.Position = at;
            seg.Add(D.Also(new Node(mesh: capsule(0.011 - k * 0.002, 0.02, hair)), o10_ => { o10_.Position = Vector3.Create(0.0, -0.016, 0.0); }));
            parent.Add(seg);
            _ponytail.Add(seg);
            parent = seg;
            at = Vector3.Create(0.0, -0.032, 0.0);
        }
        _torso.Add(_head);
        // Brazos y piernas: hombro/codo, cadera/rodilla.
        foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            var shoulder = new Node();
            shoulder.Position = Vector3.Create(side * 0.04, 0.072, 0.0);
            shoulder.Add(D.Also(new Node(mesh: capsule(0.011, 0.026, tunic)), o11_ => { o11_.Position = Vector3.Create(0.0, -0.022, 0.0); }));
            var elbow = new Node();
            elbow.Position = Vector3.Create(0.0, -0.044, 0.0);
            elbow.Add(D.Also(new Node(mesh: capsule(0.0095, 0.026, skin)), o12_ => { o12_.Position = Vector3.Create(0.0, -0.02, 0.0); }));
            elbow.Add(D.Also(new Node(mesh: sphere(0.011, skin)), o13_ => { o13_.Position = Vector3.Create(0.0, -0.044, 0.0); }));
            shoulder.Add(elbow);
            _torso.Add(shoulder);
            _shoulders.Add(shoulder);
            _elbows.Add(elbow);
            var hip = new Node();
            hip.Position = Vector3.Create(side * 0.019, -0.012, 0.0);
            hip.Add(D.Also(new Node(mesh: capsule(0.014, 0.03, pants)), o14_ => { o14_.Position = Vector3.Create(0.0, -0.027, 0.0); }));
            var knee = new Node();
            knee.Position = Vector3.Create(0.0, -0.054, 0.0);
            knee.Add(D.Also(new Node(mesh: capsule(0.012, 0.03, boots)), o15_ => { o15_.Position = Vector3.Create(0.0, -0.026, 0.0); }));
            knee.Add(D.Also(new Node(mesh: box(0.024, 0.012, 0.04, boots)), o16_ => { o16_.Position = Vector3.Create(0.0, -0.054, 0.009); }));
            hip.Add(knee);
            _torso.Add(hip);
            _hips.Add(hip);
            _knees.Add(knee);
        }
        // Lo puesto (`combate.md` §18.34): escondido hasta [setGear].
        _gearMat = mat(1.0, 1.0, 1.0);
        _trimMat = mat(1.0, 1.0, 1.0);
        var gold = mat(0.95, 0.72, 0.25);
        gold.EmissiveFactor = Vector4.Create(0.35, 0.25, 0.06, 1.0);
        var o17_ = new Node(name: "peto", mesh: capsule(0.0335, 0.041, _gearMat));
        o17_.Position = Vector3.Create(0.0, 0.046, 0.001);
        o17_.Scale = Vector3.Create(1.13, 1.0, 0.88);
        o17_.Visible = false;
        _shell = o17_;
        foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            _pauldrons.Add(D.Also(new Node(name: "hombrera", mesh: sphere(0.0145, _trimMat)), o18_ =>
            {
                o18_.Position = Vector3.Create(side * 0.042, 0.075, 0.0);
                o18_.Scale = Vector3.Create(1.15, 0.7, 1.1);
                o18_.Visible = false;
            }));
        }
        var o19_ = new Node(name: "cinturon", mesh: new Mesh(new TorusGeometry(radius: 0.031, tubeRadius: 0.0055, radialSegments: 5L, tubularSegments: 10L), _trimMat));
        o19_.Position = Vector3.Create(0.0, 0.014, 0.0);
        o19_.Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), System.Math.PI / 2L);
        o19_.Scale = Vector3.Create(1.05, 0.85, 1.0);
        o19_.Visible = false;
        _belt = o19_;
        // La capa cuelga de los hombros por la espalda, abierta abajo.
        var o20_ = new Node(name: "capa");
        o20_.Position = Vector3.Create(0.0, 0.08, -0.028);
        o20_.Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), -0.18);
        o20_.Visible = false;
        _cape = o20_;
        _cape.Add(D.Also(new Node(mesh: box(0.072, 0.088, 0.005, _trimMat)), o21_ => { o21_.Position = Vector3.Create(0.0, -0.044, 0.0); }));
        var o22_ = new Node(name: "dije", mesh: sphere(0.0065, gold));
        o22_.Position = Vector3.Create(0.0, 0.074, 0.028);
        o22_.Visible = false;
        _pendant = o22_;
        var o23_ = _torso;
        o23_.Add(_shell);
        o23_.Add(_belt);
        o23_.Add(_cape);
        o23_.Add(_pendant);
        foreach (var p in _pauldrons)
        {
            _torso.Add(p);
        }
        var o24_ = new Node(name: "traveler");
        o24_.Add(_torso);
        Root = o24_;
        // Skinning (`rendimiento.md` §4.5): cada pieza del cuerpo se hornea
        // en una sola malla, atada a su articulación (el nodo del que
        // colgaba), que la animación sigue moviendo igual. 1 dibujo por pase
        // en vez de ~20. Los colores planos de cada pieza van por vértice y
        // su luz propia (12 % del color) en una paleta de 8 × 1.
        var palette = DartList<PhysicallyBasedMaterial>.Of(new PhysicallyBasedMaterial[]
        {
            skin,
            hair,
            tunic,
            pants,
            boots,
            scarf,
        });
        DartList<Node> joints = new DartList<Node>();
        DartList<(Node, (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords), long, long)> pieces = new DartList<(Node, (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords), long, long)>();
        void collect(Node n)
        {
            foreach (var c in D.Build(new DartList<Node>(), l25_ =>
            {
                l25_.AddAll(n.Children);
            }))
            {
                var mesh = c.Mesh;
                (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords)? arrays = (mesh is null) ? ((float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords)?)(null) : ((float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords)?)(arraysOf.Get(mesh));
                long color = (mesh is null) ? -1L : palette.IndexOf((PhysicallyBasedMaterial)((MeshPrimitive)(object)mesh.Primitives.First).Material);
                if ((arrays is not null) && color >= 0 && c.Children.IsEmpty)
                {
                    long j = joints.IndexOf(n);
                    if (j < 0)
                    {
                        j = joints.Length;
                        joints.Add(n);
                    }
                    pieces.Add((c, arrays.Value, j, color));
                    n.Remove(c);
                }
                else
                {
                    collect(c);
                }
            }
        }
        collect(Root);
        var bones = new Skin();
        foreach (var j in joints)
        {
            bones.Joints.Add(j);
            bones.InverseBindMatrices.Add(Matrix4.Inverted(j.GlobalTransform));
        }
        byte[] texels = new byte[8L * 4L];
        for (long i = 0; i < palette.Length; i++)
        {
            var c = palette[i].BaseColorFactor;
            for (long k = 0; k < 3; k++)
            {
                texels[i * 4 + k] = (byte)(D.Round((_linearToSrgb(c[k]) * 255L)));
            }
            texels[i * 4 + 3] = (byte)(255L);
        }
        var glow = new PhysicallyBasedMaterial();
        glow.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        glow.VertexColorWeight = 1.0;
        glow.EmissiveFactor = Vector4.Create(0.12, 0.12, 0.12, 1.0);
        glow.EmissiveTexture = Texture2D.FromPixels(texels, 8L, 1L, content: TextureContent.Data, sampling: new TextureSampling(mipmaps: false, minFilter: MinMagFilter.Nearest, magFilter: MinMagFilter.Nearest, addressMode: SamplerAddressMode.ClampToEdge));
        glow.RoughnessFactor = 0.85;
        Root.Add(_whole = D.Also(new Node(name: "traveler-skin"), o26_ =>
        {
            o26_.Mesh = new Mesh(_skinned(pieces, bones, palette), glow);
            o26_.Skin = bones;
        }));
        // Lo que ve su propia cámara: el tronco con las piernas, y cada brazo
        // aparte (−1: la cabeza y la bufanda, que no se ven).
        long part(Node j)
        {
            for (; j is not null; j = j.Parent)
            {
                if (j == _head) return -1;
                if (_shoulders.IndexOf(j) is >= 0 and var arm) return 1 + arm;
            }
            return 0;
        }
        // La mano libre, con la piel de las que lleva la vista. Solo aquí: el
        // color del personaje para los demás no cambia.
        var mine = DartList<PhysicallyBasedMaterial>.Of(palette);
        mine[mine.IndexOf(skin)] = mat(HandView._skinColor.X, HandView._skinColor.Y, HandView._skinColor.Z);
        for (long which = 0; which < 3; which++)
        {
            var kept = new DartList<(Node, (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords), long, long)>();
            foreach (var piece in pieces) if (part(joints[piece.Item3]) == which && piece.Item4 != palette.IndexOf(scarf)) kept.Add(piece);
            var o = new Node(name: "traveler-propio");
            o.Mesh = new Mesh(_skinned(kept, bones, mine), glow);
            o.Skin = bones;
            o.ShadowCastingMode = ShadowCastingMode.Off;
            // El reflejo del agua muestra a los de afuera, no a este.
            o.Layers = RenderLayers.Clouds;
            o.Visible = false;
            Root.Add(o);
            if (which == 0) _headless = o; else _ownArms[which - 1] = o;
        }
        // Lo puesto no da sombra (como antes).
        void quiet(Node n)
        {
            if (n.Mesh is not null)
            {
                n.ShadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (var c in n.Children)
            {
                quiet(c);
            }
        }
        quiet(_torso);
    }

    /// <summary>Lineal a sRGB (la inversa de la que usa el sombreador).</summary>
    public static double _linearToSrgb(double c)
    {
        return (c <= 0.0031308) ? c * 12.92 : 1.055 * D.Pow(c, 1L / 2.4) - 0.055;
    }

    /// <summary>
    /// Las piezas en una malla con skinning: cada vértice pasa al marco de
    /// la raíz (el reposo de su articulación) y va entero a ella. Formato de
    /// `SkinnedGeometry` (26 floats: posición, normal, uv, uv1, color,
    /// tangente, articulaciones, pesos).
    /// </summary>
    public static SkinnedGeometry _skinned(DartList<(Node, (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords), long, long)> pieces, Skin bones, DartList<PhysicallyBasedMaterial> palette)
    {
        long count = 0;
        foreach (var it27_ in pieces)
        {
            (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords) a = it27_.Item2;
            count += D.DivInt(a.Positions.Length, 3);
        }
        float[] @out = new float[count * 26];
        DartList<long> idx = new DartList<long>();
        long @base = 0;
        var v = new Vector3(default(Vector3.CtorZero));
        foreach (var it28_ in pieces)
        {
            var node = it28_.Item1;
            (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords) a = it28_.Item2;
            long j = it28_.Item3;
            long color = it28_.Item4;
            var m = Matrix4.Inverted(bones.InverseBindMatrices[j]);
            m.Multiply(node.LocalTransform);
            var normal = m.GetNormalMatrix();
            var rgb = palette[color].BaseColorFactor;
            long n = D.DivInt(a.Positions.Length, 3);
            for (long k = 0; k < n; k++)
            {
                long o = (@base + k) * 26;
                v.SetValues((double)a.Positions[k * 3], (double)a.Positions[k * 3 + 1], (double)a.Positions[k * 3 + 2]);
                m.Transform3(v);
                @out[o] = (float)(v.X);
                @out[o + 1] = (float)(v.Y);
                @out[o + 2] = (float)(v.Z);
                float[] nn = a.Normals;
                v.SetValues((double)nn[k * 3], (double)nn[k * 3 + 1], (double)nn[k * 3 + 2]);
                normal.Transform(v);
                v.Normalize();
                @out[o + 3] = (float)(v.X);
                @out[o + 4] = (float)(v.Y);
                @out[o + 5] = (float)(v.Z);
                @out[o + 6] = (float)((color + 0.5) / 8L);
                @out[o + 7] = (float)(0.5);
                @out[o + 10] = (float)(rgb.X);
                @out[o + 11] = (float)(rgb.Y);
                @out[o + 12] = (float)(rgb.Z);
                @out[o + 13] = (float)(1.0);
                @out[o + 14] = (float)(1.0);
                // tangente cualquiera (sin mapas de normales)
                @out[o + 17] = (float)(1.0);
                @out[o + 18] = (float)((double)j);
                @out[o + 22] = (float)(1.0);
                // un solo peso
            }
            foreach (long i in a.Indices)
            {
                idx.Add(@base + i);
            }
            @base += n;
        }
        var o29_ = new SkinnedGeometry();
        o29_.UploadVertexData(@out, count, (count < 65536) ? (System.Array)(DartTyped.Uint16ListFromList(idx)) : (System.Array)(DartTyped.Uint32ListFromList(idx)), indexType: (count < 65536) ? IndexType.Int16 : IndexType.Int32);
        return o29_;
    }

    /// <summary>Lo puesto se ve encima de la ropa (`combate.md` §18.34).</summary>
    public void SetGear(GearLook g)
    {
        if (D.Eq(g, _gear))
        {
            return;
        }
        _gear = g;
        void tint(PhysicallyBasedMaterial m, (double, double, double)? c)
        {
            if (c is null)
            {
                return;
            }
            var (r, gg, b) = c.Value;
            var o30_ = m;
            o30_.BaseColorFactor = Vector4.Create(r, gg, b, 1.0);
            o30_.EmissiveFactor = Vector4.Create(r * 0.12, gg * 0.12, b * 0.12, 1.0);
        }
        tint(_gearMat, g.Tone);
        tint(_trimMat, g.Trim);
        _shell.Visible = g.Tone is not null;
        foreach (var p in _pauldrons)
        {
            p.Visible = g.Pauldrons && !OwnEyes;
        }
        _belt.Visible = g.Belt;
        _cape.Visible = g.Cape;
        _pendant.Visible = g.Pendant && !OwnEyes;
    }

    /// <summary>Lo puesto que se ve ahora (para las pruebas).</summary>
    public GearLook Gear
    {
        get => _gear;
    }

    /// <summary>
    /// Para poses de fuera (talar, recoger, antorcha, sentarse:
    /// `recursos.md` §5.2): se aplican después de [update]. Índice 0, el
    /// lado derecho; 1, el izquierdo. La mano queda a 0,044 bajo el codo.
    /// </summary>
    public Node Torso
    {
        get => _torso;
    }

    /// <summary>La cabeza (para medir la línea del agua, `--foto-nado`).</summary>
    public Node Head
    {
        get => _head;
    }

    public DartList<Node> Shoulders
    {
        get => _shoulders;
    }

    public DartList<Node> Elbows
    {
        get => _elbows;
    }

    public DartList<Node> Hips
    {
        get => _hips;
    }

    public DartList<Node> Knees
    {
        get => _knees;
    }

    /// <summary>
    /// Las dos piernas a horcajadas para [rideSection] (se calculan una vez
    /// por montura). Índice como [hips]: lado −1 y +1.
    /// </summary>
    public DartList<RideLeg> _straddle
    {
        get
        {
            var sec = RideSection;
            if (sec.IsEmpty)
            {
                return null;
            }
            if (!D.Identical(sec, _legsFor))
            {
                var right = TravelerBody.RideLeg(sec);
                _rideLegs = DartList<RideLeg>.Of(new RideLeg[] { right.Mirror, right });
                _legsFor = sec;
            }
            return _rideLegs;
        }
    }

    public static Quaternion _nlerp(Quaternion a, Quaternion b, double t)
    {
        double s = (a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W < 0L) ? -1.0 : 1.0;
        var o31_ = Quaternion.Create(a.X + (b.X * s - a.X) * t, a.Y + (b.Y * s - a.Y) * t, a.Z + (b.Z * s - a.Z) * t, a.W + (b.W * s - a.W) * t);
        o31_.Normalize();
        return o31_;
    }

    /// <summary>[riding]: va sobre el ave (agachado). [birdSpeed]: para inclinarse.</summary>
    public void Update(FlightState s, double dt, bool riding = false, double birdSpeed = 0.0)
    {
        _clock += dt;
        _showOwn();
        bool falling = s.IsFalling && (!riding);
        double ease(double cur, double target, double rate)
        {
            return cur + (target - cur) * (1L - System.Math.Exp((-rate) * dt));
        }
        // Paracaidista solo si ya cayó más de 3 u; si no, caída normal.
        _fallPose.Update(s, riding: riding);
        bool threads = s.Gliding || s.Hooked || s.Fling;
        bool skydiving = _fallPose.Skydiving && (!threads);
        _cloth = ease(_cloth, (s.Gliding && (!riding)) ? 1.0 : 0.0, 9.0);
        _hang = ease(_hang, ((ThreadPull is not null) && (!riding)) ? 1.0 : 0.0, 14.0);
        // Al tocar el suelo después de caer, las rodillas absorben el golpe
        // (más fuerte cuanto más rápido bajaba).
        if (_wasFalling && s.IsGrounded && (!riding))
        {
            _land = System.Math.Max(_land, 0.6 + 0.4 * _hop);
        }
        _wasFalling = falling;
        _land *= System.Math.Exp((-6L) * dt);
        bool rolling = s.Dodge > 0L && s.Speed > 0L;
        bool stepping = s.Dodge > 0L && s.Speed < 0L;
        // Rumbo visual: a pie gira con un resorte (no de golpe); en el aire o
        // montado, el de la física tal cual.
        bool onFoot = s.IsGrounded && (!riding);
        var upV = s.Up;
        double yawRate = 0.0;
        var flat = _fwd - (upV * _fwd.Dot(upV));
        var want = s.Forward - (upV * s.Forward.Dot(upV));
        bool backing = false;
        if (OwnEyes && onFoot && s.Dodge <= 0L && !s.Sliding)
        {
            // El cuerpo sigue a la vista: la cabeza gira sola hasta 50°.
            var look = LookAt - (upV * LookAt.Dot(upV));
            if (look.Length2 > 1e-8 && flat.Length2 > 1e-8)
            {
                look.Normalize();
                var across = upV.Cross(look);
                double yaw(Vector3 v) => System.Math.Atan2(v.Dot(across), v.Dot(look));
                double h = _own.Heading(yaw(flat), 0.0, (System.Math.Abs(s.Speed) > 0.15 && want.Length2 > 1e-8) ? yaw((s.Speed < 0L) ? -want : want) : (double?)null, -LookAt.Dot(upV));
                want = (look * System.Math.Cos(h)) + (across * System.Math.Sin(h));
                backing = _own.Back;
            }
        }
        if ((!onFoot) || flat.Length2 < 1e-8 || want.Length2 < 1e-8 || dt <= 0L)
        {
            _fwd.SetFrom(s.Forward);
        }
        else
        {
            flat.Normalize();
            want.Normalize();
            double angle = System.Math.Atan2(flat.Cross(want).Dot(upV), flat.Dot(want));
            double turn = angle * (1L - System.Math.Exp((-((s.Dodge > 0L) ? 30L : (OwnEyes && _own.Stepping) ? 7L : 14L)) * dt));
            yawRate = turn / dt;
            var side = upV.Cross(flat);
            _fwd.SetFrom((flat * System.Math.Cos(turn)) + (side * System.Math.Sin(turn)));
            _fwd.Normalize();
        }
        double speedAbs = System.Math.Abs(s.Speed);
        // Paso: cadencia que sube poco con la rapidez (1,7 vueltas/s
        // caminando, 2,1 corriendo): correr alarga la zancada (`Gait`).
        if (onFoot)
        {
            _gait += (backing ? -dt : dt) * 2L * System.Math.PI * GaitOfGait.Cycles(speedAbs);
        }
        // Girar en el lugar son dos pasos cortos, no un trompo.
        _turnStep = ease(_turnStep, (OwnEyes && onFoot && _own.Stepping) ? 0.55 : 0.0, 12.0);
        _walkAmt = ease(_walkAmt, onFoot ? System.Math.Max(D.Clamp((double)(speedAbs / 2.2), 0.0, 1.0), _turnStep) : 0.0, 12.0);
        _runAmt = ease(_runAmt, onFoot ? D.Clamp((double)((speedAbs - 2.2) / 2L), 0.0, 1.0) : 0.0, 8.0);
        // Se inclina hacia dentro de la curva y hacia adelante al arrancar.
        _turnLean = ease(_turnLean, onFoot ? D.Clamp((double)(yawRate * 0.05 * (0.3 + _runAmt)), -0.3, 0.3) : 0.0, 10.0);
        double accel = (dt > 0L) ? (speedAbs - _lastSpeed) / dt : 0.0;
        _lastSpeed = speedAbs;
        _accLean = ease(_accLean, (onFoot && s.Dodge <= 0L) ? D.Clamp((double)(accel * 0.025), -0.12, 0.15) : 0.0, 8.0);
        _fall = ease(_fall, skydiving ? 1.0 : 0.0, 6.0);
        _hop = ease(_hop, (falling && (!skydiving)) ? 1.0 : 0.0, 10.0);
        _ride = ease(_ride, riding ? 1.0 : 0.0, 10.0);
        // Nada solo flotando; vadeando camina (`pesca_y_cocina.md` §5.4).
        _swim = ease(_swim, (s.IsGrounded && s.Afloat && (!riding)) ? 1.0 : 0.0, 6.0);
        _diveTilt = ease(_diveTilt, System.Math.Atan2(s.Climb, System.Math.Max(System.Math.Abs(s.Speed), 0.05)), 4.0);
        _under = ease(_under, s.IsDiving ? 1.0 : 0.0, 6.0);
        // Brazada: la fase avanza según lo que nada (§5.4.1).
        _swimMove = ease(_swimMove, D.Clamp((double)(System.Math.Abs(s.Speed) / SwimPose.FullSpeed), 0.0, 1.0), 3.0);
        _underMove = ease(_underMove, D.Clamp((double)(System.Math.Sqrt(s.Speed * s.Speed + s.Climb * s.Climb) / 1.4), 0.0, 1.0), 3.0);
        double before = _swimPhase;
        _swimPhase += dt * _mix(SwimPose.PhaseRate(_swimMove), SwimPose.PhaseRate(_underMove, under: true), _under);
        double swimLean = SwimPose.SurfaceLean(_swimMove);
        _tuck = ease(_tuck, (s.Tumble > 0L || rolling) ? 1.0 : 0.0, rolling ? 28.0 : 16.0);
        _back = ease(_back, stepping ? 1.0 : 0.0, 16.0);
        _slide = ease(_slide, (s.Sliding && s.IsGrounded && (!riding)) ? 1.0 : 0.0, 12.0);
        _crouchShown = Crouch * (1L - _slide);
        // Picada: la presión (∝ v²) y qué tan de cabeza va llevan los brazos
        // hacia atrás.
        double v2 = s.Speed * s.Speed + s.Climb * s.Climb;
        double pressure = D.Clamp((double)(v2 / (24L * 24L)), 0.0, 1.0);
        double headDown = D.Clamp((double)((-s.PitchAngle) / 1.3), 0.0, 1.0);
        _sweep.Step(falling ? pressure * (0.2 + 0.8 * headDown) : 0.0, dt);
        double sweep = D.Clamp((double)_sweep.Value, 0.0, 1.2);
        double brake = (falling && s.PitchAngle > 0.05) ? 1.0 : 0.0;
        // ── Postura del cuerpo: inclinación β hacia adelante ──────────────
        double speed01 = D.Clamp((double)(System.Math.Abs(s.Speed) / 4.2), 0.0, 1.0);
        double lean = (0.06 + 0.16 * speed01 * (1L - _fall)) * (1L - _swim);
        lean += _fall * ((System.Math.PI / 2L) + 1.15 * headDown);
        lean += _ride * (0.75 + 0.25 * D.Clamp((double)(birdSpeed / 20L), 0.0, 1.0));
        // Bajo el agua, horizontal (a pie, inclinado lo que sube o baja).
        lean += _under * (riding ? (System.Math.PI / 2L) - s.PitchAngle : SwimPose.UnderLean(_diveTilt, _underMove));
        // Flotando: casi derecho, pataleando; con crol, hasta ~40°.
        lean += _swim * swimLean;
        // Hecha bolita, rodando sobre su centro (`RollPose`): la voltereta al
        // caer fuerte (una vuelta) y la rodada de la esquiva (dos).
        if (s.Tumble > 0L)
        {
            lean += RollPose.Spin(1L - (s.Tumble / 0.9), RollPose.TumbleTurns);
        }
        if (rolling)
        {
            lean += RollPose.Spin(1L - (s.Dodge / _dodgeTime), RollPose.DodgeTurns);
        }
        // Paso atrás: el cuerpo se echa un poco hacia atrás.
        lean -= 0.3 * _back;
        // Caída normal: casi derecho, un poco adelante; al aterrizar, se dobla.
        lean += 0.1 * _hop + 0.3 * _land + 0.35 * _crouchShown;
        // Deslizando, echado atrás.
        lean -= 0.55 * _slide;
        lean += _accLean;
        // Con los ojos adentro, la vista no se inclina: el pecho tampoco tanto.
        _eyesK = OwnEyes ? 1.0 : 0.0;
        if (OwnEyes && (onFoot || riding) && !rolling && s.Tumble <= 0L) lean *= _mix(0.35, 1.0, System.Math.Max(_swim, _under));
        _place(s, riding ? s.PitchAngle - lean : -lean, riding);
        // ── Extremidades ───────────────────────────────────────────────────
        // Caminar/correr: zancada desde la fase de pasos de la física.
        double ground = (1L - _fall) * (1L - _ride) * (1L - _swim) * (1L - _under) * (1L - _slide);
        double phase = _gait;
        double run = _runAmt;
        // La zancada crece con el largo del paso (0,45 rad caminando, ~0,9
        // corriendo).
        double stride = ((speedAbs > GaitOfGait.WalkSpeed) ? GaitOfGait.Swing(speedAbs) : 0.45) * _walkAmt * ground;
        double breath = System.Math.Sin(_clock * 2.2) * 0.04 * (1L - speed01);
        for (long i = 0; i < 2; i++)
        {
            double side = (i == 0) ? -1.0 : 1.0;
            double opp = (i == 0) ? 1.0 : -1.0;
            // pierna izquierda adelante = brazo derecho
            double sin = System.Math.Sin(phase) * opp;
            // Brazos: (abrir hacia el costado, balanceo adelante(−)/atrás(+),
            // codo hacia la cabeza, codo hacia adelante).
            double abduct = 0.12 + breath + 0.1 * run * ground;
            double swing = (-sin) * stride * (0.75 + 0.35 * run);
            double elbowUp = 0.0;
            // El codo se dobla más al correr y en el vaivén hacia adelante.
            double elbowFwd = 0.3 + (0.25 + 1.0 * run) * ground * _walkAmt + 0.25 * System.Math.Max(0.0, sin) * stride;
            // Paracaidista: brazos abiertos y doblados hacia la cabeza…
            double sky = _fall * (1L - D.Clamp((double)sweep, 0.0, 1.0));
            abduct = _mix(abduct, 1.35 + 0.25 * brake, sky);
            swing = _mix(swing, -0.15, sky);
            elbowUp = _mix(elbowUp, 1.1 - 0.4 * brake, sky);
            elbowFwd = _mix(elbowFwd, 0.0, sky);
            // …y en picada el aire los lleva atrás, pegados al cuerpo.
            double back = _fall * D.Clamp((double)sweep, 0.0, 1.0);
            abduct = _mix(abduct, 0.18, back);
            swing = _mix(swing, 0.35, back);
            elbowUp = _mix(elbowUp, 0.0, back);
            elbowFwd = _mix(elbowFwd, 0.0, back);
            // Agachado en el ave: manos en las plumas, adelante.
            abduct = _mix(abduct, 0.35, _ride);
            swing = _mix(swing, -1.1, _ride);
            elbowFwd = _mix(elbowFwd, 0.9, _ride);
            // Nadando: pataleo quieto o crol (§5.4.1); buceando, braza; montado
            // buceando, brazos adelante.
            (double Abduct, double ElbowFwd, double ElbowUp, double Swing) sa = SwimPose.SurfaceArm(i, _swimPhase, _swimMove, swimLean);
            abduct = _mix(abduct, sa.Abduct, _swim);
            swing = _mix(swing, sa.Swing, _swim);
            elbowUp = _mix(elbowUp, sa.ElbowUp, _swim);
            elbowFwd = _mix(elbowFwd, sa.ElbowFwd, _swim);
            (double Abduct, double ElbowFwd, double ElbowUp, double Swing) ua = riding ? (Abduct: 0.2, ElbowFwd: elbowFwd, ElbowUp: 0.0, Swing: -2.9) : SwimPose.UnderArm(i, _swimPhase, _underMove);
            abduct = _mix(abduct, ua.Abduct, _under);
            swing = _mix(swing, ua.Swing, _under);
            elbowUp = _mix(elbowUp, ua.ElbowUp, _under);
            elbowFwd = _mix(elbowFwd, ua.ElbowFwd, _under);
            // Caída normal: brazos un poco abiertos y adelante, para el
            // equilibrio.
            abduct = _mix(abduct, 0.55, _hop);
            swing = _mix(swing, -0.35, _hop);
            elbowFwd = _mix(elbowFwd, 0.5, _hop);
            // Paso atrás: brazos adelante, como frenando.
            swing = _mix(swing, -0.7, _back);
            // Bolita (voltereta, rodada): brazos abrazando las rodillas.
            swing = _mix(swing, -1.3, _tuck * (1L - _fall));
            elbowFwd = _mix(elbowFwd, 1.4, _tuck * (1L - _fall));
            // Deslizando: brazos abiertos para el equilibrio, uno adelante.
            abduct = _mix(abduct, 0.75, _slide);
            swing = _mix(swing, (i == 0) ? -0.5 : 0.25, _slide);
            elbowFwd = _mix(elbowFwd, 0.3, _slide);
            // La tela: brazos en alto, abiertos, y se mecen con el aire.
            abduct = _mix(abduct, 0.35, _cloth);
            swing = _mix(swing, (-2.75) + 0.05 * System.Math.Sin(_clock * 3L + i), _cloth);
            elbowUp = _mix(elbowUp, 0.0, _cloth);
            elbowFwd = _mix(elbowFwd, 0.25, _cloth);
            _shoulders[i].Rotation = Quaternion.AxisAngle(_z, side * abduct) * Quaternion.AxisAngle(_x, swing);
            // El brazo izquierdo apunta por el hilo (en el marco del tronco).
            var pull = ThreadPull;
            if ((i == 0) && (pull is not null) && _hang > 0.001)
            {
                var m = Root.GlobalTransform;
                double along(long c)
                {
                    return (pull.X * m[c] + pull.Y * m[c + 1] + pull.Z * m[c + 2]) / TravelerBody.Scale;
                }
                // El brazo cuelga por −Y: ese eje va a la dirección del hilo.
                var aim = Vector3.Create(along(0L), along(4L), along(8L));
                if (aim.Length2 > 1e-6)
                {
                    var c = Vector3.Create(0.0, -1.0, 0.0).Cross(D.Also(aim, o32_ => { o32_.Normalize(); }));
                    var q = Quaternion.Create(c.X, c.Y, c.Z, 1L - aim.Y);
                    if (q.Length2 > 1e-6)
                    {
                        _shoulders[i].Rotation = _nlerp(_shoulders[i].Rotation, D.Also(q, o33_ => { o33_.Normalize(); }), _hang);
                    }
                }
                elbowFwd = _mix(elbowFwd, 0.05, _hang);
                elbowUp = _mix(elbowUp, 0.0, _hang);
            }
            _elbows[i].Rotation = Quaternion.AxisAngle(_z, side * elbowUp) * Quaternion.AxisAngle(_x, -elbowFwd);
            // Piernas: (abrir, adelante(−)/atrás(+), rodilla).
            double spread = 0.03;
            double legSwing = sin * stride;
            // La rodilla se dobla cuando la pierna va por el aire hacia adelante
            // (la cadera avanza: el balanceo decrece), y apenas al apoyar.
            double lift = System.Math.Max(0.0, (-System.Math.Cos(phase)) * opp);
            double knee = stride * (0.25 + 0.3 * run) + stride * (1.6 + 1.2 * run) * lift * lift;
            spread = _mix(spread, 0.38 + 0.2 * brake, _fall * (1L - sweep * 0.8));
            knee = _mix(knee, 1.2, _fall * (1L - sweep * 0.8));
            legSwing = _mix(legSwing, 0.1, _fall);
            // A horcajadas: en el ave, agachado con los muslos adelante; en un
            // lomo ancho, abiertos por encima del costado (`criaturas.md` §7.3.1).
            (double Knee, double Spread, double Swing) legs = TravelerBody.RideLegs(RideGirth);
            spread = _mix(spread, legs.Spread, _ride);
            legSwing = _mix(legSwing, legs.Swing, _ride);
            knee = _mix(knee, legs.Knee, _ride);
            // Nadar: bicicleta quieto, patada corta en el crol (siempre bajo el
            // agua); bucear: patada de rana con la braza.
            (double Knee, double Spread, double Swing) sl = SwimPose.SurfaceLeg(i, _swimPhase, _swimMove);
            spread = _mix(spread, sl.Spread, _swim);
            legSwing = _mix(legSwing, sl.Swing, _swim);
            knee = _mix(knee, sl.Knee, _swim);
            if (!riding)
            {
                (double Knee, double Spread, double Swing) ul = SwimPose.UnderLeg(i, _swimPhase, _underMove);
                spread = _mix(spread, ul.Spread, _under);
                legSwing = _mix(legSwing, ul.Swing, _under);
                knee = _mix(knee, ul.Knee, _under);
            }
            else
            {
                legSwing = _mix(legSwing, 0.15 * System.Math.Sin(_clock * 6L + i * System.Math.PI), _under);
            }
            // Caída normal: una pierna un poco adelante, rodillas que se
            // preparan para el suelo.
            legSwing = _mix(legSwing, (i == 0) ? -0.4 : 0.15, _hop);
            knee = _mix(knee, 0.6, _hop);
            // Aterrizaje: muslos adelante y rodillas dobladas que se estiran.
            legSwing += (-0.6) * _land - 0.7 * _crouchShown;
            knee += 1.1 * _land + 1.3 * _crouchShown;
            // Paso atrás: piernas un poco dobladas.
            knee = _mix(knee, 0.5, _back);
            // Bolita.
            legSwing = _mix(legSwing, -1.7, _tuck * (1L - _fall));
            knee = _mix(knee, 2.3, _tuck * (1L - _fall));
            // Deslizando: la izquierda estirada adelante, la derecha doblada
            // debajo.
            legSwing = _mix(legSwing, (i == 0) ? -1.4 : -0.1, _slide);
            knee = _mix(knee, (i == 0) ? 0.15 : 1.9, _slide);
            var hipQ = Quaternion.AxisAngle(_z, side * spread) * Quaternion.AxisAngle(_x, legSwing);
            // Sobre una criatura: la pierna sale del corte del cuerpo bajo la
            // silla (§7.3.7): muslo por el flanco, rodilla afuera y la caña que
            // cuelga, desde cualquier ángulo.
            var straddle = _straddle;
            if ((straddle is not null) && _ride > 0L)
            {
                var leg = straddle[i];
                hipQ = _nlerp(hipQ, leg.Hip, _ride);
                knee = _mix(knee, leg.Knee, _ride);
            }
            _hips[i].Rotation = hipQ;
            _knees[i].Rotation = Quaternion.AxisAngle(_x, knee);
        }
        // Tronco: los hombros giran con los brazos, el peso pasa de una
        // pierna a otra y, quieto, se mece apenas.
        double twist = System.Math.Sin(phase) * 0.14 * stride;
        double sway = System.Math.Cos(phase) * 0.05 * stride * (1L - run) + System.Math.Sin(_clock * 0.7) * 0.015 * (1L - _walkAmt) * ground;
        // En el crol el tronco rueda hacia el brazo que tira.
        double roll = _swim * SwimPose.SurfaceRoll(_swimPhase, _swimMove);
        _torso.Rotation = Quaternion.AxisAngle(_y, twist) * Quaternion.AxisAngle(_z, sway + roll);
        // Cabeza: en caída mira hacia adelante (arqueada); montado, al frente.
        // A pie compensa el giro del tronco y mira al frente.
        _head.Rotation = Quaternion.AxisAngle(_y, (-twist) * 0.8) * Quaternion.AxisAngle(_x, (-0.9) * _fall * (1L - headDown) - 0.5 * _ride - 0.9 * _under + _swim * SwimPose.SurfaceHead(swimLean) + RollPose.Chin * _tuck * (1L - _fall));
        _handEntries(before);
        // Coleta: el aire la lleva hacia atrás según la rapidez, y ondea.
        double wind = System.Math.Sqrt(v2) + (riding ? (double)(birdSpeed) : (double)(0L));
        double wind01 = D.Clamp((double)(wind / 16L), 0.0, 1.0);
        _hair.Step(0.2 + 1.3 * wind01, dt);
        for (long k = 0; k < _ponytail.Length; k++)
        {
            double wave = System.Math.Sin(_clock * (6L + 10L * wind01) - k * 0.9) * (0.08 + 0.25 * wind01);
            _ponytail[k].Rotation = Quaternion.AxisAngle(_x, (k == 0) ? -_hair.Value : (-0.15) * wind01) * Quaternion.AxisAngle(_z, wave);
        }
    }

    public void _place(FlightState s, double pitch, bool riding)
    {
        var up = s.Up;
        // A pie, el rumbo suavizado (gira en curva); si no, el de la física.
        Vector3 heading = (_fwd.Length2 > 0.5) ? _fwd : s.Forward;
        var right = up.Cross(heading);
        right.Normalize();
        double cp = System.Math.Cos(pitch);
        double sp = System.Math.Sin(pitch);
        // "Adelante" del pecho y "arriba" de la cabeza tras inclinarse.
        var fwd = (heading * cp) + (up * sp);
        var pitchedUp = (up * cp) - (heading * sp);
        double bank = (riding ? s.Bank : s.Bank * 0.5) + _turnLean;
        double cb = System.Math.Cos(bank);
        double sb = System.Math.Sin(bank);
        var r = (right * cb) - (pitchedUp * sb);
        var u = (pitchedUp * cb) + (right * sb);
        // Rebote suave de los pasos: caminando sube al pasar sobre la pierna
        // de apoyo; corriendo es al revés (vuela entre pasos). Dos por vuelta.
        double c2 = System.Math.Cos(2L * _gait);
        double bob = (s.IsGrounded && (!riding)) ? _walkAmt * (0.003 * (1L - _runAmt) * c2 - 0.006 * _runAmt * c2) : 0.0;
        // Al aterrizar baja un poco (las rodillas se doblan). Se dibuja × 1,8
        // desde los pies (`primera_persona.md` §2): la raíz sube para que no
        // se hundan; montado no sube (la pelvis queda en la montura).
        const double k = 1.8;
        var p = s.Position + (up * (bob - 0.035 * _ride - 0.025 * _land - 0.05 * _crouchShown - 0.07 * _slide)) + (u * TravelerBody.RootLift(_ride)) - (heading * (EyesAhead * _eyesK));
        // Hecha bolita: el centro de la bolita apoyado en el suelo y el cuerpo
        // girando alrededor de él (no de la pelvis, `RollPose`).
        double ball = _tuck * (1L - _fall) * (1L - _ride);
        if (ball > 0.001)
        {
            var center = s.Position + (up * (RollPose.Radius - TravelerBody.FeetBelowCenter));
            var rooted = center - (((u * RollPose.CenterUp) + (fwd * RollPose.CenterFwd)) * k);
            p = p + ((rooted - p) * ball);
        }
        // Acostado, la cabeza está donde los ojos: el cuerpo queda atrás de la
        // vista y no delante.
        double flat = OwnEyes ? System.Math.Max(System.Math.Max(_swim, _under), System.Math.Max(_fall, _ride)) : 0.0;
        if (flat > 0.001)
        {
            var head = p + (u * (0.122 * k));
            p = p + ((EyeAt - (fwd * EyesAhead) - head) * flat);
        }
        Root.LocalTransform = Matrix4.Create(r.X * k, r.Y * k, r.Z * k, 0.0, u.X * k, u.Y * k, u.Z * k, 0.0, fwd.X * k, fwd.Y * k, fwd.Z * k, 0.0, p.X, p.Y, p.Z, 1.0);
    }

    /// <summary>
    /// Cada mano del crol que vuelve a entrar al agua (fin del recobro)
    /// deja su punto en [handSplashes].
    /// </summary>
    public void _handEntries(double before)
    {
        if (_swim < 0.6 || SwimPose.CrawlWeight(_swimMove) < 0.5)
        {
            return;
        }
        const double turn = 6.283185307179586;
        for (long i = 0; i < 2; i++)
        {
            double off = (i == 0) ? 0.0 : System.Math.PI;
            // El tirón empieza cuando la fase del brazo pasa por 0 (2π).
            if (D.Floor(((before + off) / turn)) != D.Floor(((_swimPhase + off) / turn)))
            {
                HandSplashes.Add(_elbows[i].GlobalTransform.Transformed3(Vector3.Create(0.0, -0.044, 0.0)));
            }
        }
        if (HandSplashes.Length > 8)
        {
            HandSplashes.RemoveRange(0L, HandSplashes.Length - 8);
        }
    }

    public static double _mix(double a, double b, double t)
    {
        return a + (b - a) * t;
    }
}
