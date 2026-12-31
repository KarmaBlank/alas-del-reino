// Traducido de features/building/presentation/building_icons.dart.
#nullable disable
namespace Worldloom.Features.Building.Presentation;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Íconos de los objetos de la fase 9 en el atlas (celda de 64): semillas,
/// cosechas, cristales y equipo del ave (`construccion.md` §8–§10).
/// </summary>
public static partial class BuildingIcons
{

    /// <summary>Dibuja [id] si es de la fase 9; false si no lo conoce.</summary>
    public static bool Draw(Canvas c, string id)
    {
        var seed = Plants.OfSeed(id);
        if (seed is not null)
        {
            BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
            {
                new Offset(14.0, 24.0),
                new Offset(50.0, 24.0),
                new Offset(46.0, 54.0),
                new Offset(18.0, 54.0),
            }), new Color(0xFFE6D3B0L));
            BuildingIconsLib._dot(c, new Offset(32.0, 18.0), 8.0, new Color(0xFF000000L | seed.Color));
            return true;
        }
        var crop = Plants.Of(id);
        if (crop is not null)
        {
            BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
            {
                new Offset(32.0, 6.0),
                new Offset(40.0, 18.0),
                new Offset(32.0, 22.0),
                new Offset(24.0, 18.0),
            }), new Color(0xFF6DA34AL));
            BuildingIconsLib._dot(c, new Offset(32.0, 38.0), 16.0, new Color(0xFF000000L | crop.Color));
            return true;
        }
        switch (id)
        {
            case var c1_ when c1_ == BuildingItems.Cristal:
                _crystal(c, new Color(0xFF9FD8E8L));
                break;
            case var c2_ when c2_ == TravelRules.Crystal:
                _crystal(c, new Color(0xFFB79CF0L));
                BuildingIconsLib._dot(c, new Offset(32.0, 32.0), 4.0, new Color(0xFFFFF6D8L));
                break;
            case var c3_ when c3_ == GearItems.Silla:
                _saddle(c, new Color(0xFFC6503FL), BuildingIconsLib._leather);
                break;
            case var c4_ when c4_ == GearItems.SillaCuero:
                _saddle(c, new Color(0xFF8A5A3AL), BuildingIconsLib._leather);
                break;
            case var c5_ when c5_ == GearItems.SillaViaje:
                _saddle(c, new Color(0xFF4F7FB8L), BuildingIconsLib._leather);
                break;
            case var c6_ when c6_ == GearItems.SillaJuncos:
                _saddle(c, new Color(0xFFC9B26AL), new Color(0xFF9C8A4EL));
                break;
            case var c7_ when c7_ == GearItems.ArnesVuelo:
                _saddle(c, new Color(0xFFEDE4D0L), BuildingIconsLib._leather);
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(46.0, 30.0),
                    new Offset(60.0, 12.0),
                    new Offset(54.0, 32.0),
                }), new Color(0xFFFFFFFFL));
                break;
            case var c8_ when c8_ == GearItems.YugoBronce:
                _saddle(c, new Color(0xFFCD8B3EL), new Color(0xFF8C5A26L));
                break;
            case var c9_ when c9_ == GearItems.BridasNube:
                _saddle(c, new Color(0xFFE6F2FAL), new Color(0xFF9CC3DEL));
                break;
            case var c10_ when c10_ == GearItems.Aletas:
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(8.0, 46.0),
                    new Offset(30.0, 14.0),
                    new Offset(30.0, 50.0),
                }), new Color(0xFF4FB3BFL));
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(56.0, 46.0),
                    new Offset(34.0, 14.0),
                    new Offset(34.0, 50.0),
                }), new Color(0xFF4FB3BFL));
                break;
            case var c11_ when c11_ == GearItems.VeloMarea:
                _amulet(c, new Color(0xFF2E8FA8L));
                break;
            case var c12_ when c12_ == GearItems.TesteraCorteza:
                _amulet(c, new Color(0xFF8C6A45L));
                break;
            case var c13_ when c13_ == GearItems.PetoEscamas:
                _amulet(c, new Color(0xFF6F9A8AL));
                break;
            case var c14_ when c14_ == GearItems.Cascabel:
                _amulet(c, BuildingIconsLib._gold);
                break;
            case var c15_ when c15_ == GearItems.CintaRoja:
                _amulet(c, new Color(0xFFD23C3CL));
                break;
            case var c16_ when c16_ == GearItems.SemillaViva:
                _amulet(c, new Color(0xFF5FBF5AL));
                break;
            case var c17_ when c17_ == GearItems.Alforjas:
                BuildingIconsLib._rect(c, 8.0, 22.0, 28.0, 50.0, BuildingIconsLib._leather);
                BuildingIconsLib._rect(c, 36.0, 22.0, 56.0, 50.0, BuildingIconsLib._leather);
                BuildingIconsLib._rect(c, 8.0, 16.0, 56.0, 22.0, BuildingIconsLib._woodDark);
                break;
            case var c18_ when c18_ == GearItems.AmuletoSaciedad:
                _amulet(c, new Color(0xFFE5596AL));
                break;
            case var c19_ when c19_ == GearItems.AmuletoAliento:
                _amulet(c, new Color(0xFF73CBEFL));
                break;
            case var c20_ when c20_ == GearItems.AmuletoPlaneo:
                _amulet(c, new Color(0xFF99E673L));
                break;
            default:
                return false;
        }
        return true;
    }

    public static void _crystal(Canvas c, Color col)
    {
        BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
        {
            new Offset(32.0, 6.0),
            new Offset(48.0, 26.0),
            new Offset(32.0, 58.0),
            new Offset(16.0, 26.0),
        }), col);
    }

    public static void _saddle(Canvas c, Color seat, Color flap)
    {
        BuildingIconsLib._rect(c, 10.0, 30.0, 54.0, 42.0, seat);
        BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
        {
            new Offset(16.0, 30.0),
            new Offset(20.0, 18.0),
            new Offset(44.0, 18.0),
            new Offset(48.0, 30.0),
        }), flap);
        BuildingIconsLib._rect(c, 28.0, 10.0, 36.0, 18.0, BuildingIconsLib._gold);
    }

    public static void _amulet(Canvas c, Color col)
    {
        c.DrawLine(new Offset(20.0, 8.0), new Offset(32.0, 30.0), BuildingIconsLib._line);
        c.DrawLine(new Offset(44.0, 8.0), new Offset(32.0, 30.0), BuildingIconsLib._line);
        BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
        {
            new Offset(32.0, 26.0),
            new Offset(44.0, 40.0),
            new Offset(32.0, 56.0),
            new Offset(20.0, 40.0),
        }), col);
    }
}

