// Traducido de features/voxels/presentation/voxel_lab_page.dart.
#nullable disable
namespace Worldloom.Features.Voxels.Presentation;


/// <summary>
/// Parcela de prueba de voxels chiquititos (`micro_voxels.md` §7.1):
/// cámara libre, excavar, echar arena o agua, y ver la física.
/// </summary>
public partial class VoxelLabPage : StatefulWidget
{

    public VoxelLabPage(Key key = null) : base(key: key)
    {
    }

    public override State<VoxelLabPage> CreateState()
    {
        return new VoxelLabPageState();
    }
}

public sealed partial class VoxelLabPageTool : DartEnum
{
    public static readonly VoxelLabPageTool Dig = new("dig", 0, "Excavar");
    public static readonly VoxelLabPageTool Sand = new("sand", 1, "Arena");
    public static readonly VoxelLabPageTool Water = new("water", 2, "Agua");
    public static readonly VoxelLabPageTool Dirt = new("dirt", 3, "Tierra");
    public static readonly VoxelLabPageTool Stone = new("stone", 4, "Piedra");

    public static readonly DartList<VoxelLabPageTool> Values = DartList<VoxelLabPageTool>.Unmodifiable(new VoxelLabPageTool[] { Dig, Sand, Water, Dirt, Stone });
    public readonly string Label;

    public VoxelLabPageTool(string enumName, long enumIndex, string label) : base(enumName, enumIndex)
    {
        this.Label = label;
    }
}

public partial class VoxelLabPageState : State<VoxelLabPage>
{
    public readonly Scene _scene = new Scene();
    public readonly MouseCapture _mouse = new MouseCapture();
    public Node _cameraNode;
    public CameraComponent _camera;
    public VoxelWorld _world;
    public VoxelSim _sim;
    public VoxelRenderer _renderer;
    public VoxelBrush _brush;
    public string _status = "Generando la parcela…";
    public object _error;
    public Vector3 _eye = new Vector3(default(Vector3.CtorZero));
    public double _yaw = 0.0;
    public double _pitch = -0.35;
    public VoxelLabPageTool _tool = VoxelLabPageTool.Dig;
    public long _radius = 14;
    public bool _leftDown = false;
    public bool _rightDown = false;
    public double _since = 0.0;
    public double _simClock = 0.0;
    public double _time = 0.0;
    // Contador de cuadros.
    public readonly ValueNotifier<string> _hud = new ValueNotifier<string>("");
    public long _frames = 0;
    public double _frameTime = 0.0;
    public double _worst = 0.0;
    public double _fps = 0.0;
    public double _worstMs = 0.0;
    public double _simMs = 0.0;
    public string _aim = "";
    // Hasta soltar el clic que capturó el mouse, no se usa la herramienta.
    public bool _armed = false;

    public override void InitState()
    {
        base.InitState();
        _camera = new CameraComponent(projection: new PerspectiveProjection(near: 0.005, far: 60.0, fovRadiansY: (60L * System.Math.PI) / 180L));
        var o1_ = new Node(name: "lab-camera");
        o1_.AddComponent(_camera);
        _cameraNode = o1_;
        _scene.Add(_cameraNode);
        _camera.MakeActive();
        _setUpLight();
        _load();
    }

    public override void Dispose()
    {
        _mouse.Release();
        base.Dispose();
    }

    public async Task _load()
    {
        try
        {
            var watch = new DartStopwatch();
            watch.Start();
            (double LakeLevel, VoxelWorld World) gen = await IsolatesLib.Compute<long, (double LakeLevel, VoxelWorld World)>((a0) => VoxelLabPageLib._generate(a0), 7L);
            var world = gen.World;
            long genMs = watch.ElapsedMilliseconds;
            var renderer = await VoxelRenderer.Create(world);
            await renderer.BuildAll();
            _scene.Add(renderer.Root);
            _brush = await VoxelBrush.Create();
            _scene.Add(_brush.Node);
            // Mirando el lago desde la orilla de enfrente, algo arriba.
            double w = world.SizeX * VoxelWorldLib.VoxelSize;
            _eye = Vector3.Create(w * 0.55, gen.LakeLevel + 0.8, w * 0.55);
            _yaw = System.Math.Atan2(w * 0.32 - _eye.X, w * 0.34 - _eye.Z);
            SetState(() =>
            {
                _world = world;
                _sim = new VoxelSim(world);
                _renderer = renderer;
                _status = $"Parcela lista: generar {genMs} ms, mallar {watch.ElapsedMilliseconds - genMs} ms";
            });
        }
        catch (System.Exception e)
        {
            SetState(() => { _error = e; });
        }
    }

