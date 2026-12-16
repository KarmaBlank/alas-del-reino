import 'package:material_ui/material_ui.dart';

/// Tokens del sistema de UI «Cuaderno de viaje» (`docs/specs/ui.md`,
/// `docs/design/sistema_ui.md`). Todo lo que se dibuja en la interfaz
/// toma de aquí colores, tamaños, espacios, radios, sombras y tiempos:
/// nunca un número suelto.
///
/// Las medidas están en píxeles nominales a 1080 p; se multiplican por
/// [UiScale.of] (alto de la ventana / 1080, entre 0,7 y 1,6).

/// Escala de la UI con el alto de la ventana (1 a 1080 p).
abstract final class UiScale {
  /// Tamaño de la interfaz que elige el jugador (Opciones ›
  /// Accesibilidad, `ui.md` §13.3): multiplica la escala de la ventana.
  static double user = 1;

  static const userMin = 0.8, userMax = 1.4;

  static double of(BuildContext context) =>
      (MediaQuery.sizeOf(context).height / 1080).clamp(0.7, 1.6) * user;
}

/// La paleta: papel cálido, tinta marrón, oro de acento y sombras
/// azuladas (Ghibli / BotW). Ningún negro puro ni neón.
abstract final class UiColors {
  /// Papel de las tarjetas (92 % opaco, `recursos.md` §8.1).
  static const paper = Color(0xEBF5EBD1);

  /// Papel sin transparencia (píldoras de tecla, campos).
  static const paperSolid = Color(0xFFF5EBD1);

  /// Papel más oscuro para lo hundido o elegido sin oro (filas, pestañas).
  static const paperDeep = Color(0xFFE9DCBC);

  /// Tinta principal (texto y bordes fuertes).
  static const ink = Color(0xFF3D2E1F);

  /// Tinta suave: bordes de tarjeta. Como texto no llega a 4,5:1:
  /// para texto secundario va [inkMuted].
  static const inkSoft = Color(0x993D2E1F);

  /// Texto secundario (rol Detalle): 5,4:1 sobre el papel.
  static const inkMuted = Color(0xFF6E5C48);

  /// Tinta tenue: pistas de teclas al pie, separadores.
  static const inkFaint = Color(0x663D2E1F);

  /// Lo que falta o no alcanza (ingredientes): 3,6:1, la regla de lo
  /// desactivado (antes 0xFF9A9083, 2,6:1).
  static const missing = Color(0xFF857868);

  /// Oro: lo elegido, lo nuevo, el progreso. Solo como acento.
  static const gold = Color(0xFFE0A63A);

  /// Oro oscuro para texto sobre papel (contraste ≥ 4,5:1).
  static const goldInk = Color(0xFF8A5A12);

  /// Azul de acuarela para las teclas y lo que se puede hacer.
  static const sky = Color(0xFF2F5E7E);

  /// Verde musgo: logro, vínculo, «listo».
  static const moss = Color(0xFF436B31);

  /// Teja: peligro o falta (sin vida, no alcanza). Nunca solo el color:
  /// va con texto o ícono.
  static const ember = Color(0xFFB0412E);

  /// Sombra azulada (nunca gris ni negra) bajo tarjetas y textos sobre
  /// el mundo.
  static const shadow = Color(0x402B3A55);

  /// Velo de fondo de los paneles modales: azul noche, no negro.
  static const scrim = Color(0x66141E2E);

  /// Texto claro sobre el mundo (números de la barra, carreras): siempre
  /// con [UiShadows.text].
  static const onWorld = Color(0xFFFFF8EA);

  // Colores de estado (`iconografia.md` §2 I6): las barras y sus íconos.
  // `HudIconPalette` (Dart puro) lleva los mismos valores; un test los ata.

  /// Vida: barra y corazón.
  static const statHp = Color(0xFFD9473F);

  /// Estamina: barra y rayo.
  static const statStamina = Color(0xFF7BC25A);

  /// Maná: barra (todavía sin ícono).
  static const statMana = Color(0xFF4A9BF0);

