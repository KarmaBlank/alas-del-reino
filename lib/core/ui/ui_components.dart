import 'package:material_ui/material_ui.dart';

import 'ui_tokens.dart';

/// Componentes base del sistema «Cuaderno de viaje» (`docs/specs/ui.md`).
/// Todos leen [UiScale.of] para crecer con la ventana.

/// Tarjeta de papel: la superficie de casi todo (avisos, guía, paneles).
/// Borde de tinta suave, esquinas redondeadas y sombra azulada.
class UiCard extends StatelessWidget {
  const UiCard({
    super.key,
    required this.child,
    this.padding,
    this.radius = UiRadius.md,
    this.width,
    this.highlight = 0,
    this.shadow = true,
  });

  final Widget child;
  final EdgeInsetsGeometry? padding;
  final double radius;
  final double? width;

  /// 0 = borde de tinta suave; 1 = borde de oro (elegido o pulso).
  final double highlight;
  final bool shadow;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final h = highlight.clamp(0.0, 1.0);
    return Container(
      width: width == null ? null : width! * k,
      padding: padding ??
          EdgeInsets.symmetric(
              horizontal: UiSpace.md * k, vertical: UiSpace.sm * k),
      decoration: BoxDecoration(
        color: UiColors.paper,
        borderRadius: BorderRadius.circular(radius * k),
        border: Border.all(
          color: Color.lerp(UiColors.inkSoft, UiColors.gold, h)!,
          width: (1.6 + 1.2 * h) * k,
        ),
        boxShadow: shadow ? UiShadows.card(k) : null,
      ),
      child: child,
    );
  }
}

/// Píldora de tecla: «E», «Tab», «Mantén clic». Papel sólido, borde de
/// tinta y texto en negrita; siempre al lado de la acción que hace.
class UiKey extends StatelessWidget {
  const UiKey(this.label, {super.key});
  final String label;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    // Sin `alignment` en el Container: con él la píldora se estira a todo
    // el alto que le dé una fila (se veía como una columna).
    return Container(
      constraints: BoxConstraints(minWidth: 26 * k, minHeight: 26 * k),
      padding: EdgeInsets.symmetric(horizontal: 7 * k, vertical: 3 * k),
      decoration: BoxDecoration(
        color: UiColors.paperSolid,
        borderRadius: BorderRadius.circular(UiRadius.sm * k),
        border: Border.all(color: UiColors.ink, width: 1.4 * k),
        // Borde de abajo más grueso: parece una tecla.
        boxShadow: [
          BoxShadow(color: UiColors.inkSoft, offset: Offset(0, 2 * k)),
        ],
      ),
      child: Align(
        widthFactor: 1,
        heightFactor: 1,
        child: Text(label, style: UiText.key(k)),
      ),
    );
  }
}

/// Una acción con su tecla: [UiKey] + texto en una línea.
class UiKeyHint extends StatelessWidget {
  const UiKeyHint({super.key, required this.keyLabel, required this.action});
  final String keyLabel;
  final String action;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return Row(mainAxisSize: MainAxisSize.min, children: [
      UiKey(keyLabel),
      SizedBox(width: UiSpace.sm * k),
      Text(action, style: UiText.body(k)),
    ]);
  }
}

/// Partes de un aviso con teclas, escrito como en los specs:
/// `'E  Recoger piedra  ·  Clic  Cortar'` (dos espacios entre la tecla y
/// la acción; `  ·  ` entre acciones). Una parte sin dos espacios, o con
/// una «tecla» de más de 14 letras, es texto suelto (`key == null`).
List<({String? key, String text})> parseKeyHints(String text) => [
      for (final part in text.split('  ·  '))
        if (part.trim().isNotEmpty)
          () {
            final i = part.indexOf('  ');
            if (i <= 0 || i > 14) return (key: null, text: part.trim());
            final rest = part.substring(i).trim();
            if (rest.isEmpty) return (key: null, text: part.trim());
            return (key: part.substring(0, i).trim(), text: rest);
          }(),
    ];

/// Aviso de interacción bajo la mira (`recursos.md` §5.1): una tarjeta
/// chica con píldoras de tecla. Acepta el formato de [parseKeyHints].
class UiPrompt extends StatelessWidget {
  const UiPrompt(this.text, {super.key});
  final String text;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final parts = parseKeyHints(text);
    final children = <Widget>[];
    for (var i = 0; i < parts.length; i++) {
      if (i > 0) children.add(SizedBox(width: UiSpace.lg * k));
      final p = parts[i];
      children.add(p.key == null
          ? Text(p.text, style: UiText.body(k))
          : UiKeyHint(keyLabel: p.key!, action: p.text));
    }
    return UiCard(
      padding: EdgeInsets.symmetric(
          horizontal: UiSpace.md * k, vertical: UiSpace.xs * k + 1),
      child: Row(mainAxisSize: MainAxisSize.min, children: children),
    );
  }
}

