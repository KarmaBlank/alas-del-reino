import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import 'culture.dart';
import 'village.dart';
import 'village_progress.dart';

/// Una oferta de trueque (`aldeas_y_liga.md` §7).
class TradeOffer {
  const TradeOffer(this.id, this.give, this.giveCount, this.get, this.getCount);
  final String id;
  final String give;
  final int giveCount;
  final String get;
  final int getCount;

  String get label =>
      '${Items.of(give).name} ×$giveCount → '
      '${Items.of(get).name} ×$getCount';
}

/// Las reglas de las aldeas: charla, amistad, trueque, enseñanzas y
/// encargos. Todo sobre [VillageProgress]; nada de motor.
class VillageRules {
  /// Usos de cada oferta por día del mundo.
  static const tradesPerDay = 3;

  /// Amistad que piden la segunda oferta y la enseñanza del sabio.
  static const secondOfferAt = 30, teachAt = 60;

  static const talkGain = 5, tradeGain = 2, questGain = 15;

  /// Las ofertas de un comerciante (la segunda y la tercera se abren con
  /// la amistad).
  static List<TradeOffer> offers(Villager trader, Village v) {
    final c = Culture.of(v.culture);
    return [
      for (var i = 0; i < c.trades.length; i++)
        TradeOffer(
          '${trader.id}:t$i',
          c.trades[i].$1,
          c.trades[i].$2,
          c.trades[i].$3,
          c.trades[i].$4,
        ),
    ];
  }

  /// Cuántas ofertas ve el jugador (1, o todas con amistad ≥ 30).
  static int visibleOffers(Villager trader, VillageProgress p) =>
      p.friendOf(trader.id) >= secondOfferAt ? 3 : 1;

  /// Usos que quedan hoy de [o].
  static int usesLeft(TradeOffer o, VillageProgress p, int day) {
    final t = p.trades[o.id];
    if (t == null || t.$1 != day) return tradesPerDay;
    return tradesPerDay - t.$2;
  }

  /// Por qué no se puede (o null si se puede).
  static String? tradeBlocked(
    TradeOffer o,
    VillageProgress p,
    Inventory inv,
    int day,
  ) {
    if (usesLeft(o, p, day) <= 0) return 'Ya no le queda por hoy';
    if (inv.count(o.give) < o.giveCount) {
      return 'Te faltan ${o.giveCount - inv.count(o.give)} '
          '${Items.of(o.give).name.toLowerCase()}';
    }
    if (inv.roomFor(o.get) < o.getCount) return 'No tienes lugar';
    return null;
  }

  /// Hace el trueque; true si se hizo.
  static bool trade(
    TradeOffer o,
    Villager trader,
    VillageProgress p,
    Inventory inv,
    int day,
  ) {
    if (tradeBlocked(o, p, inv, day) != null) return false;
    inv.remove(o.give, o.giveCount);
    inv.add(o.get, o.getCount);
    final t = p.trades[o.id];
    p.trades[o.id] = (day, t == null || t.$1 != day ? 1 : t.$2 + 1);
    p.addFriend(trader.id, tradeGain);
    return true;
  }

  /// Charla: una línea según el carácter, la hora y la amistad. La
  /// primera del día sube la amistad.
  static String talk(
    Villager who,
    Village v,
    VillageProgress p,
    int day,
    double hour,
  ) {
    if (p.talkedDay[who.id] != day) {
      p.talkedDay[who.id] = day;
      p.addFriend(who.id, talkGain);
    }
    final f = p.friendOf(who.id);
    final late = hour >= 18 || hour < 6;
    final lines = switch (who.temper) {
      Temper.kind => [
        'Bienvenido a ${v.name}. ¿Ya comiste algo?',
        late ? 'Qué linda noche en la plaza.' : 'Hoy el viento viene suave.',
        'Si necesitas algo, aquí estamos.',
      ],
      Temper.grumpy => [
        'Mmh. Otro viajero.',
        late ? 'Ya es tarde para charlas.' : 'Hay mucho que hacer, ¿sabes?',
        'Está bien, está bien… no eres tan molesto.',
      ],
      Temper.curious => [
        '¿De dónde vienes? ¿Volaste hasta aquí?',
        '¿Has visto criaturas raras por el camino?',
        'Cuéntame más de tus viajes.',
      ],
      Temper.shy => [
        '…hola.',
        '…me gusta tu compañera.',
        'Gracias por volver a saludarme.',
      ],
    };
    return lines[f >= 40 ? 2 : (f >= 15 ? 1 : 0)];
  }

