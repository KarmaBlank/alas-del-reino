#nullable disable
namespace Worldloom.Dibujo;

using Godot;
using RS = Godot.RenderingServer;
using Node = Worldloom.Motor.Node;
using Material = Worldloom.Motor.Material;
using Skin = Worldloom.Motor.Skin;
using Aabb3 = Worldloom.Engine.VectorMath.Aabb3;
using Vec3 = Worldloom.Engine.VectorMath.Vector3;

/// <summary>Desde dónde se mira en este cuadro.</summary>
public sealed class Vista
{
    public Vector3 Position, Look, Up, Right;
    public float TanX, TanY, Near, Far;
    /// <summary>El recuadro que se dibuja, en −1 a 1 (el espejo, solo donde hay agua).</summary>
    public float X0 = -1, X1 = 1, Y0 = -1, Y1 = 1;
    /// <summary>Seis planos (4 números cada uno); adentro es positivo.</summary>
    public readonly double[] Planes = new double[24];
    public Occlusion Occluder;

    public void Take(Motor.Camera c, float aspect)
    {
        Position = Mates.V(c.Position);
        Look = Mates.V(c.Forward).Normalized();
        Right = Mates.V(c.Up).Cross(Look).Normalized();
        Up = Look.Cross(Right).Normalized();
        Mirrored = false;
        var p = (PerspectiveProjection)c.Projection;
        (Near, Far) = ((float)p.Near, (float)p.Far);
        TanY = (float)System.Math.Tan(p.FovRadiansY / 2);
        TanX = TanY * aspect;
        Put(0, Look, -Look.Dot(Position) - Near);
        Put(1, -Look, Look.Dot(Position) + Far);
        Side(2, Right, TanX); Side(3, -Right, TanX); Side(4, Up, TanY); Side(5, -Up, TanY);
    }
    void Side(int i, Vector3 axis, float tan)
    {
        var n = (Look * tan + axis).Normalized();
        Put(i, n, -n.Dot(Position));
    }
    void Put(int i, Vector3 n, float d) => (Planes[i * 4], Planes[i * 4 + 1], Planes[i * 4 + 2], Planes[i * 4 + 3]) = (n.X, n.Y, n.Z, d);

    /// <summary>La misma mirada del otro lado del plano `n·x + d = 0`.</summary>
    public void Mirror(Vista e, Vector3 n, float d)
    {
        Position = e.Position - n * (2 * (n.Dot(e.Position) + d));
        Look = e.Look - n * (2 * n.Dot(e.Look));
        Up = e.Up - n * (2 * n.Dot(e.Up));
        Right = Up.Cross(Look).Normalized();
        (Near, Far, TanX, TanY) = (e.Near, e.Far, e.TanX, e.TanY);
    }

    /// <summary>Que entre también lo que solo se ve en el espejo del agua.</summary>
    public void Include(Vista other)
    {
        Mirrored = true;
        var up = Position.Normalized();
        var ahead = Look - up * Look.Dot(up);
        // Mirando casi derecho abajo o arriba: todo lo de alrededor.
        for (var i = 0; i < 6; i++) Put(i, Vector3.Zero, 1);
        if (ahead.Length() < 0.2f) return;
        ahead = ahead.Normalized();
        var side = up.Cross(ahead).Normalized();
        float left = 0, right = 0;
        foreach (var e in new[] { this, other })
            for (var i = 0; i < 4; i++)
            {
                var ray = e.Look + e.Right * ((i & 1) == 0 ? e.X0 : e.X1) * e.TanX + e.Up * ((i >> 1) == 0 ? e.Y0 : e.Y1) * e.TanY;
                var a = System.MathF.Atan2(ray.Dot(side), ray.Dot(ahead));
                (left, right) = (System.Math.Min(left, a), System.Math.Max(right, a));
            }
        if (right < 1.5f) Wall(2, ahead * System.MathF.Sin(right) - side * System.MathF.Cos(right));
        if (left > -1.5f) Wall(3, ahead * System.MathF.Sin(-left) + side * System.MathF.Cos(left));
    }
    void Wall(int i, Vector3 n) => Put(i, n, -n.Dot(Position));

    /// <summary>Hay un espejo a la vista en este cuadro.</summary>
    public bool Mirrored;

    public bool Sees(Vector3 c, float r)
    {
        for (var i = 0; i < 24; i += 4)
            if (Planes[i] * c.X + Planes[i + 1] * c.Y + Planes[i + 2] * c.Z + Planes[i + 3] < -r) return false;
        return true;
    }

