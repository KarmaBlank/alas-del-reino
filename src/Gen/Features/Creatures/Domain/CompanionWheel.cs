// Traducido de features/creatures/domain/companion_wheel.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Qué hay en un hueco de la rueda de compañeras (`criaturas.md` §7.4).</summary>
public sealed partial class WheelSlotKind : DartEnum
{
    /// <summary>El ave: guarda la compañera (y baja de la montura) y la llama.</summary>
    public static readonly WheelSlotKind Bird = new("bird", 0);
    /// <summary>Una compañera del grupo.</summary>
    public static readonly WheelSlotKind Companion = new("companion", 1);

    public static readonly DartList<WheelSlotKind> Values = DartList<WheelSlotKind>.Unmodifiable(new WheelSlotKind[] { Bird, Companion });

    private WheelSlotKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Un hueco de la rueda: nombre, color del icono y si puede salir aquí.</summary>
public partial class WheelSlot
{
    public readonly WheelSlotKind Kind;
    /// <summary>En [WheelSlotKind.companion]: su índice en el grupo.</summary>
    public readonly long Index;
    public readonly string Name;
    /// <summary>Color del icono (0xRRGGBB): el lomo de la especie o del ave.</summary>
    public readonly long Color;
    /// <summary>False: no puede estar aquí (una acuática en tierra seca); en gris.</summary>
    public readonly bool Available;
    /// <summary>Es la que está afuera ahora (o el ave, si no hay ninguna).</summary>
    public readonly bool Out;
    /// <summary>Se puede montar (se muestra una silla en el icono).</summary>
    public readonly bool Rideable;

    public WheelSlot(WheelSlotKind kind, string name, long color, long index = -1, bool available = true, bool @out = false, bool rideable = false)
    {
        this.Kind = kind;
        this.Name = name;
        this.Color = color;
        this.Index = index;
        this.Available = available;
        this.Out = @out;
        this.Rideable = rideable;
    }

    public override bool Equals(object other)
    {
        return (other is WheelSlot) && (((WheelSlot)other).Kind == Kind) && (((WheelSlot)other).Index == Index) && (((WheelSlot)other).Name == Name) && (((WheelSlot)other).Color == Color) && (((WheelSlot)other).Available == Available) && (((WheelSlot)other).Out == Out) && (((WheelSlot)other).Rideable == Rideable);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Kind, Index, Name, Color, Available, Out, Rideable));
    }

    public static bool operator ==(WheelSlot a, WheelSlot b) => D.Eq(a, b);
    public static bool operator !=(WheelSlot a, WheelSlot b) => !D.Eq(a, b);
}

/// <summary>Lo que dibuja la rueda abierta.</summary>
public partial class WheelView
{
    public readonly DartList<WheelSlot> Slots;
    /// <summary>Hueco apuntado (null: el centro, no cambia nada).</summary>
    public readonly long? Selected;

    public WheelView(DartList<WheelSlot> slots, long? selected)
    {
        this.Slots = slots;
        this.Selected = selected;
    }

    public override bool Equals(object other)
    {
        return (other is WheelView) && (((WheelView)other).Selected == Selected) && (((WheelView)other).Slots.Length == Slots.Length) && DartIterable.Generate<long>(Slots.Length).Every((long i) => D.Eq(((WheelView)other).Slots[i], Slots[i]));
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Selected, DartObject.HashAll(Slots)));
    }

    public static bool operator ==(WheelView a, WheelView b) => D.Eq(a, b);
    public static bool operator !=(WheelView a, WheelView b) => !D.Eq(a, b);
}

/// <summary>Qué pasó al soltar V.</summary>
public abstract partial class WheelRelease
{

    public WheelRelease()
    {
    }
}

/// <summary>Un toque corto: lo de siempre (saca o guarda; montado, cambia).</summary>
public partial class WheelTap : WheelRelease
{

    public WheelTap()
    {
    }
}

/// <summary>Se soltó sobre un hueco.</summary>
public partial class WheelPick : WheelRelease
{
    public readonly WheelSlot Slot;

    public WheelPick(WheelSlot slot)
    {
        this.Slot = slot;
    }
}

/// <summary>Se soltó en el centro o sobre una que no puede salir: nada.</summary>
public partial class WheelCancel : WheelRelease
{

    public WheelCancel()
    {
    }
}

