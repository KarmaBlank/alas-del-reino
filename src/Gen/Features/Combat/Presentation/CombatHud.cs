// Traducido de features/combat/presentation/combat_hud.dart.
#nullable disable
namespace Worldloom.Features.Combat.Presentation;


/// <summary>Una criatura en el HUD (`combate.md` v2).</summary>
public partial class CombatUnit
{
    public readonly string Name;
    public readonly string Statuses;
    /// <summary>El último daño que le hiciste (en el último segundo), 0 si nada.</summary>
    public readonly long Hit;
    /// <summary>Aguante y postura, 0–1 (redondeados para no reconstruir de más).</summary>
    public readonly double Hp;
    /// <summary>Aguante y postura, 0–1 (redondeados para no reconstruir de más).</summary>
    public readonly double Posture;
    public readonly long Level;
    public readonly bool Broken;
    public readonly bool Staggered;
    public readonly bool Tired;
    /// <summary>Te está preparando un golpe a ti.</summary>
    public readonly bool OnMe;

    public CombatUnit(string name, double hp, double posture, long level, bool broken = false, bool staggered = false, bool tired = false, bool onMe = false, string statuses = "", long hit = 0)
    {
        this.Name = name;
        this.Hp = hp;
        this.Posture = posture;
        this.Level = level;
        this.Broken = broken;
        this.Staggered = staggered;
        this.Tired = tired;
        this.OnMe = onMe;
        this.Statuses = statuses;
        this.Hit = hit;
    }

    public override bool Equals(object other)
    {
        return (other is CombatUnit) && (((CombatUnit)other).Name == Name) && (((CombatUnit)other).Hp == Hp) && (((CombatUnit)other).Posture == Posture) && (((CombatUnit)other).Level == Level) && (((CombatUnit)other).Broken == Broken) && (((CombatUnit)other).Staggered == Staggered) && (((CombatUnit)other).Tired == Tired) && (((CombatUnit)other).OnMe == OnMe) && (((CombatUnit)other).Statuses == Statuses) && (((CombatUnit)other).Hit == Hit);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Name, Hp, Posture, Level, Broken, Staggered, Tired, OnMe, Statuses, Hit));
    }

    public static bool operator ==(CombatUnit a, CombatUnit b) => D.Eq(a, b);
    public static bool operator !=(CombatUnit a, CombatUnit b) => !D.Eq(a, b);
}

/// <summary>
/// Lo que muestra el HUD del combate. Non-null en una pelea, tensando el
/// arco, cargando un fuerte o con la estamina sin llenar.
/// </summary>
public partial class CombatView
{
    public readonly bool InFight;
    /// <summary>Montado en pelea: qué hace cada tecla y su recarga (§9.1).</summary>
    public readonly DartList<(string Key, string Label, double Ready)> Mount;
    /// <summary>Tu vida (0–1, §18.1).</summary>
    public readonly double Hp;
    public readonly DartList<CombatUnit> Wild;
    public readonly CombatUnit Mine;
    /// <summary>Carga de la habilidad de tu criatura (1 = lista para Q).</summary>
    public readonly double Charge;
    /// <summary>Tu estamina (§4.1), la tensión del arco y la carga del fuerte (0–1).</summary>
    public readonly double Stamina;
    /// <summary>Tu estamina (§4.1), la tensión del arco y la carga del fuerte (0–1).</summary>
    public readonly double Draw;
    /// <summary>Tu estamina (§4.1), la tensión del arco y la carga del fuerte (0–1).</summary>
    public readonly double Heavy;
    /// <summary>Sin estamina: no atacas ni esquivas hasta que vuelva.</summary>
    public readonly bool Exhausted;
    /// <summary>Flechas que llevas, con el arco en la mano (−1 sin arco, §17.3).</summary>
    public readonly long Arrows;
    /// <summary>Cuál es, si no es la normal (`combate_v3.md` §4).</summary>
    public readonly string ArrowName;
    public readonly string Hint;
    /// <summary>Qué hace tu criatura, y si miras a una para mandarla (§7.3).</summary>
    public readonly PalDuty Duty;
    public readonly bool Aiming;
    public readonly DartList<string> Log;
    /// <summary>Tu maná (0–1; −1 no se muestra, §17.5).</summary>
    public readonly double Mana;
    /// <summary>
    /// El hechizo elegido con su costo ('' sin bastón ni varita) y si
    /// alcanza el maná (si no, gris).
    /// </summary>
    public readonly string Spell;
    public readonly bool SpellReady;

    public CombatView(bool inFight = false, DartList<CombatUnit> wild = null, CombatUnit mine = null, double charge = 0.0, double stamina = 1.0, bool exhausted = false, long arrows = -1, double draw = 0.0, double heavy = 0.0, string hint = "", PalDuty duty = PalDuty.Alone, bool aiming = false, DartList<string> log = null, double mana = -1.0, string spell = "", bool spellReady = true, double hp = 1.0, DartList<(string Key, string Label, double Ready)> mount = null, string arrowName = "")
    {
        this.ArrowName = arrowName;
        wild ??= new DartList<CombatUnit>();
        log ??= new DartList<string>();
        mount ??= new DartList<(string Key, string Label, double Ready)>();
        this.InFight = inFight;
        this.Wild = wild;
        this.Mine = mine;
        this.Charge = charge;
        this.Stamina = stamina;
        this.Exhausted = exhausted;
        this.Arrows = arrows;
        this.Draw = draw;
        this.Heavy = heavy;
        this.Hint = hint;
        this.Duty = duty;
        this.Aiming = aiming;
        this.Log = log;
        this.Mana = mana;
        this.Spell = spell;
        this.SpellReady = spellReady;
        this.Hp = hp;
        this.Mount = mount;
    }

    public override bool Equals(object other)
    {
        return (other is CombatView) && (((CombatView)other).InFight == InFight) && (D.Eq(((CombatView)other).Mine, Mine)) && (((CombatView)other).Charge == Charge) && (((CombatView)other).Stamina == Stamina) && (((CombatView)other).Exhausted == Exhausted) && (((CombatView)other).Arrows == Arrows) && (((CombatView)other).ArrowName == ArrowName) && (((CombatView)other).Draw == Draw) && (((CombatView)other).Heavy == Heavy) && (((CombatView)other).Hint == Hint) && (((CombatView)other).Duty == Duty) && (((CombatView)other).Aiming == Aiming) && (((CombatView)other).Mana == Mana) && (((CombatView)other).Hp == Hp) && (((CombatView)other).Spell == Spell) && (((CombatView)other).SpellReady == SpellReady) && _same<CombatUnit>(((CombatView)other).Wild, Wild) && _same<(string Key, string Label, double Ready)>(((CombatView)other).Mount, Mount) && _same<string>(((CombatView)other).Log, Log);
    }

    public static bool _same<T>(DartList<T> a, DartList<T> b)
    {
        if (a.Length != b.Length)
        {
            return false;
        }
        for (long i = 0; i < a.Length; i++)
        {
            if (!D.Eq(a[i], b[i]))
            {
                return false;
            }
        }
        return true;
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(InFight, Charge, Stamina, Exhausted, Arrows, Draw, Heavy, Hint, Mana, Spell, SpellReady, Hp));
    }

    public static bool operator ==(CombatView a, CombatView b) => D.Eq(a, b);
    public static bool operator !=(CombatView a, CombatView b) => !D.Eq(a, b);
}