    // Los lados del volumen desde donde algo puede echar sombra en cuadro: el
    // de la vista (hasta donde hay sombras) alargado hacia el sol.
    readonly List<(Vector3 N, float D)> _shade = [];

    /// <summary>Arma ese volumen para una luz que viaja en [light].</summary>
    public void Shine(Vector3 light, float reach)
    {
        _shade.Clear();
        System.Span<(Vector3 N, float D)> all = stackalloc (Vector3, float)[6];
        for (var i = 0; i < 6; i++) all[i] = (new((float)Planes[i * 4], (float)Planes[i * 4 + 1], (float)Planes[i * 4 + 2]), (float)Planes[i * 4 + 3]);
        all[1] = (-Look, Look.Dot(Position) + reach);
        foreach (var a in all)
        {
            var along = a.N.Dot(light);
            // Lo que ya está afuera de este lado y la luz no lo mete.
            if (along <= 0) { _shade.Add(a); continue; }
            // El lado que la luz sí cruza no descarta solo: su suma con uno que
            // no cruza da el borde de la sombra, paralelo a la luz.
            foreach (var b in all)
            {
                var other = b.N.Dot(light);
                if (other >= 0) continue;
                var k = -other / along;
                var n = b.N + a.N * k;
                var size = n.Length();
                if (size > 1e-4f) _shade.Add((n / size, (b.D + a.D * k) / size));
            }
        }
    }

    /// <summary>La sombra de esa caja puede caer en lo que se ve.</summary>
    public bool Shades(Vector3 mid, Vector3 half)
    {
        foreach (var (n, d) in _shade)
            if (n.Dot(mid) + d < -(System.Math.Abs(n.X) * half.X + System.Math.Abs(n.Y) * half.Y + System.Math.Abs(n.Z) * half.Z)) return false;
        return true;
    }
}

/// <summary>
/// Lleva la escena del juego (`Motor`) a Godot. Una vez por cuadro recoge
/// solo lo que cambió; nada del juego sabe que esto existe.
/// </summary>
public sealed class Dibujante
{
    public static Rid Scenario;
    readonly Rid _camera, _environment, _sky, _skyMesh, _skyMaterial;
    readonly Rid _viewport;
    readonly Efectos _effects;
    readonly Contacto _contact;
    readonly Rayos _rays;
    readonly Dictionary<PlanarReflectorComponent, Espejo> _mirrors = [];
    public double GpuMs => _effects.GpuMs;
    /// <summary>Lo que tardan los reflejos del agua: van en su propia vista.</summary>
    public double MirrorMs { get { double t = 0; foreach (var m in _mirrors.Values) t += m.GpuMs; return t; } }
    public double ArmMs => _effects.ArmMs;
    public readonly Vista Eye = new();
    Motor.Scene _scene;
    double _skyClock = 1e9;

    /// <summary>Lo de un nodo que está en Godot.</summary>
    sealed class Pieza
    {
        public Rid[] Items = [];
        // La que hace la sombra en su lugar, si tiene.
        public Rid[] Stand = [];
        public Motor.Mesh Mesh;
        public bool Shown;
        public Skin Skin;
        public Rid Skeleton;
        public int Bones;
        // Para no dar sombra cuando no puede caer en cuadro.
        public RS.ShadowCastingSetting[] Casts = [];
        public Aabb3[] Bounds = [];
        public Vector3 Mid, Half;
        public bool Shades = true;
    }
    // Las piezas quietas que dan sombra.
    readonly HashSet<Node> _casters = [];

