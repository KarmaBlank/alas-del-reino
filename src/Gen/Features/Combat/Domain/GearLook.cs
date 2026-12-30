// Traducido de features/combat/domain/gear_look.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// Cómo se ve lo puesto sobre el viajero en 3.ª persona (`combate.md`
/// §18.34): el tono de la armadura sobre el torso, hombreras, cinturón,
/// la capa del manto de plumas y el dije del complemento. Los tonos son
/// los de la figura de la pantalla de personaje (`ui.md` §13.7). Dart
/// puro.
/// </summary>
public partial class GearLook
{
    public static readonly GearLook None = new GearLook();
    /// <summary>
    /// Tono del peto o la cota (rgb 0–1, como los materiales del viajero);
    /// null: ropa de viaje, sin nada encima.
    /// </summary>
    public readonly (double, double, double)? Tone;
    /// <summary>Tono de los bordes (hombreras, cinturón, cuello de la capa).</summary>
    public readonly (double, double, double)? Trim;
    public readonly bool Pauldrons;
    public readonly bool Belt;
    public readonly bool Cape;
    public readonly bool Pendant;

    public GearLook((double, double, double)? tone = default, (double, double, double)? trim = default, bool pauldrons = false, bool belt = false, bool cape = false, bool pendant = false)
    {
        this.Tone = tone;
        this.Trim = trim;
        this.Pauldrons = pauldrons;
        this.Belt = belt;
        this.Cape = cape;
        this.Pendant = pendant;
    }

    /// <summary>Lo que se ve con la armadura [armor] y el complemento [trinket].</summary>
    public static GearLook Of(string armor, string trinket)
    {
        bool pendant = CombatItems.Trinkets.Contains(trinket);
        return ((GearLook)(armor switch
        {
            var c1_ when c1_ == CombatItems.PetoCorteza => new GearLook(tone: (0.45, 0.3, 0.19), trim: (0.3, 0.2, 0.12), pauldrons: true, pendant: pendant),
            var c2_ when c2_ == CombatItems.CotaCuero => new GearLook(tone: (0.55, 0.36, 0.2), trim: (0.28, 0.17, 0.09), belt: true, pendant: pendant),
            var c3_ when c3_ == CombatItems.CotaEscamas => new GearLook(tone: (0.25, 0.42, 0.38), trim: (0.17, 0.28, 0.26), pauldrons: true, belt: true, pendant: pendant),
            var c4_ when c4_ == CombatItems.MantoPlumas => new GearLook(trim: (0.88, 0.82, 0.68), cape: true, pendant: pendant),
            _ => new GearLook(pendant: pendant),
        }));
    }

    /// <summary>El mensaje del coop con lo puesto (`f7equipo`).</summary>
    public static DartMap<string, object> Message(string armor, string trinket)
    {
        return D.Build(new DartMap<string, object>(), l6_ =>
        {
            l6_["k"] = "f7equipo";
            if (armor is { } t7_) l6_["a"] = t7_;
            if (trinket is { } t8_) l6_["t"] = t8_;
        });
    }

    /// <summary>Lee [message]: (armadura, complemento), solo ids conocidos.</summary>
    public static (string, string) Read(DartMap<string, object> d)
    {
        var a = d["a"];
        var t = d["t"];
        return (((a is string) && CombatItems.Armors.Contains(((string)a))) ? (string)(((string)a)) : (string)(null), ((t is string) && CombatItems.Trinkets.Contains(((string)t))) ? (string)(((string)t)) : (string)(null));
    }

    public override bool Equals(object other)
    {
        return (other is GearLook) && (D.Eq(((GearLook)other).Tone, Tone)) && (D.Eq(((GearLook)other).Trim, Trim)) && (((GearLook)other).Pauldrons == Pauldrons) && (((GearLook)other).Belt == Belt) && (((GearLook)other).Cape == Cape) && (((GearLook)other).Pendant == Pendant);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Tone, Trim, Pauldrons, Belt, Cape, Pendant));
    }

    public static bool operator ==(GearLook a, GearLook b) => D.Eq(a, b);
    public static bool operator !=(GearLook a, GearLook b) => !D.Eq(a, b);
}