  /// Lo que enseña un sabio (con amistad ≥ 60): sus piezas y recetas y,
  /// si hay, la melodía de un legendario cercano.
  static List<String> teachings(Village v, {String? melody}) => [
    ...Culture.of(v.culture).teachings,
    ?melody,
  ];

  static String? teachBlocked(Villager sage, VillageProgress p, String what) {
    if (p.learned.contains(what)) return 'Ya lo aprendiste';
    if (p.friendOf(sage.id) < teachAt) {
      return 'Te enseña con más confianza '
          '(${p.friendOf(sage.id)}/$teachAt)';
    }
    return null;
  }

  static bool teach(Villager sage, VillageProgress p, String what) {
    if (teachBlocked(sage, p, what) != null) return false;
    p.learned.add(what);
    return true;
  }

  /// Estado del encargo de [who] (offered si no lo aceptó todavía).
  /// [quest]: otro encargo suyo (el de comida, `pesca_y_cocina.md` §6.6).
  static QuestStatus questStatus(Villager who, VillageProgress p,
      {QuestDef? quest}) {
    final q = quest ?? who.quest;
    if (q == null) return QuestStatus.done;
    return p.quests[q.id] ?? QuestStatus.offered;
  }

  static String questText(QuestDef q, {String Function(int)? speciesName}) {
    if (!q.isShow) {
      return 'Tráeme ${q.count} ${Items.of(q.item!).name.toLowerCase()}';
    }
    if (q.species != null) {
      return 'Quiero ver a ${speciesName?.call(q.species!) ?? '#${q.species}'}';
    }
    return 'Quiero ver una criatura de la familia ${q.family}';
  }

  static void accept(Villager who, VillageProgress p, {QuestDef? quest}) {
    final q = quest ?? who.quest;
    if (q == null || p.quests.containsKey(q.id)) return;
    p.quests[q.id] = QuestStatus.accepted;
  }

  /// Entrega el encargo si se cumple. [companion]: (especie, familia) de
  /// la compañera que está afuera y cerca, o null. Devuelve el texto de
  /// la recompensa, o null si todavía no.
  static String? turnIn(
    Villager who,
    VillageProgress p,
    Inventory inv,
    (int, String)? companion, {
    QuestDef? quest,
  }) {
    final q = quest ?? who.quest;
    if (q == null || p.quests[q.id] != QuestStatus.accepted) return null;
    if (q.isShow) {
      if (companion == null) return null;
      final ok = q.species != null
          ? companion.$1 == q.species
          : companion.$2 == q.family;
      if (!ok) return null;
    } else {
      if (inv.count(q.item!) < q.count) return null;
      inv.remove(q.item!, q.count);
    }
    if (inv.roomFor(q.rewardItem) < q.rewardCount) {
      // Sin lugar: se devuelve lo entregado y no se cierra.
      if (!q.isShow) inv.add(q.item!, q.count);
      return null;
    }
    inv.add(q.rewardItem, q.rewardCount);
    p.quests[q.id] = QuestStatus.done;
    p.addFriend(who.id, questGain);
    final reward = '${Items.of(q.rewardItem).name} ×${q.rewardCount}';
    return q.hint == null ? reward : '$reward. ${q.hint}';
  }
}