    public void _setUpLight()
    {
        var sun = Vector3.Create(-0.45, 0.75, -0.35);
        sun.Normalize();
        var sky = new GradientSkySource(sunDirection: sun, zenithColor: Vector3.Create(0.05, 0.28, 0.62), horizonColor: Vector3.Create(0.45, 0.7, 0.82), groundColor: Vector3.Create(0.35, 0.45, 0.4), sunColor: Vector3.Create(4.5, 3.9, 3.0), sunSharpness: 600.0);
        var light = new DirectionalLight(direction: -sun, intensity: 4.2, color: Vector3.Create(1.0, 0.9, 0.75), castsShadow: true, shadowMaxDistance: 20.0, shadowCascadeCount: 3L, shadowMapResolution: 2048L, shadowSoftness: 0.15);
        var o2_ = _scene;
        o2_.Skybox = new Skybox(sky);
        o2_.SkyEnvironment = new SkyEnvironment(sky);
        o2_.DirectionalLight = light;
        _scene.EnvironmentSettings = new EnvironmentSettings(skybox: _scene.Skybox, skyEnvironment: _scene.SkyEnvironment, environmentTransform: _scene.EnvironmentTransform, toneMapping: ToneMappingMode.Aces, exposure: 0.8, environmentIntensity: 0.5, colorGradingEnabled: true, saturation: 1.15, contrast: 1.05, bloomEnabled: true, bloomThreshold: 0.95, bloomIntensity: 0.3, fogEnabled: true, fogMode: FogMode.Exponential, fogColor: Vector3.Create(0.55, 0.75, 0.8), fogDensity: 0.025, fogMaxOpacity: 0.8, ambientOcclusionEnabled: true, ambientOcclusionMethod: AmbientOcclusionMethod.GroundTruth, ambientOcclusionIntensity: 0.8);
    }

    public Vector3 _forward
    {
        get => Vector3.Create(System.Math.Sin(_yaw) * System.Math.Cos(_pitch), System.Math.Sin(_pitch), System.Math.Cos(_yaw) * System.Math.Cos(_pitch));
    }

    public void _tick(double dt)
    {
        _time += dt;
        _countFrame(dt);
        var (dx, dy) = _mouse.Take();
        // El motor ve la derecha hacia +x (como en el planeta): mouse a la
        // derecha, la vista gira a la derecha.
        _yaw += dx * 0.0028;
        _pitch = D.Clamp((double)(_pitch - dy * 0.0028), -1.5, 1.5);
        // Moverse: WASD en el plano, Espacio sube, Ctrl o C baja.
        var keys = HardwareKeyboard.Instance.LogicalKeysPressed;
        bool k(LogicalKeyboardKey key)
        {
            return keys.Contains(key);
        }
        var flat = Vector3.Create(System.Math.Sin(_yaw), 0.0, System.Math.Cos(_yaw));
        var right = Vector3.Create(0.0, 1.0, 0.0).Cross(flat);
        var move = new Vector3(default(Vector3.CtorZero));
        if (k(LogicalKeyboardKey.KeyW))
        {
            move.Add(flat);
        }
        if (k(LogicalKeyboardKey.KeyS))
        {
            move.Sub(flat);
        }
        if (k(LogicalKeyboardKey.KeyD))
        {
            move.Add(right);
        }
        if (k(LogicalKeyboardKey.KeyA))
        {
            move.Sub(right);
        }
        if (k(LogicalKeyboardKey.Space))
        {
            move.Y += 1L;
        }
        if (k(LogicalKeyboardKey.ControlLeft) || k(LogicalKeyboardKey.KeyC))
        {
            move.Y -= 1L;
        }
        bool fast = k(LogicalKeyboardKey.ShiftLeft) || k(LogicalKeyboardKey.ShiftRight);
        if (move.Length2 > 0L)
        {
            _eye = _eye + (move.Normalized() * ((fast ? 2.5 : 0.6) * dt));
        }
        _cameraNode.LookAtFrom(_eye, _eye + _forward, up: Vector3.Create(0.0, 1.0, 0.0));
        var world = _world;
        var sim = _sim;
        var renderer = _renderer;
        if ((world is null) || (sim is null) || (renderer is null))
        {
            return;
        }
        // El pincel: dónde pega la mira y de qué tamaño (rojo: excavar).
        (long Px, long Py, long Pz, long X, long Y, long Z)? aim = VoxelRayLib.CastVoxelRay(world, _eye, _forward, maxDistance: 12.0);
        bool excavating = (_tool == VoxelLabPageTool.Dig) || _rightDown;
        if (_brush is { } t3_) t3_.Show((aim is null) ? (Vector3)(null) : (Vector3)(excavating ? Vector3.Create(aim.Value.X + 0.5, aim.Value.Y + 0.5, aim.Value.Z + 0.5) * VoxelWorldLib.VoxelSize : Vector3.Create(aim.Value.Px + 0.5, aim.Value.Py + 0.5, aim.Value.Pz + 0.5) * VoxelWorldLib.VoxelSize), (((_tool == VoxelLabPageTool.Water) && (!excavating)) ? System.Math.Max(1L, System.Math.Min(4L, D.DivInt(_radius, 4))) : _radius) * VoxelWorldLib.VoxelSize, excavating);
        // Herramienta: con el botón apretado, cada 0,08 s (los botones se leen
        // de Windows: con el mouse capturado Flutter no recibe los clics).
        (bool Left, bool Right) b = _mouse.Buttons();
        if ((!b.Left) && (!b.Right))
        {
            _armed = true;
        }
        bool pressed = _armed && (b.Left || b.Right);
        if (pressed && (!(_leftDown || _rightDown)))
        {
            _since = 1.0;
        }
        _leftDown = _armed && b.Left;
        _rightDown = _armed && b.Right;
        _since += dt;
        if ((_leftDown || _rightDown) && _since > 0.08)
        {
            _since = 0.0;
            _use(world, sim, dig: _rightDown);
        }
        // Física a 30 pasos por segundo.
        _simClock += dt;
        if (_simClock > ((double)1L / 30L))
        {
            _simClock = 0.0;
            var w = new DartStopwatch();
            w.Start();
            sim.Step(budget: 60000L, maxMs: 4.0);
            _simMs = _simMs * 0.9 + ((double)w.ElapsedMicroseconds / 1000) * 0.1;
        }
        renderer.Update(_eye, _time);
    }

