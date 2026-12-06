import 'package:flutter/foundation.dart';
import 'package:material_ui/material_ui.dart';

import 'race_controller.dart';

/// Arriba al centro: cuenta regresiva grande, tiempo, aro y lugar; al
/// terminar, el podio de la sala.
class RaceHudView extends StatelessWidget {
  const RaceHudView({super.key, required this.hud});

  final ValueListenable<RaceHud?> hud;

  @override
  Widget build(BuildContext context) {
    return ValueListenableBuilder<RaceHud?>(
      valueListenable: hud,
      builder: (context, h, _) {
        if (h == null) return const SizedBox.shrink();
        const shadow = [Shadow(blurRadius: 8, color: Colors.black54)];
        final podium = h.podium;
        final column = Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Text(
              h.time,
              style: const TextStyle(
                fontSize: 30,
                fontWeight: FontWeight.w600,
                color: Colors.white,
                shadows: shadow,
                fontFeatures: [FontFeature.tabularFigures()],
              ),
            ),
            Text(
              h.racers > 1
                  ? 'Aro ${h.ring}/${h.rings} · ${h.place}.º de ${h.racers}'
                  : 'Aro ${h.ring}/${h.rings}',
              style: const TextStyle(
                  fontSize: 15, color: Colors.white, shadows: shadow),
            ),
            // Flecha al próximo aro: siempre sabes hacia dónde ir.
            if (h.arrow != null)
              Padding(
                padding: const EdgeInsets.only(top: 6),
                child: Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Transform.rotate(
                      angle: h.arrow!,
                      child: const Icon(Icons.navigation,
                          size: 34, color: Color(0xFFFFC233), shadows: shadow),
                    ),
                    const SizedBox(width: 6),
                    Text(
                      '${h.distance ?? ''}'
                      '${h.climb > 0 ? ' ▲' : h.climb < 0 ? ' ▼' : ''}',
                      style: const TextStyle(
                          fontSize: 14, color: Colors.white, shadows: shadow),
                    ),
                  ],
                ),
              ),
            // Poder (Q), escudo y aletazo (F).
            if (h.power != null || h.shield || h.slapReady)
              Padding(
                padding: const EdgeInsets.only(top: 6),
                child: Text(
                  [
                    if (h.power != null) 'Q: ${h.power}',
                    if (h.shield) 'Escudo activo',
                    if (h.slapReady) 'F: aletazo',
                  ].join('   ·   '),
                  style: const TextStyle(
                      fontSize: 13,
                      color: Color(0xFF9FF0FF),
                      shadows: shadow),
                ),
              ),
            if (h.notice != null)
              Padding(
                padding: const EdgeInsets.only(top: 8),
                child: Text(
                  h.notice!,
                  style: const TextStyle(
                      fontSize: 20,
                      fontWeight: FontWeight.w600,
                      color: Colors.white,
                      shadows: shadow),
                ),
              ),
            if (h.countdown != null)
              Padding(
                padding: const EdgeInsets.only(top: 80),
                child: Text(
                  h.countdown!,
                  style: const TextStyle(
                    fontSize: 96,
                    fontWeight: FontWeight.w700,
                    color: Color(0xFFFFE08A),
                    shadows: shadow,
                  ),
                ),
              ),
            if (podium != null)
              Container(
                margin: const EdgeInsets.only(top: 24),
                padding: const EdgeInsets.all(16),
                decoration: BoxDecoration(
                  color: Colors.black.withValues(alpha: 0.45),
                  borderRadius: BorderRadius.circular(12),
                ),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    const Text('Llegada',
                        style: TextStyle(
                            fontSize: 18,
                            color: Color(0xFFFFE08A),
                            fontWeight: FontWeight.w600)),
                    const SizedBox(height: 8),
                    for (var i = 0; i < podium.length; i++)
                      Text(
                        '${i + 1}. ${podium[i].name} · ${podium[i].time}',
                        style: const TextStyle(
                            fontSize: 15, color: Colors.white),
                      ),
                    if (h.best != null)
                      Padding(
                        padding: const EdgeInsets.only(top: 4),
                        child: Text('Tu récord aquí: ${h.best}',
                            style: const TextStyle(
                                fontSize: 13, color: Color(0xFF9FF0FF))),
                      ),
                    const SizedBox(height: 6),
                    const Text('C: revancha · N: otra vez desde el santuario',
                        style: TextStyle(fontSize: 11, color: Colors.white54)),
                  ],
                ),
              ),
          ],
        );
        return Stack(
          children: [
            // Neblina: la pantalla se nubla un momento.
            Positioned.fill(
              child: AnimatedOpacity(
                opacity: h.fogged ? 0.55 : 0,
                duration: const Duration(milliseconds: 250),
                child: const ColoredBox(color: Color(0xFFE8EDF4)),
              ),
            ),
            Positioned(
              left: 0,
              right: 0,
              top: 16,
              child: column,
            ),
          ],
        );
      },
    );
  }
}