/// <summary>Las 3 casillas (§6): armadura, mano y complemento.</summary>
public partial class GearView
{
    public readonly string Armor;
    public readonly string Hand;
    public readonly string Trinket;

    public GearView(string armor = null, string hand = null, string trinket = null)
    {
        this.Armor = armor;
        this.Hand = hand;
        this.Trinket = trinket;
    }

    public override bool Equals(object other)
    {
        return (other is GearView) && (((GearView)other).Armor == Armor) && (((GearView)other).Hand == Hand) && (((GearView)other).Trinket == Trinket);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Armor, Hand, Trinket));
    }

    public static bool operator ==(GearView a, GearView b) => D.Eq(a, b);
    public static bool operator !=(GearView a, GearView b) => !D.Eq(a, b);
}

/// <summary>Arriba al centro: las salvajes de la pelea (aguante y postura).</summary>
public partial class CombatTimelineView : StatelessWidget
{
    public readonly ValueNotifier<CombatView> View;

    public CombatTimelineView(ValueNotifier<CombatView> view, Key key = null) : base(key: key)
    {
        this.View = view;
    }

    public override Widget Build(BuildContext context)
    {
        return new CombatHudSwitch(View, (CombatView v, double k) =>
        {
            // Una barra discreta, sin tarjeta (§18.1): la que te ataca o a la que
            // le pegaste; si no, la primera en pie.
            if ((!v.InFight) || v.Wild.IsEmpty)
            {
                return new SizedBox(default(SizedBox.CtorShrink));
            }
            var up = v.Wild.Where((CombatUnit w) => !w.Tired).ToList();
            if (up.IsEmpty)
            {
                return new SizedBox(default(SizedBox.CtorShrink));
            }
            var u = up.FirstWhere((CombatUnit w) => w.OnMe || w.Hit > 0, orElse: () => ((CombatUnit)(object)up.First));
            return new SizedBox(width: 220L * k, child: new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
            {
                new Text(u.Broken ? $"{u.Name} · Quebrada" : u.Name, style: UiText.Detail(k, color: Colors.White70).CopyWith(shadows: DartList<Shadow>.Unmodifiable(new Shadow[] { new Shadow(blurRadius: 3.0, color: Colors.Black54) }))),
                new SizedBox(height: 2L * k),
                CombatHudLib._bar(u.Hp, new Color(0xFFD9534FL), k, height: 4.0),
                new SizedBox(height: 2L * k),
                CombatHudLib._bar(u.Posture, u.Broken ? UiColors.Ember : Colors.White70, k, height: 2.0),
            })));
        });
    }
}

/// <summary>Abajo al centro: tu criatura y su carga (Q), el arco y el fuerte. Cambia como mucho 10 veces por segundo.</summary>
public partial class CombatBottomView : StatelessWidget
{
    public readonly ValueNotifier<CombatView> View;

    public CombatBottomView(ValueNotifier<CombatView> view, Key key = null) : base(key: key)
    {
        this.View = view;
    }

    public override Widget Build(BuildContext context)
    {
        return new CombatHudSwitch(View, CombatHudLib._bottom);
    }
}

/// <summary>
/// Montado en pelea (§9.2): a la derecha, el aguante de la montura (con
/// aviso cuando se cansa) y una fila por tecla con su nombre entero y su
/// recarga. Cada tecla sale una vez.
/// </summary>
public partial class CombatMountView : StatelessWidget
{
    public readonly ValueNotifier<CombatView> View;
    /// <summary>Espacio debajo del panel cuando se ve (en una columna con más cosas).</summary>
    public readonly double Gap;

    public CombatMountView(ValueNotifier<CombatView> view, Key key = null, double gap = 0.0) : base(key: key)
    {
        this.View = view;
        this.Gap = gap;
    }

    public override Widget Build(BuildContext context)
    {
        return new CombatHudSwitch(View, (CombatView v, double k) =>
        {
            var panel = CombatHudLib._mountPanel(v, k);
            if (Gap <= 0L || (panel is SizedBox))
            {
                return panel;
            }
            return new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: Gap * k), child: panel);
        });
    }
}

/// <summary>A la izquierda: lo último que pasó.</summary>
public partial class CombatLogView : StatelessWidget
{
    public readonly ValueNotifier<CombatView> View;

    public CombatLogView(ValueNotifier<CombatView> view, Key key = null) : base(key: key)
    {
        this.View = view;
    }

    public override Widget Build(BuildContext context)
    {
        return new CombatHudSwitch(View, (CombatView v, double k) => v.Log.IsEmpty ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new UiCard(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l1_ =>
        {
            foreach (var l in v.Log)
            {
                l1_.Add(new Text(l, style: UiText.Detail(k)));
            }
        })))));
    }
}

/// <summary>Abajo a la izquierda: las 3 casillas de equipo, chicas (§6).</summary>
public partial class GearSlotsView : StatelessWidget
{
    public readonly ValueNotifier<GearView> Gear;

    public GearSlotsView(ValueNotifier<GearView> gear, Key key = null) : base(key: key)
    {
        this.Gear = gear;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new ValueListenableBuilder<GearView>(valueListenable: Gear, builder: (BuildContext context2, GearView g, Widget _1) => new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            _slot(g.Armor, "Armadura", k, HudIcon.Armadura),
            new SizedBox(width: 4L * k),
            _slot(g.Hand, "Mano", k),
            new SizedBox(width: 4L * k),
            _slot(g.Trinket, "Complemento", k, HudIcon.Complemento),
        })));
    }

    /// <summary>
    /// Vacía y llena se distinguen de un vistazo (`iconografia.md` §4.1):
    /// - vacía: sin papel, solo un borde tenue, y su ícono (sin ícono, la
    ///   inicial) al 30 %;
    /// - llena: papel sólido, el objeto a color, borde de tinta y un punto
    ///   de oro arriba a la derecha.
    /// </summary>
    public static Widget _slot(string id, string label, double k, HudIcon icon = null)
    {
        bool full = id is not null;
        return new Tooltip(message: full ? label : $"{label}: vacío. Equípalo en la mochila (Tab)", child: new SizedBox(width: 32L * k, height: 32L * k, child: new Stack(children: D.Build(new DartList<Widget>(), l2_ =>
        {
            l2_.Add(new Positioned(default(Positioned.CtorFill), child: new DecoratedBox(decoration: new BoxDecoration(color: full ? (Color)(UiColors.PaperSolid) : (Color)(null), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 6L * k), border: Border.All(color: full ? UiColors.InkSoft : UiColors.InkFaint, width: (full ? 1.2 : 0.8) * k)), child: new Center(child: full ? (Widget)(new ItemIcon(id, size: 28L * k)) : (Widget)(new Opacity(opacity: 0.3, child: (icon is not null) ? (StatelessWidget)(new HudIconView(icon, size: 22L * k, mono: true)) : (StatelessWidget)(new Text(DartString.At(label, 0L), style: UiText.Detail(k)))))))));
            if (full)
            {
                l2_.Add(new Positioned(top: 2.5 * k, right: 2.5 * k, child: new Container(width: 6L * k, height: 6L * k, decoration: new BoxDecoration(color: UiColors.Gold, shape: BoxShape.Circle, border: Border.All(color: UiColors.GoldInk, width: 0.6 * k)))));
            }
        }))));
    }
}