    public void _use(VoxelWorld world, VoxelSim sim, bool dig)
    {
        VoxelLabPageTool tool = dig ? VoxelLabPageTool.Dig : _tool;
        (long Px, long Py, long Pz, long X, long Y, long Z)? hit = VoxelRayLib.CastVoxelRay(world, _eye, _forward, maxDistance: 12.0);
        if (hit is null)
        {
            _aim = "nada a la vista (más cerca: < 12 u)";
            return;
        }
        _aim = $"usó {DartString.ToLowerCase(tool.Label)} en {hit.Value.X}, {hit.Value.Y}, {hit.Value.Z}";
        switch (tool)
        {
            case var c4_ when c4_ == VoxelLabPageTool.Dig:
                sim.Dig(hit.Value.X, hit.Value.Y, hit.Value.Z, _radius);
                break;
            case var c5_ when c5_ == VoxelLabPageTool.Sand:
                sim.Place(hit.Value.Px, hit.Value.Py, hit.Value.Pz, _radius, VoxelMaterial.Sand);
                break;
            case var c6_ when c6_ == VoxelLabPageTool.Dirt:
                sim.Place(hit.Value.Px, hit.Value.Py, hit.Value.Pz, _radius, VoxelMaterial.Dirt);
                break;
            case var c7_ when c7_ == VoxelLabPageTool.Stone:
                sim.Place(hit.Value.Px, hit.Value.Py, hit.Value.Pz, _radius, VoxelMaterial.Stone);
                break;
            case var c8_ when c8_ == VoxelLabPageTool.Water:
                // Un chorro (no una esfera entera de agua cada 0,08 s: eso inundaba
                // todo y trababa el juego).
                sim.Pour(hit.Value.Px, hit.Value.Py + 2, hit.Value.Pz, System.Math.Max(1L, System.Math.Min(4L, D.DivInt(_radius, 4))));
                break;
            default: throw new DartStateError("switch");
        }
    }

    public void _countFrame(double dt)
    {
        _frames++;
        _frameTime += dt;
        _worst = System.Math.Max(_worst, dt);
        if (_frameTime >= 0.5)
        {
            _fps = _frames / _frameTime;
            _worstMs = _worst * 1000L;
            _frames = 0L;
            _frameTime = 0.0;
            _worst = 0.0;
            _hud.Value = ($"{D.ToStringAsFixed(_fps, 0L)} FPS · peor {D.ToStringAsFixed(_worstMs, 0L)} ms\n" + $"física {D.ToStringAsFixed(_simMs, 1L)} ms · celdas activas {((_sim is { } t9_ ? ((long?)t9_.Pending) : default(long?)) ?? 0)}\n" + $"rectángulos {((_renderer is { } t10_ ? ((long?)t10_.Quads) : default(long?)) ?? 0)}\n" + $"{_aim}");
        }
    }

