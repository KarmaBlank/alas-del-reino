import 'package:material_ui/material_ui.dart';

/// Aviso chico centrado abajo (`ui.md` §13.9): «HUD oculto · F10 para
/// mostrar» o «Herramientas de desarrollo: prendelas en Ajustes». Se ve
/// [show] segundos y se desvanece en el último 0,4 s. Solo lo prende una
/// tecla del jugador: las fotos (`--foto`) ocultan el HUD por código y no
/// lo llaman, así que no sale en ellas.
class KeyNoticeController extends ChangeNotifier {
  String text = '';
  Duration duration = Duration.zero;
  int _pulse = 0;
  int get pulse => _pulse;

  void show(String message, Duration d) {
    text = message;
    duration = d;
    _pulse++;
    notifyListeners();
  }
}

/// Lo que dice el aviso al ocultar el HUD.
const hudHiddenNotice = 'HUD oculto · F10 para mostrar';

/// Lo que dice el aviso de F9 con las herramientas apagadas.
const devToolsOffNotice = 'Herramientas de desarrollo: prendelas en Ajustes';

class KeyNotice extends StatefulWidget {
  const KeyNotice({super.key, required this.controller});
  final KeyNoticeController controller;

  @override
  State<KeyNotice> createState() => _KeyNoticeState();
}

class _KeyNoticeState extends State<KeyNotice>
    with SingleTickerProviderStateMixin {
  late final AnimationController _t = AnimationController(vsync: this);

  @override
  void initState() {
    super.initState();
    widget.controller.addListener(_restart);
  }

  void _restart() {
    _t.duration = widget.controller.duration;
    _t.forward(from: 0);
    setState(() {});
  }

  @override
  void dispose() {
    widget.controller.removeListener(_restart);
    _t.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return IgnorePointer(
      child: AnimatedBuilder(
        animation: _t,
        builder: (context, _) {
          final ms = widget.controller.duration.inMilliseconds;
          if (!_t.isAnimating || ms == 0) return const SizedBox.shrink();
          // Opaco hasta 0,4 s antes del final; después se desvanece.
          final left = (1 - _t.value) * ms;
          final a = (left / 400).clamp(0.0, 1.0);
          return Align(
            alignment: const Alignment(0, 0.86),
            child: Opacity(
              opacity: a,
              child: DecoratedBox(
                decoration: BoxDecoration(
                  color: const Color(0xAA15171C),
                  borderRadius: BorderRadius.circular(8),
                ),
                child: Padding(
                  padding:
                      const EdgeInsets.symmetric(horizontal: 14, vertical: 7),
                  child: Text(
                    widget.controller.text,
                    style: const TextStyle(
                        color: Color(0xFFEDEBE4), fontSize: 14),
                  ),
                ),
              ),
            ),
          );
        },
      ),
    );
  }
}