/// <summary>
/// Bajo la mira: tu estamina (§4.1), fina y verde; parpadea roja si
/// estás agotado. Encima, el destello blanco del parry (§4.4). Ocupa la
/// pantalla y no toma el mouse.
/// </summary>
public partial class CombatCrossView : StatefulWidget
{
    public readonly ValueNotifier<CombatView> View;
    public readonly ValueNotifier<long> Flash;
    /// <summary>Cada golpe recibido (§18.4) y de dónde vino (radianes, NaN sin dato).</summary>
    public readonly ValueNotifier<long> Hurt;
    public readonly System.Func<double> HurtAngle;
    /// <summary>La tensión del arco (−1 sin arco): la mira que se cierra (§17.3).</summary>
    public readonly ValueNotifier<double> Aim;
    /// <summary>
    /// Cada acierto de flecha: el hit-marker; [hitMarkFull] lo pinta
    /// dorado.
    /// </summary>
    public readonly ValueNotifier<long> HitMark;
    public readonly System.Func<bool> HitMarkFull;

    /// <summary>Con un menú delante: ni mira, ni flechas, ni resistencia (`combate.md` §17.3).</summary>
    public readonly System.Func<bool> Covered;

    public CombatCrossView(ValueNotifier<CombatView> view, ValueNotifier<long> flash, Key key = null, ValueNotifier<double> aim = null, ValueNotifier<long> hitMark = null, System.Func<bool> hitMarkFull = null, ValueNotifier<long> hurt = null, System.Func<double> hurtAngle = null, System.Func<bool> covered = null) : base(key: key)
    {
        this.Covered = covered;
        this.View = view;
        this.Flash = flash;
        this.Aim = aim;
        this.HitMark = hitMark;
        this.HitMarkFull = hitMarkFull;
        this.Hurt = hurt;
        this.HurtAngle = hurtAngle;
    }

    public override State<CombatCrossView> CreateState()
    {
        return new CombatCrossViewState();
    }
}

public partial class CombatCrossViewState : TickerState<CombatCrossView>
{
    private AnimationController _flashLate;
    private bool _flashLateSet;
    public AnimationController _flash
    {
        get
        {
            if (!_flashLateSet) { _flashLate = new AnimationController(vsync: this, duration: new DartDuration(milliseconds: 150L), value: 1.0); _flashLateSet = true; }
            return _flashLate;
        }
        set { _flashLate = value; _flashLateSet = true; }
    }
    private AnimationController _markLate;
    private bool _markLateSet;
    public AnimationController _mark
    {
        get
        {
            if (!_markLateSet) { _markLate = new AnimationController(vsync: this, duration: new DartDuration(milliseconds: 250L), value: 1.0); _markLateSet = true; }
            return _markLate;
        }
        set { _markLate = value; _markLateSet = true; }
    }
    private AnimationController _hurtLate;
    private bool _hurtLateSet;
    public AnimationController _hurt
    {
        get
        {
            if (!_hurtLateSet) { _hurtLate = new AnimationController(vsync: this, duration: new DartDuration(milliseconds: 350L), value: 1.0); _hurtLateSet = true; }
            return _hurtLate;
        }
        set { _hurtLate = value; _hurtLateSet = true; }
    }
    public double _hurtAngle = DartDouble.Nan;
    public Ticker _watch;
    public bool _covered = false;

    public override void InitState()
    {
        base.InitState();
        ((CombatCrossView)(object)Widget).Flash.AddListener(_onFlash);
        if (((CombatCrossView)(object)Widget).HitMark is { } t3_) t3_.AddListener(_onMark);
        _watch = CreateTicker((DartDuration _1) =>
        {
            bool c = (((CombatCrossView)(object)Widget).Covered is { } f) && f();
            if (c != _covered)
            {
                SetState(() => { _covered = c; });
            }
        });
        _watch.Start();
        if (((CombatCrossView)(object)Widget).Hurt is { } t4_) t4_.AddListener(_onHurt);
    }

    public void _onHurt()
    {
        _hurtAngle = (((CombatCrossView)(object)Widget).HurtAngle is { } t5_ ? t5_() : default(double?)) ?? DartDouble.Nan;
        _hurt.Forward(from: 0.0);
    }

    public override void Dispose()
    {
        ((CombatCrossView)(object)Widget).Flash.RemoveListener(_onFlash);
        if (((CombatCrossView)(object)Widget).HitMark is { } t6_) t6_.RemoveListener(_onMark);
        if (((CombatCrossView)(object)Widget).Hurt is { } t7_) t7_.RemoveListener(_onHurt);
        _watch.Dispose();
        _hurt.Dispose();
        _flash.Dispose();
        _mark.Dispose();
        base.Dispose();
    }

    public void _onFlash()
    {
        _flash.Forward(from: 0.0);
    }

    public void _onMark()
    {
        _mark.Forward(from: 0.0);
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new IgnorePointer(child: new Stack(children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l8_ =>
        {
            if (!_covered)
            {
                l8_.Add(new Center(child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), right: 190L * k, top: 6L * k), child: new ValueListenableBuilder<CombatView>(valueListenable: ((CombatCrossView)(object)Widget).View, builder: (BuildContext context2, CombatView v, global::Worldloom.Interfaz.Widget _1) => DartString.IsEmpty(((v is { } t9_ ? t9_.Spell : default(string)) ?? "")) ? (global::Worldloom.Interfaz.Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (global::Worldloom.Interfaz.Widget)(new Text($"✦ {v.Spell}", style: UiText.Detail(k, color: v.SpellReady ? new Color(0xFFBFE0FFL) : Colors.White38).CopyWith(fontWeight: FontWeight.W700)))))));
                if (((CombatCrossView)(object)Widget).Aim is var s10_ && s10_ is { } t11_ && t11_ is var aim)
                {
                    l8_.Add(new Center(child: new ValueListenableBuilder<double>(valueListenable: aim, builder: (BuildContext context2, double d, global::Worldloom.Interfaz.Widget _1) => (d < 0L) ? (SingleChildRenderObjectWidget)(new SizedBox(default(SizedBox.CtorShrink))) : (SingleChildRenderObjectWidget)(new CustomPaint(size: new Size(default(Size.CtorSquare), 64L * k), painter: new AimPainter(d, k))))));
                }
                if (((CombatCrossView)(object)Widget).HitMark is not null)
                {
                    l8_.Add(new Center(child: new AnimatedBuilder(animation: _mark, builder: (BuildContext context2, global::Worldloom.Interfaz.Widget _1) => (_mark.Value >= 1L) ? (SingleChildRenderObjectWidget)(new SizedBox(default(SizedBox.CtorShrink))) : (SingleChildRenderObjectWidget)(new CustomPaint(size: new Size(default(Size.CtorSquare), 30L * k), painter: new HitMarkPainter(1L - _mark.Value, ((((CombatCrossView)(object)Widget).HitMarkFull is { } t12_ ? t12_() : default(bool?)) ?? false) ? UiColors.Gold : Colors.White, k))))));
                }
                l8_.Add(new Center(child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), left: 120L * k, top: 6L * k), child: new ValueListenableBuilder<CombatView>(valueListenable: ((CombatCrossView)(object)Widget).View, builder: (BuildContext context2, CombatView v, global::Worldloom.Interfaz.Widget _1) => (((v is { } t13_ ? ((long?)t13_.Arrows) : default(long?)) ?? (-1)) < 0) ? (global::Worldloom.Interfaz.Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (global::Worldloom.Interfaz.Widget)(new Text($"\ud83c\udff9 {v.Arrows}{((v.ArrowName == "") ? "" : " · " + v.ArrowName)}", style: UiText.Detail(k, color: (v.Arrows < 5) ? UiColors.Ember : Colors.White).CopyWith(fontWeight: FontWeight.W700)))))));
            }
            l8_.Add(new AnimatedBuilder(animation: _hurt, builder: (BuildContext context2, global::Worldloom.Interfaz.Widget _1) => (_hurt.Value >= 1L) ? (global::Worldloom.Interfaz.Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (global::Worldloom.Interfaz.Widget)(new Positioned(default(Positioned.CtorFill), child: new CustomPaint(painter: new HurtPainter(1L - _hurt.Value, _hurtAngle))))));
            l8_.Add(new AnimatedBuilder(animation: _flash, builder: (BuildContext context2, global::Worldloom.Interfaz.Widget _1) =>
            {
                double a = (1L - _flash.Value) * 0.25;
                return (a <= 0.001) ? (global::Worldloom.Interfaz.Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (global::Worldloom.Interfaz.Widget)(new Positioned(default(Positioned.CtorFill), child: new ColoredBox(color: Colors.White.WithValues(alpha: a))));
            }));
        })));
    }
}

