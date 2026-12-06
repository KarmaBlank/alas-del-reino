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
    return Container(
      constraints: BoxConstraints(minWidth: 26 * k, minHeight: 26 * k),
      alignment: Alignment.center,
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
      child: Text(label, style: UiText.key(k)),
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
