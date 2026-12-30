// Traducido de features/audio/domain/music_director.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain;


/// <summary>
/// Los temas de la música. La pelea no tiene: allí solo suenan los
/// efectos (§8.8.4).
/// </summary>
public sealed partial class MusicTheme : DartEnum
{
    public static readonly MusicTheme Day = new("day", 0);
    public static readonly MusicTheme Night = new("night", 1);
    public static readonly MusicTheme Flight = new("flight", 2);
    public static readonly MusicTheme Forest = new("forest", 3);
    public static readonly MusicTheme Shrine = new("shrine", 4);

    public static readonly DartList<MusicTheme> Values = DartList<MusicTheme>.Unmodifiable(new MusicTheme[] { Day, Night, Flight, Forest, Shrine });

    private MusicTheme(string enumName, long enumIndex) : base(enumName, enumIndex) { }

    /// <summary>La pieza propia de cada tema.</summary>
    public System.Func<global::Worldloom.Features.Audio.Domain.Music.Piece> Piece
    {
        get => ((System.Func<global::Worldloom.Features.Audio.Domain.Music.Piece>)(this switch
        {
            var c1_ when c1_ == MusicTheme.Day => DayLib.DayPiece,
            var c2_ when c2_ == MusicTheme.Night => NightLib.NightPiece,
            var c3_ when c3_ == MusicTheme.Flight => FlightLib.FlightPiece,
            var c4_ when c4_ == MusicTheme.Forest => ForestLib.ForestPiece,
            var c5_ when c5_ == MusicTheme.Shrine => ShrineLib.ShrinePiece,
        }));
    }
}

/// <summary>Lo que el director mira del juego.</summary>
public partial class MusicContext
{
    /// <summary>0 noche cerrada, 1 pleno día.</summary>
    public readonly double Daylight;
    public readonly bool Flying;
    /// <summary>Alto del viajero (o su ave) sobre el suelo, en u.</summary>
    public readonly double HeightAboveGround;
    /// <summary>En bosque, bosque frío o pantano.</summary>
    public readonly bool Forest;
    /// <summary>A menos de [MusicDirector.shrineRadius] de un santuario.</summary>
    public readonly bool NearShrine;
    /// <summary>Hay una pelea mía en curso.</summary>
    public readonly bool Fighting;

    public MusicContext(double daylight = 1.0, bool flying = false, double heightAboveGround = 0.0, bool forest = false, bool nearShrine = false, bool fighting = false)
    {
        this.Daylight = daylight;
        this.Flying = flying;
        this.HeightAboveGround = heightAboveGround;
        this.Forest = forest;
        this.NearShrine = nearShrine;
        this.Fighting = fighting;
    }
}

/// <summary>Elige el tema con prioridad e histéresis (`audio.md` §8.4, §8.8).</summary>
public partial class MusicDirector
{
    /// <summary>Alto desde el que el vuelo es «alto».</summary>
    public const double HighFlight = 45.0;
    /// <summary>Distancia a un santuario para su tema.</summary>
    public const double ShrineRadius = 60.0;
    /// <summary>Luz del día por debajo de la cual es de noche.</summary>
    public const double NightBelow = 0.25;
    /// <summary>Segundos que un tema nuevo tiene que seguir elegido.</summary>
    public const double Hold = 2.0;
    /// <summary>Al empezar una pelea la música se apaga en este tiempo (s).</summary>
    public const double FightFadeOut = 1.5;
    /// <summary>Al volver de la pelea el tema sube en este tiempo (s).</summary>
    public const double AfterFightFadeIn = 4.0;
    public MusicTheme _current;
    public bool _started = false;
    public bool _silencedByFight = false;
    public MusicTheme _pending;
    public double _pendingFor = 0.0;

    /// <summary>El tema que suena (null: silencio).</summary>
    public MusicTheme Current
    {
        get => _current;
    }

    /// <summary>El tema que corresponde a [c] (sin histéresis); null en la pelea.</summary>
    public static MusicTheme Pick(MusicContext c)
    {
        if (c.Fighting)
        {
            return null;
        }
        if (c.NearShrine)
        {
            return MusicTheme.Shrine;
        }
        if (c.Flying && c.HeightAboveGround > HighFlight)
        {
            return MusicTheme.Flight;
        }
        if (c.Forest)
        {
            return MusicTheme.Forest;
        }
        if (c.Daylight < NightBelow)
        {
            return MusicTheme.Night;
        }
        return MusicTheme.Day;
    }

    /// <summary>Pasaron [dt] s y el juego está así: el cambio a hacer, o null.</summary>
    public (double FadeIn, double FadeOut, MusicTheme Theme)? Update(MusicContext c, double dt)
    {
        var want = Pick(c);
        if (_started && (want == _current))
        {
            _pending = null;
            return null;
        }
        // La pelea apaga al instante; lo demás tiene que sostenerse.
        if (want is null)
        {
            bool was = _started;
            _started = true;
            _current = null;
            _pending = null;
            _silencedByFight = true;
            return was ? ((double FadeIn, double FadeOut, MusicTheme Theme)?)((FadeIn: 0.0, FadeOut: FightFadeOut, Theme: (MusicTheme)(null))) : ((double FadeIn, double FadeOut, MusicTheme Theme)?)(null);
        }
        if (_started)
        {
            if (_pending != want)
            {
                _pending = want;
                _pendingFor = 0.0;
            }
            _pendingFor += dt;
            if (_pendingFor < Hold)
            {
                return null;
            }
        }
        bool afterFight = _silencedByFight;
        _started = true;
        _silencedByFight = false;
        _current = want;
        _pending = null;
        return (FadeIn: afterFight ? AfterFightFadeIn : 3.0, FadeOut: 3.0, Theme: want);
    }
}
public static partial class MusicDirectorLib
{

    /// <summary>Todas las piezas por nombre de tema (lo que arma el mezclador).</summary>
    public static DartMap<string, System.Func<Piece>> MusicThemes
    {
        get => D.Build(new DartMap<string, System.Func<Piece>>(), l6_ =>
        {
            foreach (var t in MusicTheme.Values)
            {
                l6_[t.EnumName] = t.Piece;
            }
        });
    }
}