/// <summary>El dibujo de una pieza en la barra del modo construcción.</summary>
public partial class PieceIconPainter : CustomPainter
{
    public static readonly DartMap<string, Picture> _meshIcons = new DartMap<string, Picture>();
    public readonly string Id;

    public PieceIconPainter(string id)
    {
        this.Id = id;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        canvas.Save();
        canvas.Scale(size.Width / 64L, size.Height / 64L);
        _draw(canvas);
        canvas.Restore();
    }

    public void _draw(Canvas c)
    {
        switch (Id)
        {
            case var c21_ when c21_ == Pieces.Suelo:
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(4.0, 40.0),
                    new Offset(32.0, 26.0),
                    new Offset(60.0, 40.0),
                    new Offset(32.0, 54.0),
                }), BuildingIconsLib._wood);
                break;
            case var c22_ when c22_ == Pieces.SueloPiedra:
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(4.0, 40.0),
                    new Offset(32.0, 26.0),
                    new Offset(60.0, 40.0),
                    new Offset(32.0, 54.0),
                }), BuildingIconsLib._stone);
                break;
            case var c23_ when c23_ == Pieces.Pared:
                BuildingIconsLib._rect(c, 8.0, 12.0, 56.0, 54.0, BuildingIconsLib._wood);
                foreach (double y2 in DartList<double>.Of(new double[] { 26.0, 40.0 }))
                {
                    c.DrawLine(new Offset(8.0, y2), new Offset(56.0, y2), BuildingIconsLib._line);
                }
                break;
            case var c24_ when c24_ == Pieces.ParedPiedra:
                BuildingIconsLib._rect(c, 8.0, 12.0, 56.0, 54.0, BuildingIconsLib._stone);
                c.DrawLine(new Offset(8.0, 33.0), new Offset(56.0, 33.0), BuildingIconsLib._line);
                c.DrawLine(new Offset(30.0, 12.0), new Offset(30.0, 33.0), BuildingIconsLib._line);
                c.DrawLine(new Offset(40.0, 33.0), new Offset(40.0, 54.0), BuildingIconsLib._line);
                break;
            case var c25_ when c25_ == Pieces.Ventana:
                BuildingIconsLib._rect(c, 8.0, 12.0, 56.0, 54.0, BuildingIconsLib._wood);
                BuildingIconsLib._rect(c, 22.0, 22.0, 42.0, 40.0, new Color(0xFFBFE3F0L));
                break;
            case var c26_ when c26_ == Pieces.Puerta:
                BuildingIconsLib._rect(c, 8.0, 12.0, 56.0, 54.0, BuildingIconsLib._wood);
                BuildingIconsLib._rect(c, 22.0, 22.0, 42.0, 54.0, BuildingIconsLib._woodDark);
                BuildingIconsLib._dot(c, new Offset(37.0, 39.0), 2.0, BuildingIconsLib._gold);
                break;
            case var c27_ when c27_ == Pieces.Hastial:
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(8.0, 54.0),
                    new Offset(8.0, 34.0),
                    new Offset(56.0, 10.0),
                    new Offset(56.0, 54.0),
                }), BuildingIconsLib._wood);
                foreach (double y2 in DartList<double>.Of(new double[] { 30.0, 42.0 }))
                {
                    c.DrawLine(new Offset(8L + ((y2 < 34L) ? 16.0 : 0.0), y2), new Offset(56.0, y2), BuildingIconsLib._line);
                }
                break;
            case var c28_ when c28_ == Pieces.Techo:
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(4.0, 46.0),
                    new Offset(32.0, 12.0),
                    new Offset(60.0, 46.0),
                }), BuildingIconsLib._straw);
                break;
            case var c29_ when c29_ == Pieces.Cerca:
                foreach (double x in DartList<double>.Of(new double[] { 12.0, 32.0, 52.0 }))
                {
                    BuildingIconsLib._rect(c, x - 3L, 22.0, x + 3L, 54.0, BuildingIconsLib._wood);
                }
                BuildingIconsLib._rect(c, 6.0, 30.0, 58.0, 35.0, BuildingIconsLib._woodDark);
                break;
            case var c30_ when c30_ == Pieces.Corral:
                foreach (double x in DartList<double>.Of(new double[] { 8.0, 20.0, 44.0, 56.0 }))
                {
                    BuildingIconsLib._rect(c, x - 2.5, 26.0, x + 2.5, 54.0, BuildingIconsLib._wood);
                }
                BuildingIconsLib._rect(c, 6.0, 32.0, 24.0, 36.0, BuildingIconsLib._woodDark);
                BuildingIconsLib._rect(c, 40.0, 32.0, 58.0, 36.0, BuildingIconsLib._woodDark);
                BuildingIconsLib._rect(c, 6.0, 44.0, 24.0, 48.0, BuildingIconsLib._woodDark);
                BuildingIconsLib._rect(c, 40.0, 44.0, 58.0, 48.0, BuildingIconsLib._woodDark);
                BuildingIconsLib._dot(c, new Offset(32.0, 44.0), 6.0, new Color(0xFFF3EBDDL));
                break;
            case var c31_ when c31_ == Pieces.Establo:
                BuildingIconsLib._rect(c, 8.0, 30.0, 56.0, 54.0, BuildingIconsLib._wood);
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(4.0, 32.0),
                    new Offset(32.0, 10.0),
                    new Offset(60.0, 32.0),
                }), BuildingIconsLib._straw);
                break;
            case var c32_ when c32_ == Pieces.Nido:
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(8.0, 34.0),
                    new Offset(56.0, 34.0),
                    new Offset(48.0, 50.0),
                    new Offset(16.0, 50.0),
                }), BuildingIconsLib._straw);
                BuildingIconsLib._dot(c, new Offset(32.0, 30.0), 7.0, new Color(0xFFF3EBDDL));
                break;
            case var c33_ when c33_ == Pieces.Mesa:
                BuildingIconsLib._rect(c, 6.0, 24.0, 58.0, 32.0, BuildingIconsLib._wood);
                BuildingIconsLib._rect(c, 10.0, 32.0, 16.0, 54.0, BuildingIconsLib._woodDark);
                BuildingIconsLib._rect(c, 48.0, 32.0, 54.0, 54.0, BuildingIconsLib._woodDark);
                BuildingIconsLib._rect(c, 22.0, 16.0, 34.0, 24.0, BuildingIconsLib._stone);
                break;
            case var c34_ when c34_ == Pieces.Cofre:
                BuildingIconsLib._rect(c, 10.0, 28.0, 54.0, 52.0, BuildingIconsLib._wood);
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(10.0, 28.0),
                    new Offset(14.0, 16.0),
                    new Offset(50.0, 16.0),
                    new Offset(54.0, 28.0),
                }), BuildingIconsLib._woodDark);
                BuildingIconsLib._rect(c, 29.0, 26.0, 35.0, 34.0, BuildingIconsLib._gold);
                break;
            case var c35_ when c35_ == Pieces.Maceta:
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(16.0, 30.0),
                    new Offset(48.0, 30.0),
                    new Offset(42.0, 54.0),
                    new Offset(22.0, 54.0),
                }), new Color(0xFFC0714AL));
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(32.0, 30.0),
                    new Offset(22.0, 14.0),
                    new Offset(30.0, 20.0),
                }), new Color(0xFF6DA34AL));
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(32.0, 30.0),
                    new Offset(42.0, 12.0),
                    new Offset(36.0, 22.0),
                }), new Color(0xFF6DA34AL));
                break;
            case var c36_ when c36_ == Pieces.Farol:
                BuildingIconsLib._rect(c, 30.0, 20.0, 34.0, 58.0, BuildingIconsLib._woodDark);
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(24.0, 10.0),
                    new Offset(40.0, 10.0),
                    new Offset(38.0, 26.0),
                    new Offset(26.0, 26.0),
                }), new Color(0xFFFFD27AL));
                break;
            case var c37_ when c37_ == Pieces.FarolCobre:
                BuildingIconsLib._rect(c, 30.0, 24.0, 34.0, 58.0, BuildingIconsLib._woodDark);
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(24.0, 12.0),
                    new Offset(40.0, 12.0),
                    new Offset(40.0, 28.0),
                    new Offset(24.0, 28.0),
                }), new Color(0xFFFFD27AL));
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(22.0, 12.0),
                    new Offset(32.0, 4.0),
                    new Offset(42.0, 12.0),
                }), new Color(0xFFC6743AL));
                BuildingIconsLib._rect(c, 22.0, 28.0, 42.0, 31.0, new Color(0xFFC6743AL));
                break;
            case var c38_ when c38_ == Pieces.VeletaCobre:
                BuildingIconsLib._rect(c, 30.0, 22.0, 34.0, 58.0, BuildingIconsLib._woodDark);
                BuildingIconsLib._rect(c, 14.0, 16.0, 50.0, 19.0, new Color(0xFFC6743AL));
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(50.0, 17.0),
                    new Offset(42.0, 10.0),
                    new Offset(42.0, 24.0),
                }), new Color(0xFFC6743AL));
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(16.0, 17.0),
                    new Offset(8.0, 8.0),
                    new Offset(8.0, 26.0),
                }), new Color(0xFF5C9E85L));
                break;
            case var c39_ when c39_ == Pieces.PilarPiedra:
                BuildingIconsLib._rect(c, 24.0, 8.0, 40.0, 58.0, BuildingIconsLib._stone);
                BuildingIconsLib._rect(c, 21.0, 6.0, 43.0, 12.0, BuildingIconsLib._stone);
                BuildingIconsLib._rect(c, 24.0, 26.0, 40.0, 30.0, new Color(0xFF8E8A80L));
                BuildingIconsLib._rect(c, 24.0, 42.0, 40.0, 46.0, new Color(0xFF8E8A80L));
                break;
            case var c40_ when c40_ == Pieces.CimientoPiedra:
                BuildingIconsLib._rect(c, 8.0, 20.0, 56.0, 26.0, new Color(0xFF8E8A80L));
                BuildingIconsLib._rect(c, 10.0, 26.0, 54.0, 50.0, BuildingIconsLib._stone);
                BuildingIconsLib._rect(c, 10.0, 36.0, 54.0, 38.0, new Color(0xFF8E8A80L));
                BuildingIconsLib._rect(c, 6.0, 50.0, 58.0, 56.0, new Color(0xFF8E8A80L));
                break;
            case var c41_ when c41_ == Pieces.ZocaloPiedra:
                BuildingIconsLib._rect(c, 6.0, 22.0, 30.0, 38.0, BuildingIconsLib._stone);
                BuildingIconsLib._rect(c, 30.0, 22.0, 58.0, 38.0, BuildingIconsLib._stone);
                BuildingIconsLib._rect(c, 6.0, 38.0, 22.0, 54.0, BuildingIconsLib._stone);
                BuildingIconsLib._rect(c, 22.0, 38.0, 44.0, 54.0, BuildingIconsLib._stone);
                BuildingIconsLib._rect(c, 44.0, 38.0, 58.0, 54.0, BuildingIconsLib._stone);
                break;
            case var c42_ when c42_ == Pieces.VigaMadera:
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(6.0, 26.0),
                    new Offset(58.0, 26.0),
                    new Offset(58.0, 38.0),
                    new Offset(6.0, 38.0),
                }), BuildingIconsLib._woodDark);
                BuildingIconsLib._dot(c, new Offset(12.0, 32.0), 2.5, BuildingIconsLib._woodDark);
                BuildingIconsLib._dot(c, new Offset(52.0, 32.0), 2.5, BuildingIconsLib._woodDark);
                break;
            case var c43_ when ((c43_ == Pieces.Faldon45Tablas || c43_ == Pieces.Faldon45Tejas) || c43_ == Pieces.Faldon45Paja):
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(8.0, 56.0),
                    new Offset(56.0, 8.0),
                    new Offset(56.0, 20.0),
                    new Offset(20.0, 56.0),
                }), ((Color)(Id switch
                {
                    var c44_ when c44_ == Pieces.Faldon45Tejas => new Color(0xFFAD4D33L),
                    var c45_ when c45_ == Pieces.Faldon45Paja => new Color(0xFFDBB866L),
                    _ => new Color(0xFFA87547L),
                })));
                break;
            case var c47_ when (((c47_ == Pieces.CumbreraTablas || c47_ == Pieces.CumbreraTejas) || c47_ == Pieces.Cumbrera45Tablas) || c47_ == Pieces.Cumbrera45Tejas):
                bool steep = (Id == Pieces.Cumbrera45Tablas) || (Id == Pieces.Cumbrera45Tejas);
                double tip = steep ? 10.0 : 24.0;
                BuildingIconsLib._poly(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(6.0, 48.0),
                    new Offset(32.0, tip),
                    new Offset(58.0, 48.0),
                    new Offset(50.0, 52.0),
                    new Offset(32.0, tip + 12L),
                    new Offset(14.0, 52.0),
                }), ((Id == Pieces.CumbreraTejas) || (Id == Pieces.Cumbrera45Tejas)) ? new Color(0xFFAD4D33L) : new Color(0xFFA87547L));
                break;
            case var c48_ when c48_ == Pieces.HastialCumbrera45:
                BuildingIconsLib._rect(c, 10.0, 24.0, 54.0, 58.0, new Color(0xFFA87547L));
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(10.0, 24.0),
                    new Offset(54.0, 24.0),
                    new Offset(32.0, 6.0),
                }), new Color(0xFFA87547L));
                break;
            case var c49_ when (c49_ == Pieces.ParedDiagonal || c49_ == Pieces.ParedDiagonalPiedra):
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(6.0, 50.0),
                    new Offset(14.0, 58.0),
                    new Offset(58.0, 14.0),
                    new Offset(50.0, 6.0),
                }), (Id == Pieces.ParedDiagonal) ? new Color(0xFFA87547L) : BuildingIconsLib._stone);
                break;
            case var c50_ when (c50_ == Pieces.Hastial45 || c50_ == Pieces.Hastial45Ladrillo):
                Color col = (Id == Pieces.Hastial45) ? new Color(0xFFA87547L) : new Color(0xFFB85F40L);
                BuildingIconsLib._rect(c, 10.0, 34.0, 54.0, 58.0, col);
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(10.0, 34.0),
                    new Offset(54.0, 34.0),
                    new Offset(54.0, 6.0),
                }), col);
                break;
            case var c51_ when Pieces.RoofCorners.ContainsKey(Id):
                (bool Outer, bool Steep, bool Tiles) k = Pieces.RoofCorners.Get(Id).Value;
                Color col2 = k.Tiles ? new Color(0xFFAD4D33L) : new Color(0xFFA87547L);
                double top = k.Steep ? 8.0 : 18.0;
                if (k.Outer)
                {
                    BuildingIconsLib._poly(c, DartList<Offset>.Of(new Offset[] { new Offset(6.0, 56.0), new Offset(32.0, top), new Offset(58.0, 56.0) }), col2);
                    BuildingIconsLib._poly(c, DartList<Offset>.Of(new Offset[] { new Offset(32.0, top), new Offset(58.0, 56.0), new Offset(46.0, 56.0) }), new Color(0x33000000L));
                }
                else
                {
                    BuildingIconsLib._poly(c, DartList<Offset>.Of(new Offset[]
                    {
                        new Offset(6.0, top),
                        new Offset(32.0, 56.0),
                        new Offset(58.0, top),
                        new Offset(58.0, 56.0),
                        new Offset(6.0, 56.0),
                    }), col2);
                    BuildingIconsLib._poly(c, DartList<Offset>.Of(new Offset[]
                    {
                        new Offset(30.0, top + 6L),
                        new Offset(32.0, 56.0),
                        new Offset(34.0, top + 6L),
                    }), new Color(0x44000000L));
                }
                break;
            case var c52_ when (c52_ == Pieces.VigaDiagonal || c52_ == Pieces.VigaDiagonal45):
                double y = (Id == Pieces.VigaDiagonal) ? 24.0 : 8.0;
                BuildingIconsLib._poly(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(6.0, 50.0),
                    new Offset(54.0, y),
                    new Offset(58.0, y + 8L),
                    new Offset(10.0, 58.0),
                }), BuildingIconsLib._woodDark);
                break;
            case var c53_ when ((((c53_ == Pieces.ParedTroncos || c53_ == Pieces.MediaParedTroncos) || c53_ == Pieces.HastialTroncos) || c53_ == Pieces.MarcoPuertaTroncos) || c53_ == Pieces.MarcoVentanaTroncos):
                double t = (Id == Pieces.MediaParedTroncos) ? 34.0 : 10.0;
                for (double y2 = t; y2 < 56L; y2 += 8L)
                {
                    BuildingIconsLib._rect(c, 4.0, y2, 60.0, y2 + 7L, BuildingIconsLib._wood);
                    BuildingIconsLib._dot(c, new Offset(6.0, y2 + 3.5), 3.5, BuildingIconsLib._woodDark);
                    BuildingIconsLib._dot(c, new Offset(58.0, y2 + 3.5), 3.5, BuildingIconsLib._woodDark);
                }
                if (Id == Pieces.HastialTroncos)
                {
                    BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                    {
                        new Offset(6.0, 10.0),
                        new Offset(58.0, 10.0),
                        new Offset(58.0, 0.0),
                    }), BuildingIconsLib._wood);
                }
                _frameIcon(c, Id);
                break;
            case var c54_ when c54_ == Pieces.PosteTroncos:
                BuildingIconsLib._rect(c, 25.0, 6.0, 39.0, 58.0, BuildingIconsLib._wood);
                BuildingIconsLib._dot(c, new Offset(32.0, 8.0), 7.0, BuildingIconsLib._woodDark);
                break;
            case var c55_ when c55_ == Pieces.LomaEsquina:
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(6.0, 52.0),
                    new Offset(58.0, 52.0),
                    new Offset(58.0, 14.0),
                }), new Color(0xFF8A6A48L));
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(6.0, 46.0),
                    new Offset(58.0, 46.0),
                    new Offset(58.0, 10.0),
                }), new Color(0xFF6FA347L));
                break;
            case var c56_ when c56_ == Pieces.TechoPasto:
                BuildingIconsLib._rect(c, 6.0, 34.0, 58.0, 42.0, BuildingIconsLib._wood);
                BuildingIconsLib._rect(c, 6.0, 24.0, 58.0, 34.0, new Color(0xFF8A6A48L));
                BuildingIconsLib._rect(c, 6.0, 18.0, 58.0, 24.0, new Color(0xFF6FA347L));
                break;
            case var c57_ when c57_ == Pieces.PiloteTronco:
                BuildingIconsLib._rect(c, 25.0, 6.0, 39.0, 52.0, BuildingIconsLib._wood);
                BuildingIconsLib._dot(c, new Offset(32.0, 8.0), 7.0, BuildingIconsLib._woodDark);
                BuildingIconsLib._rect(c, 18.0, 50.0, 46.0, 58.0, BuildingIconsLib._stone);
                break;
            case var c58_ when c58_ == Pieces.VigaTroncos:
                BuildingIconsLib._rect(c, 4.0, 26.0, 60.0, 38.0, BuildingIconsLib._wood);
                BuildingIconsLib._dot(c, new Offset(6.0, 32.0), 6.0, BuildingIconsLib._woodDark);
                BuildingIconsLib._dot(c, new Offset(58.0, 32.0), 6.0, BuildingIconsLib._woodDark);
                break;
            case var c59_ when (c59_ == Pieces.HastialSillar || c59_ == Pieces.HastialAdobe):
                Color col3 = (Id == Pieces.HastialSillar) ? new Color(0xFFCCC2ABL) : new Color(0xFFD4AB78L);
                BuildingIconsLib._rect(c, 10.0, 30.0, 54.0, 58.0, col3);
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(10.0, 30.0),
                    new Offset(54.0, 30.0),
                    new Offset(54.0, 12.0),
                }), col3);
                break;
            case var c60_ when c60_ == Pieces.MediaParedAdobe:
                BuildingIconsLib._rect(c, 6.0, 34.0, 58.0, 58.0, new Color(0xFFD4AB78L));
                break;
            case var c61_ when Pieces.Frames.ContainsKey(Id):
                Color col4 = ((Color)(Pieces.Frames.Get(Id).Value.Wall switch
                {
                    var c62_ when c62_ == Pieces.ParedLadrillo => new Color(0xFFB85F40L),
                    var c63_ when c63_ == Pieces.ParedAdobe => new Color(0xFFD4AB78L),
                    var c64_ when c64_ == Pieces.ParedSillar => new Color(0xFFCCC2ABL),
                    _ => BuildingIconsLib._stone,
                }));
                BuildingIconsLib._rect(c, 6.0, 6.0, 58.0, 58.0, col4);
                _frameIcon(c, Id);
                break;
            case var c66_ when c66_ == Pieces.Altar:
                BuildingIconsLib._rect(c, 18.0, 26.0, 46.0, 54.0, BuildingIconsLib._stone);
                BuildingIconsLib._poly(c, DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(32.0, 6.0),
                    new Offset(40.0, 18.0),
                    new Offset(32.0, 26.0),
                    new Offset(24.0, 18.0),
                }), new Color(0xFF9FD8E8L));
                break;
            case var c67_ when ((((((((((c67_ == Pieces.BalsaTroncos || c67_ == Pieces.MastilVela) || c67_ == Pieces.Espadilla) || c67_ == Pieces.Caldera) || c67_ == Pieces.CorazonTorre) || c67_ == Pieces.Rodillo) || c67_ == Pieces.Molino) || c67_ == Pieces.RuedaAgua) || c67_ == Pieces.PosteHilo) || c67_ == Pieces.PosteHierro) || c67_ == Pieces.Taladro):
                c.DrawPicture((_meshIcons[Id] ??= _meshIcon(Id)));
                break;
            default:
                // Sin dibujo propio: la pieza misma (`construccion.md` §5.2.1).
                c.DrawPicture((_meshIcons[Id] ??= _meshIcon(Id)));
                break;
        }
    }

    /// <summary>
    /// La malla misma de la pieza en proyección ortográfica, de atrás para
    /// adelante y con luz por cara: el ícono es la pieza, no un dibujo.
    /// </summary>
    public static Picture _meshIcon(string id)
    {
        var m = PieceMeshes.Model(id);
        DartList<(double, DartList<Vector3>, long)> tris = new DartList<(double, DartList<Vector3>, long)>();
        void add(DartList<Vector3> p, Vector3 n, Vector3 col)
        {
            double light = 0.42 + 0.58 * System.Math.Abs(n.Dot(Vector3.Create(0.3, 0.8, 0.52)));
            long ch(double v)
            {
                return D.Round((D.Pow(D.Clamp((double)(v * light), 0.0, 1.0), 1L / 1.7) * 255L));
            }
            var q = D.Build(new DartList<Vector3>(), l68_ =>
            {
                foreach (var v in p)
                {
                    l68_.Add(Vector3.Create(0.866 * v.X - 0.5 * v.Z, 0.9 * v.Y - 0.43 * (0.5 * v.X + 0.866 * v.Z), 0.9 * (0.5 * v.X + 0.866 * v.Z) + 0.43 * v.Y));
                }
            });
            tris.Add(((q[0].Z + q[1].Z + q[2].Z) / 3L, q, ((0xFF000000L | (D.Shl(ch(col.X), 16))) | (D.Shl(ch(col.Y), 8))) | ch(col.Z)));
        }
        for (long t = 0; t < m.Indices.Length; t += 3L)
        {
            long k = (long)m.Indices[t];
            add(D.Build(new DartList<Vector3>(), l69_ =>
            {
                for (long j = 0; j < 3; j++)
                {
                    l69_.Add(m.Position((long)m.Indices[t + j]));
                }
            }), m.Normal(k), Vector3.Create((double)m.Colors[k * 4], (double)m.Colors[k * 4 + 1], (double)m.Colors[k * 4 + 2]));
        }
        // Lo que se mueve: la vela llena y el remo.
        void quad(Vector3 a, Vector3 b, Vector3 c2, Vector3 d, Vector3 col)
        {
            var n = (b - a).Cross(c2 - a);
            n.Normalize();
            add(DartList<Vector3>.Of(new Vector3[] { a, b, c2 }), n, col);
            add(DartList<Vector3>.Of(new Vector3[] { b, d, c2 }), n, col);
        }
        // Las partes que giran, en su lugar.
        void moving(EnergyPart part, double y, double z)
        {
            var a = PieceMeshesLib.EnergyPartOf(part);
            for (long t = 0; t < a.Indices.Length; t += 3L)
            {
                long k = (long)a.Indices[t];
                add(D.Build(new DartList<Vector3>(), l70_ =>
                {
                    for (long j = 0; j < 3; j++)
                    {
                        l70_.Add(a.Position((long)a.Indices[t + j]) + Vector3.Create(0.0, y, z));
                    }
                }), a.Normal(k), Vector3.Create((double)a.Colors[k * 4], (double)a.Colors[k * 4 + 1], (double)a.Colors[k * 4 + 2]));
            }
        }
        if (id == Pieces.Molino)
        {
            moving(EnergyPart.Cap, EnergyMounts.MillAxle, 0.0);
            moving(EnergyPart.Sails, EnergyMounts.MillAxle, EnergyMounts.MillNose);
        }
        if (id == Pieces.RuedaAgua)
        {
            moving(EnergyPart.Wheel, EnergyMounts.WheelAxle, 0.0);
        }
        if (id == Pieces.Taladro)
        {
            moving(EnergyPart.Head, EnergyMounts.DrillHead, 0.0);
            moving(EnergyPart.Bit, EnergyMounts.DrillHead, 0.6);
        }
        if (id == Pieces.MastilVela)
        {
            const long nx = 6;
            const long ny = 7;
            Vector3 at(long i, long j)
            {
                return SailShape.Point(((double)i / nx) * 2L - 1L, (double)j / ny, 1.0, 0.8, 0.0) / 1.5;
            }
            for (long j = 0; j < ny; j++)
            {
                for (long i = 0; i < nx; i++)
                {
                    quad(at(i, j), at(i + 1, j), at(i, j + 1), at(i + 1, j + 1), Vector3.Create(0.84, 0.75, 0.57) * (D.IsEven(i) ? 1.0 : 0.88));
                }
            }
        }
        if (id == Pieces.Espadilla)
        {
            var wood = Vector3.Create(0.36, 0.2, 0.09);
            Vector3 p(double s2, double w)
            {
                return Vector3.Create(w, 0.15 - s2 * 0.27, s2);
            }
            quad(p(-0.4, -0.018), p(-0.4, 0.018), p(0.62, -0.018), p(0.62, 0.018), wood);
            quad(p(0.62, -0.04), p(0.62, 0.04), p(0.95, -0.075), p(0.95, 0.075), wood * 1.2);
        }
        tris.Sort(((double, DartList<Vector3>, long) a, (double, DartList<Vector3>, long) b) => D.Compare(a.Item1, b.Item1));
        double x0 = 1e9;
        double x1 = -1e9;
        double y0 = 1e9;
        double y1 = -1e9;
        foreach (var it71_ in tris)
        {
            var q = it71_.Item2;
            foreach (var v in q)
            {
                x0 = System.Math.Min(x0, v.X);
                x1 = System.Math.Max(x1, v.X);
                y0 = System.Math.Min(y0, v.Y);
                y1 = System.Math.Max(y1, v.Y);
            }
        }
        double s = 56L / System.Math.Max(x1 - x0, y1 - y0);
        Offset to(Vector3 v)
        {
            return new Offset(32L + (v.X - ((x0 + x1) / 2L)) * s, 32L - (v.Y - ((y0 + y1) / 2L)) * s);
        }
        var rec = new PictureRecorder();
        var c = new Canvas(rec);
        foreach (var it72_ in tris)
        {
            var q = it72_.Item2;
            long rgb = it72_.Item3;
            var path = new Path();
            path.AddPolygon(D.Build(new DartList<Offset>(), l73_ =>
            {
                foreach (var v in q)
                {
                    l73_.Add(to(v));
                }
            }), true);
            c.DrawPath(path, D.Also(new global::Worldloom.Interfaz.Paint(), o74_ => { o74_.Color = new Color(rgb); }));
            // El borde del mismo color tapa la juntura entre triángulos.
            c.DrawPath(path, D.Also(new global::Worldloom.Interfaz.Paint(), o75_ =>
            {
                o75_.Color = new Color(rgb);
                o75_.Style = PaintingStyle.Stroke;
                o75_.StrokeWidth = 0.5;
            }));
        }
        return rec.EndRecording();
    }

    /// <summary>El hueco de un marco (2b) sobre su pared: puerta o ventana.</summary>
    public static void _frameIcon(Canvas c, string id)
    {
        (bool Door, string Wall)? f = Pieces.Frames.Get(id);
        if (f is null)
        {
            return;
        }
        BuildingIconsLib._rect(c, 20.0, f.Value.Door ? 16.0 : 18.0, 44.0, f.Value.Door ? 58.0 : 42.0, BuildingIconsLib._woodDark);
        BuildingIconsLib._rect(c, 23.0, f.Value.Door ? 19.0 : 21.0, 41.0, f.Value.Door ? 58.0 : 39.0, f.Value.Door ? BuildingIconsLib._wood : new Color(0xFF9FD8E8L));
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        PieceIconPainter old = (PieceIconPainter)old_;
        return old.Id != Id;
    }
}
public static partial class BuildingIconsLib
{
    public static readonly Color _ink = new Color(0xFF3D2E1FL);
    public static readonly Color _wood = new Color(0xFFB07A48L);
    public static readonly Color _woodDark = new Color(0xFF7F5432L);
    public static readonly Color _stone = new Color(0xFFA9A49AL);
    public static readonly Color _straw = new Color(0xFFD9B865L);
    public static readonly Color _leather = new Color(0xFF8C5230L);
    public static readonly Color _gold = new Color(0xFFE3B23CL);
    public static readonly Paint _line = D.Also(new Paint(), o76_ =>
    {
        o76_.Color = BuildingIconsLib._ink;
        o76_.Style = PaintingStyle.Stroke;
        o76_.StrokeWidth = 2.2;
        o76_.StrokeJoin = StrokeJoin.Round;
    });

    public static void _poly(Canvas c, DartList<Offset> pts, Color fill)
    {
        var p = new Path();
        p.AddPolygon(pts, true);
        var o77_ = c;
        o77_.DrawPath(p, D.Also(new Paint(), o78_ => { o78_.Color = fill; }));
        o77_.DrawPath(p, BuildingIconsLib._line);
    }

    public static void _rect(Canvas c, double l, double t, double r, double b, Color fill)
    {
        BuildingIconsLib._poly(c, DartList<Offset>.Of(new Offset[] { new Offset(l, t), new Offset(r, t), new Offset(r, b), new Offset(l, b) }), fill);
    }

    public static void _dot(Canvas c, Offset at, double r, Color fill)
    {
        var o79_ = c;
        o79_.DrawCircle(at, r, D.Also(new Paint(), o80_ => { o80_.Color = fill; }));
        o79_.DrawCircle(at, r, BuildingIconsLib._line);
    }
}