    public Dibujante(Rid viewport)
    {
        _viewport = viewport;
        AddGlobals();
        Scenario = RS.ScenarioCreate();
        _camera = RS.CameraCreate();
        _environment = RS.EnvironmentCreate();
        RS.EnvironmentSetBackground(_environment, RS.EnvironmentBG.Color);
        RS.EnvironmentSetBgColor(_environment, Colors.Black);
        RS.EnvironmentSetAmbientLight(_environment, Colors.Black, RS.EnvironmentAmbientSource.Disabled);
        RS.EnvironmentSetTonemap(_environment, RS.EnvironmentToneMapper.Linear, 1, 1);
        RS.ScenarioSetEnvironment(Scenario, _environment);
        _effects = new Efectos(viewport) { Eye = Eye };
        var compositor = RS.CompositorCreate();
        _contact = new Contacto { From = _effects };
        RS.CompositorSetCompositorEffects(compositor, [_contact.GetRid(), _effects.GetRid()]);
        RS.CameraSetCompositor(_camera, compositor);
        RS.CameraSetCullMask(_camera, 0x3FFFF);

        // El sol siempre está encendido: con él los materiales suman también
        // la luz del cielo. Su color y su fuerza van en `wl_sun_light`.
        // Cada vista con sol dibuja sus propios mapas de sombra. El reflejo tiene
        // su sol aparte, con la mitad de cortes: antes pagaba los cuatro otra vez
        // (`rendimiento.md` §11). Cada uno se ve solo en su capa.
        for (var i = 0; i < 2; i++)
        {
            var light = _sunLights[i] = RS.DirectionalLightCreate();
            _suns[i] = RS.InstanceCreate2(light, Scenario);
            RS.InstanceSetLayerMask(_suns[i], i == 0 ? OnlyEye : Espejo.First | Espejo.Second);
            RS.LightDirectionalSetShadowMode(light, i == 0 ? RS.LightDirectionalShadowMode.Parallel4Splits : RS.LightDirectionalShadowMode.Parallel2Splits);
            RS.LightDirectionalSetBlendSplits(light, true);
        }
        PutShadows();

        _skyMesh = RS.MeshCreate();
        using var a = new Godot.Collections.Array();
        a.Resize((int)RS.ArrayType.Max);
        a[(int)RS.ArrayType.Vertex] = new Vector3[] { new(-1, -1, 0), new(3, -1, 0), new(-1, 3, 0) };
        RS.MeshAddSurfaceFromArrays(_skyMesh, RS.PrimitiveType.Triangles, a);
        _sky = RS.InstanceCreate2(_skyMesh, Scenario);
        _skyMaterial = RS.MaterialCreate();
        _skyShader = GD.Load<Godot.Shader>("res://assets/materials/cielo.gdshader");
        RS.MaterialSetShader(_skyMaterial, _skyShader.GetRid());
        // Antes que todo lo transparente: los cúmulos del horizonte van encima (`clouds.md` §18).
        RS.MaterialSetRenderPriority(_skyMaterial, -127);
        RS.InstanceGeometrySetMaterialOverride(_sky, _skyMaterial);
        RS.InstanceSetIgnoreCulling(_sky, true);
        RS.InstanceGeometrySetCastShadowsSetting(_sky, RS.ShadowCastingSetting.Off);

        _rays = new Rayos(Scenario);

        RS.ViewportSetScenario(viewport, Scenario);
        RS.ViewportAttachCamera(viewport, _camera);
    }
    /// <summary>La capa que solo ve la cámara: los espejos la dejan fuera.</summary>
    const uint OnlyEye = 1u << 17;
    readonly Rid[] _sunLights = new Rid[2], _suns = new Rid[2];
    int _shadows = -1;

    // Sombras Bajas, Medias o Altas (`opciones_graficas.md` §2).
    void PutShadows()
    {
        var level = Features.Graphics.Domain.GraphicsOptions.Current.Shadows;
        if (level == _shadows) return;
        _shadows = level;
        RS.DirectionalShadowAtlasSetSize(level == 0 ? 2048 : 4096, false);
        var soft = (System.Environment.GetEnvironmentVariable("WL_BORDE") ?? (level == 0 ? "1,1.5" : level == 1 ? "2,2" : "3,2")).Split(',');
        RS.DirectionalSoftShadowFilterSetQuality((RS.ShadowQuality)int.Parse(soft[0]));
        foreach (var l in _sunLights) RS.LightSetParam(l, RS.LightParam.ShadowBlur, float.Parse(soft[1], System.Globalization.CultureInfo.InvariantCulture));
    }
    readonly Godot.Shader _skyShader;

    // ── Los números de todo el juego ───────────────────────────────────

    static readonly string[] Vec4s = ["wl_sun_direction", "wl_sun_light", "wl_sky_zenith", "wl_sky_horizon", "wl_sky_ground",
        "wl_sky_sun_direction", "wl_sky_sun_color", "wl_fog_color", "wl_fog_params", "wl_fog_sun",
        "wl_lights_info", "wl_cloud_at", "wl_cloud_x", "wl_cloud_y", "wl_mirror_a", "wl_mirror_b", "wl_sh0", "wl_sh1", "wl_sh2", "wl_sh3", "wl_sh4", "wl_sh5", "wl_sh6", "wl_sh7", "wl_sh8"];

