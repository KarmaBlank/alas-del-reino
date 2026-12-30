// Traducido de features/building/presentation/build_hammer.dart.
#nullable disable
namespace Worldloom.Features.Building.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Lo que mira el martillo: la pieza (si mira una), el marco donde cae lo
/// nuevo, la colocación y si se puede.
/// </summary>
public partial class HammerAim
{
    /// <summary>Dónde toca el rayo (pieza o terreno), en el mundo.</summary>
    public readonly Vector3 Point;
    /// <summary>Dónde el rayo tocó [piece], en el mundo (para abrir huecos, §5 v3).</summary>
    public readonly Vector3 Hit;
    /// <summary>Al borde del voladizo: se puede, pero el fantasma va ámbar (§3 v3).</summary>
    public readonly bool Weak;
    /// <summary>La base donde va (null: la pieza funda una nueva en [foundAt]).</summary>
    public readonly BuildBase Base;
    public readonly BaseFrame Frame;
    public readonly (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) Place;
    public readonly string Why;
    /// <summary>Inclinación del camino (nx, nz de la normal del terreno), o null.</summary>
    public readonly (double, double)? Tilt;
    /// <summary>La pieza apuntada (para desarmar y copiar).</summary>
    public readonly PieceRecord Piece;
    public readonly Vector3 FoundAt;
    /// <summary>La pendiente de un andamio que se mira (§9.2), o null.</summary>
    public readonly (long Index, (double H, string Type, double X, double Yaw, double Z) Piece, ScaffoldOfBlueprints Scaffold)? Pending;
    /// <summary>Con un plano en la mano: sus piezas donde caerían (§9.2).</summary>
    public readonly DartList<(double H, string Type, double X, double Yaw, double Z)> Plan;
    /// <summary>Las máscaras que puso el asiento (lo que baja cada pilar).</summary>
    public readonly DartMap<long, long> PlanMasks;

    public HammerAim(BuildBase @base, BaseFrame frame, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) place, string why, (double, double)? tilt, PieceRecord piece, Vector3 foundAt, (long Index, (double H, string Type, double X, double Yaw, double Z) Piece, ScaffoldOfBlueprints Scaffold)? pending = default, DartList<(double H, string Type, double X, double Yaw, double Z)> plan = null, DartMap<long, long> planMasks = null, bool weak = false, Vector3 hit = null, Vector3 point = null)
    {
        planMasks ??= new DartMap<long, long>();
        this.Base = @base;
        this.Frame = frame;
        this.Place = place;
        this.Why = why;
        this.Tilt = tilt;
        this.Piece = piece;
        this.FoundAt = foundAt;
        this.Pending = pending;
        this.Plan = plan;
        this.PlanMasks = planMasks;
        this.Weak = weak;
        this.Hit = hit;
        this.Point = point;
    }

    public bool Ok
    {
        get => Why is null;
    }

    /// <summary>Clave del lugar (para pintar arrastrando: una vez por lugar).</summary>
    public string Key
    {
        get => Place.Slot ?? ($"{D.Round((Place.X / 0.05))}:{D.Round((Place.Z / 0.05))}:" + $"{D.Round((Place.H / 0.05))}");
    }
}

/// <summary>
/// El martillo de obra (`construccion.md` §2): construir caminando, en
/// 1.ª persona, con la grilla sí o no, pintando con el clic mantenido.
/// También apunta para la vista de obra (B). Vive dentro del controlador.
/// </summary>
public partial class Hammer
{
    /// <summary>Alcance desde los ojos (§2); en la vista de obra, más.</summary>
    public const double Reach = 4.0;
    /// <summary>Alcance desde los ojos (§2); en la vista de obra, más.</summary>
    public const double FreeCamReach = 30.0;
    /// <summary>Pinta como mucho 10 piezas por segundo.</summary>
    public const double PaintGap = 0.1;
    /// <summary>Hasta dónde llega un arrastre desde los ojos, a pie.</summary>
    public const double DragReach = 10.0;
    /// <summary>Lo que la prueba considera pegado: a menos de esto de otra pieza.</summary>
    public const double Apart = 1.2;
    public readonly BuildingController C;
    /// <summary>Grilla sí / no (G).</summary>
    public bool Grid = true;
    /// <summary>Giro pedido (R o la rueda).</summary>
    public double Rotate = 0.0;
    public HammerAim Aim;
    public bool Painting = false;
    /// <summary>El plano elegido en el catálogo (§9), o null: una pieza.</summary>
    public Blueprint Plan;
    public long PlanTurn = 0;
    /// <summary>
    /// En las tomas para las redes: el giro del plano y sin el fantasma de
    /// la pieza elegida.
    /// </summary>
    public long ShotTurn = 0;
    public bool HideGhost = false;
    public string _planKey;
    public string _fitKey;
    public string _copyKey;
    /// <summary>
    /// El plano asentado donde se mira y sus choques (se rehace al cambiar
    /// de celda, de obra o de giro, o si cambia la obra: §13).
    /// </summary>
    public (Vector3 At, DartList<(long Index, string Why)> Clashes, long D, BaseFrame Frame, long Loose, DartList<string> LooseWhat, double Ox, double Oz, PlanSeat Seat, long W, bool Wet)? _fit;
    /// <summary>
    /// La última dirección horizontal de la mirada (por si miras recto
    /// abajo o arriba).
    /// </summary>
    public Vector3 _ahead;
    /// <summary>Primera esquina de Ctrl + C (§9.3): base, celda y alto.</summary>
    public (long Base, double H, long I, long J)? _corner;
    public string _lastKey;
    public double _paintT = 0.0;
    /// <summary>El arrastre en curso, con su obra y cuántas lleva puestas.</summary>
    public (BuildBase Base, BuildDrag Drag)? _drag;
    public long _dragCount = 0;
    /// <summary>La pieza que fundó una obra: el arrastre empieza cuando ya está.</summary>
    public Vector3 _dragSeed;
    /// <summary>La base de la última obra de prueba.</summary>
    public long? TestBase;
    /// <summary>
    /// El andamio de la última obra de prueba (si queda, lo que no se pudo
    /// construir).
    /// </summary>
    public long? TestScaffold;
    /// <summary>
    /// El rumbo que tuvo que probar la última obra de prueba (0: el de la
    /// cámara; k: k × 45° a la izquierda).
    /// </summary>
    public long LastHeading = 0;
    /// <summary>Rumbo forzado para el plano delante (la búsqueda de la prueba).</summary>
    public Vector3 _aheadOverride;
    /// <summary>
    /// Desde dónde se proyecta el plano delante (la prueba prueba otros
    /// lugares); null: el viajero.
    /// </summary>
    public Vector3 _meOverride;
    /// <summary>
    /// Lo que pasó en cada rumbo de la última búsqueda (diagnóstico de la
    /// prueba de obra).
    /// </summary>
    public readonly DartList<string> SearchLog = new DartList<string>();
    /// <summary>La herramienta «seleccionar» (V).</summary>
    public bool Selecting = false;
    /// <summary>Las piezas elegidas (de una sola obra).</summary>
    public readonly DartSet<long> Selected = new DartSet<long>();
    /// <summary>Lo último copiado (Ctrl+C con selección o M), para Ctrl+V.</summary>
    public Blueprint Clipboard;
    public long? _lastClickId;
    public double _lastClickAt = -10.0;
    public string _selKey;
    /// <summary>
    /// La caja arrastrada (§7): desde dónde (base y punto local) y hasta
    /// dónde llega ahora.
    /// </summary>
    public (long Base, double H, double X, double Z)? _dragFrom;
    public (double H, double X, double Z)? _dragTo;
    public string _dragKey;
    public PieceRecord _pressPiece;
    /// <summary>Abrir (true) o cerrar (false) mientras se mantiene X; null: suelta.</summary>
    public bool? _holePaint;
    public bool _middleHeld = false;
    /// <summary>El último cuadro tocado al pintar (pieza:fila:columna).</summary>
    public string _holeLast;
    public string _holeCellKey;

    public Hammer(BuildingController c)
    {
        this.C = c;
    }

    public bool InHand
    {
        get => (C.Inventory.Slots[D.L(C.Camp.Selected.Value)] is { } t1_ ? t1_.Id : default(string)) == BuildMaterials.Martillo;
    }

    /// <summary>El martillo manda ahora (en la mano y a pie), o la vista de obra.</summary>
    public bool Live
    {
        get => ((bool)(object)C.Active.Value) || (InHand && (C.HelmHint is null) && C.Camp.FreeOnFoot && (!C.Game.LocalState.Mounted) && (((BuildPanel)(object)C.Panel.Value) is null));
    }

    public PieceDef Def
    {
        get => C.SelectedPiece;
    }

    // ── Cada cuadro ───────────────────────────────────────────────────
    public void Frame(double dt)
    {
        var view = C._view;
        if (view is null)
        {
            return;
        }
        if (!Live)
        {
            if ((Aim is not null) || Painting)
            {
                Aim = null;
                Release();
                view.ShowGhost(null, null, false);
                _showPlan(view, null);
                _showCopyBox(view);
            }
            return;
        }
        _paintT -= dt;
        bool dragged = Painting && _dragging();
        Aim = dragged ? _dragFrameAim() : _aimNow();
        var a = Aim;
        _showPlan(view, a);
        _showCopyBox(view);
        if ((a is null) || (a.Plan is not null) || (a.Pending is not null) || HideGhost || (Selecting && (Plan is null)))
        {
            view.ShowGhost(null, null, false);
        }
        else
        {
            var rec = _record(a);
            view.ShowGhost(Def.Id, PieceRecords.Matrix(_frameBase(a), rec), a.Ok, weak: a.Weak, mask: rec.Mask);
        }
        C.Hint.Value = _hint(a);
        _showHoleCell(view, a);
        _showSelection(view);
        _dragFrame(view);
        // X mantenida (o el clic medio): sigue abriendo o cerrando cuadros.
        if (_holePaint is not null)
        {
            bool held = HardwareKeyboard.Instance.LogicalKeysPressed.Contains(LogicalKeyboardKey.KeyX) || _middleHeld;
            if (!held)
            {
                _holePaint = null;
            }
            else if (a is not null)
            {
                _holeAt(a, paint: true);
            }
        }
        // Pintar: el clic mantenido pone en cada lugar nuevo.
        if (Painting && (!dragged) && (a is not null) && a.Ok && (a.Key != _lastKey) && _paintT <= 0L)
        {
            _place(a, quiet: true);
        }
    }

    /// <summary>Si el clic mantenido va por la línea o el plano de la pieza puesta.</summary>
    public bool _dragging()
    {
        if ((Plan is not null) || (!Grid))
        {
            return false;
        }
        if (_drag is var s2_ && s2_ is { } t3_ && t3_ is var d)
        {
            return d.Drag.Def.Id == Def.Id;
        }
        var seed = _dragSeed;
        if (seed is null)
        {
            return false;
        }
        foreach (var b in C._state.Bases.Values)
        {
            if (b.Center.DistanceTo(seed) > 0.05)
            {
                continue;
            }
            foreach (var p in C._state.PiecesOf(b.Id))
            {
                if (p.Type == Def.Id)
                {
                    _startDrag(b, _placeOf(p));
                }
            }
        }
        return true;
    }

    public (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) _placeOf(PieceRecord p)
    {
        return (Free: p.Free, H: p.H, Level: p.Level, Slot: p.Slot, X: p.X, Yaw: p.Yaw, Z: p.Z);
    }

    public ((double, double, double), (double, double, double)) _lookIn(BaseFrame f)
    {
        (double H, double X, double Z) e = f.ToLocal(C.Game.CameraPosition);
        var d = C._cameraForward();
        return ((e.X, e.H, e.Z), (d.Dot(f.East), d.Dot(f.Up), d.Dot(f.North)));
    }

