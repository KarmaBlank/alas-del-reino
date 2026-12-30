// Traducido de core/ui/ui_tokens.dart.
#nullable disable
namespace Worldloom.Core.Ui;


/// <summary>
/// Tokens del sistema de UI «Cuaderno de viaje» (`docs/specs/ui.md`,
/// `docs/design/sistema_ui.md`). Todo lo que se dibuja en la interfaz
/// toma de aquí colores, tamaños, espacios, radios, sombras y tiempos:
/// nunca un número suelto.
///
/// Las medidas están en píxeles nominales a 1080 p; se multiplican por
/// [UiScale.of] (alto de la ventana / 1080, entre 0,7 y 1,6).
/// Escala de la UI con el alto de la ventana (1 a 1080 p).
/// </summary>
public static partial class UiScale
{
    /// <summary>
    /// Tamaño de la interfaz que elige el jugador (Opciones ›
    /// Accesibilidad, `ui.md` §13.3): multiplica la escala de la ventana.
    /// </summary>
    public static double User = 1.0;
    public const double UserMin = 0.8;
    public const double UserMax = 1.4;

    public static double Of(BuildContext context)
    {
        return D.Clamp((double)(MediaQuery.SizeOf(context).Height / 1080L), 0.7, 1.6) * User;
    }
}

/// <summary>
/// La paleta: papel cálido, tinta marrón, oro de acento y sombras
/// azuladas (Ghibli / BotW). Ningún negro puro ni neón.
/// </summary>
public static partial class UiColors
{
    /// <summary>Papel de las tarjetas (92 % opaco, `recursos.md` §8.1).</summary>
    public static readonly Color Paper = new Color(0xEBF5EBD1L);
    /// <summary>Papel sin transparencia (píldoras de tecla, campos).</summary>
    public static readonly Color PaperSolid = new Color(0xFFF5EBD1L);
    /// <summary>Papel más oscuro para lo hundido o elegido sin oro (filas, pestañas).</summary>
    public static readonly Color PaperDeep = new Color(0xFFE9DCBCL);
    /// <summary>Tinta principal (texto y bordes fuertes).</summary>
    public static readonly Color Ink = new Color(0xFF3D2E1FL);
    /// <summary>
    /// Tinta suave: bordes de tarjeta. Como texto no llega a 4,5:1:
    /// para texto secundario va [inkMuted].
    /// </summary>
    public static readonly Color InkSoft = new Color(0x993D2E1FL);
    /// <summary>Texto secundario (rol Detalle): 5,4:1 sobre el papel.</summary>
    public static readonly Color InkMuted = new Color(0xFF6E5C48L);
    /// <summary>Tinta tenue: pistas de teclas al pie, separadores.</summary>
    public static readonly Color InkFaint = new Color(0x663D2E1FL);
    /// <summary>
    /// Lo que falta o no alcanza (ingredientes): 3,6:1, la regla de lo
    /// desactivado (antes 0xFF9A9083, 2,6:1).
    /// </summary>
    public static readonly Color Missing = new Color(0xFF857868L);
    /// <summary>Oro: lo elegido, lo nuevo, el progreso. Solo como acento.</summary>
    public static readonly Color Gold = new Color(0xFFE0A63AL);
    /// <summary>Oro oscuro para texto sobre papel (contraste ≥ 4,5:1).</summary>
    public static readonly Color GoldInk = new Color(0xFF8A5A12L);
    /// <summary>Azul de acuarela para las teclas y lo que se puede hacer.</summary>
    public static readonly Color Sky = new Color(0xFF2F5E7EL);
    /// <summary>Verde musgo: logro, vínculo, «listo».</summary>
    public static readonly Color Moss = new Color(0xFF436B31L);
    /// <summary>
    /// Teja: peligro o falta (sin vida, no alcanza). Nunca solo el color:
    /// va con texto o ícono.
    /// </summary>
    public static readonly Color Ember = new Color(0xFFB0412EL);
    /// <summary>
    /// Sombra azulada (nunca gris ni negra) bajo tarjetas y textos sobre
    /// el mundo.
    /// </summary>
    public static readonly Color Shadow = new Color(0x402B3A55L);
    /// <summary>Velo de fondo de los paneles modales: azul noche, no negro.</summary>
    public static readonly Color Scrim = new Color(0x66141E2EL);
    /// <summary>
    /// Texto claro sobre el mundo (números de la barra, carreras): siempre
    /// con [UiShadows.text].
    /// </summary>
    public static readonly Color OnWorld = new Color(0xFFFFF8EAL);
    /// <summary>Vida: barra y corazón.</summary>
    public static readonly Color StatHp = new Color(0xFFD9473FL);
    /// <summary>Estamina: barra y rayo.</summary>
    public static readonly Color StatStamina = new Color(0xFF7BC25AL);
    /// <summary>Maná: barra y gota.</summary>
    public static readonly Color StatMana = new Color(0xFF4A9BF0L);
    /// <summary>Saciedad: barra chica y presa.</summary>
    public static readonly Color StatFood = new Color(0xFFD9A441L);
    /// <summary>Armadura: escudo.</summary>
    public static readonly Color StatArmor = new Color(0xFF8FA3B5L);
    /// <summary>Complemento: amuleto y su gema.</summary>
    public static readonly Color StatTrinket = new Color(0xFFE0A63AL);
    public static readonly Color StatGem = new Color(0xFF3FA39AL);
}