    static void AddGlobals()
    {
        foreach (var n in Vec4s) RS.GlobalShaderParameterAdd(n, RS.GlobalShaderParameterType.Vec4, new Vector4());
        RS.GlobalShaderParameterAdd("wl_cloud_map", RS.GlobalShaderParameterType.Sampler2D, default(Rid));
        RS.GlobalShaderParameterAdd("wl_lights", RS.GlobalShaderParameterType.Sampler2D, default(Rid));
        RS.GlobalShaderParameterAdd("wl_env_intensity", RS.GlobalShaderParameterType.Float, 0f);
        RS.GlobalShaderParameterAdd("wl_night", RS.GlobalShaderParameterType.Vec4, Vector4.Zero);
        RS.GlobalShaderParameterAdd("wl_env_transform", RS.GlobalShaderParameterType.Mat3, Basis.Identity);
    }

    readonly Dictionary<string, Vector4> _globals = [];
    void Global(string name, Vec3 v, double w = 0, double k = 1) =>
        Global(name, new Vector4((float)(v.X * k), (float)(v.Y * k), (float)(v.Z * k), (float)w));
    void Global(string name, Vector4 v)
    {
        if (_globals.TryGetValue(name, out var was) && was == v) return;
        RS.GlobalShaderParameterSet(name, _globals[name] = v);
    }

    ImageTexture _cloudMap;
    long _cloudVersion = -1;

    /// <summary>La sombra de las nubes en el suelo (`CloudShade`): se sube solo cuando hay un plano nuevo.</summary>
    void PutCloudShade()
    {
        var now = Features.Sky.Domain.CloudShade.Now;
        if (now == null) { Global("wl_cloud_at", Vector4.Zero); _cloudVersion = -1; return; }
        if (now.Version == _cloudVersion) return;
        _cloudVersion = now.Version;
        const int n = Features.Sky.Domain.CloudShade.Size;
        var i = Sueltas.Sent(Image.CreateFromData(n, n, false, Image.Format.Rg8, now.Cells));
        if (_cloudMap != null) _cloudMap.Update(i);
        else RS.GlobalShaderParameterSet("wl_cloud_map", (_cloudMap = ImageTexture.CreateFromImage(i)).GetRid());
        Global("wl_cloud_at", new Vector4(now.At.X, now.At.Y, now.At.Z, (float)Features.Sky.Domain.CloudShade.Half));
        Global("wl_cloud_x", new Vector4(now.X.X, now.X.Y, now.X.Z, 0));
        Global("wl_cloud_y", new Vector4(now.Y.X, now.Y.Y, now.Y.Z, 0));
    }

