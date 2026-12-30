// Traducido de features/resources/presentation/particles.dart.
#nullable disable
namespace Worldloom.Features.Resources.Presentation;


/// <summary>Una partícula: astilla, hoja, viruta, chispa, llama o humo.</summary>
public partial class P
{
    public readonly Vector3 Pos = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Vel = new Vector3(default(Vector3.CtorZero));
    public readonly Vector4 Color = new Vector4(default(Vector4.CtorZero));
    public double Age = 0.0;
    public double Life = 0.0;
    public double Size = 0.0;
    public double Spin = 0.0;
    public double Angle = 0.0;
    public double Gravity = 0.0;
    public double Drag = 0.0;
    public double Grow = 0.0;
    public bool Alive = false;
}

/// <summary>
/// Partículas de la fase 3 (`recursos.md` §5.8): un solo sistema con dos
/// tandas instanciadas (sólidas con luz, y brillantes sin luz: chispas,
/// llamas y humo). Tope de [maxEach] vivas por tanda; las más viejas se
/// reciclan antes. Todo nace y muere con fundido de tamaño o alfa.
/// </summary>
public partial class ParticleSystem
{
    public const long MaxEach = 300;
    public static readonly Matrix4 _zero = new Matrix4(default(Matrix4.CtorZero));
    public readonly Node Root = new Node(name: "particulas-fase3");
    public Node _solidNode;
    public Node _glowNode;
    public InstancedMesh _solid;
    public InstancedMesh _glow;
    public UnlitMaterial _glowMat;
    public readonly DartList<P> _solidP = new DartList<P>();
    public readonly DartList<P> _glowP = new DartList<P>();
    public long _nextSolid = 0;
    public long _nextGlow = 0;
    public readonly DartRandom _rng = new DartRandom(7L);
    /// <summary>Viento (u/s) que empuja hojas y humo.</summary>
    public Vector3 Wind = new Vector3(default(Vector3.CtorZero));
    public readonly Matrix4 _m = Matrix4.Identity();
    // Reusados (sin basura por partícula y cuadro).
    public readonly Vector3 _up = new Vector3(default(Vector3.CtorZero));
    // Reusados (sin basura por partícula y cuadro).
    public readonly Vector3 _d = new Vector3(default(Vector3.CtorZero));
    public readonly Quaternion _q = Quaternion.Identity();
    public readonly Vector4 _c = new Vector4(default(Vector4.CtorZero));

    public ParticleSystem()
    {
        _solid = new InstancedMesh(geometry: _geo(ResourceMeshes.Flame()), material: D.Also(new PhysicallyBasedMaterial(), o1_ =>
        {
            o1_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
            o1_.RoughnessFactor = 0.9;
        }));
        var o2_ = new UnlitMaterial();
        o2_.AlphaMode = AlphaMode.Blend;
        o2_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        _glowMat = o2_;
        _glow = new InstancedMesh(geometry: _geo(ResourceMeshes.Flame()), material: _glowMat);
        for (long i = 0; i < MaxEach; i++)
        {
            _solid.AddInstance(_zero, color: new Vector4(default(Vector4.CtorZero)));
            _glow.AddInstance(_zero, color: new Vector4(default(Vector4.CtorZero)));
            _solidP.Add(new P());
            _glowP.Add(new P());
        }
        var o3_ = new Node(name: "particulas");
        o3_.AddComponent(new InstancedMeshComponent(_solid));
        o3_.ShadowCastingMode = ShadowCastingMode.Off;
        o3_.Visible = false;
        _solidNode = o3_;
        var o4_ = new Node(name: "brillos");
        o4_.AddComponent(new InstancedMeshComponent(_glow));
        o4_.ShadowCastingMode = ShadowCastingMode.Off;
        o4_.Visible = false;
        _glowNode = o4_;
        var o5_ = Root;
        o5_.Add(_solidNode);
        o5_.Add(_glowNode);
    }

    public long Alive
    {
        get => _solidP.Where((P p) => p.Alive).Length + _glowP.Where((P p) => p.Alive).Length;
    }