/// <summary>
/// Las 4 marcas de la mira del arco: de 26 px a 4 px con la tensión
/// [d] (doradas a tope).
/// La viñeta roja del borde y la cuña de dirección (§18.4).
/// </summary>
public partial class HurtPainter : CustomPainter
{
    public readonly double A;
    public readonly double Angle;

    public HurtPainter(double a, double angle)
    {
        this.A = a;
        this.Angle = angle;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        var rect = Offset.Zero & size;
        var c = rect.Center;
        double r = size.LongestSide * 0.62;
        canvas.DrawRect(rect, D.Also(new global::Worldloom.Interfaz.Paint(), o14_ =>
        {
            o14_.Shader = new RadialGradient(colors: DartList<Color>.Of(new Color[]
            {
                new Color(0x00C0281EL),
                new Color(0x00C0281EL),
                new Color(default(Color.CtorFromRGBO), 190L, 30L, 20L, 0.45 * A),
            }), stops: DartList<double>.Unmodifiable(new double[] { 0.0, 0.72, 1.0 })).CreateShader(new Rect(default(Rect.CtorFromCircle), center: c, radius: r));
        }));
        if (double.IsNaN(Angle))
        {
            return;
        }
        // La cuña: en el borde de un óvalo, hacia donde vino (0 = arriba).
        double rx = size.Width * 0.36;
        double ry = size.Height * 0.36;
        var dir = new Offset(System.Math.Sin(Angle), -System.Math.Cos(Angle));
        var at = c + new Offset(dir.Dx * rx, dir.Dy * ry);
        var side = new Offset(-dir.Dy, dir.Dx);
        var path = new Path();
        path.MoveTo(at.Dx + dir.Dx * 22L, at.Dy + dir.Dy * 22L);
        path.LineTo(at.Dx + side.Dx * 26L, at.Dy + side.Dy * 26L);
        path.LineTo(at.Dx - side.Dx * 26L, at.Dy - side.Dy * 26L);
        path.Close();
        canvas.DrawPath(path, D.Also(new global::Worldloom.Interfaz.Paint(), o15_ => { o15_.Color = new Color(default(Color.CtorFromRGBO), 230L, 60L, 40L, 0.85 * A); }));
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        HurtPainter old = (HurtPainter)old_;
        return (old.A != A) || (old.Angle != Angle);
    }
}

public partial class AimPainter : CustomPainter
{
    public readonly double D_;
    public readonly double K;

    public AimPainter(double d, double k)
    {
        this.D_ = d;
        this.K = k;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        var c = size.Center(Offset.Zero);
        double r = (26L - 22L * D.Clamp((double)D_, 0.0, 1.0)) * K;
        var p = new global::Worldloom.Interfaz.Paint();
        p.Color = (D_ >= 1L) ? UiColors.Gold : Colors.White.WithValues(alpha: 0.85);
        p.StrokeWidth = 2L * K;
        p.StrokeCap = StrokeCap.Round;
        double l = 6L * K;
        foreach (var dir in DartList<Offset>.Unmodifiable(new Offset[]
        {
            new Offset(1.0, 0.0),
            new Offset(-1.0, 0.0),
            new Offset(0.0, 1.0),
            new Offset(0.0, -1.0),
        }))
        {
            canvas.DrawLine(c + (dir * r), c + (dir * (r + l)), p);
        }
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        AimPainter old = (AimPainter)old_;
        return (old.D_ != D_) || (old.K != K);
    }
}

/// <summary>La X del acierto, que se desvanece con [a] (1 → 0).</summary>
public partial class HitMarkPainter : CustomPainter
{
    public readonly double A;
    public readonly double K;
    public readonly global::Worldloom.Interfaz.Color Color;

    public HitMarkPainter(double a, global::Worldloom.Interfaz.Color color, double k)
    {
        this.A = a;
        this.Color = color;
        this.K = k;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        var c = size.Center(Offset.Zero);
        var p = new global::Worldloom.Interfaz.Paint();
        p.Color = Color.WithValues(alpha: A);
        p.StrokeWidth = 2.2 * K;
        p.StrokeCap = StrokeCap.Round;
        const double gap = 4.0;
        const double len = 7.0;
        foreach (var d in DartList<Offset>.Unmodifiable(new Offset[]
        {
            new Offset(1.0, 1.0),
            new Offset(-1.0, 1.0),
            new Offset(1.0, -1.0),
            new Offset(-1.0, -1.0),
        }))
        {
            canvas.DrawLine(c + (d * gap * K), c + (d * (gap + len) * K), p);
        }
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        HitMarkPainter old = (HitMarkPainter)old_;
        return (old.A != A) || (old.Color != Color);
    }
}

/// <summary>Las piezas juntas en una capa. `world_page` las pone por separado.</summary>
public partial class CombatHudView : StatelessWidget
{
    public readonly ValueNotifier<CombatView> View;

    public CombatHudView(ValueNotifier<CombatView> view, Key key = null) : base(key: key)
    {
        this.View = view;
    }

    public override Widget Build(BuildContext context)
    {
        return new Stack(children: DartList<Widget>.Of(new Widget[]
        {
            new Positioned(top: 14.0, left: 0.0, right: 0.0, child: new Center(child: new CombatTimelineView(view: View))),
            new Positioned(bottom: 96.0, left: 0.0, right: 0.0, child: new Center(child: new CombatBottomView(view: View))),
            new Positioned(left: 16.0, top: 0.0, bottom: 0.0, child: new Center(child: new CombatLogView(view: View))),
            new Positioned(right: 16.0, bottom: 96.0, child: new CombatMountView(view: View)),
        }));
    }
}

public partial class CombatHudSwitch : StatelessWidget
{
    public readonly ValueNotifier<CombatView> View;
    public readonly System.Func<CombatView, double, Widget> Build1;

    public CombatHudSwitch(ValueNotifier<CombatView> view, System.Func<CombatView, double, Widget> build1)
    {
        this.View = view;
        this.Build1 = build1;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new ValueListenableBuilder<CombatView>(valueListenable: View, builder: (BuildContext context2, CombatView v, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Change, child: (v is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new KeyedSubtree(key: new ValueKey<string>("pelea"), child: Build1(v, k)))));
    }
}