    void PutLook(Motor.Scene s, double dt)
    {
        PutCloudShade();
        var sun = s.DirectionalLight;
        Global("wl_sun_direction", sun?.Direction ?? Vec3.Create(0, -1, 0));
        Global("wl_sun_light", sun?.Color ?? Vec3.All(0), 0, sun?.Intensity ?? 0);
        var dir = sun != null ? Mates.V(sun.Direction).Normalized() : Vector3.Down;
        for (var k = 0; k < 2; k++)
        {
            var light = _sunLights[k];
            RS.InstanceSetTransform(_suns[k], new Transform3D(Basis.LookingAt(dir, System.Math.Abs(dir.Y) > 0.99f ? Vector3.Right : Vector3.Up), Vector3.Zero));
            RS.LightSetShadow(light, (sun?.CastsShadow ?? false) && !Sonda.Hides("sombra") && !(k == 1 && Sonda.Hides("sombra-espejo")));
            if (sun != null)
            {
                RS.LightSetParam(light, RS.LightParam.ShadowMaxDistance, (float)sun.ShadowMaxDistance);
                RS.LightSetParam(light, RS.LightParam.ShadowFadeStart, (float)(1 - sun.ShadowFadeRange / sun.ShadowMaxDistance));
                // Los cortes de siempre: entre parejos y logarítmicos.
                int parts = k == 0 ? 4 : 2;
                for (var i = 1; i < parts; i++)
                {
                    double p = i / (double)parts, far = sun.ShadowMaxDistance, near = 0.1;
                    var cut = near * System.Math.Pow(far / near, p) * sun.ShadowCascadeSplitLambda + (near + (far - near) * p) * (1 - sun.ShadowCascadeSplitLambda);
                    RS.LightSetParam(light, RS.LightParam.ShadowSplit1Offset + i - 1, (float)(cut / far));
                }
                RS.LightSetParam(light, RS.LightParam.ShadowOpacity, (float)sun.ShadowStrength);
                // El margen de verdad lo pone cada material (`WlShadowOffset`).
                RS.LightSetParam(light, RS.LightParam.ShadowBias, 0.02f);
                RS.LightSetParam(light, RS.LightParam.ShadowNormalBias, 0);
                // Las mallas van al revés por el espejo de la cámara, y la luz no lo
                // tiene: sin esto daría sombra la cara de atrás de cada cosa.
                RS.LightSetReverseCullFaceMode(light, true);
            }
        }
        if (s.EnvironmentIntensity is var e && e != _env) RS.GlobalShaderParameterSet("wl_env_intensity", (float)(_env = e));
        if (s.NightFill is var (nx, ny, nz) && (nx, ny, nz) != _night) { _night = (nx, ny, nz); RS.GlobalShaderParameterSet("wl_night", new Vector4((float)nx, (float)ny, (float)nz, 0)); }
        var m = s.EnvironmentTransform.Storage;
        var b = new Basis(new Vector3(m[0], m[1], m[2]), new Vector3(m[3], m[4], m[5]), new Vector3(m[6], m[7], m[8]));
        if (b != _turn) RS.GlobalShaderParameterSet("wl_env_transform", _turn = b);
        if (s.Skybox?.Source is { } sky)
        {
            Global("wl_sky_zenith", sky.ZenithColor);
            Global("wl_sky_horizon", sky.HorizonColor);
            Global("wl_sky_ground", sky.GroundColor);
            Global("wl_sky_sun_direction", sky.SunDirection, sky.SunSharpness);
            Global("wl_sky_sun_color", sky.SunColor);
            RS.MaterialSetParam(_skyMaterial, "u_intensity", (float)s.Skybox.Intensity);
        }
        RS.InstanceSetVisible(_sky, s.Skybox != null);
        var f = s.Fog;
        Global("wl_fog_color", f.Color, f.MaxOpacity);
        Global("wl_fog_params", new Vector4((float)f.Density, (float)f.Start, (float)f.SkyColorInfluence, f.Enabled ? 1 : 0));
        Global("wl_fog_sun", sun?.Color ?? Vec3.All(0), f.SunInScatterExponent, (sun?.Intensity ?? 0) * f.SunInScatter);
        _skyClock += dt;
        if (s.SkyEnvironment is { } env && _skyClock >= env.Interval)
        {
            _skyClock = 0;
            env.Bake();
            for (var i = 0; i < 9; i++)
                Global("wl_sh" + i, new Vector4((float)env.Terms[i * 3], (float)env.Terms[i * 3 + 1], (float)env.Terms[i * 3 + 2], 0));
        }
    }
    (double, double, double) _night;
    double _env = -1;
    Basis _turn;

    // ── Un cuadro ──────────────────────────────────────────────────────

    public void Draw(Motor.Scene s, Vector2 size, float scale, double dt)
    {
        PutShadows();
        Sonda.Lap();
        EnPlaca.Sweep();
        RS.ViewportSetDisable3D(_viewport, s?.Camera == null);
        if (s != _scene)
        {
            if (_scene != null) { Forget(_scene.Root); foreach (var g in _scene.Gone) Forget(g); foreach (var c in _scene.Render.Instanced) { c.Drawn?.Dispose(); c.Drawn = null; } }
            _scene = s;
            _skyClock = 1e9;
        }
        if (s?.Camera == null) return;
        s.OnFrameView?.Invoke(s.Camera.GetFrustum(new Size(size.X, size.Y)));
        Eye.Take(s.Camera, size.X / size.Y);
        Eye.Occluder = Occlusion.ForEye(s.Camera.Position, true);
        // El juego mira con la derecha al otro lado que Godot: se le da la
        // cámara espejada y la imagen sale al derecho.
        RS.CameraSetTransform(_camera, new Transform3D(new Basis(Eye.Right, Eye.Up, -Eye.Look), Eye.Position));
        RS.CameraSetPerspective(_camera, Mathf.RadToDeg(2 * System.MathF.Atan(Eye.TanY)), Eye.Near, Eye.Far);
        PutLook(s, dt);

        foreach (var g in s.Gone) if (g.Scene != s) Forget(g);
        s.Gone.Clear();
        (Copias.Drawn, Copias.Moved) = (0, 0);
        Sonda.Lap("dibujo: ambiente");
        Sync(s.Root, true, false);
        Sonda.Lap("dibujo: nodos");
        Skins();
        Sonda.Lap("dibujo: huesos");
        Mirrors(s, size, scale);
        Sonda.Lap("dibujo: espejos");
        if (s.DirectionalLight is { CastsShadow: true } sun) Eye.Shine(Mates.V(sun.Direction).Normalized(), (float)sun.ShadowMaxDistance);
        Shade();
        Sonda.Lap("dibujo: quién da sombra");
        foreach (var c in s.Render.Instanced)
        {
            c.Drawn ??= new Copias(c, Scenario);
            ((Copias)c.Drawn).Update(Eye);
        }
        Sonda.Lap("dibujo: copias");
        Lights(s);
        Acabado.TakeDirty();
        _effects.Take(s);
        _contact.Take(s);
        _rays.Take(s);
        Sonda.Lap("dibujo: materiales y luces");
        s.PacedFrameCount++;
    }

