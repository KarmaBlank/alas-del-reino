import 'helper_jobs.dart';

/// Una persona contratada para trabajar en una base (`granja.md` §9.4):
/// un pariente de un vecino de una aldea. Lo decide el anfitrión y todas
/// las PCs la tienen igual.
class FarmHand {
  FarmHand({
    required this.id,
    required this.name,
    required this.tint,
    required this.base,
    required this.from,
    required this.who,
    this.task = HelperTask.all,
    this.hiredAt = 0,
    this.trade = HandTrade.campo,
  });

  final int id;
  final String name;

  /// Color de la ropa (0xRRGGBB, el del vecino que la recomendó).
  final int tint;

  /// Base donde trabaja.
  int base;

  /// Id del vecino que la recomendó (cada uno recomienda a uno solo).
  final String from;

  /// Quién la contrató (su PC la hace trabajar, §9.6).
  final String who;

  /// La tarea asignada (§9.2, `HelperTask`).
  String task;

  /// Hora del mundo en que llegó (entra con fundido).
  final double hiredAt;

  /// Su oficio (§9.7): qué sabe hacer.
  final HandTrade trade;

  Set<FarmJob> get skills => HelperJobs.trade(trade);

  Set<FarmJob> get jobs => HelperJobs.active(skills, task);

  Map<String, Object?> toJson() => {
        'i': id,
        'n': name,
        'c': tint,
        'b': base,
        'de': from,
        'j': who,
        'ta': task,
        'h': hiredAt,
        if (trade != HandTrade.campo) 'of': trade.name,
      };

  static FarmHand? fromJson(Object? m) {
    if (m is! Map) return null;
    final id = (m['i'] as num?)?.toInt();
    final name = m['n'] as String?;
    if (id == null || name == null) return null;
    return FarmHand(
      id: id,
      name: name,
      tint: (m['c'] as num?)?.toInt() ?? 0x8a6a4a,
      base: (m['b'] as num?)?.toInt() ?? 0,
      from: m['de'] as String? ?? '',
      who: '${m['j'] ?? ''}',
      task: m['ta'] as String? ?? HelperTask.all,
      hiredAt: (m['h'] as num?)?.toDouble() ?? 0,
      trade: HandTrade.values.asNameMap()[m['of']] ?? HandTrade.campo,
    );
  }
}