/// Aviso corto de una línea (arriba al centro): franja de color a la
/// izquierda según el tipo y el texto. Lo decide quien lo muestra; el
/// tipo nunca va solo por color (el texto lo dice).
class UiToast extends StatelessWidget {
  const UiToast(this.text, {super.key, this.accent = UiColors.gold});
  final String text;
  final Color accent;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return UiCard(
      padding: EdgeInsets.zero,
      child: IntrinsicHeight(
        child: Row(mainAxisSize: MainAxisSize.min, children: [
          Container(
            width: 4 * k,
            margin: EdgeInsets.symmetric(vertical: UiSpace.xs * k),
            decoration: BoxDecoration(
              color: accent,
              borderRadius: BorderRadius.circular(2 * k),
            ),
          ),
          Padding(
            padding: EdgeInsets.fromLTRB(UiSpace.sm * k, UiSpace.xs * k,
                UiSpace.md * k, UiSpace.xs * k),
            child: Text(text, style: UiText.body(k)),
          ),
        ]),
      ),
    );
  }
}

/// Panel modal (F1, Códice, inventario): velo azul noche, tarjeta grande,
/// título, pista de cierre y contenido. Entra y sale con fundido.
class UiPanel extends StatelessWidget {
  const UiPanel({
    super.key,
    required this.open,
    required this.title,
    required this.child,
    this.closeHint = 'Esc cerrar',
    this.onClose,
    this.maxWidth = 980,
    this.maxHeight = 680,
  });