    // El mar y un lago (el más cercano, o el de la cueva).
    void Mirrors(Motor.Scene s, Vector2 size, float scale)
    {
        // Los de un mundo que ya se cerró.
        foreach (var (k, old) in _mirrors)
            if (!s.Render.Reflectors.Contains(k)) { old.Dispose(); _mirrors.Remove(k); }
        foreach (var c in s.Render.Reflectors)
        {
            if (!_mirrors.TryGetValue(c, out var m))
                _mirrors[c] = m = new Espejo(c, Scenario, _viewport, c.Slot == 0 ? Espejo.First : Espejo.Second);
            if (m.Update(Eye, size * scale)) Eye.Include(m.Eye);
        }
    }

    public static bool ShownInTree(Node n)
    {
        for (; n != null; n = n.Parent) if (!n.Visible) return false;
        return true;
    }

    // ── Nodos ──────────────────────────────────────────────────────────

    readonly HashSet<Node> _skinned = [];

    void Sync(Node n, bool parentShown, bool force)
    {
        if (!force && !n.Changed && !n.ChangedBelow) return;
        var p = n.Drawn as Pieza;
        if (p == null) n.Drawn = p = new Pieza();
        if (!parentShown || !n.Visible) { if (p.Shown) Hide(n); return; }
        if (!p.Shown) { p.Shown = true; force = true; }
        if (n.Changed || force) Put(n, p);
        n.Changed = n.ChangedBelow = false;
        for (var i = 0; i < n.Children.Length; i++) Sync(n.Children[i], true, force);
    }

    void Hide(Node n)
    {
        if (n.Drawn is not Pieza { Shown: true } p) return;
        p.Shown = false;
        foreach (var r in p.Items) RS.InstanceSetVisible(r, false);
        foreach (var r in p.Stand) if (r.IsValid) RS.InstanceSetVisible(r, false);
        foreach (var c in n.Children) Hide(c);
    }

    void Put(Node n, Pieza p)
    {
        var count = n.Mesh == null ? 0 : (int)n.Mesh.Primitives.Length;
        if (p.Mesh != n.Mesh || p.Items.Length != count)
        {
            foreach (var r in p.Items) RS.FreeRid(r);
            foreach (var r in p.Stand) if (r.IsValid) RS.FreeRid(r);
            p.Stand = count == 0 ? [] : new Rid[count];
            p.Mesh = n.Mesh;
            p.Items = count == 0 ? [] : new Rid[count];
            for (var i = 0; i < count; i++) p.Items[i] = RS.InstanceCreate2(default, Scenario);
        }
        if (count == 0) return;
        if (n.Skin != p.Skin) { p.Skin = n.Skin; if (n.Skin != null) _skinned.Add(n); else _skinned.Remove(n); }
        var at = n.Skin != null ? Transform3D.Identity : Mates.At(n.GlobalTransform);
        if (p.Casts.Length != count) (p.Casts, p.Bounds) = (new RS.ShadowCastingSetting[count], new Aabb3[count]);
        System.Array.Clear(p.Bounds);
        p.Shades = true;
        if (n.Skin == null && n.ShadowCastingMode != ShadowCastingMode.Off) _casters.Add(n); else _casters.Remove(n);
        for (var i = 0; i < count; i++)
        {
            var r = p.Items[i];
            var g = n.Mesh.Primitives[i];
            RS.InstanceSetBase(r, Malla.Of(g.Geometry).Rid);
            if (g.Material.DrawsNothing || Sonda.Hides(Copias.Name(g.Material))) { RS.InstanceSetVisible(r, false); continue; }
            RS.InstanceGeometrySetMaterialOverride(r, Acabado.Of(g.Material).Rid);
            var byEye = g.Material is Motor.UnlitMaterial { AtEye: true };
            RS.InstanceSetTransform(r, byEye && n.FromEye() is { } eye ? Mates.At(eye) : at);
            RS.InstanceSetLayerMask(r, (uint)n.Layers & 0xFFFFF);
            RS.InstanceSetIgnoreCulling(r, byEye || !n.FrustumCulled);
            var cast = g.Visible ? (RS.ShadowCastingSetting)n.ShadowCastingMode.Index
                : n.ShadowCastingMode == ShadowCastingMode.Off ? RS.ShadowCastingSetting.Off : RS.ShadowCastingSetting.ShadowsOnly;
            if (g.Geometry.Shade != null) StandIn(p, i, g, n, at, ref cast);
            RS.InstanceGeometrySetCastShadowsSetting(r, p.Casts[i] = cast);
            RS.InstanceSetVisible(r, g.Visible || cast != RS.ShadowCastingSetting.Off);
            if (n.RenderOrder != 0) RS.InstanceSetPivotData(r, (float)n.RenderOrder * 20000, true);
            if (p.Skeleton.IsValid) RS.InstanceAttachSkeleton(r, p.Skeleton);
        }
    }

