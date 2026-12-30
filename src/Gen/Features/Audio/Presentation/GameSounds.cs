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

    /// <summary>
    /// Una pisada de coloso a [distance] u del viajero (§10.6). [size]:
    /// tamaño relativo (1 el coloso normal). Llamar una vez por pisada; el
    /// sonido ya trae su retraso por distancia.
    /// </summary>
    public static void ColossusStep(double distance, double size = 1.0)
    {
        var e = SfxRules.ColossusStep(distance, size);
        if (e is not null)
        {
            MusicController.PlaySfx(e);
        }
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