  final bool open;
  final String title;
  final String closeHint;
  final Widget child;
  final VoidCallback? onClose;
  final double maxWidth, maxHeight;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return AnimatedOpacity(
      opacity: open ? 1 : 0,
      duration: open ? UiMotion.enter : UiMotion.quick,
      curve: open ? UiMotion.curveIn : UiMotion.curveOut,
      child: IgnorePointer(
        ignoring: !open,
        child: GestureDetector(
          onTap: onClose,
          child: Container(
            color: UiColors.scrim,
            alignment: Alignment.center,
            child: GestureDetector(
              // Un clic dentro de la tarjeta no la cierra.
              onTap: () {},
              child: Container(
                constraints: BoxConstraints(
                    maxWidth: maxWidth * k, maxHeight: maxHeight * k),
                margin: EdgeInsets.all(UiSpace.xl * k),
                padding: EdgeInsets.all(UiSpace.xl * k),
                decoration: BoxDecoration(
                  color: UiColors.paperSolid,
                  borderRadius: BorderRadius.circular(UiRadius.lg * k),
                  border: Border.all(color: UiColors.inkSoft, width: 1.6 * k),
                  boxShadow: UiShadows.card(k),
                ),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Row(
                      crossAxisAlignment: CrossAxisAlignment.baseline,
                      textBaseline: TextBaseline.alphabetic,
                      children: [
                        Expanded(child: Text(title, style: UiText.title(k))),
                        Text(closeHint, style: UiText.detail(k)),
                      ],
                    ),
                    SizedBox(height: UiSpace.md * k),
                    Flexible(child: child),
                  ],
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

/// Título de sección dentro de un panel: subtítulo en oro oscuro y una
/// línea fina de tinta tenue debajo.
class UiSectionTitle extends StatelessWidget {
  const UiSectionTitle(this.text, {super.key});
  final String text;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return Container(
      padding: EdgeInsets.only(bottom: UiSpace.xs * k),
      margin: EdgeInsets.only(bottom: UiSpace.sm * k),
      decoration: BoxDecoration(
        border: Border(
            bottom: BorderSide(color: UiColors.inkFaint, width: 1 * k)),
      ),
      child: Text(text, style: UiText.subtitle(k, color: UiColors.goldInk)),
    );
  }
}

/// Muestra u oculta con fundido (nada aparece de golpe). Con `visible`
/// en falso y el fundido terminado, no dibuja nada.
class UiFade extends StatelessWidget {
  const UiFade({super.key, required this.visible, required this.child});
  final bool visible;
  final Widget child;

  @override
  Widget build(BuildContext context) => AnimatedOpacity(
        opacity: visible ? 1 : 0,
        duration: visible ? UiMotion.enter : UiMotion.exit,
        curve: visible ? UiMotion.curveIn : UiMotion.curveOut,
        child: child,
      );
}

/// Botón de papel. `primary`: relleno de oro (la acción principal del
/// panel, una sola); si no, papel con borde de tinta. Desactivado: tinta
/// de `missing` y sin relleno (el motivo va en texto al lado, R5).
class UiButton extends StatelessWidget {
  const UiButton({
    super.key,
    required this.label,
    this.primary = false,
    this.enabled = true,
    this.onTapDown,
    this.onTapUp,
    this.onTapCancel,
    this.onTap,
  });

  final String label;
  final bool primary, enabled;
  final GestureTapDownCallback? onTapDown;
  final GestureTapUpCallback? onTapUp;
  final VoidCallback? onTapCancel;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final fill = !enabled
        ? Colors.transparent
        : primary
            ? UiColors.gold.withValues(alpha: 0.85)
            : UiColors.paperSolid;
    return MouseRegion(
      cursor: enabled ? SystemMouseCursors.click : MouseCursor.defer,
      child: GestureDetector(
        onTapDown: enabled ? onTapDown : null,
        onTapUp: enabled ? onTapUp : null,
        onTapCancel: enabled ? onTapCancel : null,
        onTap: enabled ? onTap : null,
        child: AnimatedContainer(
          duration: UiMotion.quick,
          padding: EdgeInsets.symmetric(
              horizontal: UiSpace.lg * k, vertical: UiSpace.sm * k),
          decoration: BoxDecoration(
            color: fill,
            borderRadius: BorderRadius.circular(UiRadius.md * k),
            border: Border.all(
                color: enabled ? UiColors.ink : UiColors.missing,
                width: 1.4 * k),
            boxShadow: enabled
                ? [BoxShadow(color: UiColors.inkSoft, offset: Offset(0, 2 * k))]
                : null,
          ),
          child: Text(label,
              style: UiText.body(k,
                      color: enabled ? UiColors.ink : UiColors.missing)
                  .copyWith(fontWeight: FontWeight.w700)),
        ),
      ),
    );
  }
}

/// Pestaña o filtro en forma de píldora; la elegida con fondo de oro
/// suave y borde de oro.
class UiChip extends StatelessWidget {
  const UiChip({
    super.key,
    required this.label,
    required this.selected,
    this.onTap,
  });

  final String label;
  final bool selected;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return MouseRegion(
      cursor: SystemMouseCursors.click,
      child: GestureDetector(
        onTap: onTap,
        child: AnimatedContainer(
          duration: UiMotion.quick,
          padding: EdgeInsets.symmetric(
              horizontal: UiSpace.md * k, vertical: UiSpace.xs * k),
          decoration: BoxDecoration(
            color: selected
                ? UiColors.gold.withValues(alpha: 0.3)
                : Colors.transparent,
            borderRadius: BorderRadius.circular(UiRadius.lg * k),
            border: Border.all(
                color: selected ? UiColors.gold : UiColors.inkSoft,
                width: (selected ? 2 : 1.2) * k),
          ),
          child: Text(label, style: UiText.detail(k, color: UiColors.ink)),
        ),
      ),
    );
  }
}

/// Fila de pistas de teclas al pie de un panel:
/// `[Clic] tomar  [Q] tirar …` en Detalle. Reemplaza las líneas largas
/// de texto con teclas (R8).
class UiKeyLegend extends StatelessWidget {
  const UiKeyLegend(this.items, {super.key});

  /// (tecla, acción).
  final List<(String, String)> items;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return Wrap(
      spacing: UiSpace.md * k,
      runSpacing: UiSpace.xs * k,
      children: [
        for (final (key, what) in items)
          Row(mainAxisSize: MainAxisSize.min, children: [
            UiKey(key),
            SizedBox(width: UiSpace.xs * k),
            Text(what, style: UiText.detail(k)),
          ]),
      ],
    );
  }
}

/// Entra con fundido y un deslizamiento corto al montarse (para piezas
/// que el padre agrega y quita; la salida la hace un `AnimatedSwitcher`
/// del padre).
class UiEnter extends StatelessWidget {
  const UiEnter({super.key, required this.child, this.offset = 14});
  final Widget child;

  /// Píxeles a 1080p que se desliza hacia arriba al entrar.
  final double offset;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return TweenAnimationBuilder<double>(
      tween: Tween(begin: 0, end: 1),
      duration: UiMotion.enter,
      curve: UiMotion.curveIn,
      child: child,
      builder: (context, t, child) => Opacity(
        opacity: t,
        child: Transform.translate(
            offset: Offset(0, offset * k * (1 - t)), child: child),
      ),
    );
  }
}

/// Tema de Material sobre papel: campos, botones, deslizadores e
/// interruptores toman la tinta, el oro y los tamaños del sistema. Va
/// alrededor de los paneles que usan widgets de Material (inicio, sala,
/// ajustes) para que no salgan con el tema oscuro de la app.
class UiPaperTheme extends StatelessWidget {
  const UiPaperTheme({super.key, required this.child});
  final Widget child;