    // La sombra de una malla pesada la hace su malla liviana. Mientras se
    // funde con otra, la hace ella misma, a puntos.
    void StandIn(Pieza p, int i, MeshPrimitive g, Node n, Transform3D at, ref RS.ShadowCastingSetting cast)
    {
        var use = g.Material.PlainShade && cast != RS.ShadowCastingSetting.Off;
        if (use && !p.Stand[i].IsValid)
        {
            var s = p.Stand[i] = RS.InstanceCreate2(Malla.Of(g.Geometry.Shade).Rid, Scenario);
            RS.InstanceSetTransform(s, at);
            RS.InstanceGeometrySetCastShadowsSetting(s, RS.ShadowCastingSetting.ShadowsOnly);
        }
        if (p.Stand[i].IsValid) RS.InstanceSetVisible(p.Stand[i], use);
        if (use) cast = RS.ShadowCastingSetting.Off;
    }

    const float SwayRoom = 4;

    /// <summary>
    /// Apaga la sombra de lo que no puede echarla en cuadro. La cuenta de
    /// Godot para esto supone una cámara sin espejo y se comía sombras
    /// (`lighting.md`, «La sombra no depende de hacia dónde miras»).
    /// </summary>
    void Shade()
    {
        foreach (var n in _casters)
        {
            if (n.Drawn is not Pieza { Shown: true } p) continue;
            var known = true;
            for (var i = 0; i < p.Bounds.Length; i++) known &= ReferenceEquals(p.Bounds[i], n.Mesh.Primitives[i].Geometry.LocalBounds) && p.Bounds[i] != null;
            if (!known)
            {
                Vector3 lo = Vector3.Inf, hi = -Vector3.Inf;
                var at = Mates.At(n.GlobalTransform);
                known = true;
                for (var i = 0; i < p.Bounds.Length; i++)
                {
                    if ((p.Bounds[i] = n.Mesh.Primitives[i].Geometry.LocalBounds) == null) { known = false; break; }
                    var b = at * Mates.Box(p.Bounds[i]);
                    (lo, hi) = (lo.Min(b.Position), hi.Max(b.End));
                }
                (p.Mid, p.Half) = known ? ((lo + hi) / 2, (hi - lo) / 2 + Vector3.One * SwayRoom) : default;
            }
            var shades = !known || Eye.Shades(p.Mid, p.Half);
            if (shades == p.Shades) continue;
            p.Shades = shades;
            for (var i = 0; i < p.Casts.Length; i++)
            {
                if (p.Stand[i].IsValid && n.Mesh.Primitives[i].Material.PlainShade) RS.InstanceSetVisible(p.Stand[i], shades);
                if (p.Casts[i] == RS.ShadowCastingSetting.Off || Sonda.Hides(Copias.Name(n.Mesh.Primitives[i].Material))) continue;
                if (p.Casts[i] == RS.ShadowCastingSetting.ShadowsOnly) RS.InstanceSetVisible(p.Items[i], shades);
                else RS.InstanceGeometrySetCastShadowsSetting(p.Items[i], shades ? p.Casts[i] : RS.ShadowCastingSetting.Off);
            }
        }
    }