    public KeyEventResult _onKey(FocusNode node, KeyEvent @event)
    {
        if (!(@event is KeyDownEvent))
        {
            return KeyEventResult.Ignored;
        }
        var key = ((KeyDownEvent)@event).LogicalKey;
        if (key == LogicalKeyboardKey.Escape)
        {
            _mouse.Release();
            SetState(() =>
            {
            });
            return KeyEventResult.Handled;
        }
        if (key == LogicalKeyboardKey.KeyL)
        {
            _mouse.Release();
            // Abierta con `--parcela` no hay a dónde volver.
            if (Navigator.Of(Context).CanPop())
            {
                Navigator.Of(Context).Pop<object>();
            }
            return KeyEventResult.Handled;
        }
        var tools = new DartMap<LogicalKeyboardKey, VoxelLabPageTool>
        {
            { LogicalKeyboardKey.Digit1, VoxelLabPageTool.Dig },
            { LogicalKeyboardKey.Digit2, VoxelLabPageTool.Sand },
            { LogicalKeyboardKey.Digit3, VoxelLabPageTool.Water },
            { LogicalKeyboardKey.Digit4, VoxelLabPageTool.Dirt },
            { LogicalKeyboardKey.Digit5, VoxelLabPageTool.Stone },
        };
        var t = tools[key];
        if (t is not null)
        {
            SetState(() => { _tool = t; });
            return KeyEventResult.Handled;
        }
        return KeyEventResult.Ignored;
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        if (_error is not null)
        {
            return new Center(child: new Text($"No se pudo armar la parcela:\n{D.S(_error)}"));
        }
        return new Focus(autofocus: true, onKeyEvent: _onKey, child: new Stack(children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l11_ =>
        {
            l11_.Add(new Positioned(default(Positioned.CtorFill), child: new Listener(onPointerDown: (PointerDownEvent e) =>
            {
                if (!_mouse.Captured)
                {
                    _mouse.Capture();
                    _armed = false;
                    SetState(() =>
                    {
                    });
                }
            }, onPointerSignal: (PointerSignalEvent e) =>
            {
                if (e is PointerScrollEvent)
                {
                    SetState(() =>
                    {
                        _radius = D.Clamp((_radius - 2 * D.ToInt(D.Sign(((PointerScrollEvent)e).ScrollDelta.Dy))), 2L, 60L);
                    });
                }
            }, child: new MouseRegion(cursor: _mouse.Captured ? (MouseCursor)(SystemMouseCursors.None) : (MouseCursor)(MouseCursor.Defer), child: new SceneView(_scene, onTick: (DartDuration _1, double dt) => { _tick(dt); })))));
            if (_mouse.Captured)
            {
                l11_.Add(new Center(child: new SizedBox(width: 6.0, height: 6.0, child: new DecoratedBox(decoration: new BoxDecoration(color: Colors.White70, shape: BoxShape.Circle)))));
            }
            l11_.Add(new Positioned(left: 16.0, top: 16.0, child: new DecoratedBox(decoration: new BoxDecoration(color: Colors.Black.WithValues(alpha: 0.35), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 8.0)), child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorAll), 10.0), child: new DefaultTextStyle(style: new TextStyle(color: Colors.White, fontSize: 12.0), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                new Text("Parcela de voxels (prueba)", style: new TextStyle(fontWeight: FontWeight.Bold)),
                new Text(_status),
                new Text($"Herramienta: {_tool.Label} · radio {_radius} cubitos ({D.ToStringAsFixed((_radius * VoxelWorldLib.VoxelSize * 100L), 0L)} cm)"),
                new ValueListenableBuilder<string>(valueListenable: _hud, builder: (BuildContext _1, string v, global::Worldloom.Interfaz.Widget _2) => new Text(v)),
                new SizedBox(height: 6.0),
                new Text(("Clic: capturar mouse · clic izq.: usar · clic der.: excavar\n" + "1 excavar · 2 arena · 3 agua · 4 tierra · 5 piedra · rueda: radio\n" + "WASD moverse · Espacio subir · C bajar · Shift rápido\n" + "Esc soltar mouse · L volver al planeta")),
            })))))));
        })));
    }
}
public static partial class VoxelLabPageLib
{

    // Corre en un isolate.
    public static (double LakeLevel, VoxelWorld World) _generate(long seed)
    {
        var g = new VoxelGenerator(seed: seed);
        var world = g.Build();
        return (LakeLevel: g.LakeLevel, World: world);
    }
}