/// <summary>Un número de daño que salta junto a la mira (§18.5).</summary>
public partial class DamagePop
{
    /// <summary>Cuánto dura a la vista (s).</summary>
    public const double Life = 1.0;
    public readonly long Id;
    public readonly long Value;
    /// <summary>Cuándo salió (el reloj del combate, s).</summary>
    public readonly double At;
    /// <summary>A tope o con reacción: más grande y dorado.</summary>
    public readonly bool Strong;
    /// <summary>De qué elemento fue (null: arma sola) y si le dolió más (1) o menos (−1).</summary>
    public CreatureElement Element;
    public int Affinity;
    /// <summary>Lo que pasó («Tormenta»), si pasó algo.</summary>
    public string Word;
    /// <summary>Dónde fue, si no es donde miras.</summary>
    public Vector3 At3;

    /// <summary>El color del elemento, claro para leerse sobre cualquier fondo.</summary>
    public Color Tint => Element is null ? (Strong ? UiColors.Gold : Colors.White) : TintOf(Element);

    public static Color TintOf(CreatureElement e)
    {
        var v = FightZoneView.ElementColor(e);
        double top = System.Math.Max(v.X, System.Math.Max(v.Y, v.Z));
        long C(double x) => D.Round(255 * (0.35 + 0.65 * x / top));
        return new Color(0xff000000L | (C(v.X) << 16) | (C(v.Y) << 8) | C(v.Z));
    }

    public DamagePop(long id, long value, double at, bool strong = false)
    {
        this.Id = id;
        this.Value = value;
        this.At = at;
        this.Strong = strong;
    }
}

/// <summary>
/// Los números de daño de tus golpes (§18.5): cada uno sube y se apaga
/// en [DamagePop.life], un poco a la derecha de la mira y en escalera
/// para que no se tapen.
/// </summary>
public partial class CombatDamageView : StatelessWidget
{
    public readonly ValueNotifier<DartList<DamagePop>> Pops;
    /// <summary>Apagados en Opciones.</summary>
    public static bool Hidden = false;
    /// <summary>Dónde cae un punto del mundo en la pantalla (null: atrás o afuera).</summary>
    public readonly System.Func<Vector3, Offset> Place;

    public CombatDamageView(ValueNotifier<DartList<DamagePop>> pops, System.Func<Vector3, Offset> place = null, Key key = null) : base(key: key)
    {
        this.Place = place;
        this.Pops = pops;
    }

    /// <summary>Del centro de la pantalla: junto a la mira o sobre a quien le llegó.</summary>
    Offset PopAt(DamagePop p, double t, double k)
    {
        double up = ((-14L) - 46L * t - 12 * (D.Mod(p.Id, 2))) * k;
        if (p.At3 is not null && Place?.Invoke(p.At3) is { } o) return new Offset(o.Dx, o.Dy + up);
        return new Offset((34 + 10 * (D.Mod(p.Id, 3))) * k, up);
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new IgnorePointer(child: new ValueListenableBuilder<DartList<DamagePop>>(valueListenable: Pops, builder: (BuildContext context2, DartList<DamagePop> list, Widget _1) => new Stack(children: D.Build(new DartList<Widget>(), l16_ =>
        {
            if (Hidden)
            {
                return;
            }
            foreach (var p in list)
            {
                l16_.Add(new Align(key: new ValueKey<long>(p.Id), alignment: Alignment.Center, child: new TweenAnimationBuilder<double>(tween: new Tween<double>(begin: 0.0, end: 1.0), duration: new DartDuration(milliseconds: D.Round((DamagePop.Life * 1000L))), builder: (BuildContext context3, double t, Widget child) => new Opacity(opacity: D.Clamp((double)(1L - t * t), 0.0, 1.0), child: new Transform(default(Transform.CtorTranslate), offset: PopAt(p, t, k), child: new Transform(default(Transform.CtorScale), scale: 1L + 0.35 * System.Math.Max((double)0L, 1L - t * 6L), child: child))), child: new Text((p.Word is null) ? $"{p.Value}" : $"{p.Value} {p.Word}", style: UiText.Detail(k, color: p.Tint).CopyWith(fontSize: (p.Strong ? 32L : (p.Affinity < 0 ? 18L : 24L)) * k, fontWeight: FontWeight.W800, shadows: DartList<Shadow>.Unmodifiable(new Shadow[] { new Shadow(blurRadius: 4.0, color: Colors.Black87) }))))));
            }
        }))));
    }
}

/// <summary>
/// Lo que muestran las barras grandes (§4.1.1). Cambia como mucho 10
/// veces por segundo; la animación la hace [PlayerBarsView].
/// </summary>
public partial class PlayerBars
{
    /// <summary>Vida, estamina y maná (0–1; maná −1 si no se muestra).</summary>
    public readonly double Hp;
    /// <summary>Vida, estamina y maná (0–1; maná −1 si no se muestra).</summary>
    public readonly double Stamina;
    /// <summary>Vida, estamina y maná (0–1; maná −1 si no se muestra).</summary>
    public readonly double Mana;
    /// <summary>
    /// La saciedad (0–1, `progresion_y_automatizacion.md` §3.1): la barra
    /// chica de abajo.
    /// </summary>
    public readonly double Satiety;
    public readonly bool Exhausted;
    public readonly bool InFight;
    /// <summary>
    /// Resaltadas con un borde dorado que late (el circuito de combate,
    /// `tutorial_combate.md` §4, paso «Mira tus barras»).
    /// </summary>
    public readonly bool Highlight;

    public PlayerBars(double hp = 1.0, double stamina = 1.0, double mana = -1.0, bool exhausted = false, bool inFight = false, bool highlight = false, double satiety = 1.0)
    {
        this.Hp = hp;
        this.Stamina = stamina;
        this.Mana = mana;
        this.Exhausted = exhausted;
        this.InFight = inFight;
        this.Highlight = highlight;
        this.Satiety = satiety;
    }

    public override bool Equals(object other)
    {
        return (other is PlayerBars) && (((PlayerBars)other).Hp == Hp) && (((PlayerBars)other).Stamina == Stamina) && (((PlayerBars)other).Mana == Mana) && (((PlayerBars)other).Exhausted == Exhausted) && (((PlayerBars)other).InFight == InFight) && (((PlayerBars)other).Highlight == Highlight) && (((PlayerBars)other).Satiety == Satiety);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Hp, Stamina, Mana, Exhausted, InFight, Highlight, Satiety));
    }

    public static bool operator ==(PlayerBars a, PlayerBars b) => D.Eq(a, b);
    public static bool operator !=(PlayerBars a, PlayerBars b) => !D.Eq(a, b);
}

/// <summary>
/// Una barra animada: lo lleno sigue rápido, lo gastado queda blanco
/// [ghostHold] s y luego baja a [ghostSpeed]/s (como en los Souls), y se
/// desvanece fuera de pelea [fadeAfter] s después de llenarse.
/// </summary>
public partial class BarAnim
{
    public const double GhostHold = 0.4;
    public const double GhostSpeed = 0.8;
    public const double FadeAfter = 1.5;
    public double Fill = 1.0;
    public double Ghost = 1.0;
    public double Alpha = 0.0;
    public double _hold = 0.0;
    public double _full = FadeAfter;
    public double _last = 1.0;