/// <summary>Espacios (px a 1080 p, multiplicar por la escala).</summary>
public static partial class UiSpace
{
    public const double Xs = 4.0;
    public const double Sm = 8.0;
    public const double Md = 12.0;
    public const double Lg = 16.0;
    public const double Xl = 24.0;
    /// <summary>Margen de los bordes de la pantalla (zonas, `sistema_ui.md` §6).</summary>
    public const double Edge = 16.0;
}

/// <summary>
/// Radios de las esquinas: todo redondeado y suave (cuaderno), nunca
/// recto ni circular salvo los íconos de criatura y el radar.
/// </summary>
public static partial class UiRadius
{
    public const double Sm = 6.0;
    public const double Md = 10.0;
    public const double Lg = 16.0;
}

/// <summary>
/// Tamaños de texto (px a 1080 p). Cuatro roles y nada fuera de la
/// escala; el mínimo de lectura es 16 (`recursos.md` §8.1).
/// </summary>
public static partial class UiFontSize
{
    public const double Title = 26.0;
    public const double Subtitle = 20.0;
    public const double Body = 18.0;
    public const double Detail = 16.0;
    /// <summary>Solo para datos técnicos que no son lectura (contador de FPS).</summary>
    public const double Tiny = 13.0;
}

/// <summary>
/// Estilos de texto por rol. Jerarquía por tamaño y color; la negrita
/// solo en títulos y en la píldora de tecla.
/// </summary>
public static partial class UiText
{

    public static TextStyle _base(double size, double k, Color color, FontWeight weight = null, double height = 1.2)
    {
        weight ??= FontWeight.W500;
        return new TextStyle(color: color, fontSize: size * k, fontWeight: weight, height: height);
    }

    public static TextStyle Title(double k, Color color = null)
    {
        color ??= UiColors.Ink;
        return _base(UiFontSize.Title, k, color, weight: FontWeight.W700);
    }

    public static TextStyle Subtitle(double k, Color color = null)
    {
        color ??= UiColors.Ink;
        return _base(UiFontSize.Subtitle, k, color, weight: FontWeight.W700);
    }

    public static TextStyle Body(double k, Color color = null)
    {
        color ??= UiColors.Ink;
        return _base(UiFontSize.Body, k, color, height: 1.3);
    }

    public static TextStyle Detail(double k, Color color = null)
    {
        color ??= UiColors.InkMuted;
        return _base(UiFontSize.Detail, k, color, height: 1.3);
    }

    /// <summary>Rótulo chico arriba de una tarjeta («Primeros pasos · 3 de 9»).</summary>
    public static TextStyle Label(double k, Color color = null)
    {
        color ??= UiColors.GoldInk;
        return _base(UiFontSize.Detail, k, color, weight: FontWeight.W700);
    }

    /// <summary>Texto de la píldora de tecla.</summary>
    public static TextStyle Key(double k, Color color = null)
    {
        color ??= UiColors.Ink;
        return _base(UiFontSize.Detail, k, color, weight: FontWeight.W700, height: 1.0);
    }
}

/// <summary>Sombras: suaves y azuladas.</summary>
public static partial class UiShadows
{
    /// <summary>Para texto claro dibujado directo sobre el mundo.</summary>
    public static readonly DartList<Shadow> Text = DartList<Shadow>.Unmodifiable(new Shadow[]
    {
        new Shadow(color: new Color(0x992B3A55L), blurRadius: 6.0),
        new Shadow(color: new Color(0x662B3A55L), blurRadius: 2.0, offset: new Offset(0.0, 1.0)),
    });

    public static DartList<BoxShadow> Card(double k)
    {
        return DartList<BoxShadow>.Of(new BoxShadow[]
        {
            new BoxShadow(color: UiColors.Shadow, blurRadius: 10L * k, offset: new Offset(0.0, 3L * k)),
        });
    }
}

/// <summary>Tiempos: nada aparece ni se va de golpe.</summary>
public static partial class UiMotion
{
    /// <summary>Entrar (fundido + deslizamiento corto).</summary>
    public static readonly DartDuration Enter = new DartDuration(milliseconds: 250L);
    /// <summary>Irse (fundido).</summary>
    public static readonly DartDuration Exit = new DartDuration(milliseconds: 400L);
    /// <summary>Cambiar de contenido dentro de algo que ya está (paso de la guía).</summary>
    public static readonly DartDuration Change = new DartDuration(milliseconds: 300L);
    /// <summary>Respuesta a una tecla (rueda, foco): rápido pero no instantáneo.</summary>
    public static readonly DartDuration Quick = new DartDuration(milliseconds: 140L);
    public static readonly Cubic CurveIn = Curves.EaseOutCubic;
    public static readonly Cubic CurveOut = Curves.EaseInCubic;
}
