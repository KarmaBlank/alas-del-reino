// Traducido de features/audio/presentation/game_sounds.dart.
#nullable disable
namespace Worldloom.Features.Audio.Presentation;


/// <summary>
/// La puerta de los efectos para el resto del juego (`audio.md` §10).
/// Todo se sintetiza en el isolate de la música; si todavía no arrancó,
/// los efectos se pierden sin error.
/// </summary>
public static partial class GameSounds
{
    /// <summary>
    /// ¿Hay hierba alta o arbustos a menos de [radius] u de [p]? Lo pone
    /// el campamento (sus nodos de recursos); null: solo cuenta el bioma.
    /// </summary>
    public static System.Func<Vector3, double, bool> TallPlantsNear;
    /// <summary>
    /// El viento donde está el jugador (§9.5): [gust] la ráfaga que pasa
    /// (0..1, la misma que se ve en el pasto y los hilos) y [base] la
    /// fuerza del viento del clima (0 calma, 1 tormenta). Lo pone el clima;
    /// null: el reloj propio de brisas (`Breeze.at`) y base 0.
    /// </summary>
    public static System.Func<Vector3, double, (double Base, double Gust)> WindAt;

    /// <summary>Está el menú principal (§13.5): manda la música y los titanes quedan lejos.</summary>
    public static bool InMenu = false;

    /// <summary>Un sonido de un titán (§13): ya trae su distancia y su retraso.</summary>
    public static void Titan(TitanNote n)
    {
        if (InMenu)
        {
            if (n.Say != TitanSay.Call) return;
            n = n.FromAfar();
        }
        if (n.Heard) MusicController.SendTitan(new DartMap<string, object> { { "titan", n.ToList() } });
    }

    static StormLevels _storm;
    /// <summary>La lluvia y el viento donde está el jugador (§14). Se manda si cambió.</summary>
    public static void Storm(StormLevels s)
    {
        if (s.Near(_storm) && (s.Rain > 0 || _storm.Rain == 0)) return;
        if (!MusicController.Ready) return;
        _storm = s;
        MusicController.SendTitan(new DartMap<string, object> { { "storm", s.ToList() } });
    }

    /// <summary>Llegó el trueno de un rayo a [distance] u (§14).</summary>
    public static void Thunder(double loudness, double distance)
    {
        MusicController.SendTitan(new DartMap<string, object> { { "thunder", DartList<double>.Of(new[] { loudness, distance }) } });
    }

    static double _near = 0;
    /// <summary>Cuánto pesa el titán más cercano (0..1, §13.1).</summary>
    public static void TitanPresence(double k)
    {
        if (InMenu) k = 0;
        if (System.Math.Abs(k - _near) < 0.02 && (k > 0 || _near == 0)) return;
        _near = k;
        MusicController.SendTitan(new DartMap<string, object> { { "titanNear", k } });
    }

    /// <summary>
    /// Un sonido del combate (§10.8.1): silbido, impactos, metal, parry y
    /// roce de la esquiva. [pitch] &lt; 1 suena más grave (el fuerte).
    /// </summary>
    public static void Combat(SfxKind kind, double gain = 1.0, double pitch = 1.0)
    {
        MusicController.PlaySfx(new SfxEvent(kind, gain: gain, pitch: pitch));
    }

    /// <summary>Cualquier efecto ya armado (los de `world_sounds.dart`).</summary>
    public static void Play(SfxEvent e)
    {
        MusicController.PlaySfx(e);
    }

    /// <summary>
    /// La pesca del jugador (§10.9.3): el sedal al lanzar y el «plop» del
    /// corcho al caer al agua (en tierra no suena: se pierde el lance).
    /// </summary>
    public static void FishPhase(global::Worldloom.Features.Fishing.Domain.FishPhase from, global::Worldloom.Features.Fishing.Domain.FishPhase to)
    {
        if (to == global::Worldloom.Features.Fishing.Domain.FishPhase.Flying)
        {
            MusicController.PlaySfx(new SfxEvent(SfxKind.LineCast));
        }
        else if ((from == global::Worldloom.Features.Fishing.Domain.FishPhase.Flying) && (to == global::Worldloom.Features.Fishing.Domain.FishPhase.Waiting))
        {
            MusicController.PlaySfx(new SfxEvent(SfxKind.BobberPlop, gain: 0.8));
        }
    }

    /// <summary>Conecta los avisos de otras features (la pesca).</summary>
    public static void Install()
    {
        FishingMinigame.OnPhase = FishPhase;
    }

    /// <summary>Algo entró a la mochila (§10.5).</summary>
    public static void Pickup()
    {
        MusicController.PlaySfx(new SfxEvent(SfxKind.Pickup));
    }
}