    /// <summary>
    /// Avanza [dt] hacia [target]; [shown]: se quiere a la vista (en pelea
    /// o con sentido); fuera de pelea solo mientras no esté llena.
    /// </summary>
    public void Step(double dt, double target, bool inFight, bool shown = true, bool? want = default)
    {
        target = D.Clamp((double)target, 0.0, 1.0);
        if (target < _last - 1e-4)
        {
            _hold = GhostHold;
        }
        _last = target;
        Fill += (target - Fill) * (1L - System.Math.Exp((-20L) * dt));
        if (Fill > Ghost)
        {
            Ghost = Fill;
        }
        if (_hold > 0L)
        {
            _hold -= dt;
        }
        else
        {
            Ghost = System.Math.Max(Fill, Ghost - GhostSpeed * dt);
        }
        // En pelea no cuenta: al salir, aún se ve [fadeAfter] s.
        _full = (target >= 0.999 && (!inFight)) ? _full + dt : 0.0;
        double on = (shown && (want ?? (inFight || _full < FadeAfter))) ? 1.0 : 0.0;
        Alpha += (on - Alpha) * (1L - System.Math.Exp((-8L) * dt));
    }

    public bool Settled
    {
        get => System.Math.Abs((Ghost - Fill)) < 1e-3 && (Alpha < 0.01 || Alpha > 0.99);
    }
}

/// <summary>
/// Abajo a la izquierda: vida, estamina y maná grandes (§4.1.1), 220 × 8
/// con borde, sobre las casillas de equipo.
/// </summary>
public partial class PlayerBarsView : StatefulWidget
{
    public readonly ValueNotifier<PlayerBars> Bars;

    public PlayerBarsView(ValueNotifier<PlayerBars> bars, Key key = null) : base(key: key)
    {
        this.Bars = bars;
    }

    public override State<PlayerBarsView> CreateState()
    {
        return new PlayerBarsViewState();
    }
}

public partial class PlayerBarsViewState : TickerState<PlayerBarsView>
{
    public readonly BarAnim _hp = new BarAnim();
    public readonly BarAnim _st = new BarAnim();
    public readonly BarAnim _mp = new BarAnim();
    public readonly BarAnim _food = new BarAnim();
    private Ticker _tickerLate;
    private bool _tickerLateSet;
    public Ticker _ticker
    {
        get
        {
            if (!_tickerLateSet) { _tickerLate = CreateTicker(_tick); _tickerLateSet = true; }
            return _tickerLate;
        }
        set { _tickerLate = value; _tickerLateSet = true; }
    }
    public DartDuration _prev = DartDuration.Zero;
    public double _time = 0.0;
    /// <summary>
    /// Las barras van juntas (2026-12-18, el dueño): si alguna se mueve
    /// (gastas estamina, te pegan, baja el hambre) se ven todas; quietas
    /// [BarAnim.fadeAfter] s, se difuminan todas. [_ref]: los valores de
    /// la última vez que algo cambió de verdad (el hambre baja de a poco:
    /// cuenta al juntar 1 %).
    /// </summary>
    public double _quiet = BarAnim.FadeAfter;
    public (double, double, double, double)? _ref;

    /// <summary>Un ícono recién rasterizado repinta aunque el ticker duerma.</summary>
    public void _iconReady()
    {
        SetState(() =>
        {
        });
    }

    public override void InitState()
    {
        base.InitState();
        ((PlayerBarsView)(object)Widget).Bars.AddListener(_wake);
        HudIconImages.Ready.AddListener(_iconReady);
        _ticker.Start();
    }

    public void _wake()
    {
        if (!_ticker.IsActive)
        {
            _prev = DartDuration.Zero;
            _ticker.Start();
        }
    }

    public void _tick(DartDuration now)
    {
        double dt = (D.Eq(_prev, DartDuration.Zero)) ? (double)1L / 60L : D.Clamp((double)((now - _prev).InMicroseconds / 1e6), 0.0, 0.1);
        _prev = now;
        _time += dt;
        var b = ((PlayerBars)(object)((PlayerBarsView)(object)Widget).Bars.Value);
        (double, double, double, double) vals = (b.Hp, b.Stamina, System.Math.Max(0.0, b.Mana), b.Satiety);
        (double, double, double, double)? @ref = _ref;
        if ((@ref is null) || System.Math.Abs((vals.Item1 - @ref.Value.Item1)) > 0.002 || System.Math.Abs((vals.Item2 - @ref.Value.Item2)) > 0.002 || System.Math.Abs((vals.Item3 - @ref.Value.Item3)) > 0.002 || System.Math.Abs((vals.Item4 - @ref.Value.Item4)) > 0.01)
        {
            if (@ref is not null)
            {
                _quiet = 0.0;
            }
            _ref = vals;
        }
        else
        {
            _quiet += dt;
        }
        // Con poca vida o hambre (late) también se quedan a la vista.
        bool want = b.InFight || b.Highlight || b.Exhausted || _quiet < BarAnim.FadeAfter || b.Hp < 0.25 || b.Satiety < PlayerHunger.WarnAt;
        _hp.Step(dt, b.Hp, inFight: b.InFight, want: want);
        _st.Step(dt, b.Stamina, inFight: b.InFight, want: want);
        _mp.Step(dt, System.Math.Max(0.0, b.Mana), inFight: b.InFight, shown: b.Mana >= 0L, want: want);
        _food.Step(dt, b.Satiety, inFight: b.InFight, want: want);
        SetState(() =>
        {
        });
        // Quieta e invisible o entera: se duerme hasta el próximo cambio.
        // Contando la quietud no se duerme: si no, nunca se difuminarían.
        bool blink = b.Exhausted || _quiet < BarAnim.FadeAfter + 1L || b.Highlight || (b.Hp < 0.25 && _hp.Alpha > 0.01) || (b.Satiety < PlayerHunger.WarnAt && _food.Alpha > 0.01);
        if ((!blink) && _hp.Settled && _st.Settled && _mp.Settled && _food.Settled)
        {
            _ticker.Stop();
        }
    }

    public override void Dispose()
    {
        ((PlayerBarsView)(object)Widget).Bars.RemoveListener(_wake);
        HudIconImages.Ready.RemoveListener(_iconReady);
        _ticker.Dispose();
        base.Dispose();
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var b = ((PlayerBars)(object)((PlayerBarsView)(object)Widget).Bars.Value);
        return new IgnorePointer(child: new RepaintBoundary(child: new CustomPaint(size: new Size((220L + BarsPainter.IconW) * k, BarsPainter.Slot * 4L * k), painter: new BarsPainter(k: k, dpr: MediaQuery.MaybeDevicePixelRatioOf(context) ?? 1.0, time: _time, rows: DartList<(BarAnim, Color, bool, HudIcon)>.Of(new (BarAnim, Color, bool, HudIcon)[]
        {
            (_hp, UiColors.StatHp, b.Hp < 0.25, HudIcon.Vida),
            (_st, UiColors.StatStamina, false, HudIcon.Estamina),
            (_mp, UiColors.StatMana, false, HudIcon.Mana),
        }), exhausted: b.Exhausted, highlight: b.Highlight, food: (_food, b.Satiety < PlayerHunger.WarnAt)))));
    }
}