    public void _startDrag(BuildBase b, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) at)
    {
        var (eye, dir) = _lookIn(b.Frame);
        var d = BuildDrag.Start(Def, at, eye, dir);
        _dragSeed = null;
        _drag = (d is null) ? ((BuildBase Base, BuildDrag Drag)?)(null) : ((BuildBase Base, BuildDrag Drag)?)((Base: b, Drag: d));
    }

    /// <summary>
    /// La casilla que sigue: la pone si ya toca y se puede; si no, su
    /// fantasma dice por qué se detuvo. null: ya está donde se mira.
    /// </summary>
    public HammerAim _dragFrameAim()
    {
        (BuildBase Base, BuildDrag Drag)? d = _drag;
        if (d is null)
        {
            return null;
        }
        var b = d.Value.Base;
        var f = b.Frame;
        var (eye, dir) = _lookIn(f);
        for (long k = 0; k < BuildDrag.Most; k++)
        {
            (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z)? place = d.Value.Drag.Next(eye, dir);
            if (place is null)
            {
                return null;
            }
            var at = f.ToWorld(place.Value.X, place.Value.Z, place.Value.H);
            if (at.DistanceTo(C.Game.CameraPosition) > (((bool)(object)C.Active.Value) ? FreeCamReach : DragReach))
            {
                return null;
            }
            double ground = _groundH(f, place.Value.X, place.Value.Z);
            // Bajo tierra se termina.
            if (d.Value.Drag.Buried(place.Value, ground))
            {
                return null;
            }
            // Lo que ya está puesto se pasa de largo, sin pagarlo.
            if (C._state.PiecesOf(b.Id).Any((PieceRecord p) => p.Slot == place.Value.Slot))
            {
                d.Value.Drag.Advance(place.Value);
                continue;
            }
            var why = C._state.PlacementProblem(b.Id, Def.Id, place.Value.X, place.Value.Z, place.Value.Yaw, h: place.Value.H) ?? (C.SiteGuard is { } t4_ ? t4_(Def, at) : default(string));
            double? support = C._state.SupportValue(b.Id, _dragRecord(b, place.Value, ground));
            if ((support is not null) && support.Value <= BuildSupport.Eps)
            {
                why ??= BuildState.NoSupport;
            }
            if ((why is null) && (BuildState.PlanPayment(Def.Cost, C.Inventory, C._state.ChestsOf(b.Id)) is null))
            {
                why = "Te faltan materiales";
            }
            var a = new HammerAim(@base: b, frame: f, place: place.Value, why: why, tilt: null, piece: null, foundAt: null, weak: (support is not null) && BuildState.WeakSupport(Def.Id, support.Value));
            if ((why is null) && _paintT <= 0L)
            {
                _place(a, quiet: true);
                d.Value.Drag.Advance(place.Value);
                _dragCount++;
            }
            return a;
        }
        return null;
    }

    public PieceRecord _dragRecord(BuildBase b, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p, double ground)
    {
        return new PieceRecord(id: -1L, @base: b.Id, type: Def.Id, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0, mask: _depthMask(p, ground));
    }

    /// <summary>Lo que baja un poste o cimiento puesto a mano (0: otra pieza).</summary>
    public long _depthMask((bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p, double ground)
    {
        return PillarDepth.Applies(Def.Id) ? PillarDepth.MaskAt(Def.Id, p.H - ground) : 0L;
    }

    /// <summary>
    /// El fantasma del plano (§9.2, §13): el cuerpo se arma una vez por
    /// plano y giro y se mueve; lo variable (caminos, cimiento, cajas de
    /// choque) se rearma solo al cambiar de lugar.
    /// </summary>
    public void _showPlan(BuildingView view, HammerAim a)
    {
        var bp = Plan;
        (Vector3 At, DartList<(long Index, string Why)> Clashes, long D, BaseFrame Frame, long Loose, DartList<string> LooseWhat, double Ox, double Oz, PlanSeat Seat, long W, bool Wet)? fit = _fit;
        if ((a is null) || (a.Plan is null) || (bp is null) || (fit is null))
        {
            view.HidePlanBody();
            if (_planKey is not null)
            {
                var o6_ = view;
                o6_.SetPlanMesh("fantasma-plano", null);
                o6_.SetPlanMesh("fantasma-choques", null);
                o6_.SetPlanMesh("contorno-plano", null);
                _planKey = null;
            }
            return;
        }
        var b = _frameBase(a);
        var m = PlanMeshes.FrameMatrix(b.Frame);
        m.Multiply(Matrix4.TranslationValues(fit.Value.Ox, fit.Value.Seat.Level * BuildGrid.Level, fit.Value.Oz));
        view.ShowPlanBody($"{bp.Id}:{PlanTurn}", () => PlanMeshes.PlanBody(bp, PlanTurn), m, a.Ok);
        var key = $"{D.S(_fitKey)}:{D.S(a.Ok)}";
        if (key == _planKey)
        {
            return;
        }
        _planKey = key;
        var ps = fit.Value.Seat.Pieces;
        long firstFoundation = ps.Length - fit.Value.Seat.Foundations;
        var o7_ = view;
        o7_.SetPlanMesh("fantasma-plano", PlanMeshes.Merge(D.Build(new DartList<(string, Matrix4)>(), l8_ =>
        {
            foreach (var it9_ in ps.Indexed)
            {
                long i = it9_.Item1;
                (double H, string Type, double X, double Yaw, double Z) p = it9_.Item2;
                if (i >= firstFoundation || Pieces.Of(p.Type).IsPath)
                {
                    l8_.Add((p.Type, PieceRecords.Matrix(b, _planRecord(b.Id, p))));
                }
            }
        })), look: a.Ok ? PlanLook.Ghost : PlanLook.Bad);
        o7_.SetPlanMesh("fantasma-choques", fit.Value.Clashes.IsEmpty ? (MeshArraysOfMeshArrays)(null) : (MeshArraysOfMeshArrays)(PlanMeshes.Join(D.Build(new DartList<MeshArraysOfMeshArrays>(), l10_ =>
        {
            foreach ((long Index, string Why) k in fit.Value.Clashes)
            {
                l10_.Add(_boxOf(b, ps[k.Index]));
            }
        }))), look: PlanLook.BadBox);
        o7_.SetPlanMesh("contorno-plano", PlanMeshes.Moved(PlanMeshes.Outline(fit.Value.W, fit.Value.D, fit.Value.Ox, fit.Value.Oz, PlanSeat.DoorsOf(ps.Sublist(0L, firstFoundation), fit.Value.W, fit.Value.D, fit.Value.Ox, fit.Value.Oz, fit.Value.Seat.Level * BuildGrid.Level), (double x, double z) => _groundH(b.Frame, x, z)), PlanMeshes.FrameMatrix(b.Frame)), look: a.Ok ? PlanLook.Outline : PlanLook.BadBox);
    }

    /// <summary>La caja de selección de [p] en el mundo.</summary>
    public static MeshArraysOfMeshArrays _boxOf(BuildBase b, (double H, string Type, double X, double Yaw, double Z) p)
    {
        (Vector3, Vector3) box = PieceRecords.AimBox(Pieces.Of(p.Type));
        return PlanMeshes.Moved(PlanMeshes.SelectionBox(box.Item1, box.Item2), PieceRecords.Matrix(b, _planRecord(b.Id, p)));
    }

    /// <summary>La celda (i, j) de lo apuntado (Ctrl + C, §9.3).</summary>
    public static (long, long) _cellOf(HammerAim a)
    {
        const double cell = 0.7;
        double x = (a.Piece is { } t11_ ? ((double?)t11_.X) : default(double?)) ?? a.Place.X;
        double z = (a.Piece is { } t12_ ? ((double?)t12_.Z) : default(double?)) ?? a.Place.Z;
        return (D.Floor(((x / cell) - 1e-6)), D.Floor(((z / cell) - 1e-6)));
    }

    /// <summary>Las piezas de [base] como piezas de plano.</summary>
    public DartList<(double H, string Type, double X, double Yaw, double Z)> _planPiecesOf(long @base)
    {
        return D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l13_ =>
        {
            foreach (var p in C._state.PiecesOf(@base))
            {
                l13_.Add((H: p.H, Type: p.Type, X: p.X, Yaw: p.Yaw, Z: p.Z));
            }
        });
    }

    /// <summary>
    /// La caja dorada de Ctrl + C (§9.3): de la primera esquina a la celda
    /// que se mira, del pie más bajo al tope más alto de lo que hay dentro.
    /// </summary>
    public void _showCopyBox(BuildingView view)
    {
        (long Base, double H, long I, long J)? k = _corner;
        var a = Aim;
        string key = default;
        if ((k is not null) && (a is not null) && ((a.Base is { } t14_ ? ((long?)t14_.Id) : default(long?)) == k.Value.Base))
        {
            var (i, j) = _cellOf(a);
            key = $"{k.Value.I}:{k.Value.J}:{i}:{j}:{C._state.Seq}";
            if (key == _copyKey)
            {
                return;
            }
            var b = a.Base;
            (double Hi, double Lo, double Top)? hs = Blueprint.HeightsIn(_planPiecesOf(b.Id), k.Value.I, k.Value.J, i, j);
            const double cell = 0.7;
            double lo = (hs is { } t15_ ? t15_.Lo : default(double?)) ?? k.Value.H;
            double top = (hs is { } t16_ ? t16_.Top : default(double?)) ?? (k.Value.H + 0.3);
            var box = PlanMeshes.SelectionBox(Vector3.Create(System.Math.Min(k.Value.I, i) * cell, lo, System.Math.Min(k.Value.J, j) * cell), Vector3.Create((System.Math.Max(k.Value.I, i) + 1) * cell, top, (System.Math.Max(k.Value.J, j) + 1) * cell), bar: 0.02);
            view.SetPlanMesh("caja-copia", PlanMeshes.Moved(box, PlanMeshes.FrameMatrix(b.Frame)), look: PlanLook.CopyBox);
        }
        else if (_copyKey is not null)
        {
            view.SetPlanMesh("caja-copia", null);
        }
        _copyKey = key;
    }

    public static PieceRecord _planRecord(long @base, (double H, string Type, double X, double Yaw, double Z) p)
    {
        return new PieceRecord(id: 0L, @base: @base, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0);
    }

    public BuildBase _frameBase(HammerAim a)
    {
        return a.Base ?? new BuildBase(-1L, a.Frame.Center, a.Frame.Up, "");
    }

    public PieceRecord _record(HammerAim a)
    {
        return new PieceRecord(id: 0L, @base: (a.Base is { } t17_ ? ((long?)t17_.Id) : default(long?)) ?? (-1), type: Def.Id, x: a.Place.X, z: a.Place.Z, h: a.Place.H, yaw: a.Place.Yaw, author: "", born: 0.0, free: a.Place.Free, tilt: a.Tilt, mask: PillarDepth.Applies(Def.Id) ? _depthMask(a.Place, _groundH(a.Frame, a.Place.X, a.Place.Z)) : 0L);
    }

    public string _hint(HammerAim a)
    {
        if (Selecting && (Plan is null))
        {
            long n = Selected.Length;
            string what2 = (n == 0) ? ("Clic  Elegir  ·  Arrastrar  Caja  ·  Ctrl+clic  Agregar  ·  " + "Doble clic  Obra entera") : ($"{n} {((n == 1) ? "pieza" : "piezas")}  ·  Ctrl+C  Copiar  ·  " + "M  Mover  ·  Ctrl+S  Guardar  ·  Supr  Desarmar  ·  " + "Esc  Soltar");
            string paste = (Clipboard is null) ? "" : "  ·  Ctrl+V  Pegar";
            return $"{what2}{paste}  ·  V  Construir";
        }
        if (_corner is not null)
        {
            return "Ctrl+C  Otra esquina: guarda el plano  ·  Clic der.  Cancelar";
        }
        if (Painting && (_drag is not null))
        {
            long n = _dragCount + 1;
            return ($"{((a is { } t18_ ? t18_.Why : default(string)) ?? "Arrastra la mirada para seguir")}  ·  " + $"{n} {((n == 1) ? "puesta" : "puestas")}  ·  Suelta para terminar");
        }
        (long Index, (double H, string Type, double X, double Yaw, double Z) Piece, ScaffoldOfBlueprints Scaffold)? pd = (a is { } t19_ ? t19_.Pending : default((long Index, (double H, string Type, double X, double Yaw, double Z) Piece, ScaffoldOfBlueprints Scaffold)?));
        if (pd is not null)
        {
            var name2 = DartString.ToLowerCase(Pieces.Of(pd.Value.Piece.Type).Name);
            var cost = Blueprint.CostOf(pd.Value.Scaffold.Pending.Values);
            return ($"{(a.Why ?? $"Clic  Construir {name2}")}  ·  " + $"{C.MissingText(cost, pd.Value.Scaffold.Base)}  ·  Enter  Todo" + "  ·  Clic der.  Quitar esta  ·  Supr  Quitar andamio" + "  ·  Shift  Atravesar");
        }
        if (Plan is not null)
        {
            string what2 = (a is null) ? "Mira hacia tierra firme" : a.Why ?? $"Clic  Proyectar {Plan.Name}";
            return ($"{what2}  ·  R  Girar" + "  ·  Clic der.  Soltar  ·  Q  Piezas");
        }
        string mode = Grid ? "G  Grilla" : "G  Libre";
        var name = DartString.ToLowerCase(Def.Name);
        string what = (a is null) ? "Apunta donde construir" : (a.Why ?? $"Clic  Colocar {name}");
        string site = ((a is null) || (a.Why is not null) || (C.SiteHint is null)) ? (string)(null) : (string)(C.SiteHint(Def, a.Frame.ToWorld(a.Place.X, a.Place.Z, a.Place.H)));
        string gives = (site is null) ? "" : $"{site}  ·  ";
        string undo = (C._state.UndoTarget() is null) ? "" : "  ·  Ctrl+Z  Deshacer";
        string off = ((a is { } t20_ ? t20_.Piece : default(PieceRecord)) is not null) ? "  ·  Clic der.  Desarmar" : "";
        string wall = (((a is { } t21_ ? t21_.Piece : default(PieceRecord)) is not null) && WallHoles.CanHole(a.Piece.Type)) ? "  ·  X  Hueco  ·  Shift+X  Vidrio" : "";
        // B a la vista (pedido del dueño, 2026-12-18): cerca de una fogata.
        string free = (C.FireNear is not null) ? "  ·  B  Cámara libre" : "";
        string turn = (Grid && BuildDrag.IsPost(Def)) ? (_under ? "R  Poner encima" : "R  Poner debajo") : "R  Girar";
        string hold = (Grid && BuildDrag.Works(Def)) ? "  ·  Mantén y arrastra  Seguir" : "";
        return ($"{gives}{what}{hold}{off}{wall}  ·  Q  Piezas  ·  {turn}  ·  {mode}{undo}" + $"  ·  V  Elegir{free}");
    }

    /// <summary>Un poste que va debajo del piso que se mira (R).</summary>
    public bool _under
    {
        get => Grid && BuildDrag.IsPost(Def) && D.IsOdd(GridSnap.Quarter(Rotate));
    }

    // ── Apuntar ───────────────────────────────────────────────────────
    public HammerAim _aimNow()
    {
        // A pie, el plano va delante del viajero, no donde pega el rayo
        // (§9.2): así nunca apareces dentro y se ve igual en 3.ª persona.
        var bp0 = Plan;
        if ((bp0 is not null) && (!((bool)(object)C.Active.Value)))
        {
            return _aimPlanAhead(bp0);
        }
        var eye = C.Game.CameraPosition;
        var dir = C._cameraForward();
        double far = ((bool)(object)C.Active.Value) ? FreeCamReach : Reach;
        // Piezas de las bases cercanas: la cara más cercana.
        PieceRecord hitP = default;
        BuildBase hitB = default;
        double best = far;
        Vector3 hitN = default;
        foreach (var b in C._state.Bases.Values)
        {
            double r = C._state.RadiusOf(b.Id) + far + 1L;
            if (b.Center.DistanceToSquared(eye) > r * r)
            {
                continue;
            }
            foreach (var p in C._state.PiecesOf(b.Id))
            {
                (double, Vector3)? h = _rayBox(b, p, eye, dir, best);
                if (h is not null)
                {
                    best = h.Value.Item1;
                    hitN = h.Value.Item2;
                    hitP = p;
                    hitB = b;
                }
            }
        }
        // Las pendientes de los andamios (§9.2): se apuntan como piezas.
        // Con un plano en la mano o con Mayús, el martillo los atraviesa.
        (long Index, (double H, string Type, double X, double Yaw, double Z) Piece, ScaffoldOfBlueprints Scaffold)? pend = default;
        bool throughScaffolds = (Plan is not null) || HardwareKeyboard.Instance.IsShiftPressed;
        foreach (var sc in throughScaffolds ? (IEnumerable<ScaffoldOfBlueprints>)(new DartList<ScaffoldOfBlueprints>()) : (IEnumerable<ScaffoldOfBlueprints>)(C._state.Scaffolds.Values))
        {
            var b = C._state.Bases[sc.Base];
            if (b is null)
            {
                continue;
            }
            double r = C._state.RadiusOf(b.Id) + far + 1L;
            if (b.Center.DistanceToSquared(eye) > r * r)
            {
                continue;
            }
            foreach (var e in sc.Pending.Entries)
            {
                (double, Vector3)? h = _rayBox(b, _planRecord(b.Id, (((double H, string Type, double X, double Yaw, double Z))(object)e.Value)), eye, dir, best);
                if (h is not null)
                {
                    best = h.Value.Item1;
                    hitN = h.Value.Item2;
                    hitP = null;
                    hitB = b;
                    pend = (Index: D.L(e.Key), Piece: (((double H, string Type, double X, double Yaw, double Z))(object)e.Value), Scaffold: sc);
                }
            }
        }
        if (pend is not null)
        {
            return _aimPending(pend.Value);
        }
        // El terreno, hasta la pieza (no lo atraviesa).
        var world = C.Game.FlightWorld;
        double t = 0.0;
        Vector3 ground = default;
        for (long k = 0; k < 120 && t < best; k++)
        {
            var p = eye + (dir * t);
            var d = p.Normalized();
            double alt = p.Length - world.SurfaceRadius(d);
            if (alt < 0.005)
            {
                ground = d * world.SurfaceRadius(d);
                break;
            }
            t += D.Clamp((double)(alt * 0.6), 0.01, 1.0);
        }
        bool pieceFirst = ((hitP is not null) || (pend is not null)) && ((ground is null) || best <= t);
        Vector3 at = pieceFirst ? eye + (dir * best) : ground;
        if (at is null)
        {
            return null;
        }
        // El marco: el de la pieza, la base que contiene el punto o uno nuevo.
        // Sin zonas (`construccion_v3.md` §6): la obra con una pieza cerca;
        // si el punto ya cae más allá de lo que alcanza su grilla, otra nueva.
        // Los troncos siguen a la balsa que tengan al lado; lo demás, desde la
        // orilla, no se pega a ella (`balsa_y_viento.md` §2).
        bool logs = Def.Id == Pieces.BalsaTroncos;
        BuildBase @base = pieceFirst ? hitB : C._state.BaseAt(at, where: (BuildBase b) => RaftRules.IsRaft(b.Carrier) == logs);
        if ((!pieceFirst) && (@base is not null) && @base.Center.DistanceTo(at) > BaseRules.MaxSpan - 1L)
        {
            @base = null;
        }
        var frame = (@base is { } t22_ ? t22_.Frame : default(BaseFrame)) ?? new BaseFrame(at.Clone(), at.Normalized());
        frame.Afloat = (@base is { } t23_ ? ((bool?)t23_.Frame.Afloat) : default(bool?)) ?? logs;
        (double H, double X, double Z) l = frame.ToLocal(at);
        double nx = default;
        double ny = default;
        double nz = default;
        if (pieceFirst)
        {
            var n = hitN;
            nx = n.Dot(frame.East);
            ny = n.Dot(frame.Up);
            nz = n.Dot(frame.North);
        }
        else
        {
            _ = (nx, ny, nz) = (0.0, 1.0, 0.0);
        }
        (bool Ground, double H, double Nx, double Ny, double Nz, double X, double Z) aimed = (Ground: !pieceFirst, H: l.H, Nx: nx, Ny: ny, Nz: nz, X: l.X, Z: l.Z);
        double groundAt(double x, double z)
        {
            return _groundH(frame, x, z);
        }
        var bp = Plan;
        if (bp is not null)
        {
            // Vista de obra: centrado en la celda que se mira.
            var floor = Pieces.Of(Pieces.Suelo);
            (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = BuildGrid.Place(floor, aimed, 0.0, grid: true, groundAt: groundAt);
            const double cell = 0.7;
            var (w, d) = bp.SizeTurned(PlanTurn);
            return _aimPlan(bp, @base, frame, (D.Floor((p.X / cell)) - (D.DivInt(w, 2))) * cell, (D.Floor((p.Z / cell)) - (D.DivInt(d, 2))) * cell, at, on: pieceFirst ? (long?)(p.Level) : (long?)(null));
        }
        (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) place = BuildGrid.Place(Def, aimed, Rotate, grid: Grid, groundAt: groundAt);
        // Los troncos van siempre a flor de agua y en su celda.
        if (logs)
        {
            (double, double)? next = (@base is null) ? ((double, double)?)(null) : ((double, double)?)(_nextLog(@base, eye, dir));
            place = BuildGrid.Place(Def, (Ground: true, H: 0.0, Nx: nx, Ny: 0.0, Nz: nz, X: (next is { } t24_ ? t24_.Item1 : default(double?)) ?? l.X, Z: (next is { } t25_ ? t25_.Item2 : default(double?)) ?? l.Z), 0.0, grid: true, groundAt: groundAt);
        }
        // Un poste no se gira: R lo pasa debajo del piso que se mira (§13).
        if (_under && pieceFirst && ny > 0.5 && (hitP.Def.Snap == Snap.Cell))
        {
            place = (Free: false, H: place.H - BuildGrid.Level, Level: place.Level - 1, Slot: BuildGrid.SlotOf(Def, place.X, place.Z, place.Yaw, place.Level - 1), X: place.X, Yaw: place.Yaw, Z: place.Z);
        }
        // Ocupado (con grilla): prueba arriba (mirar una pared la apila).
        if ((@base is not null) && (!logs))
        {
            place = C._state.FreeAbove(@base.Id, Def, place);
        }
        (double, double)? tilt = default;
        if (Def.IsPath)
        {
            tilt = _tiltAt(frame, place.X, place.Z);
        }
        // Un cofre sobre otro se apila (`inventario.md` §7).
        if ((@base is not null) && (Def.Use == PieceUse.Chest))
        {
            (long Below, double H, double X, double Yaw, double Z)? s = C._state.ChestStackAt(@base.Id, place.X, place.Z);
            if (s is not null)
            {
                place = (Free: place.Free, H: s.Value.H, Level: place.Level, Slot: place.Slot, X: s.Value.X, Yaw: s.Value.Yaw, Z: s.Value.Z);
            }
        }
        // Una pieza fuera de toda base funda una nueva (§4).
        Vector3 foundAt = default;
        string why = default;
        if (@base is null)
        {
            foundAt = frame.ToWorld(place.X, place.Z, place.H);
            why = C._state.FoundProblem(foundAt);
            if (logs)
            {
                var d = foundAt.Normalized();
                double deep = world.WaterRadius(d, world.Time) - world.FloorRadius(d);
                if ((!world.IsWater(d)) || deep < RaftRules.MinDepth)
                {
                    why ??= RaftRules.NeedsWater;
                }
            }
            else if (Def.Category == PieceCategory.Raft)
            {
                why ??= RaftRules.OffDeck;
            }
        }
        if (@base is not null)
        {
            PieceRecord reemplaza = Def.IsPath ? (PieceRecord)(_pathAt(@base.Id, place)) : (PieceRecord)(null);
            why ??= C._state.PlacementProblem(@base.Id, Def.Id, place.X, place.Z, place.Yaw, h: place.H, free: place.Free, replacing: (reemplaza is { } t26_ ? ((long?)t26_.Id) : default(long?)));
        }
        why ??= (C.SiteGuard is { } t27_ ? t27_(Def, frame.ToWorld(place.X, place.Z, place.H)) : default(string));
        // Apoyo (`construccion_v3.md` §4): lo que flota va rojo; al borde del
        // voladizo, ámbar.
        double? support = C._state.SupportValue((@base is { } t28_ ? ((long?)t28_.Id) : default(long?)), new PieceRecord(id: -1L, @base: (@base is { } t29_ ? ((long?)t29_.Id) : default(long?)) ?? (-1), type: Def.Id, x: place.X, z: place.Z, h: place.H, yaw: place.Yaw, author: "", born: 0.0, free: place.Free, mask: _depthMask(place, groundAt(place.X, place.Z))), ground: groundAt);
        if ((support is not null) && support.Value <= BuildSupport.Eps)
        {
            why ??= BuildState.NoSupport;
        }
        bool weak = (support is not null) && BuildState.WeakSupport(Def.Id, support.Value);
        (DartMap<long, DartMap<string, long>> Chests, DartMap<string, long> Inv)? pay = BuildState.PlanPayment(Def.Cost, C.Inventory, (@base is null) ? new DartList<(long, Inventory)>() : C._state.ChestsOf(@base.Id));
        if ((why is null) && (pay is null))
        {
            why = "Te faltan materiales";
        }
        return new HammerAim(@base: @base, frame: frame, place: place, why: why, tilt: tilt, piece: pieceFirst ? (PieceRecord)(hitP) : (PieceRecord)(null), foundAt: foundAt, weak: weak, hit: pieceFirst ? (Vector3)(at.Clone()) : (Vector3)(null), point: at.Clone());
    }

    /// <summary>
    /// Dónde sigue la balsa [b] mirando desde [eye] hacia [dir]: la celda del
    /// plano de la cubierta que se mira o, si ya tiene troncos, la primera
    /// libre en esa dirección (`balsa_y_viento.md` §2). null: ninguna pegada.
    /// </summary>
    public (double, double)? _nextLog(BuildBase b, Vector3 eye, Vector3 dir)
    {
        var f = b.Frame;
        double up = dir.Dot(b.Frame.Up);
        (double H, double X, double Z) e = f.ToLocal(eye);
        if (up > (-0.02) || e.H < 0.1)
        {
            return null;
        }
        double t = System.Math.Min(Reach, (e.H - 0.05) / (-up));
        double dx = dir.Dot(f.East);
        double dz = dir.Dot(f.North);
        double flat = System.Math.Sqrt(dx * dx + dz * dz);
        var pieces = C._state.PiecesOf(b.Id).ToList();
        var has = RaftRules.LogsOf(pieces);
        for (long k = 0; k <= 12; k++)
        {
            double far = (k * BuildGrid.Cell) / 4L;
            double x = e.X + dx * t + ((flat < 1e-6) ? (double)(0L) : (double)((dx / flat) * far));
            double z = e.Z + dz * t + ((flat < 1e-6) ? (double)(0L) : (double)((dz / flat) * far));
            if (has.Contains(RaftRules.CellOf(x, z)))
            {
                continue;
            }
            return (RaftRules.PlaceProblem(pieces, Def, x, z) is null) ? ((double, double)?)((x, z)) : ((double, double)?)(null);
        }
        return null;
    }

    /// <summary>Mirando una pendiente de andamio: construirla (§9.2).</summary>
    public HammerAim _aimPending((long Index, (double H, string Type, double X, double Yaw, double Z) Piece, ScaffoldOfBlueprints Scaffold) pd)
    {
        var b = C._state.Bases[pd.Scaffold.Base];
        (double H, string Type, double X, double Yaw, double Z) p = pd.Piece;
        var why = C._state.PlacementProblem(b.Id, p.Type, p.X, p.Z, p.Yaw, h: p.H);
        if ((why is null) && (BuildState.PlanPayment(Pieces.Of(p.Type).Cost, C.Inventory, C._state.ChestsOf(b.Id)) is null))
        {
            why = "Te faltan materiales";
        }
        return new HammerAim(@base: b, frame: b.Frame, place: (Free: false, H: p.H, Level: BuildGrid.LevelOf(p.H + 0.01), Slot: (string)(null), X: p.X, Yaw: p.Yaw, Z: p.Z), why: why, tilt: null, piece: null, foundAt: null, pending: pd);
    }

    /// <summary>
    /// Con un plano a pie (§9.2): delante del viajero, con el borde cercano
    /// a `PlanAnchor.gap`, en la grilla de la obra donde cae su centro.
    /// </summary>
    public HammerAim _aimPlanAhead(Blueprint bp)
    {
        var me = _meOverride ?? C._pos;
        var up = me.Normalized();
        var f = (_aheadOverride is { } t30_ ? t30_.Clone() : default(Vector3)) ?? C._cameraForward();
        f.Sub(up * f.Dot(up));
        if (f.Length2 > 1e-6)
        {
            _ahead = f.Normalized();
        }
        var ahead = _ahead;
        if (ahead is null)
        {
            return null;
        }
        const double cell = 0.7;
        var (w, d) = bp.SizeTurned(PlanTurn);
        var here = new BaseFrame(me.Clone(), up);
        var (cx, cz) = PlanAnchor.Center(w, d, 0.0, 0.0, ahead.Dot(here.East), ahead.Dot(here.North));
        var dir = here.ToWorld(cx, cz).Normalized();
        var at = dir * C.Game.FlightWorld.SurfaceRadius(dir);
        double half = (System.Math.Sqrt(w * w + d * d) * cell) / 2L;
        var @base = C._state.BaseAt(at, extra: half);
        var frame = (@base is { } t31_ ? t31_.Frame : default(BaseFrame)) ?? new BaseFrame(at.Clone(), dir);
        double ox = default;
        double oz = default;
        if (@base is not null)
        {
            (double H, double X, double Z) p = frame.ToLocal(me);
            _ = (ox, oz) = PlanAnchor.Corner(w, d, p.X, p.Z, ahead.Dot(frame.East), ahead.Dot(frame.North));
        }
        else
        {
            // Obra nueva: su centro bajo el del plano, en su grilla.
            _ = (ox, oz) = ((-(D.DivInt(w, 2))) * cell, (-(D.DivInt(d, 2))) * cell);
        }
        return _aimPlan(bp, @base, frame, ox, oz, at);
    }

    /// <summary>
    /// Con un plano: dónde cae entero con la esquina en (ox, oz), asentado
    /// en el terreno y probado contra lo que hay (§9.2). [on]: el nivel de
    /// la pieza que se mira (una copia se puede poner encima).
    /// </summary>
    public HammerAim _aimPlan(Blueprint bp, BuildBase @base, BaseFrame frame, double ox, double oz, Vector3 at, long? on = default)
    {
        const double cell = 0.7;
        var (w, d) = bp.SizeTurned(PlanTurn);
        // Fuera de toda obra el marco sigue al punto: se rehace cada 0,2 u.
        string where = (@base is not null) ? $"{@base.Id}:{D.S(ox)}:{D.S(oz)}" : ($"{D.Round((at.X / 0.2))}:{D.Round((at.Y / 0.2))}:" + $"{D.Round((at.Z / 0.2))}");
        var key = ($"{bp.Id}:{PlanTurn}:{where}:{D.S(on)}:{C._state.Seq}:" + $"{C._state.Scaffolds.Length}");
        if ((key != _fitKey) || (_fit is null))
        {
            _fitKey = key;
            double groundAt(double x, double z)
            {
                return _groundH(frame, x, z);
            }
            DartList<PieceRecord> there = (@base is null) ? new DartList<PieceRecord>() : C._state.PiecesOf(@base.Id).ToList();
            DartList<(long Index, string Why)> clashesOf(PlanSeat s)
            {
                return (@base is null) ? new DartList<(long Index, string Why)>() : C._state.PlanClashes(@base.Id, s.Pieces);
            }
            PlanSeat pick = default;
            if (bp.Exact)
            {
                // Igual al original: en el nivel del suelo (o de lo que se mira) o
                // el de arriba, el primero que se apoya y no choca.
                long first = on ?? PlanSeat.ExactLevel(bp, PlanTurn, ox, oz, groundAt);
                foreach (long level in DartList<long>.Of(new long[] { first, first + 1 }))
                {
                    var s = PlanSeat.Exact(bp, PlanTurn, ox, oz, level, groundAt);
                    pick ??= s;
                    if (PlanSeat.Holds(s, groundAt, existing: there) && clashesOf(s).IsEmpty)
                    {
                        pick = s;
                        break;
                    }
                }
            }
            var seat = pick ?? PlanSeat.Seat(bp, PlanTurn, ox, oz, groundAt);
            // ¿Alguna celda de la huella sobre el agua?
            var world = C.Game.FlightWorld;
            bool wet = false;
            for (long j = 0; j < d && (!wet); j++)
            {
                for (long i = 0; i < w && (!wet); i++)
                {
                    var p = frame.ToWorld(ox + (i + 0.5) * cell, oz + (j + 0.5) * cell);
                    wet = world.IsWater(p.Normalized());
                }
            }
            // Apoyo (`construccion_v3.md` §4): el plano entero, con lo que ya
            // hay en la obra; lo que quedaría en el aire no se proyecta.
            // Una copia solo tiene que apoyarse en algo (§7).
            DartList<PieceRecord> looseRecs = (bp.Exact && PlanSeat.Holds(seat, groundAt, existing: there)) ? new DartList<PieceRecord>() : PlanSeat.LooseOf(seat, groundAt, @base: (@base is { } t32_ ? ((long?)t32_.Id) : default(long?)) ?? (-1), existing: there);
            long loose = looseRecs.Length;
            // Para el diagnóstico de la prueba: cada suelta con el suelo del
            // juego y el del terreno sin voxels (`TerrainSampler`).
            var sampler = C.Game.FlightWorld.Sampler;
            double natural(double x, double z)
            {
                var d2 = frame.ToWorld(x, z).Normalized();
                double e = sampler.Elevation(d2.X, d2.Y, d2.Z);
                double r = sampler.Config.Radius + e * sampler.Config.MaxElevation;
                return frame.ToLocal(d2 * r).H;
            }
            var looseWhat = D.Build(new DartList<string>(), l33_ =>
            {
                foreach (var r in looseRecs.Take(12L))
                {
                    l33_.Add(($"{r.Type} x {D.ToStringAsFixed(r.X, 2L)} z {D.ToStringAsFixed(r.Z, 2L)} " + $"pie {D.ToStringAsFixed(r.H, 2L)} suelo " + $"{D.ToStringAsFixed(groundAt(r.X, r.Z), 2L)} (sin voxels " + $"{D.ToStringAsFixed(natural(r.X, r.Z), 2L)})"));
                }
            });
            _fit = D.Let<(long, DartList<string>, PlanSeat, DartList<(long Index, string Why)>, double, double, long, long, BaseFrame, Vector3, bool), (Vector3 At, DartList<(long Index, string Why)> Clashes, long D, BaseFrame Frame, long Loose, DartList<string> LooseWhat, double Ox, double Oz, PlanSeat Seat, long W, bool Wet)>((loose, looseWhat, seat, clashesOf(seat), ox, oz, w, d, frame, at.Clone(), wet), static r_ => (At: r_.Item10, Clashes: r_.Item4, D: r_.Item8, Frame: r_.Item9, Loose: r_.Item1, LooseWhat: r_.Item2, Ox: r_.Item5, Oz: r_.Item6, Seat: r_.Item3, W: r_.Item7, Wet: r_.Item11));
        }
        (Vector3 At, DartList<(long Index, string Why)> Clashes, long D, BaseFrame Frame, long Loose, DartList<string> LooseWhat, double Ox, double Oz, PlanSeat Seat, long W, bool Wet) fit = _fit.Value;
        string why = default;
        Vector3 foundAt = default;
        if (fit.Wet)
        {
            why = "Hay agua: busca tierra firme";
        }
        if (@base is null)
        {
            foundAt = fit.At;
            why ??= C._state.FoundProblem(fit.At);
        }
        why ??= fit.Seat.Why;
        if ((why is null) && bp.Exact && fit.Loose > 0)
        {
            why = "Sin apoyo: tiene que tocar el suelo u otra pieza";
        }
        if ((why is null) && fit.Loose > 0)
        {
            why = (fit.Loose == 1) ? "Sin apoyo: 1 pieza quedaría en el aire" : $"Sin apoyo: {fit.Loose} piezas quedarían en el aire";
        }
        if ((why is null) && fit.Clashes.IsNotEmpty)
        {
            long n = fit.Clashes.Length;
            why = (n == 1) ? (((long Index, string Why))(object)fit.Clashes.First).Why : $"{(((long Index, string Why))(object)fit.Clashes.First).Why} ({n})";
        }
        double h = fit.Seat.Level * BuildGrid.Level;
        return new HammerAim(@base: @base, frame: (@base is { } t34_ ? t34_.Frame : default(BaseFrame)) ?? fit.Frame, place: (Free: false, H: h, Level: fit.Seat.Level, Slot: (string)(null), X: ox, Yaw: 0.0, Z: oz), why: why, tilt: null, piece: null, foundAt: foundAt, plan: fit.Seat.Pieces, planMasks: fit.Seat.Masks);
    }

    /// <summary>El camino que ya hay en ese lugar (para cambiarle el material).</summary>
    public PieceRecord _pathAt(long @base, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) place)
    {
        if (place.Slot is null)
        {
            return null;
        }
        foreach (var p in C._state.PiecesOf(@base))
        {
            if (p.Def.IsPath && (p.Slot == place.Slot) && (p.Type != Def.Id))
            {
                return p;
            }
        }
        return null;
    }

    /// <summary>Alto del terreno (sobre el centro del marco) en (x, z).</summary>
    public double _groundH(BaseFrame f, double x, double z)
    {
        if (f.Afloat)
        {
            return 0.0;
        }
        var d = f.ToWorld(x, z).Normalized();
        var g = d * C.Game.FlightWorld.SurfaceRadius(d);
        return f.ToLocal(g).H;
    }

    /// <summary>La normal del terreno en (x, z) del marco: (nx, nz).</summary>
    public (double, double) _tiltAt(BaseFrame f, double x, double z)
    {
        const double e = 0.2;
        double dx = (_groundH(f, x + e, z) - _groundH(f, x - e, z)) / (2L * e);
        double dz = (_groundH(f, x, z + e) - _groundH(f, x, z - e)) / (2L * e);
        var n = Vector3.Create(-dx, 1.0, -dz);
        n.Normalize();
        return (n.X, n.Z);
    }

    /// <summary>
    /// Rayo contra la caja de la pieza [p]: (distancia, normal en el mundo)
    /// si pega antes de [maxT].
    /// </summary>
    public (double, Vector3)? _rayBox(BuildBase b, PieceRecord p, Vector3 eye, Vector3 dir, double maxT)
    {
        return PieceRecords.RayHit(b, p, eye, dir, maxT);
    }

    /// <summary>Clic izquierdo: coloca y empieza a pintar.</summary>
    public bool Primary()
    {
        if (!Live)
        {
            return false;
        }
        if (Selecting && (Plan is null))
        {
            return _selectClick();
        }
        var a = Aim;
        Release();
        Painting = true;
        _paintT = 0.0;
        if (a is null)
        {
            if (Plan is not null)
            {
                C.Camp.Say("Mira hacia tierra firme");
            }
            return true;
        }
        if (!a.Ok)
        {
            // Clic en una igual ya puesta: se sigue desde ella.
            var b = a.Base;
            if (Grid && (b is not null) && (Plan is null) && (a.Pending is null) && BuildDrag.Works(Def))
            {
                foreach (var p in C._state.PiecesOf(b.Id))
                {
                    if ((p.Type == Def.Id) && (p.Slot is not null) && (p.Slot == a.Place.Slot))
                    {
                        _startDrag(b, _placeOf(p));
                        return true;
                    }
                }
            }
            C.Camp.Say(a.Why ?? "Aquí no se puede");
            return true;
        }
        if (a.Plan is not null)
        {
            _project(a);
        }
        else if (a.Pending is not null)
        {
            _buildPending(a);
        }
        else if (_place(a) && Grid && (!a.Place.Free) && BuildDrag.Works(Def))
        {
            // Mantener el clic sigue la obra desde esta pieza.
            if (a.Base is var s35_ && s35_ is { } t36_ && t36_ is var b)
            {
                _startDrag(b, a.Place);
            }
            else
            {
                _dragSeed = a.FoundAt;
            }
        }
        return true;
    }

    /// <summary>Proyecta el plano como andamio (sin costo, §9.2).</summary>
    public void _project(HammerAim a)
    {
        var b = a.Base;
        var bp = Plan;
        C._request(D.Build(new DartMap<string, object>(), l37_ =>
        {
            l37_["k"] = "proyectar";
            if ((b is { } t39_ ? ((long?)t39_.Id) : default(long?)) is { } t38_) l37_["b"] = t38_;
            if (b is null)
            {
                l37_["fb"] = new DartMap<string, DartList<double>>
                {
                    { "c", BuildStateLib.BuildVecJson(a.FoundAt) },
                    { "u", BuildStateLib.BuildVecJson(a.FoundAt.Normalized()) },
                };
            }
            l37_["nombre"] = bp.Name;
            l37_["p"] = D.Build(new DartList<DartList<object>>(), l40_ =>
            {
                foreach (var it41_ in a.Plan.Indexed)
                {
                    long i = it41_.Item1;
                    (double H, string Type, double X, double Yaw, double Z) p = it41_.Item2;
                    l40_.Add(ScaffoldOfBlueprints.Row(p, (a.PlanMasks.Get(i) ?? bp.Masks.Get(i)) ?? 0));
                }
            });
        }));
        Painting = false;
        // Se suelta el plano (§9.2): su fantasma tapaba el andamio recién
        // puesto y el clic atravesaba las pendientes.
        Plan = null;
        C.Camp.Say("Andamio listo: clic en cada pieza o Enter para todas");
        C.Revision.Value++;
    }

    public void _buildPending(HammerAim a)
    {
        (long Index, (double H, string Type, double X, double Yaw, double Z) Piece, ScaffoldOfBlueprints Scaffold) pd = a.Pending.Value;
        (double H, string Type, double X, double Yaw, double Z) p = pd.Piece;
        var b = a.Base;
        (DartMap<long, DartMap<string, long>> Chests, DartMap<string, long> Inv)? plan = BuildState.PlanPayment(Pieces.Of(p.Type).Cost, C.Inventory, C._state.ChestsOf(b.Id));
        if (plan is null)
        {
            return;
        }
        _lastKey = a.Key;
        _paintT = PaintGap;
        C._request(new DartMap<string, object>
        {
            { "k", "construir" },
            { "b", b.Id },
            { "a", DartList<long>.Of(new long[] { pd.Scaffold.Id, pd.Index }) },
            { "o", p.Type },
            { "x", p.X },
            { "z", p.Z },
            { "h", p.H },
            { "g", p.Yaw },
            { "inv", plan.Value.Inv },
            { "cofres", D.Build(new DartMap<string, DartMap<string, long>>(), l42_ =>
            {
                foreach (var e in plan.Value.Chests.Entries)
                {
                    l42_[$"{D.L(e.Key)}"] = ((DartMap<string, long>)(object)e.Value);
                }
            }) },
        });
        C.Game.CameraKick(0.002, -0.012);
    }

    /// <summary>
    /// Enter: construye las pendientes que alcancen del andamio que se mira
    /// (o del más cercano en la obra), de abajo arriba, de un solo pago.
    /// </summary>
    public bool BuildAll(ScaffoldOfBlueprints only = null)
    {
        if ((!Live) && (only is null))
        {
            return false;
        }
        var sc = only ?? (Aim is { } t44_ && t44_.Pending is { } t43_ ? t43_.Scaffold : default(ScaffoldOfBlueprints));
        if (sc is null)
        {
            var b = C._state.BaseAt(C._pos, extra: 2.0);
            foreach (var s in C._state.Scaffolds.Values)
            {
                if (s.Base == (b is { } t47_ ? ((long?)t47_.Id) : default(long?)))
                {
                    sc = s;
                }
            }
        }
        if (sc is null)
        {
            return false;
        }
        var chests = C._state.ChestsOf(sc.Base);
        var order = sc.Pending.Entries.ToList();
        order.Sort((DartMapEntry<long, (double H, string Type, double X, double Yaw, double Z)> x, DartMapEntry<long, (double H, string Type, double X, double Yaw, double Z)> y) => D.Compare((((double H, string Type, double X, double Yaw, double Z))(object)x.Value).H, (((double H, string Type, double X, double Yaw, double Z))(object)y.Value).H));
        var cost = new DartMap<string, long>();
        DartList<long> picked = new DartList<long>();
        foreach (var e in order)
        {
            (double H, string Type, double X, double Yaw, double Z) p = (((double H, string Type, double X, double Yaw, double Z))(object)e.Value);
            if (C._state.PlacementProblem(sc.Base, p.Type, p.X, p.Z, p.Yaw, h: p.H) is not null)
            {
                continue;
            }
            var more = D.Build(new DartMap<string, long>(), l48_ =>
            {
                l48_.AddAll(cost);
            });
            foreach (var k in Pieces.Of(p.Type).Cost.Entries)
            {
                more[((string)(object)k.Key)] = (more.Get(((string)(object)k.Key)) ?? 0) + D.L(k.Value);
            }
            if (BuildState.PlanPayment(more, C.Inventory, chests) is null)
            {
                continue;
            }
            cost.Clear();
            cost.AddAll(more);
            picked.Add(D.L(e.Key));
        }
        // Lo que falta para terminarlo entero (antes de pagar, §9.2).
        long total = sc.Pending.Length;
        var missing = C.MissingFor(Blueprint.CostOf(sc.Pending.Values), @base: sc.Base);
        string missingText = missing.IsEmpty ? "" : $"Faltan: {D.Build(new DartList<string>(), l49_ =>
        {
            foreach (var e in missing.Entries)
            {
                l49_.Add($"{D.L(e.Value)} {DartString.ToLowerCase(Items.Of(((string)(object)e.Key)).Name)}");
            }
        }).Join(", ")}";
        if (picked.IsEmpty)
        {
            C.Camp.Say(DartString.IsEmpty(missingText) ? "Nada del andamio cabe: algo está en el camino" : $"No alcanza para ninguna pieza · {missingText}");
            return true;
        }
        (DartMap<long, DartMap<string, long>> Chests, DartMap<string, long> Inv) pay = BuildState.PlanPayment(cost, C.Inventory, chests).Value;
        C._request(new DartMap<string, object>
        {
            { "k", "construir_todo" },
            { "i", sc.Id },
            { "x", picked },
            { "inv", pay.Inv },
            { "cofres", D.Build(new DartMap<string, DartMap<string, long>>(), l50_ =>
            {
                foreach (var e in pay.Chests.Entries)
                {
                    l50_[$"{D.L(e.Key)}"] = ((DartMap<string, long>)(object)e.Value);
                }
            }) },
        });
        long left = total - picked.Length;
        if (left == 0)
        {
            C.Camp.Say($"¡{sc.Name} {Blueprint.BuiltWord(sc.Name)}!");
        }
        else
        {
            // Las que no son por materiales es que algo está en el camino.
            var notes = D.Build(new DartList<string>(), l51_ =>
            {
                l51_.Add($"Construidas {picked.Length} de {total}");
                if (DartString.IsNotEmpty(missingText))
                {
                    l51_.Add(missingText);
                }
                else
                {
                    l51_.Add($"{left} no caben");
                }
            });
            C.Camp.Say(notes.Join("  ·  "));
        }
        return true;
    }

    /// <summary>
    /// La obra de prueba (§7.2) delante del viajero: se proyecta como un
    /// plano y se construye entera. El motivo si no se pudo, o null.
    /// </summary>
    public string BuildTestYard()
    {
        return BuildPlanAhead(ObraProbe.Blueprint, search: true);
    }

    /// <summary>
    /// Proyecta [bp] delante del viajero, como con el plano en la mano, y lo
    /// construye entero con lo que alcance (la obra de prueba, §7.2, y la
    /// casa de `--prueba-obra`, §16). null si quedó proyectado; si no, por
    /// qué. Deja su base en [testBase].
    /// </summary>
    public string BuildPlanAhead(Blueprint bp, bool search = false, Vector3 from = null, Vector3 ahead = null, bool build = true)
    {
        long turn = PlanTurn;
        PlanTurn = ShotTurn;
        SearchLog.Clear();
        _meOverride = from;
        // Con [search] (la prueba de obra), si delante no se puede, prueba
        // los otros 7 rumbos de a 45°: el terreno de verdad suele tener
        // barrancos de un lado (`construccion_v3.md` §11).
        var me = from ?? C._pos;
        var up = me.Normalized();
        var cam = (ahead ?? C._cameraForward()).Clone();
        cam.Sub(up * cam.Dot(up));
        if (cam.Length2 < 1e-6)
        {
            cam.SetFrom(new BaseFrame(me, up).East);
        }
        cam.Normalize();
        var side = up.Cross(cam);
        side.Normalize();
        HammerAim a = default;
        string first = default;
        for (long k = 0; k < (search ? 8L : 1L); k++)
        {
            double ang = (k * System.Math.PI) / 4L;
            _aheadOverride = ((k == 0) && (!search)) ? (Vector3)(null) : (Vector3)((cam * System.Math.Cos(ang)) + (side * System.Math.Sin(ang)));
            var got = _aimPlanAhead(bp);
            // La prueba deja cada obra aparte: pegada a otra, el doble clic y la
            // copia las tomarían como una sola (§11).
            string near = (search && (got is not null) && (got.Why is null)) ? (string)(_nearOther(got)) : (string)(null);
            if ((got is not null) && (got.Why is null) && (near is null))
            {
                a = got;
                LastHeading = k;
                break;
            }
            if (near is not null)
            {
                first ??= near;
                SearchLog.Add($"rumbo +{k * 45}°: {near}");
                continue;
            }
            first ??= (got is { } t52_ ? t52_.Why : default(string)) ?? "Mira hacia tierra firme";
            (Vector3 At, DartList<(long Index, string Why)> Clashes, long D, BaseFrame Frame, long Loose, DartList<string> LooseWhat, double Ox, double Oz, PlanSeat Seat, long W, bool Wet)? fit = _fit;
            SearchLog.Add(($"rumbo +{k * 45}°: {((got is { } t53_ ? t53_.Why : default(string)) ?? "sin tierra")}" + $"{(((fit is not null) && fit.Value.Loose > 0) ? $"\n    {fit.Value.LooseWhat.Join("\n    ")}" : "")}"));
        }
        _aheadOverride = null;
        _meOverride = null;
        PlanTurn = turn;
        if (a is null)
        {
            return first;
        }
        var before = C._state.Scaffolds.Keys.ToSet();
        Plan = bp;
        _project(a);
        ScaffoldOfBlueprints sc = default;
        foreach (var e in C._state.Scaffolds.Entries)
        {
            if (!before.Contains(D.L(e.Key)))
            {
                sc = ((ScaffoldOfBlueprints)(object)e.Value);
            }
        }
        if (sc is null)
        {
            return "No se pudo proyectar";
        }
        TestBase = sc.Base;
        TestScaffold = sc.Id;
        if (build)
        {
            BuildAll(only: sc);
        }
        return null;
    }

    /// <summary>Construye la pendiente [index] del andamio de la obra de prueba.</summary>
    public void BuildIndex(long index)
    {
        var sc = C._state.Scaffolds.GetN(TestScaffold);
        (double H, string Type, double X, double Yaw, double Z)? p = (sc is { } t54_ ? t54_.Pending.Get(index) : default((double H, string Type, double X, double Yaw, double Z)?));
        if ((sc is null) || (p is null))
        {
            return;
        }
        (DartMap<long, DartMap<string, long>> Chests, DartMap<string, long> Inv)? pay = BuildState.PlanPayment(Pieces.Of(p.Value.Type).Cost, C.Inventory, C._state.ChestsOf(sc.Base));
        if (pay is null)
        {
            return;
        }
        C._request(new DartMap<string, object>
        {
            { "k", "construir" },
            { "b", sc.Base },
            { "a", DartList<long>.Of(new long[] { sc.Id, index }) },
            { "o", p.Value.Type },
            { "x", p.Value.X },
            { "z", p.Value.Z },
            { "h", p.Value.H },
            { "g", p.Value.Yaw },
            { "inv", pay.Value.Inv },
            { "cofres", D.Build(new DartMap<string, DartMap<string, long>>(), l55_ =>
            {
                foreach (var e in pay.Value.Chests.Entries)
                {
                    l55_[$"{D.L(e.Key)}"] = ((DartMap<string, long>)(object)e.Value);
                }
            }) },
        });
        C.Game.CameraKick(0.002, -0.012);
    }

    /// <summary>
    /// Si el plano de [a] cae a menos de [apart] u (de costado) de una pieza
    /// que ya está en su obra, cuál; si no, null.
    /// </summary>
    public string _nearOther(HammerAim a)
    {
        var b = a.Base;
        var plan = a.Plan;
        if ((b is null) || (plan is null))
        {
            return null;
        }
        foreach (var q in C._state.Pieces.Values)
        {
            if (q.Base != b.Id)
            {
                continue;
            }
            foreach ((double H, string Type, double X, double Yaw, double Z) p in plan)
            {
                double dx = p.X - q.X;
                double dz = p.Z - q.Z;
                if (dx * dx + dz * dz < Apart * Apart)
                {
                    return ($"Pegado a otra obra ({((Pieces.Of(q.Type) is { } t56_ ? t56_.Name : default(string)) ?? q.Type)} " + $"en x {D.ToStringAsFixed(q.X, 2L)} z {D.ToStringAsFixed(q.Z, 2L)})");
                }
            }
        }
        return null;
    }

    /// <summary>Ctrl + C (§9.3): primera esquina y luego la otra; guarda el plano.</summary>
    public bool CopyCorner()
    {
        var a = Aim;
        if ((!Live) || (a is null) || (a.Base is null))
        {
            return false;
        }
        var b = a.Base;
        double h = (a.Piece is { } t57_ ? ((double?)t57_.H) : default(double?)) ?? a.Place.H;
        var (i, j) = _cellOf(a);
        (long Base, double H, long I, long J)? first = _corner;
        if ((first is null) || (first.Value.Base != b.Id))
        {
            _corner = (Base: b.Id, H: h, I: i, J: j);
            C.Camp.Say("Ctrl+C en la otra esquina para guardar el plano");
            return true;
        }
        _corner = null;
        // La altura: todo lo que hay en la huella, apuntes donde apuntes.
        var all = _planPiecesOf(b.Id);
        (double Hi, double Lo, double Top)? hs = Blueprint.HeightsIn(all, first.Value.I, first.Value.J, i, j);
        long n = C.MyPlans.Length + 1;
        Blueprint bp = (hs is null) ? (Blueprint)(null) : (Blueprint)(Blueprint.Capture($"propio_{DartDateTime.Now().MillisecondsSinceEpoch}", $"Plano {n}", all, i0: first.Value.I, j0: first.Value.J, i1: i, j1: j, lo: hs.Value.Lo, hi: hs.Value.Hi, masks: D.Build(new DartList<long>(), l58_ =>
        {
            foreach (var p in C._state.PiecesOf(b.Id))
            {
                l58_.Add(p.Mask);
            }
        })));
        if (bp is null)
        {
            C.Camp.Say("No hay piezas en esa caja");
            return true;
        }
        C.AddPlan(bp);
        return true;
    }

    public void Release()
    {
        Painting = false;
        _drag = null;
        _dragSeed = null;
        _dragCount = 0L;
    }

    public bool _place(HammerAim a, bool quiet = false)
    {
        var b = a.Base;
        (DartMap<long, DartMap<string, long>> Chests, DartMap<string, long> Inv)? plan = BuildState.PlanPayment(Def.Cost, C.Inventory, (b is null) ? new DartList<(long, Inventory)>() : C._state.ChestsOf(b.Id));
        if (plan is null)
        {
            if (!quiet)
            {
                C.Camp.Say("Te faltan materiales");
            }
            return false;
        }
        _lastKey = a.Key;
        _paintT = PaintGap;
        PieceRecord replace = (b is null) ? (PieceRecord)(null) : (PieceRecord)(_pathAt(b.Id, a.Place));
        C._request(D.Build(new DartMap<string, object>(), l59_ =>
        {
            l59_["k"] = "construir";
            if ((b is { } t61_ ? ((long?)t61_.Id) : default(long?)) is { } t60_) l59_["b"] = t60_;
            if (b is null)
            {
                l59_["fb"] = D.Build(new DartMap<string, object>(), l62_ =>
                {
                    l62_["c"] = BuildStateLib.BuildVecJson(a.FoundAt);
                    l62_["u"] = BuildStateLib.BuildVecJson(a.FoundAt.Normalized());
                    if (Def.Id == Pieces.BalsaTroncos)
                    {
                        l62_["balsa"] = true;
                    }
                });
            }
            l59_["o"] = Def.Id;
            l59_["x"] = a.Place.X;
            l59_["z"] = a.Place.Z;
            l59_["h"] = a.Place.H;
            l59_["g"] = a.Place.Yaw;
            if (PillarDepth.Applies(Def.Id))
            {
                l59_["m"] = _depthMask(a.Place, _groundH(a.Frame, a.Place.X, a.Place.Z));
            }
            if (a.Place.Free)
            {
                l59_["l"] = true;
            }
            if (a.Tilt is not null)
            {
                l59_["n"] = DartList<double>.Of(new double[] { a.Tilt.Value.Item1, a.Tilt.Value.Item2 });
            }
            if ((replace is { } t64_ ? ((long?)t64_.Id) : default(long?)) is { } t63_) l59_["reemplaza"] = t63_;
            l59_["inv"] = plan.Value.Inv;
            l59_["cofres"] = D.Build(new DartMap<string, DartMap<string, long>>(), l65_ =>
            {
                foreach (var e in plan.Value.Chests.Entries)
                {
                    l65_[$"{D.L(e.Key)}"] = ((DartMap<string, long>)(object)e.Value);
                }
            });
        }));
        C.Game.CameraKick(0.002, -0.012);
        return true;
    }

    /// <summary>V: elegir o construir.</summary>
    public void ToggleSelect()
    {
        Selecting = !Selecting;
        Plan = null;
        C.Camp.Say(Selecting ? ("Seleccionar: clic elige, Ctrl+clic agrega, doble clic la obra " + "entera") : "Construir");
        C.Revision.Value++;
    }

    public bool _selectClick()
    {
        // Se decide al soltar: si se arrastró, es una caja; si no, un clic.
        var a = Aim;
        var b = (a is { } t66_ ? t66_.Base : default(BuildBase));
        var at = (a is { } t67_ ? t67_.Point : default(Vector3));
        if ((b is not null) && (at is not null))
        {
            (double H, double X, double Z) l = b.Frame.ToLocal(at);
            _dragFrom = (Base: b.Id, H: l.H, X: l.X, Z: l.Z);
            _dragTo = (H: l.H, X: l.X, Z: l.Z);
        }
        else
        {
            _dragFrom = null;
            _dragTo = null;
        }
        _pressPiece = (a is { } t68_ ? t68_.Piece : default(PieceRecord));
        return true;
    }

    /// <summary>Mientras se mantiene el clic eligiendo: la caja sigue a la mira.</summary>
    public void _dragFrame(BuildingView view)
    {
        (long Base, double H, double X, double Z)? from = _dragFrom;
        var a = Aim;
        string key = default;
        if ((from is not null) && (a is not null) && (a.Point is not null))
        {
            var b = C._state.Bases[from.Value.Base];
            if (b is not null)
            {
                (double H, double X, double Z) l = b.Frame.ToLocal(a.Point);
                _dragTo = (H: l.H, X: l.X, Z: l.Z);
                double dx = System.Math.Abs((l.X - from.Value.X));
                double dz = System.Math.Abs((l.Z - from.Value.Z));
                if (dx > 0.3 || dz > 0.3)
                {
                    key = $"{D.Round((l.X / 0.1))}:{D.Round((l.Z / 0.1))}";
                    if (key != _dragKey)
                    {
                        double lo = System.Math.Min(from.Value.H, l.H) - 0.3;
                        var box = PlanMeshes.SelectionBox(Vector3.Create(System.Math.Min(from.Value.X, l.X), lo, System.Math.Min(from.Value.Z, l.Z)), Vector3.Create(System.Math.Max(from.Value.X, l.X), lo + 3.5, System.Math.Max(from.Value.Z, l.Z)), bar: 0.03);
                        view.SetPlanMesh("caja-elegir", PlanMeshes.Moved(box, PlanMeshes.FrameMatrix(b.Frame)), look: PlanLook.CopyBox);
                    }
                }
            }
        }
        if ((key is null) && (_dragKey is not null))
        {
            view.SetPlanMesh("caja-elegir", null);
        }
        _dragKey = key;
    }

    /// <summary>Soltar el clic eligiendo: caja (si se arrastró) o clic.</summary>
    public void SelectRelease()
    {
        if (!Selecting)
        {
            return;
        }
        (long Base, double H, double X, double Z)? from = _dragFrom;
        (double H, double X, double Z)? to = _dragTo;
        var press = _pressPiece;
        _dragFrom = null;
        _dragTo = null;
        _pressPiece = null;
        if ((from is null) && (press is null))
        {
            _clickSelect(null);
            return;
        }
        if ((from is not null) && (to is not null) && (System.Math.Abs((to.Value.X - from.Value.X)) > 0.3 || System.Math.Abs((to.Value.Z - from.Value.Z)) > 0.3))
        {
            // Lo que cae en la caja (vista desde arriba, todos los niveles).
            var inBox = C._state.PiecesInBox(from.Value.Base, from.Value.X, from.Value.Z, to.Value.X, to.Value.Z);
            bool ctrl = HardwareKeyboard.Instance.IsControlPressed;
            bool same = Selected.IsEmpty || ((C._state.Pieces[D.L(Selected.First)] is { } t69_ ? ((long?)t69_.Base) : default(long?)) == from.Value.Base);
            _setSelection((ctrl && same) ? D.Build(new DartSet<long>(), l70_ =>
            {
                l70_.AddAll(Selected);
                l70_.AddAll(inBox);
            }) : inBox);
            C.Camp.Say($"{inBox.Length} piezas en la caja");
            return;
        }
        _clickSelect(press);
    }

    public void _clickSelect(PieceRecord p)
    {
        bool ctrl = HardwareKeyboard.Instance.IsControlPressed;
        if (p is null)
        {
            if ((!ctrl) && Selected.IsNotEmpty)
            {
                _setSelection(new DartSet<long>());
            }
            return;
        }
        // De una sola obra: lo de otra base empieza de nuevo.
        bool other = Selected.IsNotEmpty && ((C._state.Pieces[D.L(Selected.First)] is { } t72_ ? ((long?)t72_.Base) : default(long?)) != p.Base);
        double now = C._clock;
        bool twice = (_lastClickId == p.Id) && now - _lastClickAt < 0.4;
        _lastClickId = p.Id;
        _lastClickAt = now;
        if (twice)
        {
            var sup = C._state.SupportOf(p.Base);
            _setSelection((sup is { } t73_ ? t73_.Connected(p.Id) : default(DartSet<long>)) ?? DartSet<long>.Of(new long[] { p.Id }));
            _lastClickId = null;
        }
        else if (ctrl && (!other))
        {
            var next = D.Build(new DartSet<long>(), l74_ =>
            {
                l74_.AddAll(Selected);
            });
            if (!next.Remove(p.Id))
            {
                next.Add(p.Id);
            }
            _setSelection(next);
        }
        else
        {
            _setSelection(DartSet<long>.Of(new long[] { p.Id }));
        }
    }

    public void _setSelection(DartSet<long> ids)
    {
        var changed = D.Build(new DartSet<long>(), l75_ =>
        {
            l75_.AddAll(Selected);
            l75_.AddAll(ids);
        });
        var o76_ = Selected;
        o76_.Clear();
        o76_.AddAll(ids);
        C._refreshPieces(changed);
    }

    /// <summary>Esc: suelta la selección. true si había.</summary>
    public bool ClearSelection()
    {
        if (Selected.IsEmpty)
        {
            return false;
        }
        _setSelection(new DartSet<long>());
        return true;
    }

    public DartList<PieceRecord> _selectedPieces()
    {
        return D.Build(new DartList<PieceRecord>(), l77_ =>
        {
            foreach (long id in Selected)
            {
                if (C._state.Pieces[id] is { } t78_) l77_.Add(t78_);
            }
        });
    }

    public Blueprint _selectionPlan(string id, string name)
    {
        return Blueprint.FromPieces(id, name, D.Build(new DartList<((double H, string Type, double X, double Yaw, double Z), long)>(), l79_ =>
        {
            foreach (var p in _selectedPieces())
            {
                l79_.Add(((H: p.H, Type: p.Type, X: p.X, Yaw: p.Yaw, Z: p.Z), p.Mask));
            }
        }));
    }

    /// <summary>Ctrl+C con selección: el plano en la mano (y para Ctrl+V).</summary>
    public bool CopySelection()
    {
        var bp = _selectionPlan("copia", "Copia");
        if (bp is null)
        {
            return false;
        }
        Clipboard = bp;
        Plan = bp;
        PlanTurn = 0L;
        C.Camp.Say($"Copiaste {bp.Pieces.Length} piezas: clic proyecta, R gira");
        C.Revision.Value++;
        return true;
    }

    /// <summary>Ctrl+V: lo copiado, otra vez en la mano.</summary>
    public bool Paste()
    {
        var bp = Clipboard;
        if ((!Live) || (bp is null))
        {
            return false;
        }
        Plan = bp;
        C.Camp.Say("Pegar: clic proyecta, R gira, clic der. suelta");
        C.Revision.Value++;
        return true;
    }

    /// <summary>Ctrl+S: guarda la selección como plano propio.</summary>
    public bool SaveSelection()
    {
        var bp = _selectionPlan($"propio_{DartDateTime.Now().MillisecondsSinceEpoch}", $"Plano {C.MyPlans.Length + 1}");
        if (bp is null)
        {
            return false;
        }
        C.AddPlan(bp);
        return true;
    }

    /// <summary>M: copia, desarma lo elegido (devuelve todo) y deja el fantasma.</summary>
    public bool MoveSelection()
    {
        if (Selected.IsEmpty)
        {
            return false;
        }
        var bp = _selectionPlan("copia", "Copia");
        if (bp is null)
        {
            return false;
        }
        long left = _dismantleSelection();
        if (left > 0)
        {
            C.Camp.Say($"No se pudo mover: {left} piezas no se desarman");
            return true;
        }
        Clipboard = bp;
        Plan = bp;
        PlanTurn = 0L;
        C.Camp.Say($"Moviendo {bp.Pieces.Length} piezas: clic proyecta");
        C.Revision.Value++;
        return true;
    }

    /// <summary>Supr con selección: la desarma de arriba hacia abajo.</summary>
    public bool DeleteSelection()
    {
        if (Selected.IsEmpty)
        {
            return false;
        }
        long n = Selected.Length;
        long left = _dismantleSelection();
        C.Camp.Say((left == 0) ? $"Desarmaste {n} piezas" : $"Desarmaste {n - left}; {left} no se pueden quitar");
        return true;
    }

    /// <summary>
    /// Desarma lo elegido, de arriba hacia abajo y en varias vueltas (lo
    /// que sostiene a otra elegida sale después). Devuelve cuántas quedan.
    /// </summary>
    public long _dismantleSelection()
    {
        var todo = _selectedPieces();
        todo.Sort((PieceRecord a, PieceRecord b) => D.Compare(b.H, a.H));
        for (long pass = 0; pass < 6 && todo.IsNotEmpty; pass++)
        {
            DartList<PieceRecord> next = new DartList<PieceRecord>();
            foreach (var p in todo)
            {
                var why = (C._state.DismantleGuard is { } t81_ ? t81_(p) : default(string)) ?? ((!((C._state.Chests[p.Id] is { } t80_ ? ((bool?)t80_.IsEmpty) : default(bool?)) ?? true)) ? "cofre" : C._state.RemovalProblem(p.Id));
                if (why is not null)
                {
                    next.Add(p);
                    continue;
                }
                C._request(new DartMap<string, object> { { "k", "desarmar" }, { "i", p.Id } });
                if (C._state.Pieces.ContainsKey(p.Id))
                {
                    next.Add(p);
                }
            }
            if (next.Length == todo.Length)
            {
                break;
            }
            todo = next;
        }
        var gone = D.Build(new DartSet<long>(), l83_ =>
        {
            foreach (long id in Selected)
            {
                if (!C._state.Pieces.ContainsKey(id))
                {
                    l83_.Add(id);
                }
            }
        });
        _setSelection(D.Also(D.Build(new DartSet<long>(), l85_ =>
        {
            l85_.AddAll(Selected);
        }), o84_ => { o84_.RemoveAll(gone); }));
        return Selected.Length;
    }

    /// <summary>El contorno de lo elegido (cajas, como las del plano).</summary>
    public void _showSelection(BuildingView view)
    {
        Selected.RemoveWhere((long id) => !C._state.Pieces.ContainsKey(id));
        var key = ($"{Selected.Length}:{C._state.Revision}:" + $"{(Selected.IsEmpty ? 0L : Selected.Reduce((long a, long b) => a ^ (b * 31)))}");
        if (key == _selKey)
        {
            return;
        }
        _selKey = key;
        DartList<MeshArraysOfMeshArrays> parts = new DartList<MeshArraysOfMeshArrays>();
        foreach (var p in _selectedPieces().Take(300L))
        {
            var b = C._state.Bases[p.Base];
            if (b is null)
            {
                continue;
            }
            (Vector3, Vector3) box = PieceRecords.AimBox(p.Def);
            parts.Add(PlanMeshes.Moved(PlanMeshes.SelectionBox(box.Item1, box.Item2), PieceRecords.Matrix(b, p)));
        }
        view.SetPlanMesh("seleccion", parts.IsEmpty ? (MeshArraysOfMeshArrays)(null) : (MeshArraysOfMeshArrays)(PlanMeshes.Join(parts)), look: PlanLook.CopyBox);
    }

    /// <summary>
    /// X (o clic medio): abre o cierra el cuadro de la pared que se mira;
    /// con [glass] (Mayús), le pone o le quita el vidrio a un hueco.
    /// </summary>
    public bool Hole(bool glass = false, bool middle = false)
    {
        if (!Live)
        {
            return false;
        }
        var a = Aim;
        if (a is null)
        {
            return false;
        }
        _middleHeld = middle;
        _holePaint = null;
        _holeLast = null;
        return _holeAt(a, glass: glass);
    }

    /// <summary>La caja del cuadro de la pared que X abriría (§5 v3).</summary>
    public void _showHoleCell(BuildingView view, HammerAim a)
    {
        var p = (a is { } t86_ ? t86_.Piece : default(PieceRecord));
        var at = (a is { } t87_ ? t87_.Hit : default(Vector3));
        var b = (a is { } t88_ ? t88_.Base : default(BuildBase));
        string key = default;
        MeshArraysOfMeshArrays mesh = default;
        if ((p is not null) && (at is not null) && (b is not null) && WallHoles.CanHole(p.Type))
        {
            var f = b.Frame;
            var d = at - f.ToWorld(p.X, p.Z, p.H);
            double s = p.Def.Scale;
            (long, long)? cell = WallHoles.CellAt(p.Type, d.Dot(f.Direction(p.Yaw)) / s, d.Dot(f.Up) / s);
            if (cell is not null)
            {
                key = $"{p.Id}:{p.Mask}:{cell.Value.Item1}:{cell.Value.Item2}";
                if (key != _holeCellKey)
                {
                    const double cw = 0.1;
                    const double ch = 0.105;
                    double x0 = (((-BaseRules.ModelCell) / 2L) + cell.Value.Item2 * cw) * s;
                    double y0 = cell.Value.Item1 * ch * s;
                    mesh = PlanMeshes.Moved(PlanMeshes.SelectionBox(Vector3.Create(x0, y0, (-0.04) * s), Vector3.Create(x0 + cw * s, y0 + ch * s, 0.04 * s), bar: 0.008, minHeight: 0.0, pad: 0.004), PieceRecords.Matrix(b, p));
                }
            }
        }
        if (key == _holeCellKey)
        {
            return;
        }
        _holeCellKey = key;
        view.SetPlanMesh("cuadro-hueco", mesh, look: PlanLook.CopyBox);
    }

    /// <summary>Soltar el clic medio.</summary>
    public void HoleRelease()
    {
        _middleHeld = false;
    }

    public bool _holeAt(HammerAim a, bool glass = false, bool paint = false)
    {
        var p = a.Piece;
        var at = a.Hit;
        var b = a.Base;
        if ((p is null) || (at is null) || (b is null))
        {
            return false;
        }
        if (!WallHoles.CanHole(p.Type))
        {
            if (!paint)
            {
                C.Camp.Say("Esa pieza no se abre: prueba en una pared");
            }
            return !paint;
        }
        var f = b.Frame;
        var foot = f.ToWorld(p.X, p.Z, p.H);
        var d = at - foot;
        double s = p.Def.Scale;
        (long, long)? cell = WallHoles.CellAt(p.Type, d.Dot(f.Direction(p.Yaw)) / s, d.Dot(f.Up) / s);
        if (cell is null)
        {
            return !paint;
        }
        var (row, col) = cell.Value;
        var key = $"{p.Id}:{row}:{col}";
        if (paint && (key == _holeLast))
        {
            return true;
        }
        _holeLast = key;
        long bit = WallHoles.Bit(row, col);
        bool isOpen = (WallHoles.Holes(p.Mask) & bit) != 0;
        long to = default;
        if (glass)
        {
            if (!isOpen)
            {
                C.Camp.Say("Abre el hueco primero (X)");
                return true;
            }
            to = p.Mask ^ (D.Shl(bit, 16));
        }
        else
        {
            bool open = paint ? _holePaint.Value : !isOpen;
            if (!paint)
            {
                _holePaint = open;
            }
            if (open == isOpen)
            {
                return true;
            }
            // Cerrar quita también el vidrio.
            to = open ? p.Mask | bit : (p.Mask & (~bit)) & (~(D.Shl(bit, 16)));
        }
        var why = WallHoles.Why(p.Type, to);
        if (why is not null)
        {
            if (!paint)
            {
                C.Camp.Say(why);
            }
            return true;
        }
        var cost = WallHoles.Cost(p.Type, p.Mask, to);
        (DartMap<long, DartMap<string, long>> Chests, DartMap<string, long> Inv)? pay = BuildState.PlanPayment(cost, C.Inventory, C._state.ChestsOf(b.Id));
        if (pay is null)
        {
            if (!paint)
            {
                C.Camp.Say(glass ? "Te falta vidrio" : "Te faltan materiales");
            }
            return true;
        }
        C._request(new DartMap<string, object>
        {
            { "k", "hueco" },
            { "p", p.Id },
            { "m", to },
            { "inv", pay.Value.Inv },
            { "cofres", D.Build(new DartMap<string, DartMap<string, long>>(), l89_ =>
            {
                foreach (var e in pay.Value.Chests.Entries)
                {
                    l89_[$"{D.L(e.Key)}"] = ((DartMap<string, long>)(object)e.Value);
                }
            }) },
        });
        return true;
    }

    /// <summary>Clic derecho: desarma lo apuntado.</summary>
    public bool Secondary()
    {
        if (!Live)
        {
            return false;
        }
        if (_corner is not null)
        {
            _corner = null;
            C.Camp.Say("Esquina cancelada");
            return true;
        }
        if (Plan is not null)
        {
            Plan = null;
            C.Revision.Value++;
            return true;
        }
        // Sobre un andamio, solo esa pendiente (Supr quita el entero, §9.2).
        (long Index, (double H, string Type, double X, double Yaw, double Z) Piece, ScaffoldOfBlueprints Scaffold)? pd = (Aim is { } t90_ ? t90_.Pending : default((long Index, (double H, string Type, double X, double Yaw, double Z) Piece, ScaffoldOfBlueprints Scaffold)?));
        if (pd is not null)
        {
            C._request(new DartMap<string, object>
            {
                { "k", "quitar_pendiente" },
                { "i", pd.Value.Scaffold.Id },
                { "x", pd.Value.Index },
            });
            return true;
        }
        var p = (Aim is { } t91_ ? t91_.Piece : default(PieceRecord));
        if (p is null)
        {
            return ((bool)(object)C.Active.Value);
        }
        var guard = (C._state.DismantleGuard is { } t92_ ? t92_(p) : default(string));
        if (guard is not null)
        {
            C.Camp.Say(guard);
            return true;
        }
        if (!((C._state.Chests[p.Id] is { } t93_ ? ((bool?)t93_.IsEmpty) : default(bool?)) ?? true))
        {
            C.Camp.Say("Vacía el cofre primero");
            return true;
        }
        if (C._state.ChestHasAbove(p.Id))
        {
            C.Camp.Say("Saca primero el cofre de arriba");
            return true;
        }
        // Lo que sostiene a otras no se quita (`construccion_v3.md` §4).
        var holds = C._state.RemovalProblem(p.Id);
        if (holds is not null)
        {
            C.Camp.Say(holds);
            return true;
        }
        C._request(new DartMap<string, object> { { "k", "desarmar" }, { "i", p.Id } });
        return true;
    }

    /// <summary>Supr: quita entero el andamio que se mira (§9.2).</summary>
    public bool RemoveScaffold()
    {
        (long Index, (double H, string Type, double X, double Yaw, double Z) Piece, ScaffoldOfBlueprints Scaffold)? pd = (Aim is { } t94_ ? t94_.Pending : default((long Index, (double H, string Type, double X, double Yaw, double Z) Piece, ScaffoldOfBlueprints Scaffold)?));
        if ((!Live) || (pd is null))
        {
            return false;
        }
        C._request(new DartMap<string, object> { { "k", "quitar_andamio" }, { "i", pd.Value.Scaffold.Id } });
        C.Camp.Say($"Quitaste el andamio de {pd.Value.Scaffold.Name}");
        return true;
    }

    /// <summary>F: copia la pieza apuntada (tipo y giro).</summary>
    public bool Pick()
    {
        var p = (Aim is { } t95_ ? t95_.Piece : default(PieceRecord));
        if ((!Live) || (p is null))
        {
            return false;
        }
        Plan = null;
        C.Selected.Value = Pieces.IndexOf(p.Type);
        Rotate = p.Yaw;
        Grid = !p.Free;
        C.Revision.Value++;
        return true;
    }

    public void ToggleGrid()
    {
        Grid = !Grid;
        C.Camp.Say(Grid ? "Grilla: las piezas encajan" : "Libre: donde apuntas");
        C.Revision.Value++;
    }

    public void Turn(long dir)
    {
        if (Plan is not null)
        {
            PlanTurn = D.Mod((PlanTurn + dir), 4);
            return;
        }
        Rotate += dir * ((Grid || (Def.Snap == Snap.Edge)) ? Def.YawStep : BuildGrid.FreeYawStep);
    }
}
public static partial class BuildingControllerLib
{