  static ThemeData of(BuildContext context) {
    final k = UiScale.of(context);
    final scheme = ColorScheme.fromSeed(
      seedColor: UiColors.gold,
      brightness: Brightness.light,
    ).copyWith(
      primary: UiColors.goldInk,
      onPrimary: UiColors.paperSolid,
      primaryContainer: UiColors.gold,
      onPrimaryContainer: UiColors.ink,
      secondaryContainer: UiColors.paperDeep,
      onSecondaryContainer: UiColors.ink,
      surface: UiColors.paperSolid,
      onSurface: UiColors.ink,
      onSurfaceVariant: UiColors.inkMuted,
      outline: UiColors.inkSoft,
      outlineVariant: UiColors.inkFaint,
      error: UiColors.ember,
    );
    final base = ThemeData(colorScheme: scheme, brightness: Brightness.light);
    final body = UiText.body(k);
    final detail = UiText.detail(k);
    return base.copyWith(
      textTheme: base.textTheme.copyWith(
        headlineSmall: UiText.title(k),
        titleLarge: UiText.title(k),
        titleMedium: UiText.subtitle(k),
        titleSmall: UiText.body(k).copyWith(fontWeight: FontWeight.w700),
        bodyLarge: body,
        bodyMedium: body,
        bodySmall: detail,
        labelLarge: body.copyWith(fontWeight: FontWeight.w700),
      ),
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: UiColors.paperSolid,
        labelStyle: detail,
        border: OutlineInputBorder(
          borderRadius: BorderRadius.circular(UiRadius.md * k),
          borderSide: const BorderSide(color: UiColors.inkSoft),
        ),
        enabledBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(UiRadius.md * k),
          borderSide: const BorderSide(color: UiColors.inkSoft),
        ),
        focusedBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(UiRadius.md * k),
          borderSide: const BorderSide(color: UiColors.gold, width: 2),
        ),
      ),
      filledButtonTheme: FilledButtonThemeData(
        style: FilledButton.styleFrom(
          backgroundColor: UiColors.gold,
          foregroundColor: UiColors.ink,
          textStyle: body.copyWith(fontWeight: FontWeight.w700),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(UiRadius.md * k),
            side: const BorderSide(color: UiColors.ink, width: 1.4),
          ),
        ),
      ),
      outlinedButtonTheme: OutlinedButtonThemeData(
        style: OutlinedButton.styleFrom(
          foregroundColor: UiColors.ink,
          textStyle: body.copyWith(fontWeight: FontWeight.w700),
          side: const BorderSide(color: UiColors.ink, width: 1.4),
          shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(UiRadius.md * k)),
        ),
      ),
      textButtonTheme: TextButtonThemeData(
        style: TextButton.styleFrom(
          foregroundColor: UiColors.goldInk,
          textStyle: body.copyWith(fontWeight: FontWeight.w700),
        ),
      ),
      sliderTheme: const SliderThemeData(
        activeTrackColor: UiColors.goldInk,
        inactiveTrackColor: UiColors.paperDeep,
        thumbColor: UiColors.gold,
      ),
      switchTheme: SwitchThemeData(
        thumbColor: WidgetStateProperty.resolveWith((s) =>
            s.contains(WidgetState.selected)
                ? UiColors.gold
                : UiColors.paperSolid),
        trackColor: WidgetStateProperty.resolveWith((s) =>
            s.contains(WidgetState.selected)
                ? UiColors.goldInk
                : UiColors.paperDeep),
      ),
      progressIndicatorTheme:
          const ProgressIndicatorThemeData(color: UiColors.goldInk),
      iconTheme: const IconThemeData(color: UiColors.ink),
    );
  }

  @override
  Widget build(BuildContext context) =>
      Theme(data: of(context), child: child);
}