    // Las mallas que cambian de datos sin que su nodo se entere.
    // Los huesos se pasan cada cuadro: los mueve la física.
    float[] _pose;
    void Skins()
    {
        foreach (var n in _skinned)
        {
            if (n.Drawn is not Pieza { Shown: true } p || p.Skin == null) continue;
            var count = p.Skin.WritePose(ref _pose);
            var origin = new Vector3(p.Skin.Origin.X, p.Skin.Origin.Y, p.Skin.Origin.Z);
            if (!p.Skeleton.IsValid || p.Bones != count)
            {
                if (!p.Skeleton.IsValid) p.Skeleton = RS.SkeletonCreate();
                RS.SkeletonAllocateData(p.Skeleton, p.Bones = count);
                foreach (var r in p.Items) RS.InstanceAttachSkeleton(r, p.Skeleton);
            }
            Vector3 lo = Vector3.Inf, hi = -Vector3.Inf;
            for (var j = 0; j < count; j++)
            {
                var o = j * 12;
                RS.SkeletonBoneSetTransform(p.Skeleton, j, new Transform3D(
                    new Basis(new Vector3(_pose[o], _pose[o + 4], _pose[o + 8]), new Vector3(_pose[o + 1], _pose[o + 5], _pose[o + 9]), new Vector3(_pose[o + 2], _pose[o + 6], _pose[o + 10])),
                    new Vector3(_pose[o + 3], _pose[o + 7], _pose[o + 11])));
                if (p.Skin.Joints[j] is not { } joint) continue;
                var at = Mates.V(joint.GlobalTransform.GetTranslation());
                (lo, hi) = (lo.Min(at), hi.Max(at));
            }
            // La caja: los huesos con margen para el cuerpo que los rodea.
            var pad = Vector3.One * ((hi - lo).Length() * 0.6f + 0.5f);
            foreach (var r in p.Items)
            {
                RS.InstanceSetTransform(r, new Transform3D(Basis.Identity, origin));
                RS.InstanceSetCustomAabb(r, new Aabb(lo - pad - origin, hi - lo + pad * 2));
            }
        }
    }

    void Forget(Node n)
    {
        if (n.Drawn is Pieza p)
        {
            foreach (var r in p.Items) RS.FreeRid(r);
            foreach (var r in p.Stand) if (r.IsValid) RS.FreeRid(r);
            if (p.Skeleton.IsValid) RS.FreeRid(p.Skeleton);
            n.Drawn = null;
            _skinned.Remove(n);
            _casters.Remove(n);
        }
        n.Changed = n.ChangedBelow = true;
        foreach (var c in n.Children) if (c.Scene == null || c.Drawn != null) Forget(c);
    }

    // ── Luces ──────────────────────────────────────────────────────────

    // Van en una imagen que leen los materiales: tres píxeles por luz. Así
    // pasan por la misma cuenta que el sol (acuarela, tono y neblina).
    const int MostLights = 32;
    readonly float[] _lights = new float[MostLights * 12];
    ImageTexture _lightImage;
    void Lights(Motor.Scene s)
    {
        var n = 0;
        foreach (var l in s.Render.Lights)
        {
            var g = l.Light;
            if (!l.Enabled || g.Intensity <= 0 || n == MostLights || !ShownInTree(l.Node)) continue;
            var at = Mates.V(l.Node.GlobalTransform.GetTranslation());
            var o = n++ * 12;
            (_lights[o], _lights[o + 1], _lights[o + 2], _lights[o + 3]) = (at.X, at.Y, at.Z, g.Range > 0 ? (float)(1 / g.Range) : 0);
            (_lights[o + 4], _lights[o + 5], _lights[o + 6], _lights[o + 7]) =
                ((float)(g.Color.X * g.Intensity), (float)(g.Color.Y * g.Intensity), (float)(g.Color.Z * g.Intensity), (float)System.Math.Max(g.FalloffExponent, 0));
            _lights[o + 8] = (float)g.Radius;
        }
        if (n > 0 || _lightImage == null)
        {
            var bytes = System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(_lights).ToArray();
            var i = Sueltas.Sent(Image.CreateFromData(3, MostLights, false, Image.Format.Rgbaf, bytes));
            if (_lightImage != null) _lightImage.Update(i);
            else RS.GlobalShaderParameterSet("wl_lights", (_lightImage = ImageTexture.CreateFromImage(i)).GetRid());
        }
        Global("wl_lights_info", new Vector4(n, 0, 0, 0));
    }
}