    /// <summary>
    /// El martillo en la mano: mango a lo largo de −Y (como el pico) y una
    /// cabeza de piedra atada.
    /// </summary>
    public static MeshArrays _hammerMesh()
    {
        var m = new MeshArrays();
        void box(Vector3 lo, Vector3 hi, Vector3 c)
        {
            Vector3 p(long x, long y, long z)
            {
                return Vector3.Create((x == 0) ? lo.X : hi.X, (y == 0) ? lo.Y : hi.Y, (z == 0) ? lo.Z : hi.Z);
            }
            void quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 dd, Vector3 col)
            {
                m.Tri(a, b, cc, col, col, col);
                m.Tri(a, cc, dd, col, col, col);
            }
            quad(p(0L, 1L, 0L), p(0L, 1L, 1L), p(1L, 1L, 1L), p(1L, 1L, 0L), c);
            quad(p(0L, 0L, 0L), p(1L, 0L, 0L), p(1L, 0L, 1L), p(0L, 0L, 1L), c * 0.7);
            quad(p(0L, 0L, 1L), p(1L, 0L, 1L), p(1L, 1L, 1L), p(0L, 1L, 1L), c * 0.9);
            quad(p(0L, 0L, 0L), p(0L, 1L, 0L), p(1L, 1L, 0L), p(1L, 0L, 0L), c * 0.9);
            quad(p(1L, 0L, 0L), p(1L, 1L, 0L), p(1L, 1L, 1L), p(1L, 0L, 1L), c * 0.85);
            quad(p(0L, 0L, 0L), p(0L, 0L, 1L), p(0L, 1L, 1L), p(0L, 1L, 0L), c * 0.85);
        }
        box(Vector3.Create(-0.004, -0.08, -0.004), Vector3.Create(0.004, 0.01, 0.004), Vector3.Create(0.5, 0.34, 0.2));
        box(Vector3.Create(-0.022, -0.096, -0.01), Vector3.Create(0.022, -0.074, 0.01), Vector3.Create(0.55, 0.54, 0.5));
        box(Vector3.Create(-0.008, -0.078, -0.011), Vector3.Create(0.008, -0.07, 0.011), Vector3.Create(0.75, 0.62, 0.38));
        return m;
    }
}