public partial class BarsPainter : CustomPainter
{
    /// <summary>Alto de la barra de saciedad (la mitad de las otras).</summary>
    public const double FoodH = 4.0;
    /// <summary>
    /// Lado del ícono de cada barra y la columna que ocupa, con su aire
    /// (`iconografia.md` §4); cada fila mide [slot] para que quepa.
    /// </summary>
    public const double Icon = 18.0;
    /// <summary>
    /// Lado del ícono de cada barra y la columna que ocupa, con su aire
    /// (`iconografia.md` §4); cada fila mide [slot] para que quepa.
    /// </summary>
    public const double IconW = 22.0;
    /// <summary>
    /// Lado del ícono de cada barra y la columna que ocupa, con su aire
    /// (`iconografia.md` §4); cada fila mide [slot] para que quepa.
    /// </summary>
    public const double Slot = 20.0;
    public readonly double K;
    public readonly double Dpr;
    public readonly double Time;
    /// <summary>Barra, color, si late y su ícono (null: sin ícono todavía).</summary>
    public readonly DartList<(BarAnim, Color, bool, HudIcon)> Rows;
    public readonly bool Exhausted;
    public readonly bool Highlight;
    /// <summary>La saciedad y si late (poca).</summary>
    public readonly (BarAnim, bool)? Food;

    public BarsPainter(double k, double time, DartList<(BarAnim, Color, bool, HudIcon)> rows, bool exhausted, double dpr = 1.0, bool highlight = false, (BarAnim, bool)? food = default)
    {
        this.K = k;
        this.Dpr = dpr;
        this.Time = time;
        this.Rows = rows;
        this.Exhausted = exhausted;
        this.Highlight = highlight;
        this.Food = food;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        double h = 8L * K;
        double s = Slot * K;
        double x0 = IconW * K;
        double w = size.Width - x0;
        // Cada fila es una franja de [slot]: la barra y su ícono al centro.
        double mid = size.Height - (s / 2L);
        void drawIcon(HudIcon icon, double a)
        {
            HudIconImages.Paint(canvas, icon, new Rect(default(Rect.CtorFromCenter), center: new Offset((BarsPainter.Icon * K) / 2L, mid), width: BarsPainter.Icon * K, height: BarsPainter.Icon * K), alpha: a, dpr: Dpr);
        }
        // Abajo de todo, la saciedad chica (§3.1 de progresión); si no se
        // ve, las otras bajan.
        if (Food is var s17_ && s17_ is { } t18_ && t18_.Item1 is var bar && t18_.Item2 is var low && (bar.Alpha >= 0.01))
        {
            double fh = FoodH * K;
            double a = bar.Alpha;
            if (low)
            {
                a *= 0.7 + 0.3 * System.Math.Sin(Time * 2L * System.Math.PI * 1.2);
            }
            var r = new RRect(default(RRect.CtorFromRectAndRadius), new Rect(default(Rect.CtorFromLTWH), x0, mid - (fh / 2L), w * 0.6, fh), new Radius(default(Radius.CtorCircular), fh / 2L));
            canvas.DrawRRect(r, D.Also(new global::Worldloom.Interfaz.Paint(), o19_ => { o19_.Color = new Color(default(Color.CtorFromRGBO), 10L, 8L, 6L, 0.45 * a); }));
            canvas.Save();
            canvas.ClipRRect(r);
            canvas.DrawRect(new Rect(default(Rect.CtorFromLTWH), x0, mid - (fh / 2L), w * 0.6 * bar.Fill, fh), D.Also(new global::Worldloom.Interfaz.Paint(), o20_ => { o20_.Color = UiColors.StatFood.WithValues(alpha: a); }));
            canvas.Restore();
            canvas.DrawRRect(r, D.Also(new global::Worldloom.Interfaz.Paint(), o21_ =>
            {
                o21_.Style = PaintingStyle.Stroke;
                o21_.StrokeWidth = 1L * K;
                o21_.Color = new Color(default(Color.CtorFromRGBO), 26L, 20L, 16L, 0.85 * a);
            }));
            drawIcon(HudIcon.Hambre, a);
            mid -= s;
        }
        // De abajo arriba: maná (si está), estamina y vida.
        foreach (var it22_ in Rows.Reversed.Indexed)
        {
            long i = it22_.Item1;
            (BarAnim, Color, bool, HudIcon) row = it22_.Item2;
            var (bar2, color, low2, icon) = row;
            if (bar2.Alpha < 0.01)
            {
                if (i == 0)
                {
                    continue;
                }
                // sin maná, las otras bajan
                mid -= s;
                continue;
            }
            double y = mid - (h / 2L);
            double a = bar2.Alpha;
            var c = color;
            // Agotado: la estamina parpadea (3 Hz, teja ↔ verde).
            if ((i == 1) && Exhausted)
            {
                double t = 0.5 + 0.5 * System.Math.Sin(Time * 2L * System.Math.PI * 3L);
                c = Color.Lerp(new Color(0xFFE07A3AL), color, t);
            }
            // Poca vida: late suave.
            if (low2)
            {
                a *= 0.75 + 0.25 * System.Math.Sin(Time * 2L * System.Math.PI * 1.5);
            }
            var r = new RRect(default(RRect.CtorFromRectAndRadius), new Rect(default(Rect.CtorFromLTWH), x0, y, w, h), new Radius(default(Radius.CtorCircular), h / 2L));
            canvas.DrawRRect(r, D.Also(new global::Worldloom.Interfaz.Paint(), o23_ => { o23_.Color = new Color(default(Color.CtorFromRGBO), 10L, 8L, 6L, 0.45 * a); }));
            canvas.Save();
            canvas.ClipRRect(r);
            canvas.DrawRect(new Rect(default(Rect.CtorFromLTWH), x0, y, w * bar2.Ghost, h), D.Also(new global::Worldloom.Interfaz.Paint(), o24_ => { o24_.Color = new Color(default(Color.CtorFromRGBO), 255L, 255L, 255L, 0.85 * a); }));
            canvas.DrawRect(new Rect(default(Rect.CtorFromLTWH), x0, y, w * bar2.Fill, h), D.Also(new global::Worldloom.Interfaz.Paint(), o25_ => { o25_.Color = c.WithValues(alpha: a); }));
            canvas.Restore();
            canvas.DrawRRect(r, D.Also(new global::Worldloom.Interfaz.Paint(), o26_ =>
            {
                o26_.Style = PaintingStyle.Stroke;
                o26_.StrokeWidth = 1.2 * K;
                o26_.Color = new Color(default(Color.CtorFromRGBO), 26L, 20L, 16L, 0.85 * a);
            }));
            if (Highlight)
            {
                double g = 0.55 + 0.45 * System.Math.Sin(Time * 2L * System.Math.PI * 1.2);
                canvas.DrawRRect(r.Inflate(2.5 * K), D.Also(new global::Worldloom.Interfaz.Paint(), o27_ =>
                {
                    o27_.Style = PaintingStyle.Stroke;
                    o27_.StrokeWidth = 2L * K;
                    o27_.Color = new Color(default(Color.CtorFromRGBO), 255L, 214L, 110L, g * a);
                }));
            }
            if (icon is not null)
            {
                drawIcon(icon, a);
            }
            mid -= s;
        }
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        BarsPainter old = (BarsPainter)old_;
        return true;
    }
}
public static partial class CombatHudLib
{