  /// Saciedad: barra chica y presa.
  static const statFood = Color(0xFFD9A441);

  /// Armadura: escudo.
  static const statArmor = Color(0xFF8FA3B5);

  /// Complemento: amuleto y su gema.
  static const statTrinket = Color(0xFFE0A63A);
  static const statGem = Color(0xFF3FA39A);
}

/// Espacios (px a 1080 p, multiplicar por la escala).
abstract final class UiSpace {
  static const double xs = 4;
  static const double sm = 8;
  static const double md = 12;
  static const double lg = 16;
  static const double xl = 24;

  /// Margen de los bordes de la pantalla (zonas, `sistema_ui.md` §6).
  static const double edge = 16;
}

/// Radios de las esquinas: todo redondeado y suave (cuaderno), nunca
/// recto ni circular salvo los íconos de criatura y el radar.
abstract final class UiRadius {
  static const double sm = 6;
  static const double md = 10;
  static const double lg = 16;
}

/// Tamaños de texto (px a 1080 p). Cuatro roles y nada fuera de la
/// escala; el mínimo de lectura es 16 (`recursos.md` §8.1).
abstract final class UiFontSize {
  static const double title = 26;
  static const double subtitle = 20;
  static const double body = 18;
  static const double detail = 16;

  /// Solo para datos técnicos que no son lectura (contador de FPS).
  static const double tiny = 13;
}

/// Estilos de texto por rol. Jerarquía por tamaño y color; la negrita
/// solo en títulos y en la píldora de tecla.
abstract final class UiText {
  static TextStyle _base(double size, double k, Color color,
          {FontWeight weight = FontWeight.w500, double height = 1.2}) =>
      TextStyle(
        color: color,
        fontSize: size * k,
        fontWeight: weight,
        height: height,
      );

  static TextStyle title(double k, {Color color = UiColors.ink}) =>
      _base(UiFontSize.title, k, color, weight: FontWeight.w700);

  static TextStyle subtitle(double k, {Color color = UiColors.ink}) =>
      _base(UiFontSize.subtitle, k, color, weight: FontWeight.w700);

  static TextStyle body(double k, {Color color = UiColors.ink}) =>
      _base(UiFontSize.body, k, color, height: 1.3);

  static TextStyle detail(double k, {Color color = UiColors.inkMuted}) =>
      _base(UiFontSize.detail, k, color, height: 1.3);

  /// Rótulo chico arriba de una tarjeta («Primeros pasos · 3 de 9»).
  static TextStyle label(double k, {Color color = UiColors.goldInk}) =>
      _base(UiFontSize.detail, k, color, weight: FontWeight.w700);

  /// Texto de la píldora de tecla.
  static TextStyle key(double k, {Color color = UiColors.ink}) =>
      _base(UiFontSize.detail, k, color, weight: FontWeight.w700, height: 1);
}

/// Sombras: suaves y azuladas.
abstract final class UiShadows {
  static List<BoxShadow> card(double k) => [
        BoxShadow(
          color: UiColors.shadow,
          blurRadius: 10 * k,
          offset: Offset(0, 3 * k),
        ),
      ];

  /// Para texto claro dibujado directo sobre el mundo.
  static const text = [
    Shadow(color: Color(0x992B3A55), blurRadius: 6),
    Shadow(color: Color(0x662B3A55), blurRadius: 2, offset: Offset(0, 1)),
  ];
}

/// Tiempos: nada aparece ni se va de golpe.
abstract final class UiMotion {
  /// Entrar (fundido + deslizamiento corto).
  static const enter = Duration(milliseconds: 250);

  /// Irse (fundido).
  static const exit = Duration(milliseconds: 400);

  /// Cambiar de contenido dentro de algo que ya está (paso de la guía).
  static const change = Duration(milliseconds: 300);

  /// Respuesta a una tecla (rueda, foco): rápido pero no instantáneo.
  static const quick = Duration(milliseconds: 140);

  static const curveIn = Curves.easeOutCubic;
  static const curveOut = Curves.easeInCubic;
}
