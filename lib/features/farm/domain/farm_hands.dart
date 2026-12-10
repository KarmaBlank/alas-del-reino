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
    this.skin,
    this.tall = 1,
    this.wide = 1,
    this.village = '',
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

  /// Aldeana reclutada (`aldeas_y_liga.md` §15): piel (0xRRGGBB; null,
  /// la de la malla), cuerpo de su raza (relativo a `PersonMesh`) y el
  /// nombre de su aldea. [from] es entonces el id de la aldeana misma.
  final int? skin;
  final double tall, wide;
  final String village;

  /// Se mudó ella misma (y no un pariente de §9.4): necesita cama.
  bool get recruit => village.isNotEmpty;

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
        if (skin != null) 'pi': skin,
        if (tall != 1) 'al': tall,
        if (wide != 1) 'an': wide,
        if (village.isNotEmpty) 'ald': village,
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
      skin: (m['pi'] as num?)?.toInt(),
      tall: (m['al'] as num?)?.toDouble() ?? 1,
      wide: (m['an'] as num?)?.toDouble() ?? 1,
      village: m['ald'] as String? ?? '',
    );
  }
}