    public static Widget _mountPanel(CombatView v, double k)
    {
        var m = v.Mine;
        if (v.Mount.IsEmpty || (m is null))
        {
            return new SizedBox(default(SizedBox.CtorShrink));
        }
        bool low = m.Hp <= MountGuard.WarnAt;
        return new UiCard(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Sm * k), child: new ConstrainedBox(constraints: new BoxConstraints(minWidth: 190L * k), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l28_ =>
        {
            l28_.Add(new Text(m.Name, style: UiText.Detail(k, color: UiColors.Ink).CopyWith(fontWeight: FontWeight.W600)));
            l28_.Add(new SizedBox(height: 2L * k));
            l28_.Add(new Text(low ? "Resistencia · ¡casi agotada!" : "Aguante", style: UiText.Detail(k, color: low ? UiColors.Ember : UiColors.InkMuted)));
            l28_.Add(new SizedBox(height: 2L * k));
            l28_.Add(new SizedBox(width: 190L * k, child: CombatHudLib._bar(m.Hp, low ? UiColors.Ember : UiColors.Moss, k, height: 7.0)));
            l28_.Add(new SizedBox(height: UiSpace.Sm * k));
            foreach ((string Key, string Label, double Ready) s in v.Mount)
            {
                l28_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * k), child: new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                {
                    new SizedBox(width: 74L * k, child: new Align(alignment: Alignment.CenterLeft, child: new UiKey(s.Key))),
                    new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                    {
                        new Text(s.Label, softWrap: false, style: UiText.Detail(k, color: (s.Ready >= 1L) ? UiColors.Ink : UiColors.InkMuted)),
                        new SizedBox(height: 2L * k),
                        CombatHudLib._bar(s.Ready, (s.Ready >= 1L) ? UiColors.Moss : UiColors.GoldInk, k, height: 4.0, width: 110.0),
                    })),
                }))));
            }
        }))));
    }

    /// <summary>
    /// Una criatura: nombre y nivel, aguante (musgo) y postura (azul; teja si
    /// quebrada), y su estado en texto (R5: nunca solo color).
    /// </summary>
    public static Widget _unit(CombatUnit u, double k)
    {
        return new Opacity(opacity: u.Tired ? 0.5 : 1.0, child: new SizedBox(width: 150L * k, child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l29_ =>
        {
            l29_.Add(new Row(children: D.Build(new DartList<Widget>(), l30_ =>
            {
                l30_.Add(new Expanded(child: new Text(($"{(u.OnMe ? "⚠ " : "")}{u.Name}" + $"{(u.Tired ? " (cansada)" : "")}"), overflow: TextOverflow.Ellipsis, style: UiText.Detail(k, color: UiColors.Ink).CopyWith(fontWeight: u.OnMe ? FontWeight.W700 : FontWeight.W500))));
                if (u.Hit > 0)
                {
                    l30_.Add(new Text($"−{u.Hit}", style: UiText.Detail(k, color: UiColors.Ember).CopyWith(fontWeight: FontWeight.W700)));
                }
            })));
            l29_.Add(new SizedBox(height: 3L * k));
            l29_.Add(CombatHudLib._bar(u.Hp, UiColors.Moss, k));
            l29_.Add(new SizedBox(height: 2L * k));
            l29_.Add(CombatHudLib._bar(u.Posture, u.Broken ? UiColors.Ember : UiColors.Sky, k, height: 4.0));
            if (DartString.IsNotEmpty(u.Statuses) || u.Broken || u.Staggered)
            {
                l29_.Add(new Text(D.Build(new DartList<string>(), l31_ =>
                {
                    if (u.Broken)
                    {
                        l31_.Add("Quebrada");
                    }
                    if ((!u.Broken) && u.Staggered)
                    {
                        l31_.Add("Tambaleada");
                    }
                    if (DartString.IsNotEmpty(u.Statuses))
                    {
                        l31_.Add(u.Statuses);
                    }
                }).Join(" · "), overflow: TextOverflow.Ellipsis, style: UiText.Detail(k)));
            }
        }))));
    }

    public static Widget _bar(double f, Color c, double k, double height = 6.0, double width = double.PositiveInfinity)
    {
        return new Container(height: height * k, width: (width == DartDouble.Infinity) ? (double?)(null) : (double?)(width * k), decoration: new BoxDecoration(color: UiColors.PaperDeep, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), height * k), border: Border.All(color: UiColors.InkFaint, width: 0.8 * k)), clipBehavior: Clip.AntiAlias, child: new FractionallySizedBox(alignment: Alignment.CenterLeft, widthFactor: D.Clamp((double)f, 0.0, 1.0), child: new ColoredBox(color: c)));
    }

    public static Widget _bottom(CombatView v, double k)
    {
        // Montado, la montura y sus teclas van aparte, a la derecha
        // ([CombatMountView], §9.2): no tapan la montura ni los avisos.
        bool mounted = v.Mount.IsNotEmpty;
        CombatUnit mine = mounted ? (CombatUnit)(null) : (CombatUnit)(v.Mine);
        bool ready = v.Charge >= 1L;
        var rows = D.Build(new DartList<Widget>(), l32_ =>
        {
            if (mine is not null)
            {
                l32_.Add(new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                {
                    CombatHudLib._unit(mine, k),
                    new SizedBox(width: UiSpace.Md * k),
                    new UiKey("Z"),
                    new SizedBox(width: UiSpace.Xs * k),
                    new SizedBox(width: 150L * k, child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                    {
                        new Text(v.Aiming ? "¡A esa!" : v.Duty == PalDuty.Heel ? "¡A pelear!" : "¡Conmigo!", style: UiText.Body(k)),
                        new Text(v.Duty == PalDuty.Heel ? "A tu lado" : v.Duty == PalDuty.Sent ? "Atacando a tu objetivo" : "Pelea sola", style: UiText.Detail(k)),
                        new SizedBox(height: 2L * k),
                        CombatHudLib._bar(v.Charge, ready ? UiColors.Gold : UiColors.GoldInk, k),
                    }))),
                })));
            }
            if (v.Draw > 0L || v.Heavy > 0L)
            {
                l32_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Xs * k), child: new Row(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l33_ =>
                {
                    if (v.Draw > 0L)
                    {
                        l33_.AddAll(DartList<Widget>.Of(new Widget[]
                        {
                            new Text("Arco ", style: UiText.Detail(k)),
                            CombatHudLib._bar(v.Draw, (v.Draw >= 1L) ? UiColors.Gold : UiColors.Moss, k, height: 5.0, width: 80.0),
                            new SizedBox(width: UiSpace.Sm * k),
                        }));
                    }
                    if (v.Heavy > 0L)
                    {
                        l33_.AddAll(DartList<Widget>.Of(new Widget[]
                        {
                            new Text("Fuerte ", style: UiText.Detail(k)),
                            CombatHudLib._bar(v.Heavy, (v.Heavy >= 1L) ? UiColors.Gold : UiColors.Ember, k, height: 5.0, width: 80.0),
                        }));
                    }
                }))));
            }
            if (DartString.IsNotEmpty(v.Hint))
            {
                l32_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Xs * k), child: new Text(v.Hint, style: UiText.Detail(k, color: UiColors.GoldInk))));
            }
        });
        if (rows.IsEmpty)
        {
            return new SizedBox(default(SizedBox.CtorShrink));
        }
        return new UiCard(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Sm * k), child: new Column(mainAxisSize: MainAxisSize.Min, children: rows));
    }
}