/// <summary>
/// La rueda de compañeras (`criaturas.md` §7.4): mantener V la abre, el
/// ratón (o un número) apunta y al soltar sale esa. Un toque corto de V
/// sigue siendo sacar o guardar. Dart puro: tiempos, apuntado y huecos.
/// </summary>
public partial class CompanionWheel
{
    /// <summary>Mantener V más que esto abre la rueda (s).</summary>
    public const double HoldTime = 0.22;
    /// <summary>El ratón debe alejarse esto del centro para apuntar (px acumulados).</summary>
    public const double DeadZone = 36.0;
    /// <summary>Tope del apuntado (px): volver atrás no cuesta un viaje largo.</summary>
    public const double AimRadius = 120.0;
    public double _held = -1.0;
    public double _ax = 0.0;
    public double _ay = 0.0;
    public DartList<WheelSlot> _slots = new DartList<WheelSlot>();
    public long? _selected;
    public bool _open = false;

    public bool Open
    {
        get => _open;
    }

    public bool Held
    {
        get => _held >= 0L;
    }

    public long? Selected
    {
        get => _selected;
    }

    public DartList<WheelSlot> Slots
    {
        get => _slots;
    }

    /// <summary>V bajó.</summary>
    public void Press()
    {
        if (_held < 0L)
        {
            _held = 0.0;
        }
    }

    /// <summary>
    /// Avanza el tiempo con V mantenida. [slots] los pide solo al abrir.
    /// Devuelve true si la rueda se acaba de abrir.
    /// </summary>
    public bool Step(double dt, System.Func<DartList<WheelSlot>> slots)
    {
        if (_held < 0L)
        {
            return false;
        }
        _held += dt;
        if (_open || _held < HoldTime)
        {
            return false;
        }
        _open = true;
        _slots = slots();
        _ax = 0.0;
        _ay = 0.0;
        _selected = null;
        return true;
    }

    /// <summary>
    /// Movimiento del ratón con la rueda abierta (px). Devuelve si lo usó
    /// (entonces la cámara no gira).
    /// </summary>
    public bool Aim(double dx, double dy)
    {
        if (!_open)
        {
            return false;
        }
        _ax += dx;
        _ay += dy;
        double len = System.Math.Sqrt(_ax * _ax + _ay * _ay);
        if (len > AimRadius)
        {
            _ax *= AimRadius / len;
            _ay *= AimRadius / len;
        }
        _selected = SlotAt(_ax, _ay, _slots.Length);
        return true;
    }

    /// <summary>Un número (1 = el primero) con la rueda abierta.</summary>
    public bool PickNumber(long n)
    {
        if ((!_open) || n < 1 || n > _slots.Length)
        {
            return false;
        }
        _selected = n - 1;
        return true;
    }

    /// <summary>V se soltó.</summary>
    public WheelRelease Release()
    {
        // Sin [press] no hubo toque: una subida perdida o atrasada (con V
        // usada por la obra) no saca ni guarda a nadie.
        if (_held < 0L && (!_open))
        {
            return new WheelCancel();
        }
        bool wasOpen = _open;
        long? sel = _selected;
        _held = -1.0;
        _open = false;
        _selected = null;
        if (!wasOpen)
        {
            return new WheelTap();
        }
        if ((sel is null) || sel.Value >= _slots.Length)
        {
            return new WheelCancel();
        }
        var s = _slots[sel.Value];
        if (!s.Available)
        {
            return new WheelCancel();
        }
        return new WheelPick(s);
    }

    /// <summary>Cierra sin elegir (otra ventana, el inventario).</summary>
    public void Cancel()
    {
        _held = -1.0;
        _open = false;
        _selected = null;
    }

    /// <summary>
    /// Hueco en la dirección (x, y) (pantalla: y hacia abajo) con [n]
    /// huecos repartidos en círculo, el 0 arriba y en el sentido del reloj.
    /// Null dentro de la zona muerta.
    /// </summary>
    public static long? SlotAt(double x, double y, long n)
    {
        if (n <= 0 || x * x + y * y < DeadZone * DeadZone)
        {
            return null;
        }
        // Ángulo desde arriba, en el sentido del reloj, en [0, 2π).
        double a = System.Math.Atan2(x, -y);
        if (a < 0L)
        {
            a += 2L * System.Math.PI;
        }
        double sector = (2L * System.Math.PI) / n;
        return D.Mod((D.ToInt((double)(a + (sector / 2L)) / sector)), n);
    }

    /// <summary>Ángulo (desde arriba, en el sentido del reloj) del hueco [i] de [n].</summary>
    public static double AngleOf(long i, long n)
    {
        return (2L * System.Math.PI * i) / n;
    }

    public WheelView View
    {
        get => new WheelView(_slots, _selected);
    }
}