    public static MeshGeometry _geo(MeshArrays m)
    {
        return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false);
    }

    public P _take(bool glow)
    {
        DartList<P> list = glow ? _glowP : _solidP;
        long i = glow ? _nextGlow : _nextSolid;
        // Busca una libre cerca del cursor; si no hay, recicla la siguiente
        // (la más vieja en orden de nacimiento).
        for (long k = 0; k < 8; k++)
        {
            long j = D.Mod((i + k), MaxEach);
            if (!list[j].Alive)
            {
                if (glow)
                {
                    _nextGlow = D.Mod((j + 1), MaxEach);
                }
                else
                {
                    _nextSolid = D.Mod((j + 1), MaxEach);
                }
                return list[j];
            }
        }
        if (glow)
        {
            _nextGlow = D.Mod((i + 1), MaxEach);
        }
        else
        {
            _nextSolid = D.Mod((i + 1), MaxEach);
        }
        return list[i];
    }

    public Vector3 _randUnit()
    {
        double z = _rng.NextDouble() * 2L - 1L;
        double a = _rng.NextDouble() * 2L * System.Math.PI;
        double r = System.Math.Sqrt(1L - z * z);
        return Vector3.Create(r * System.Math.Cos(a), r * System.Math.Sin(a), z);
    }

    /// <summary>Astillas de un golpe (6–10), saliendo hacia [out].</summary>
    public void Chips(Vector3 at, Vector3 @out, Vector3 up, Vector3 color = null, long count = 8, double speed = 0.6, double size = 1.0)
    {
        var c = color ?? Vector3.Create(0.78, 0.6, 0.38);
        for (long k = 0; k < count; k++)
        {
            var p = _take(false);
            p.Alive = true;
            p.Age = 0.0;
            p.Life = 0.6 + _rng.NextDouble() * 0.5;
            p.Size = (0.006 + _rng.NextDouble() * 0.006) * size;
            p.Gravity = 7.0;
            p.Drag = 0.5;
            p.Grow = 0.0;
            p.Spin = (_rng.NextDouble() - 0.5) * 20L;
            p.Pos.SetFrom(at);
            p.Vel.SetFrom((@out + (_randUnit() * 0.6) + (up * 0.5)).Normalized() * (speed * (0.6 + _rng.NextDouble() * 0.8)));
            double shade = 0.8 + _rng.NextDouble() * 0.3;
            p.Color.SetValues(c.X * shade, c.Y * shade, c.Z * shade, 1.0);
        }
    }

    /// <summary>Hojas que caen y vuelan con el viento (la copa que se deshace).</summary>
    public void Leaves(Vector3 center, double radius, Vector3 up, long count, Vector3 color = null)
    {
        var c = color ?? Vector3.Create(0.3, 0.5, 0.2);
        for (long k = 0; k < count; k++)
        {
            var p = _take(false);
            p.Alive = true;
            p.Age = 0.0;
            p.Life = 2L + _rng.NextDouble();
            p.Size = 0.012 + _rng.NextDouble() * 0.01;
            p.Gravity = 1.2;
            p.Drag = 2.5;
            p.Grow = 0.0;
            p.Spin = (_rng.NextDouble() - 0.5) * 8L;
            p.Pos.SetFrom(center + (_randUnit() * (radius * _rng.NextDouble())));
            p.Vel.SetFrom((_randUnit() * 0.4) + (up * 0.3));
            double shade = 0.75 + _rng.NextDouble() * 0.4;
            p.Color.SetValues(c.X * shade, c.Y * shade, c.Z * shade, 1.0);
        }
    }

    /// <summary>
    /// Llama de fuego o antorcha: [scale] 1 = fogata.
    /// [bright] &gt; 1 la hace más brillante que el blanco (el bloom la abre;
    /// la antorcha de día, `recursos.md` §7.3).
    /// </summary>
    public void Flame(Vector3 at, Vector3 up, double scale, Vector3 lean = null, double bright = 1.0)
    {
        var p = _take(true);
        p.Alive = true;
        p.Age = 0.0;
        p.Life = 0.45 + _rng.NextDouble() * 0.3;
        p.Size = (0.018 + _rng.NextDouble() * 0.012) * scale;
        p.Gravity = (-0.6) * scale;
        p.Drag = 1.5;
        p.Grow = -0.6;
        p.Spin = (_rng.NextDouble() - 0.5) * 3L;
        p.Pos.SetFrom(at + (_randUnit() * (0.01 * scale)));
        p.Vel.SetFrom((up * (0.08 * scale)) + (lean ?? new Vector3(default(Vector3.CtorZero))));
        double hot = _rng.NextDouble();
        p.Color.SetValues(bright, (0.45 + 0.45 * hot) * bright, (0.12 + 0.3 * hot) * bright, 0.85);
    }

    public void Spark(Vector3 at, Vector3 up, double scale)
    {
        var p = _take(true);
        p.Alive = true;
        p.Age = 0.0;
        p.Life = 0.8 + _rng.NextDouble() * 0.8;
        p.Size = 0.003 * scale;
        p.Gravity = -0.25;
        p.Drag = 0.8;
        p.Grow = 0.0;
        p.Spin = 0.0;
        p.Pos.SetFrom(at);
        p.Vel.SetFrom((up * (0.15 + _rng.NextDouble() * 0.15) * scale) + (_randUnit() * 0.05));
        p.Color.SetValues(1.0, 0.7, 0.25, 1.0);
    }

    /// <summary>
    /// Chispas de un martillazo en el yunque (`estaciones.md` §3): saltan
    /// de [at] hacia arriba y a los lados, caen con gravedad y se apagan.
    /// </summary>
    public void ForgeSparks(Vector3 at, Vector3 up, long count)
    {
        for (long k = 0; k < count; k++)
        {
            var p = _take(true);
            p.Alive = true;
            p.Age = 0.0;
            p.Life = 0.35 + _rng.NextDouble() * 0.35;
            p.Size = 0.0028 + _rng.NextDouble() * 0.0018;
            p.Gravity = 5.0;
            p.Drag = 0.4;
            p.Grow = -0.8;
            p.Spin = 0.0;
            p.Pos.SetFrom(at);
            p.Vel.SetFrom(((up * 0.9) + (_randUnit() * 0.7)).Normalized() * (0.9 + _rng.NextDouble() * 0.9));
            double hot = _rng.NextDouble();
            p.Color.SetValues(1.4, 0.75 + 0.35 * hot, 0.25 + 0.25 * hot, 1.0);
        }
    }

    /// <summary>
    /// Destello al recoger (`recursos.md` §5.9): chispas cálidas que se
    /// abren en anillo y se apagan rápido, para que se note en la mano.
    /// </summary>
    public void Glint(Vector3 at, Vector3 up, long count = 10)
    {
        for (long k = 0; k < count; k++)
        {
            var p = _take(true);
            p.Alive = true;
            p.Age = 0.0;
            p.Life = 0.3 + _rng.NextDouble() * 0.2;
            p.Size = 0.005 + _rng.NextDouble() * 0.003;
            p.Gravity = 0.0;
            p.Drag = 6.0;
            p.Grow = 0.0;
            p.Spin = 0.0;
            p.Pos.SetFrom(at);
            p.Vel.SetFrom((_randUnit() * (0.5 + _rng.NextDouble() * 0.3)) + (up * 0.1));
            p.Color.SetValues(1.0, 0.92, 0.6, 1.0);
        }
    }

    /// <summary>
    /// Magia al guardar, domar o invocar una criatura (`criaturas.md`
    /// §7.1.1): chispas que salen de todo su cuerpo ([body], [radius]) y
    /// vuelan al pecho del jugador ([hand]), achicándose al llegar. Con
    /// [absorb] en false, al revés: salen de la mano y forman el cuerpo.
    /// [color]: 0xRRGGBB (se aclara hacia el blanco).
    /// </summary>
    public void Magic(Vector3 body, double radius, Vector3 hand, bool absorb = true, long color = 10479359)
    {
        long count = D.Round(D.Clamp((double)(36L + 30L * radius), 36L, 110L));
        double r = (double)((D.Shr(color, 16)) & 0xff) / 255;
        double g = (double)((D.Shr(color, 8)) & 0xff) / 255;
        double b = (double)(color & 0xff) / 255;
        for (long k = 0; k < count; k++)
        {
            double life = 0.55 + _rng.NextDouble() * 0.35;
            var cloud = body + (_randUnit() * (radius * System.Math.Sqrt(_rng.NextDouble())));
            Vector3 from = absorb ? cloud : hand + (_randUnit() * 0.04);
            Vector3 to = absorb ? hand + (_randUnit() * 0.04) : cloud;
            var p = _take(true);
            p.Alive = true;
            // Salen escalonadas: la nube se deshace (o se arma) de a poco.
            p.Age = (-_rng.NextDouble()) * 0.25;
            p.Life = life;
            p.Size = 0.008 + _rng.NextDouble() * 0.01;
            p.Gravity = 0.0;
            p.Drag = 0.0;
            p.Grow = absorb ? -0.7 : 0.6;
            p.Spin = (_rng.NextDouble() - 0.5) * 6L;
            p.Pos.SetFrom(from);
            p.Vel.SetFrom(D.Also((to - from), o6_ => { o6_.Scale(1L / life); }));
            double white = 0.35 + _rng.NextDouble() * 0.5;
            p.Color.SetValues(r + (1L - r) * white, g + (1L - g) * white, b + (1L - b) * white, 0.9);
        }
    }

    public void Smoke(Vector3 at, Vector3 up)
    {
        var p = _take(true);
        p.Alive = true;
        p.Age = 0.0;
        p.Life = 3L + _rng.NextDouble() * 1.5;
        p.Size = 0.02;
        p.Gravity = -0.12;
        p.Drag = 0.6;
        p.Grow = 1.4;
        p.Spin = (_rng.NextDouble() - 0.5);
        p.Pos.SetFrom(at);
        p.Vel.SetFrom(up * 0.06);
        p.Color.SetValues(0.55, 0.55, 0.58, 0.16);
    }

    /// <summary>
    /// Una gota de grasa que cae de la brocheta al fuego
    /// (`pesca_y_cocina.md` §6.3). Sólida, dorada, cae rápido.
    /// </summary>
    public void Drip(Vector3 at, Vector3 up)
    {
        var p = _take(false);
        p.Alive = true;
        p.Age = 0.0;
        p.Life = 0.3;
        p.Size = 0.0022;
        p.Gravity = 0.9;
        p.Drag = 0.0;
        p.Grow = 0.0;
        p.Spin = 0.0;
        p.Pos.SetFrom(at);
        p.Vel.SetFrom(up * (-0.05));
        p.Color.SetValues(0.95, 0.72, 0.28, 1.0);
    }

    /// <summary>
    /// Una bocanada de vapor de la olla o de humo de lo que se cocina
    /// (`pesca_y_cocina.md` §6.3, §6.4). [dark] 0 vapor blanco, 1 humo de
    /// quemado; [strength] 0..1 su opacidad.
    /// </summary>
    public void Vapor(Vector3 at, Vector3 up, double strength = 1.0, double dark = 0.0)
    {
        var p = _take(true);
        p.Alive = true;
        p.Age = 0.0;
        p.Life = 1.8 + _rng.NextDouble() * 1.0;
        p.Size = 0.012 + _rng.NextDouble() * 0.006;
        p.Gravity = -0.18;
        p.Drag = 0.9;
        p.Grow = 2.6;
        p.Spin = (_rng.NextDouble() - 0.5) * 1.5;
        p.Pos.SetFrom(at + (_randUnit() * 0.006));
        p.Vel.SetFrom((up * 0.05) + (_randUnit() * 0.01));
        double g = 0.95 - 0.7 * dark;
        p.Color.SetValues(g, g, g * 1.02, (0.4 + 0.15 * dark) * strength);
    }

    /// <summary>Vapor de la antorcha al bucear.</summary>
    public void Steam(Vector3 at, Vector3 up)
    {
        for (long k = 0; k < 12; k++)
        {
            var p = _take(true);
            p.Alive = true;
            p.Age = 0.0;
            p.Life = 1L + _rng.NextDouble();
            p.Size = 0.01;
            p.Gravity = -0.4;
            p.Drag = 1.0;
            p.Grow = 1.2;
            p.Spin = 0.0;
            p.Pos.SetFrom(at);
            p.Vel.SetFrom((up * 0.15) + (_randUnit() * 0.1));
            p.Color.SetValues(0.92, 0.94, 0.96, 0.35);
        }
    }

    /// <summary>Polvo al colocar algo.</summary>
    public void Dust(Vector3 at, Vector3 up)
    {
        for (long k = 0; k < 10; k++)
        {
            var p = _take(true);
            p.Alive = true;
            p.Age = 0.0;
            p.Life = 0.8;
            p.Size = 0.012;
            p.Gravity = 0.3;
            p.Drag = 2.0;
            p.Grow = 0.8;
            p.Spin = 0.0;
            p.Pos.SetFrom(at);
            var @out = _randUnit();
            p.Vel.SetFrom(((@out - (up * @out.Dot(up))) * 0.3) + (up * 0.05));
            p.Color.SetValues(0.7, 0.62, 0.5, 0.35);
        }
    }

    /// <summary>Avanza [dt] y sube las instancias que cambiaron.</summary>
    public void Update(double dt, Vector3 camera)
    {
        _solidNode.Visible = _step(_solidP, _solid, dt, camera);
        _glowNode.Visible = _step(_glowP, _glow, dt, camera);
    }

    /// <summary>Devuelve si queda alguna viva (si no, la tanda no se dibuja).</summary>
    public bool _step(DartList<P> list, InstancedMesh mesh, double dt, Vector3 camera)
    {
        bool any = false;
        for (long i = 0; i < list.Length; i++)
        {
            var p = list[i];
            if (!p.Alive)
            {
                continue;
            }
            p.Age += dt;
            if (p.Age < 0L)
            {
                // Todavía no sale (salida escalonada de [magic]).
                mesh.SetInstanceTransform(i, _zero);
                any = true;
                continue;
            }
            if (p.Age >= p.Life)
            {
                p.Alive = false;
                mesh.SetInstanceTransform(i, _zero);
                continue;
            }
            any = true;
            var o7_ = _up;
            o7_.SetFrom(p.Pos);
            o7_.Normalize();
            // Gravedad hacia el centro y arrastre hacia el viento.
            p.Vel.AddScaled(_up, (-p.Gravity) * dt);
            var o8_ = _d;
            o8_.SetFrom(Wind);
            o8_.Sub(p.Vel);
            p.Vel.AddScaled(_d, p.Drag * dt * 0.3);
            p.Pos.AddScaled(p.Vel, dt);
            p.Angle += p.Spin * dt;
            double t = p.Age / p.Life;
            // Nace y muere con fundido de tamaño.
            double fade = System.Math.Min(1.0, System.Math.Min(t * 6L, (1L - t) * 3L));
            double s = p.Size * (1L + p.Grow * t) * fade;
            _setFromTwo(_q, _up);
            _spinY(_q, p.Angle);
            var o9_ = _m;
            o9_.SetFromTranslationRotation(p.Pos, _q);
            o9_.ScaleByDouble(s, s * 1.4, s, 1.0);
            mesh.SetInstanceTransform(i, _m);
            if (p.Color.W < 1L)
            {
                _c.SetValues(p.Color.X, p.Color.Y, p.Color.Z, p.Color.W * fade);
                mesh.SetInstanceColor(i, _c);
            }
            else
            {
                mesh.SetInstanceColor(i, p.Color);
            }
        }
        return any;
    }

    /// <summary>q = q · giro de [angle] en su Y local (sin reservar memoria).</summary>
    public static void _spinY(Quaternion q, double angle)
    {
        double s = System.Math.Sin(angle / 2L);
        double c = System.Math.Cos(angle / 2L);
        double x = q.X;
        double y = q.Y;
        double z = q.Z;
        double w = q.W;
        q.SetValues(c * x - s * z, c * y + s * w, c * z + s * x, c * w - s * y);
    }

    /// <summary>Gira +Y hasta [to] (unitario) sin reservar memoria.</summary>
    public static void _setFromTwo(Quaternion q, Vector3 to)
    {
        // q = (Y × to, 1 + Y·to), normalizado; con to ≈ −Y, media vuelta en X.
        double w = 1L + to.Y;
        if (w < 1e-6)
        {
            q.SetValues(1.0, 0.0, 0.0, 0.0);
            return;
        }
        q.SetValues(to.Z, 0.0, -to.X, w);
        q.Normalize();
    }
}
