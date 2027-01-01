// Traducido de features/inventory/presentation/icon_atlas.dart.
#nullable disable
namespace Worldloom.Features.Inventory.Presentation;


/// <summary>
/// Íconos de los objetos (`recursos.md` §8.4): se dibujan **una vez** al
/// iniciar, de forma procedural (trazo de tinta + acuarela plana), en un
/// atlas `ui.Image`. Ninguna imagen se carga de disco.
/// </summary>
public partial class IconAtlas
{
    public const double Cell = 64.0;
    public static IconAtlas _instance;
    public static Task<IconAtlas> _loading;
    /// <summary>
    /// Los objetos que salieron sin dibujo propio (con su inicial): un test
    /// pide que no quede ninguno.
    /// </summary>
    public static readonly DartSet<string> WithoutIcon = new DartSet<string>();
    // ── Dibujos ────────────────────────────────────────────────────────
    public static readonly Color _ink = new Color(0xFF3D2E1FL);
    public static readonly Paint _stroke = D.Also(new Paint(), o1_ =>
    {
        o1_.Color = _ink;
        o1_.Style = PaintingStyle.Stroke;
        o1_.StrokeWidth = 2.6;
        o1_.StrokeJoin = StrokeJoin.Round;
        o1_.StrokeCap = StrokeCap.Round;
    });
    public static readonly Color _copper = new Color(0xFFC27A48L);
    public static readonly Color _copperDark = new Color(0xFF8E5530L);
    public static readonly Color _woodCol = new Color(0xFFB08454L);
    public static readonly Color _metal = new Color(0xFF9AA2AEL);
    public static readonly Color _metalDark = new Color(0xFF6E7684L);
    public readonly global::Worldloom.Interfaz.Image Image;
    public readonly DartMap<string, long> _cells;

    public struct CtorPrivate { }
    public IconAtlas(CtorPrivate _, global::Worldloom.Interfaz.Image image, DartMap<string, long> _cells)
    {
        this.Image = image;
        this._cells = _cells;
    }

    /// <summary>El atlas (se arma la primera vez).</summary>
    public static Task<IconAtlas> Load()
    {
        return (_loading ??= _build().Then((IconAtlas a) => _instance = a));
    }

    public static IconAtlas Ready
    {
        get => _instance;
    }

    public Rect RectOf(string id)
    {
        long i = _cells.Get(id) ?? _cells.Get("?").Value;
        const long cols = 16;
        return new Rect(default(Rect.CtorFromLTWH), (D.Mod(i, cols)) * Cell, (D.DivInt(i, cols)) * Cell, Cell, Cell);
    }

    public static async Task<IconAtlas> _build()
    {
        var ids = D.Build(new DartList<string>(), l2_ =>
        {
            l2_.AddAll(Items.All.Map((System.Func<ItemDef, string>)((ItemDef d) => d.Id)));
            l2_.Add("?");
        });
        // Los de fórmula (`iconografia.md` §3.4), en otro hilo.
        var raster = await WorkerPool.Heavy.Run<long, DartMap<string, byte[]>>((a0) => ItemIconSdf.RasterAll(a0), 64L);
        var byFormula = (await D.BuildAsync(new DartMap<string, global::Worldloom.Interfaz.Image>(), async l3_ =>
        {
            foreach (var e in raster.Entries)
            {
                l3_[((string)(object)e.Key)] = await _decode(((byte[])(object)e.Value));
            }
        }));
        var rec = new PictureRecorder();
        var canvas = new Canvas(rec);
        var cells = new DartMap<string, long>();
        for (long i = 0; i < ids.Length; i++)
        {
            cells[ids[i]] = i;
            canvas.Save();
            canvas.Translate((D.Mod(i, 16)) * Cell, (D.DivInt(i, 16)) * Cell);
            if (byFormula[ids[i]] is var s4_ && s4_ is { } t5_ && t5_ is var img2)
            {
                canvas.DrawImage(img2, Offset.Zero, new Paint());
            }
            else
            {
                _draw(canvas, ids[i]);
            }
            canvas.Restore();
        }
        long rows = D.Ceil(((double)ids.Length / 16));
        var img = await rec.EndRecording().ToImage(D.ToInt((16L * Cell)), D.ToInt((rows * Cell)));
        foreach (var i in byFormula.Values)
        {
            i.Dispose();
        }
        return new IconAtlas(default(IconAtlas.CtorPrivate), img, cells);
    }

    public static Task<global::Worldloom.Interfaz.Image> _decode(byte[] rgba)
    {
        var done = new DartCompleter<global::Worldloom.Interfaz.Image>();
        UiLib.DecodeImageFromPixels(rgba, 64L, 64L, PixelFormat.Rgba8888, (global::Worldloom.Interfaz.Image im) => { done.Complete(im); });
        return done.Future;
    }

    public static Paint _fill(Color c)
    {
        var o6_ = new Paint();
        o6_.Color = c;
        return o6_;
    }

    /// <summary>Un trazo levemente irregular (tinta a mano).</summary>
    public static Path _wobbly(DartList<Offset> pts, bool close = true)
    {
        var p = new Path();
        p.MoveTo(pts[0].Dx, pts[0].Dy);
        for (long i = 1; i <= pts.Length - (close ? 0L : 1L); i++)
        {
            var a = pts[i - 1];
            var b = pts[D.Mod(i, pts.Length)];
            var mid = new Offset(((a.Dx + b.Dx) / 2L) + System.Math.Sin(i * 1.7) * 1.2, ((a.Dy + b.Dy) / 2L) + System.Math.Cos(i * 2.3) * 1.2);
            p.QuadraticBezierTo(mid.Dx, mid.Dy, b.Dx, b.Dy);
        }
        if (close)
        {
            p.Close();
        }
        return p;
    }

    public static void _shape(Canvas c, DartList<Offset> pts, Color fill, Color shade = null)
    {
        var path = _wobbly(pts);
        c.DrawPath(path, _fill(fill));
        if (shade is not null)
        {
            c.Save();
            c.ClipPath(path);
            c.DrawRect(new Rect(default(Rect.CtorFromLTWH), 0.0, 38.0, 64.0, 30.0), _fill(shade));
            c.Restore();
        }
        c.DrawPath(path, _stroke);
    }

    public static DartList<Offset> _circle(Offset c, double r, long n = 10, double j = 0.0)
    {
        return D.Build(new DartList<Offset>(), l7_ =>
        {
            for (long k = 0; k < n; k++)
            {
                l7_.Add(c + (new Offset(System.Math.Cos((k * 2 * System.Math.PI) / n), System.Math.Sin((k * 2 * System.Math.PI) / n)) * (r + (D.IsEven(k) ? j : -j))));
            }
        });
    }

    public static void _stick(Canvas c, Offset a, Offset b, double w, Color col)
    {
        var d = b - a;
        var n = (new Offset(-d.Dy, d.Dx) / d.Distance) * w;
        _shape(c, DartList<Offset>.Of(new Offset[] { a + n, b + n, b - n, a - n }), col);
    }

    /// <summary>Un pez de perfil del color [col] (fase 8).</summary>
    public static void _fish(Canvas c, Color col)
    {
        _shape(c, DartList<Offset>.Of(new Offset[]
        {
            new Offset(8.0, 32.0),
            new Offset(22.0, 20.0),
            new Offset(42.0, 22.0),
            new Offset(50.0, 32.0),
            new Offset(42.0, 42.0),
            new Offset(22.0, 44.0),
        }), col, shade: Color.Lerp(col, new Color(0xFF000000L), 0.25));
        _shape(c, DartList<Offset>.Of(new Offset[] { new Offset(48.0, 32.0), new Offset(60.0, 20.0), new Offset(60.0, 44.0) }), col);
        c.DrawCircle(new Offset(17.0, 30.0), 2.6, _fill(_ink));
    }

    /// <summary>Un plato hondo con [food] encima (fase 8); fino con borde dorado.</summary>
    public static void _dish(Canvas c, Color food, bool fine = false)
    {
        _shape(c, _circle(new Offset(32.0, 30.0), 13.0, 9L, 2.0), food);
        _shape(c, DartList<Offset>.Of(new Offset[]
        {
            new Offset(6.0, 34.0),
            new Offset(58.0, 34.0),
            new Offset(48.0, 52.0),
            new Offset(16.0, 52.0),
        }), new Color(0xFFE6D3B0L), shade: new Color(0xFFC9B48EL));
        if (fine)
        {
            c.DrawLine(new Offset(10.0, 36.0), new Offset(54.0, 36.0), D.Also(new Paint(), o8_ =>
            {
                o8_.Color = new Color(0xFFE3B23CL);
                o8_.StrokeWidth = 3.0;
            }));
        }
    }

    /// <summary>Un pergamino enrollado con el sello del color de su hechizo (§17.5).</summary>
    public static void _scroll(Canvas c, Color seal)
    {
        _shape(c, DartList<Offset>.Of(new Offset[]
        {
            new Offset(14.0, 14.0),
            new Offset(48.0, 14.0),
            new Offset(48.0, 52.0),
            new Offset(14.0, 52.0),
        }), new Color(0xFFEEDDB4L), shade: new Color(0xFFD9C394L));
        _shape(c, DartList<Offset>.Of(new Offset[]
        {
            new Offset(10.0, 8.0),
            new Offset(52.0, 8.0),
            new Offset(52.0, 18.0),
            new Offset(10.0, 18.0),
        }), new Color(0xFFD9C394L));
        _shape(c, DartList<Offset>.Of(new Offset[]
        {
            new Offset(10.0, 48.0),
            new Offset(52.0, 48.0),
            new Offset(52.0, 58.0),
            new Offset(10.0, 58.0),
        }), new Color(0xFFD9C394L));
        foreach (double y in DartList<double>.Unmodifiable(new double[] { 26.0, 32.0 }))
        {
            c.DrawLine(new Offset(20.0, y), new Offset(42.0, y), D.Also(new Paint(), o9_ =>
            {
                o9_.Color = new Color(0x803D2E1FL);
                o9_.StrokeWidth = 1.6;
            }));
        }
        _shape(c, _circle(new Offset(40.0, 42.0), 7.0, 9L, 1.0), seal);
    }

    /// <summary>El color de cada hechizo en su sello (igual que en la mano, §17.6).</summary>
    public static Color _spellInk(SpellDef s)
    {
        return ((Color)(s.Id switch
        {
            var c10_ when c10_ == Spells.Fuego => new Color(0xFFE8551EL),
            var c11_ when c11_ == Spells.Hielo => new Color(0xFF8FD3F5L),
            var c12_ when c12_ == Spells.Rayo => new Color(0xFFB58CF0L),
            var c13_ when c13_ == Spells.Tierra => new Color(0xFF9A6A3CL),
            var c14_ when c14_ == Spells.Agua => new Color(0xFF2E7FD9L),
            var c15_ when (c15_ == Spells.Curar || c15_ == Spells.Sanar) => new Color(0xFF5CCB6AL),
            var c16_ when (c16_ == Spells.Aura || c16_ == Spells.Barrera) => new Color(0xFFE9D27AL),
            var c17_ when c17_ == Spells.Vigor => new Color(0xFFF08A3CL),
            _ => new Color(0xFFA9C8F0L),
        }));
    }

    /// <summary>
    /// Herramientas, armas y lo de la granja y el agua (antes salían «?»).
    /// Semillas de árbol (`recursos.md` §5.16): bellota con capuchón, piña
    /// de escamas, sámara con dos alas, amento lanudo, nuez redonda.
    /// </summary>
    public static bool _treeSeed(Canvas c, string id)
    {
        long? kind = TreeSeeds.SpeciesOf(id);
        if (kind is null)
        {
            return false;
        }
        var brown = new Color(0xFF8C5A2CL);
        var dark = new Color(0xFF5E3A1CL);
        switch (kind.Value)
        {
            case 1:
                // bellota
                _shape(c, _circle(new Offset(32.0, 38.0), 13.0, 12L), brown, shade: dark);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(16.0, 30.0),
                    new Offset(20.0, 20.0),
                    new Offset(32.0, 16.0),
                    new Offset(44.0, 20.0),
                    new Offset(48.0, 30.0),
                }), new Color(0xFF6B5330L), shade: new Color(0xFF4A391FL));
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(30.0, 16.0),
                    new Offset(31.0, 8.0),
                    new Offset(34.0, 8.0),
                    new Offset(34.0, 16.0),
                }), dark);
                break;
            case 2:
                // piña
                for (long row = 0; row < 5; row++)
                {
                    double y = 14.0 + row * 9;
                    double w = 7.0 + ((row < 3) ? row * 3 : (4 - row) * 3 + 3);
                    foreach (double x in DartList<double>.Of(new double[] { 32L - w * 0.6, 32L + w * 0.6 }))
                    {
                        _shape(c, _circle(new Offset(x, y), 6.0, 6L), new Color(0xFF7E5228L), shade: new Color(0xFF55361AL));
                    }
                }
                break;
            case 3:
                // sámara
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(8.0, 22.0),
                    new Offset(30.0, 30.0),
                    new Offset(30.0, 38.0),
                    new Offset(10.0, 40.0),
                }), new Color(0xFFD8C08AL), shade: new Color(0xFFB59D68L));
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(56.0, 22.0),
                    new Offset(34.0, 30.0),
                    new Offset(34.0, 38.0),
                    new Offset(54.0, 40.0),
                }), new Color(0xFFD8C08AL), shade: new Color(0xFFB59D68L));
                _shape(c, _circle(new Offset(32.0, 34.0), 6.0, 8L), brown, shade: dark);
                break;
            case 4:
                // amento
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(26.0, 10.0),
                    new Offset(38.0, 10.0),
                    new Offset(40.0, 52.0),
                    new Offset(32.0, 58.0),
                    new Offset(24.0, 52.0),
                }), new Color(0xFFE6E0B8L), shade: new Color(0xFFBDB68AL));
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(30.0, 4.0),
                    new Offset(34.0, 4.0),
                    new Offset(34.0, 11.0),
                    new Offset(30.0, 11.0),
                }), dark);
                break;
            default:
                // nuez
                _shape(c, _circle(new Offset(32.0, 34.0), 16.0, 12L, 1.0), new Color(0xFFA06A34L), shade: dark);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(31.0, 18.0),
                    new Offset(33.0, 18.0),
                    new Offset(33.0, 50.0),
                    new Offset(31.0, 50.0),
                }), dark);
                break;
        }
        return true;
    }

    public static bool _drawTool(Canvas c, string id)
    {
        switch (id)
        {
            case var c19_ when c19_ == Items.Olla:
                _stick(c, new Offset(14.0, 20.0), new Offset(50.0, 20.0), 2.5, new Color(0xFF55504AL));
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(10.0, 24.0),
                    new Offset(54.0, 24.0),
                    new Offset(48.0, 52.0),
                    new Offset(16.0, 52.0),
                }), new Color(0xFF8A847CL), shade: new Color(0xFF625D56L));
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(12.0, 24.0),
                    new Offset(52.0, 24.0),
                    new Offset(50.0, 29.0),
                    new Offset(14.0, 29.0),
                }), new Color(0xFF3E3A35L));
                break;
            case var c20_ when (c20_ == MetalItems.MenaCobre || c20_ == MetalItems.MenaHierro):
                Color fleck = (id == MetalItems.MenaCobre) ? new Color(0xFFD9823EL) : new Color(0xFFA34A32L);
                _shape(c, _circle(new Offset(32.0, 36.0), 20.0, 9L, 3.0), new Color(0xFF8E8A84L), shade: new Color(0xFF6A6660L));
                foreach (var o in DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(24.0, 30.0),
                    new Offset(38.0, 28.0),
                    new Offset(30.0, 44.0),
                    new Offset(42.0, 42.0),
                }))
                {
                    _shape(c, _circle(o, 4.5, 6L, 1.0), fleck);
                }
                break;
            case var c21_ when (c21_ == MetalItems.LingoteCobre || c21_ == MetalItems.LingoteHierro):
                bool copper = id == MetalItems.LingoteCobre;
                Color top = copper ? new Color(0xFFE39A5AL) : new Color(0xFFB4BCC8L);
                Color side = copper ? new Color(0xFFB36A34L) : new Color(0xFF7E8794L);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(8.0, 40.0),
                    new Offset(56.0, 40.0),
                    new Offset(50.0, 52.0),
                    new Offset(14.0, 52.0),
                }), side);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(14.0, 24.0),
                    new Offset(50.0, 24.0),
                    new Offset(56.0, 40.0),
                    new Offset(8.0, 40.0),
                }), top, shade: side);
                _stick(c, new Offset(18.0, 29.0), new Offset(40.0, 29.0), 2.0, new Color(0x80FFFFFFL));
                break;
            case var c22_ when c22_ == MetalItems.Tela:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(8.0, 22.0),
                    new Offset(52.0, 16.0),
                    new Offset(58.0, 44.0),
                    new Offset(14.0, 50.0),
                }), new Color(0xFF5279A0L), shade: new Color(0xFF3A5A7CL));
                for (long k = 0; k < 3; k++)
                {
                    _stick(c, new Offset(11L + k * 1.0, 30L + k * 7.0), new Offset(54L + k * 1.0, 24L + k * 7.0), 1.6, new Color(0xFFE6DCC8L));
                }
                break;
            case var c23_ when c23_ == MetalItems.HachaHierro:
                _stick(c, new Offset(16.0, 56.0), new Offset(42.0, 10.0), 3.5, _woodCol);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(30.0, 10.0),
                    new Offset(54.0, 6.0),
                    new Offset(58.0, 32.0),
                    new Offset(36.0, 24.0),
                }), new Color(0xFFA8B2C0L), shade: new Color(0xFF6E7888L));
                _stick(c, new Offset(55.0, 8.0), new Offset(58.0, 30.0), 2.0, new Color(0xFFEAF0F6L));
                break;
            case var c24_ when c24_ == MetalItems.PicoHierro:
                _stick(c, new Offset(18.0, 58.0), new Offset(36.0, 14.0), 3.5, _woodCol);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(8.0, 22.0),
                    new Offset(34.0, 6.0),
                    new Offset(60.0, 22.0),
                    new Offset(36.0, 15.0),
                }), new Color(0xFFA8B2C0L), shade: new Color(0xFF6E7888L));
                _stick(c, new Offset(9.0, 21.0), new Offset(16.0, 15.0), 2.0, new Color(0xFFEAF0F6L));
                break;
            case var c25_ when c25_ == DigItems.Pico:
                _stick(c, new Offset(18.0, 58.0), new Offset(36.0, 14.0), 3.5, _woodCol);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(10.0, 20.0),
                    new Offset(34.0, 8.0),
                    new Offset(58.0, 22.0),
                    new Offset(36.0, 16.0),
                }), _metal, shade: _metalDark);
                break;
            case var c26_ when c26_ == BuildMaterials.Martillo:
                _stick(c, new Offset(20.0, 58.0), new Offset(34.0, 20.0), 3.5, _woodCol);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(18.0, 10.0),
                    new Offset(50.0, 18.0),
                    new Offset(46.0, 32.0),
                    new Offset(14.0, 24.0),
                }), new Color(0xFF8C8478L), shade: new Color(0xFF6A635AL));
                break;
            case var c27_ when c27_ == FarmItems.Azada:
                _stick(c, new Offset(14.0, 58.0), new Offset(44.0, 12.0), 3.2, _woodCol);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(40.0, 8.0),
                    new Offset(56.0, 12.0),
                    new Offset(54.0, 30.0),
                    new Offset(46.0, 24.0),
                }), _metal, shade: _metalDark);
                break;
            case var c28_ when c28_ == FarmItems.Regadera:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(14.0, 26.0),
                    new Offset(42.0, 26.0),
                    new Offset(42.0, 54.0),
                    new Offset(14.0, 54.0),
                }), new Color(0xFF7BAE9AL), shade: new Color(0xFF5A8C78L));
                _stick(c, new Offset(42.0, 46.0), new Offset(58.0, 24.0), 2.6, new Color(0xFF7BAE9AL));
                _shape(c, _circle(new Offset(28.0, 18.0), 9.0, 8L), new Color(0x00000000L));
                break;
            case var c29_ when c29_ == MetalItems.HachaRoca:
                _stick(c, new Offset(16.0, 56.0), new Offset(42.0, 10.0), 3.5, _woodCol);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(30.0, 10.0),
                    new Offset(54.0, 8.0),
                    new Offset(56.0, 30.0),
                    new Offset(36.0, 24.0),
                }), new Color(0xFF8C8478L), shade: new Color(0xFF6A635AL));
                break;
            case var c30_ when c30_ == MetalItems.HachaCobre:
                _stick(c, new Offset(16.0, 56.0), new Offset(42.0, 10.0), 3.5, _woodCol);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(30.0, 10.0),
                    new Offset(54.0, 6.0),
                    new Offset(58.0, 32.0),
                    new Offset(36.0, 24.0),
                }), _copper, shade: _copperDark);
                break;
            case var c31_ when c31_ == MetalItems.PicoCobre:
                _stick(c, new Offset(18.0, 58.0), new Offset(36.0, 14.0), 3.5, _woodCol);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(8.0, 22.0),
                    new Offset(34.0, 6.0),
                    new Offset(60.0, 22.0),
                    new Offset(36.0, 15.0),
                }), _copper, shade: _copperDark);
                break;
            case var c32_ when (c32_ == MetalItems.AzadaCobre || c32_ == MetalItems.AzadaHierro):
                _stick(c, new Offset(14.0, 58.0), new Offset(44.0, 12.0), 3.2, _woodCol);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(40.0, 8.0),
                    new Offset(56.0, 12.0),
                    new Offset(54.0, 30.0),
                    new Offset(46.0, 24.0),
                }), (id == MetalItems.AzadaCobre) ? _copper : new Color(0xFFA8B2C0L), shade: (id == MetalItems.AzadaCobre) ? _copperDark : new Color(0xFF6E7888L));
                break;
            case var c33_ when (c33_ == MetalItems.RegaderaCobre || c33_ == MetalItems.RegaderaHierro):
                Color col = (id == MetalItems.RegaderaCobre) ? _copper : new Color(0xFFA8B2C0L);
                Color dark = (id == MetalItems.RegaderaCobre) ? _copperDark : new Color(0xFF6E7888L);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(14.0, 26.0),
                    new Offset(42.0, 26.0),
                    new Offset(42.0, 54.0),
                    new Offset(14.0, 54.0),
                }), col, shade: dark);
                _stick(c, new Offset(42.0, 46.0), new Offset(58.0, 24.0), 2.6, col);
                break;
            case var c34_ when c34_ == MetalItems.CarbonMineral:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(10.0, 44.0),
                    new Offset(18.0, 18.0),
                    new Offset(42.0, 12.0),
                    new Offset(54.0, 34.0),
                    new Offset(40.0, 54.0),
                }), new Color(0xFF1E1F24L), shade: new Color(0xFF101114L));
                c.DrawLine(new Offset(22.0, 22.0), new Offset(38.0, 18.0), D.Also(new Paint(), o35_ =>
                {
                    o35_.Color = new Color(0xFF7A8090L);
                    o35_.StrokeWidth = 2.0;
                }));
                break;
            case var c36_ when c36_ == CombatItems.Espada:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(44.0, 6.0),
                    new Offset(52.0, 12.0),
                    new Offset(26.0, 40.0),
                    new Offset(20.0, 34.0),
                }), _metal, shade: _metalDark);
                _stick(c, new Offset(14.0, 32.0), new Offset(30.0, 48.0), 2.6, new Color(0xFF8A6A3AL));
                _stick(c, new Offset(22.0, 42.0), new Offset(10.0, 56.0), 3.0, _woodCol);
                break;
            case var c37_ when c37_ == CombatItems.EspadaEscudo:
                // Escudo redondo detrás y la espada corta cruzada delante.
                _shape(c, _circle(new Offset(24.0, 34.0), 17.0, 12L, 1.0), new Color(0xFF8E5B34L), shade: new Color(0xFF6E4426L));
                _shape(c, _circle(new Offset(24.0, 34.0), 5.0, 8L), _metal);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(50.0, 6.0),
                    new Offset(56.0, 12.0),
                    new Offset(36.0, 34.0),
                    new Offset(30.0, 28.0),
                }), _metal, shade: _metalDark);
                _stick(c, new Offset(26.0, 26.0), new Offset(38.0, 38.0), 2.4, new Color(0xFF8A6A3AL));
                _stick(c, new Offset(32.0, 34.0), new Offset(24.0, 44.0), 2.6, _woodCol);
                break;
            case var c38_ when c38_ == CombatItems.Mandoble:
                // Hoja larga y ancha en diagonal, guarda amplia.
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(50.0, 2.0),
                    new Offset(60.0, 10.0),
                    new Offset(26.0, 44.0),
                    new Offset(18.0, 36.0),
                }), _metal, shade: _metalDark);
                _stick(c, new Offset(10.0, 34.0), new Offset(30.0, 54.0), 3.0, new Color(0xFF8A6A3AL));
                _stick(c, new Offset(20.0, 44.0), new Offset(6.0, 60.0), 3.2, _woodCol);
                break;
            case var c39_ when c39_ == CombatItems.Baston:
                // Vara larga con una gema azul en el gancho de arriba.
                _stick(c, new Offset(14.0, 60.0), new Offset(40.0, 16.0), 2.8, _woodCol);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(36.0, 18.0),
                    new Offset(36.0, 8.0),
                    new Offset(48.0, 4.0),
                    new Offset(54.0, 12.0),
                    new Offset(48.0, 20.0),
                }), _woodCol);
                _shape(c, _circle(new Offset(45.0, 13.0), 5.5, 8L), new Color(0xFF5FB3F0L), shade: new Color(0xFF3A86C8L));
                break;
            case var c40_ when c40_ == CombatItems.Varita:
                // Varita corta con estrella brillante en la punta.
                _stick(c, new Offset(14.0, 52.0), new Offset(40.0, 26.0), 2.2, new Color(0xFF6B4A2EL));
                _shape(c, D.Build(new DartList<Offset>(), l41_ =>
                {
                    for (long k = 0; k < 10; k++)
                    {
                        l41_.Add(new Offset(46.0, 18.0) + (new Offset(System.Math.Cos(((k * System.Math.PI) / 5L) - (System.Math.PI / 2L)), System.Math.Sin(((k * System.Math.PI) / 5L) - (System.Math.PI / 2L))) * (D.IsEven(k) ? 12.0 : 5.0)));
                    }
                }), new Color(0xFFF2D25CL));
                break;
            case var c42_ when c42_ == CombatItems.Lanza:
                _stick(c, new Offset(10.0, 58.0), new Offset(46.0, 16.0), 2.4, _woodCol);
                _shape(c, DartList<Offset>.Of(new Offset[] { new Offset(44.0, 12.0), new Offset(58.0, 4.0), new Offset(52.0, 20.0) }), new Color(0xFF545B66L));
                break;
            case var c43_ when c43_ == CombatItems.Maza:
                _stick(c, new Offset(16.0, 58.0), new Offset(36.0, 28.0), 3.2, _woodCol);
                _shape(c, _circle(new Offset(40.0, 22.0), 12.0, 8L, 2.0), new Color(0xFF9C978CL), shade: new Color(0xFF7A766CL));
                break;
            case var c44_ when c44_ == CombatItems.Arco:
            case var c45_ when c45_ == CombatItems.ArcoCobre:
            case var c46_ when c46_ == CombatItems.ArcoHierro || BowForm.IsShort(c46_):
                long tier = BowTiers.Of(id).Value.Tier;
                // El corto, el mismo dibujo más chico y centrado.
                double size = BowForm.Size(id);
                c.Save();
                c.Translate(32.0 * (1.0 - size), 32.0 * (1.0 - size));
                c.Scale(size, size);
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(16.0, 6.0),
                    new Offset(40.0, 18.0),
                    new Offset(44.0, 32.0),
                    new Offset(40.0, 46.0),
                    new Offset(16.0, 58.0),
                    new Offset(34.0, 40.0),
                    new Offset(36.0, 32.0),
                    new Offset(34.0, 24.0),
                }), (tier >= 3) ? new Color(0xFF5A3A22L) : _woodCol);
                c.DrawLine(new Offset(16.0, 6.0), new Offset(16.0, 58.0), D.Also(new Paint(), o47_ =>
                {
                    o47_.Color = new Color(0xFFEDE6D2L);
                    o47_.StrokeWidth = 1.6;
                }));
                // El tier se ve (§5.0.2): bandas del metal en el agarre y los
                // brazos.
                if (tier > 0)
                {
                    var band = new Paint();
                    band.Color = (tier >= 3) ? new Color(0xFFB4BAC4L) : new Color(0xFFD27A3CL);
                    band.StrokeWidth = 4.0;
                    c.DrawLine(new Offset(34.0, 30.0), new Offset(44.0, 34.0), band);
                    c.DrawLine(new Offset(27.0, 13.0), new Offset(33.0, 19.0), band);
                    c.DrawLine(new Offset(27.0, 51.0), new Offset(33.0, 45.0), band);
                }
                c.Restore();
                break;
            case var c48_ when c48_ == ArrowKind.Of(c48_).Id:
                var (_, tipCol, featherCol) = ((Color, Color, Color))(ArrowKind.Of(id).Index switch
                {
                    1 => (default, new Color(0xFFB4BAC4L), new Color(0xFF4A5A80L)),
                    2 => (default, new Color(0xFFF0802AL), new Color(0xFFFFC23CL)),
                    3 => (default, new Color(0xFFEFE6CCL), new Color(0xFF6FC4B8L)),
                    _ => (default, new Color(0xFF545B66L), new Color(0xFFE6E0D0L)),
                });
                _stick(c, new Offset(12.0, 52.0), new Offset(48.0, 16.0), 1.8, _woodCol);
                _shape(c, DartList<Offset>.Of(new Offset[] { new Offset(46.0, 10.0), new Offset(56.0, 8.0), new Offset(54.0, 18.0) }), tipCol);
                _shape(c, DartList<Offset>.Of(new Offset[] { new Offset(12.0, 52.0), new Offset(8.0, 44.0), new Offset(18.0, 48.0) }), featherCol);
                break;
            case var c49_ when c49_ == FarmItems.Dardo:
                _stick(c, new Offset(16.0, 48.0), new Offset(46.0, 18.0), 1.6, _woodCol);
                _shape(c, DartList<Offset>.Of(new Offset[] { new Offset(44.0, 14.0), new Offset(54.0, 10.0), new Offset(50.0, 20.0) }), new Color(0xFF7A5FB0L));
                break;
            case var c50_ when c50_ == FarmItems.Jaula:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(12.0, 20.0),
                    new Offset(52.0, 20.0),
                    new Offset(52.0, 54.0),
                    new Offset(12.0, 54.0),
                }), new Color(0xFFD9C49AL), shade: new Color(0xFFBFA878L));
                for (long k = 0; k < 4; k++)
                {
                    double x = 18.0 + k * 9.5;
                    c.DrawLine(new Offset(x, 22.0), new Offset(x, 52.0), D.Also(new Paint(), o51_ =>
                    {
                        o51_.Color = new Color(0xFF8A6A3AL);
                        o51_.StrokeWidth = 2.0;
                    }));
                }
                break;
            case var c52_ when c52_ == LiquidItems.Balde:
            case var c53_ when c53_ == LiquidItems.BaldeAgua:
                // Visto un poco desde arriba (`water.md` §12.4): vacío, la boca
                // oscura; lleno, la boca azul con gotas que saltan. Así se lee en
                // la barra si va lleno.
                c.DrawArc(new Rect(default(Rect.CtorFromLTRB), 14.0, 4.0, 50.0, 44.0), System.Math.PI, System.Math.PI, false, D.Also(new Paint(), o54_ =>
                {
                    o54_.Color = _ink;
                    o54_.Style = PaintingStyle.Stroke;
                    o54_.StrokeWidth = 2.5;
                }));
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(13.0, 26.0),
                    new Offset(51.0, 26.0),
                    new Offset(45.0, 58.0),
                    new Offset(19.0, 58.0),
                }), _woodCol, shade: new Color(0xFF8A6A3AL));
                foreach (double y in DartList<double>.Unmodifiable(new double[] { 36.0, 50.0 }))
                {
                    c.DrawLine(new Offset(15L + (y - 26L) * 0.19, y), new Offset(49L - (y - 26L) * 0.19, y), D.Also(new Paint(), o55_ =>
                    {
                        o55_.Color = new Color(0xFF6B4A2AL);
                        o55_.StrokeWidth = 2.5;
                    }));
                }
                bool full = id == LiquidItems.BaldeAgua;
                var mouth = D.Build(new DartList<Offset>(), l56_ =>
                {
                    foreach (var o in _circle(Offset.Zero, 1.0, 14L))
                    {
                        l56_.Add(new Offset(32L + o.Dx * 19L, 26L + o.Dy * 6L));
                    }
                });
                _shape(c, mouth, full ? new Color(0xFF5DB2EEL) : new Color(0xFF5A3D22L));
                if (full)
                {
                    c.DrawLine(new Offset(22.0, 26.0), new Offset(30.0, 24.0), D.Also(new Paint(), o57_ =>
                    {
                        o57_.Color = new Color(0xFFD8F0FFL);
                        o57_.StrokeWidth = 2.0;
                    }));
                    foreach (var it58_ in DartList<(Offset, double)>.Unmodifiable(new (Offset, double)[]
                    {
                        (new Offset(44.0, 14.0), 3.5),
                        (new Offset(52.0, 20.0), 2.5),
                    }))
                    {
                        var o = it58_.Item1;
                        double r = it58_.Item2;
                        _shape(c, _circle(o, r, 8L), new Color(0xFF5DB2EEL));
                    }
                }
                break;
            default:
                var spell = Spells.OfScroll(id);
                if (spell is not null)
                {
                    _scroll(c, _spellInk(spell));
                    return true;
                }
                if (DartString.StartsWith(id, "semilla_"))
                {
                    foreach (var o in DartList<Offset>.Unmodifiable(new Offset[]
                    {
                        new Offset(24.0, 30.0),
                        new Offset(38.0, 26.0),
                        new Offset(32.0, 42.0),
                        new Offset(44.0, 40.0),
                    }))
                    {
                        _shape(c, _circle(o, 5.0, 6L), new Color(0xFFC9A66BL), shade: new Color(0xFFA6844EL));
                    }
                    return true;
                }
                return false;
        }
        return true;
    }

    public static void _draw(Canvas c, string id)
    {
        if (BuildingIcons.Draw(c, id))
        {
            return;
        }
        if (_treeSeed(c, id))
        {
            return;
        }
        if (_drawTool(c, id))
        {
            return;
        }
        var fishDef = FishCatalog.ByItem(id);
        if (fishDef is not null)
        {
            _fish(c, new Color(0xFF000000L | fishDef.Color));
            return;
        }
        (DishDef, DishGrade)? dish = Dishes.OfItem(id);
        if (dish is not null)
        {
            var col = new Color(dish.Value.Item1.Color);
            if (dish.Value.Item2 == DishGrade.Burnt)
            {
                col = Color.Lerp(col, new Color(0xFF2A1E16L), 0.6);
            }
            _dish(c, col, fine: dish.Value.Item2 == DishGrade.Fine);
            return;
        }
        switch (id)
        {
            case var c59_ when c59_ == MapItems.Catalejo:
                // El catalejo (`mapa_y_marcas.md` §6): tubo de cuero en diagonal,
                // aros de latón y el vidrio celeste en la punta.
                _stick(c, new Offset(12.0, 52.0), new Offset(36.0, 28.0), 7.0, new Color(0xFF7A4E2EL));
                _stick(c, new Offset(34.0, 30.0), new Offset(52.0, 12.0), 5.0, new Color(0xFFC9A04AL));
                foreach (var p in DartList<Offset>.Unmodifiable(new Offset[] { new Offset(14.0, 50.0), new Offset(34.0, 30.0) }))
                {
                    _shape(c, _circle(p, 7.5, 8L), new Color(0xFFD9B25AL), shade: new Color(0xFFA9823AL));
                }
                _shape(c, _circle(new Offset(52.0, 12.0), 5.0, 8L), new Color(0xFFA9DDF0L));
                break;
            case var c60_ when c60_ == Items.Cana:
                _stick(c, new Offset(10.0, 56.0), new Offset(54.0, 8.0), 2.6, new Color(0xFF8A5A32L));
                c.DrawLine(new Offset(54.0, 8.0), new Offset(56.0, 46.0), D.Also(new Paint(), o61_ =>
                {
                    o61_.Color = _ink;
                    o61_.StrokeWidth = 1.2;
                }));
                _shape(c, _circle(new Offset(56.0, 48.0), 4.0, 6L), new Color(0xFFD8403AL));
                break;
            case var c62_ when c62_ == Items.Trampa:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(8.0, 46.0),
                    new Offset(56.0, 46.0),
                    new Offset(56.0, 54.0),
                    new Offset(8.0, 54.0),
                }), new Color(0xFF9A6A3EL));
                _stick(c, new Offset(32.0, 46.0), new Offset(30.0, 24.0), 2.0, new Color(0xFF8A5A32L));
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(8.0, 22.0),
                    new Offset(56.0, 14.0),
                    new Offset(58.0, 22.0),
                    new Offset(10.0, 30.0),
                }), new Color(0xFFA8A398L), shade: new Color(0xFF85807AL));
                break;
            case var c63_ when c63_ == Items.Carne:
                _shape(c, _circle(new Offset(30.0, 34.0), 17.0, 9L, 2.0), new Color(0xFFC8505AL), shade: new Color(0xFFA63C48L));
                _stick(c, new Offset(44.0, 22.0), new Offset(56.0, 10.0), 3.0, new Color(0xFFF2EADBL));
                break;
            case var c64_ when c64_ == Items.Cuero:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(12.0, 14.0),
                    new Offset(30.0, 18.0),
                    new Offset(52.0, 12.0),
                    new Offset(50.0, 36.0),
                    new Offset(54.0, 54.0),
                    new Offset(30.0, 48.0),
                    new Offset(10.0, 54.0),
                    new Offset(14.0, 34.0),
                }), new Color(0xFFB07A48L), shade: new Color(0xFF8E5F36L));
                break;
            case var c65_ when c65_ == Items.Hueso:
                _stick(c, new Offset(16.0, 48.0), new Offset(48.0, 16.0), 4.0, new Color(0xFFF2EADBL));
                foreach (var o in DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(13.0, 46.0),
                    new Offset(18.0, 52.0),
                    new Offset(46.0, 12.0),
                    new Offset(51.0, 18.0),
                }))
                {
                    _shape(c, _circle(o, 5.0, 7L), new Color(0xFFF2EADBL));
                }
                break;
            case var c66_ when c66_ == Items.Pluma:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(14.0, 54.0),
                    new Offset(24.0, 24.0),
                    new Offset(46.0, 8.0),
                    new Offset(40.0, 34.0),
                }), new Color(0xFFB4552FL), shade: new Color(0xFF2F6B55L));
                c.DrawLine(new Offset(14.0, 54.0), new Offset(44.0, 12.0), _stroke);
                break;
            case var c67_ when c67_ == Items.Concha:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(32.0, 12.0),
                    new Offset(54.0, 40.0),
                    new Offset(32.0, 52.0),
                    new Offset(10.0, 40.0),
                }), new Color(0xFFF0C8B0L), shade: new Color(0xFFD9A58CL));
                foreach (double x in DartList<double>.Unmodifiable(new double[] { 24.0, 32.0, 40.0 }))
                {
                    c.DrawLine(new Offset(32.0, 14.0), new Offset(x, 50.0), D.Also(_stroke, o68_ => { o68_.StrokeWidth = 1.4; }));
                }
                _stroke.StrokeWidth = 2.6;
                break;
            case var c69_ when c69_ == Items.Huevo:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(32.0, 10.0),
                    new Offset(46.0, 26.0),
                    new Offset(44.0, 48.0),
                    new Offset(32.0, 54.0),
                    new Offset(20.0, 48.0),
                    new Offset(18.0, 26.0),
                }), new Color(0xFFF0E6CFL), shade: new Color(0xFFD9CBACL));
                c.DrawCircle(new Offset(28.0, 30.0), 2.0, _fill(new Color(0xFFA08A68L)));
                c.DrawCircle(new Offset(36.0, 40.0), 2.0, _fill(new Color(0xFFA08A68L)));
                break;
            case var c70_ when c70_ == Items.Madera:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(10.0, 26.0),
                    new Offset(46.0, 18.0),
                    new Offset(50.0, 40.0),
                    new Offset(14.0, 48.0),
                }), new Color(0xFF9A6A3EL), shade: new Color(0xFF7A5030L));
                _shape(c, _circle(new Offset(48.0, 29.0), 11.0), new Color(0xFFE2C08CL));
                c.DrawCircle(new Offset(48.0, 29.0), 5.0, _stroke);
                break;
            case var c71_ when c71_ == Items.Palo:
                _stick(c, new Offset(10.0, 52.0), new Offset(54.0, 12.0), 3.5, new Color(0xFF8A5A32L));
                _stick(c, new Offset(34.0, 30.0), new Offset(46.0, 34.0), 2.0, new Color(0xFF8A5A32L));
                break;
            case var c72_ when c72_ == Items.Hoja:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(12.0, 52.0),
                    new Offset(20.0, 22.0),
                    new Offset(50.0, 10.0),
                    new Offset(44.0, 40.0),
                }), new Color(0xFF6FA34AL), shade: new Color(0xFF55843AL));
                c.DrawLine(new Offset(14.0, 50.0), new Offset(46.0, 16.0), _stroke);
                break;
            case var c73_ when c73_ == Items.Fibra:
                for (long k = 0; k < 5; k++)
                {
                    double x = 18.0 + k * 7;
                    _shape(c, DartList<Offset>.Of(new Offset[]
                    {
                        new Offset(x, 56.0),
                        new Offset(x + 3L, 56.0),
                        new Offset(x + 8L - k * 3, 10.0),
                    }), new Color(0xFFC7B46AL));
                }
                _stick(c, new Offset(14.0, 40.0), new Offset(52.0, 40.0), 2.5, new Color(0xFF8C6E3AL));
                break;
            case var c74_ when c74_ == Items.Piedra:
                _shape(c, _circle(new Offset(32.0, 36.0), 19.0, 9L, 2.0), new Color(0xFFA8A398L), shade: new Color(0xFF85807AL));
                break;
            case var c75_ when c75_ == Items.Pedernal:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(14.0, 44.0),
                    new Offset(26.0, 14.0),
                    new Offset(50.0, 22.0),
                    new Offset(46.0, 50.0),
                }), new Color(0xFF4C5462L), shade: new Color(0xFF343A44L));
                c.DrawLine(new Offset(28.0, 20.0), new Offset(36.0, 30.0), D.Also(new Paint(), o76_ =>
                {
                    o76_.Color = new Color(0xFFDDE6F2L);
                    o76_.StrokeWidth = 2.4;
                }));
                break;
            case var c77_ when c77_ == Items.BroteLuz:
                _stick(c, new Offset(32.0, 58.0), new Offset(32.0, 30.0), 3.0, new Color(0xFF4E7A3CL));
                c.DrawCircle(new Offset(32.0, 24.0), 14.0, _fill(new Color(0x5578E6D2L)));
                _shape(c, _circle(new Offset(32.0, 24.0), 9.0, 7L), new Color(0xFF9FF0DEL), shade: new Color(0xFF6CCDB8L));
                break;
            case var c78_ when c78_ == Items.Carbon:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(12.0, 42.0),
                    new Offset(22.0, 20.0),
                    new Offset(40.0, 18.0),
                    new Offset(44.0, 40.0),
                    new Offset(30.0, 50.0),
                }), new Color(0xFF2E2A28L), shade: new Color(0xFF1C1918L));
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(36.0, 48.0),
                    new Offset(44.0, 30.0),
                    new Offset(56.0, 36.0),
                    new Offset(52.0, 52.0),
                }), new Color(0xFF3A3532L), shade: new Color(0xFF23201EL));
                c.DrawLine(new Offset(24.0, 24.0), new Offset(34.0, 22.0), D.Also(new Paint(), o79_ =>
                {
                    o79_.Color = new Color(0xFF6E6660L);
                    o79_.StrokeWidth = 2.0;
                }));
                break;
            case var c80_ when c80_ == Items.Resina:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(32.0, 8.0),
                    new Offset(48.0, 38.0),
                    new Offset(32.0, 56.0),
                    new Offset(16.0, 38.0),
                }), new Color(0xFFE79A2AL), shade: new Color(0xFFC4741AL));
                c.DrawCircle(new Offset(27.0, 34.0), 3.0, _fill(new Color(0xFFFFE2A6L)));
                break;
            case var c81_ when c81_ == Items.Cuerda:
                for (long k = 0; k < 3; k++)
                {
                    var p = new Path();
                    p.AddOval(new Rect(default(Rect.CtorFromCenter), center: new Offset(32.0, 24.0 + k * 9), width: 38.0, height: 14.0));
                    c.DrawPath(p, D.Also(new Paint(), o82_ =>
                    {
                        o82_.Color = new Color(0xFFCDB57EL);
                        o82_.Style = PaintingStyle.Stroke;
                        o82_.StrokeWidth = 6.0;
                    }));
                    c.DrawPath(p, D.Also(new Paint(), o83_ =>
                    {
                        o83_.Color = _ink;
                        o83_.Style = PaintingStyle.Stroke;
                        o83_.StrokeWidth = 2.0;
                    }));
                }
                break;
            case var c84_ when c84_ == EnergyItems.Hilo:
                // Una madeja: la curva de un nudo de toro (11 vueltas en 2 giros).
                var skein = new Path();
                for (long k = 0; k <= 220; k++)
                {
                    double t = ((double)k / 220) * 4L * System.Math.PI;
                    double r = 17L + 5L * System.Math.Cos(5.5 * t);
                    double x = 32L + r * System.Math.Cos(t);
                    double y = 32L + r * 0.82 * System.Math.Sin(t);
                    if (k == 0)
                    {
                        skein.MoveTo(x, y);
                    }
                    else
                    {
                        skein.LineTo(x, y);
                    }
                }
                Paint line(Color col, double w)
                {
                    var o85_ = new Paint();
                    o85_.Color = col;
                    o85_.Style = PaintingStyle.Stroke;
                    o85_.StrokeJoin = StrokeJoin.Round;
                    o85_.StrokeWidth = w;
                    return o85_;
                }
                c.DrawPath(skein, line(_ink, 6.4));
                c.DrawPath(skein, line(new Color(0xFFF0B03AL), 3.6));
                c.DrawPath(skein, line(new Color(0xFFFFEDB0L), 1.2));
                break;
            case var c86_ when c86_ == BeltItems.Cinta:
                // Un rollo de banda: la espiral de Arquímedes r = 5 + 1,5·θ.
                var roll = new Path();
                for (long k = 0; k <= 160; k++)
                {
                    double t = ((double)k / 160) * 5L * System.Math.PI;
                    double r = 5L + 1.2 * t;
                    double x = 30L + r * System.Math.Cos(t);
                    double y = 32L + r * System.Math.Sin(t);
                    if (k == 0)
                    {
                        roll.MoveTo(x, y);
                    }
                    else
                    {
                        roll.LineTo(x, y);
                    }
                }
                // La punta suelta sale por la tangente.
                roll.MoveTo(30.0, 32L + 5L + 1.2 * 4.5 * System.Math.PI);
                roll.LineTo(58.0, 32L + 5L + 1.2 * 4.5 * System.Math.PI);
                Paint band(Color col, double w)
                {
                    var o87_ = new Paint();
                    o87_.Color = col;
                    o87_.Style = PaintingStyle.Stroke;
                    o87_.StrokeJoin = StrokeJoin.Round;
                    o87_.StrokeWidth = w;
                    return o87_;
                }
                c.DrawPath(roll, band(_ink, 6.6));
                c.DrawPath(roll, band(new Color(0xFFB8463AL), 4.2));
                c.DrawPath(roll, band(new Color(0xFFF0B03AL), 1.1));
                break;
            case var c88_ when c88_ == Items.Baya:
                foreach (var o in DartList<Offset>.Unmodifiable(new Offset[]
                {
                    new Offset(24.0, 38.0),
                    new Offset(40.0, 40.0),
                    new Offset(32.0, 26.0),
                }))
                {
                    _shape(c, _circle(o, 10.0, 8L), new Color(0xFFC0304AL), shade: new Color(0xFF962238L));
                    c.DrawCircle(o + new Offset(-3.0, -3.0), 2.2, _fill(new Color(0xFFFFC2CCL)));
                }
                _stick(c, new Offset(32.0, 16.0), new Offset(36.0, 6.0), 1.6, new Color(0xFF55843AL));
                break;
            case var c89_ when c89_ == Items.Hacha:
                _stick(c, new Offset(16.0, 56.0), new Offset(42.0, 10.0), 3.5, new Color(0xFFB08454L));
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(30.0, 10.0),
                    new Offset(54.0, 8.0),
                    new Offset(56.0, 30.0),
                    new Offset(36.0, 24.0),
                }), new Color(0xFF6E7684L), shade: new Color(0xFF545B66L));
                _stick(c, new Offset(34.0, 16.0), new Offset(42.0, 22.0), 2.0, new Color(0xFFCDB57EL));
                break;
            case var c90_ when c90_ == Items.Antorcha:
                _stick(c, new Offset(24.0, 58.0), new Offset(36.0, 24.0), 3.5, new Color(0xFF8A5A32L));
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(36.0, 4.0),
                    new Offset(48.0, 20.0),
                    new Offset(38.0, 30.0),
                    new Offset(28.0, 22.0),
                }), new Color(0xFFFFB347L));
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(37.0, 12.0),
                    new Offset(43.0, 21.0),
                    new Offset(37.0, 26.0),
                    new Offset(32.0, 21.0),
                }), new Color(0xFFFFE9A6L));
                break;
            case var c91_ when c91_ == Items.Fogata:
                for (long k = 0; k < 7; k++)
                {
                    double a = System.Math.PI * (0.1 + k * 0.13);
                    _shape(c, _circle(new Offset(32L + System.Math.Cos(a) * 22L, 50L - System.Math.Sin(a) * 4L), 6.0, 7L), new Color(0xFF9C978CL));
                }
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(32.0, 8.0),
                    new Offset(46.0, 36.0),
                    new Offset(32.0, 48.0),
                    new Offset(18.0, 36.0),
                }), new Color(0xFFFF8C3AL));
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(32.0, 22.0),
                    new Offset(39.0, 36.0),
                    new Offset(32.0, 44.0),
                    new Offset(25.0, 36.0),
                }), new Color(0xFFFFE08AL));
                break;
            case var c92_ when c92_ == Items.Lecho:
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(6.0, 34.0),
                    new Offset(58.0, 34.0),
                    new Offset(58.0, 48.0),
                    new Offset(6.0, 48.0),
                }), new Color(0xFF8A5A32L));
                _shape(c, DartList<Offset>.Of(new Offset[]
                {
                    new Offset(8.0, 26.0),
                    new Offset(56.0, 24.0),
                    new Offset(56.0, 36.0),
                    new Offset(8.0, 36.0),
                }), new Color(0xFF7DAE55L), shade: new Color(0xFF5E8E40L));
                _shape(c, _circle(new Offset(16.0, 26.0), 7.0, 8L), new Color(0xFF9CCB6EL));
                break;
            default:
                // Sin dibujo propio: una mancha del color de su nombre con su
                // inicial (nunca «?», que parece un error).
                if (id != "?")
                {
                    WithoutIcon.Add(id);
                }
                var name = Items.Of(id).Name;
                double hue = (double)(D.Mod(DartString.CodeUnits(name).Fold(0L, (long a, long b) => a * 31 + b), 360));
                _shape(c, _circle(new Offset(32.0, 32.0), 18.0, 10L, 1.5), new HSLColor(default(HSLColor.CtorFromAHSL), 1.0, hue, 0.35, 0.72).ToColor(), shade: new HSLColor(default(HSLColor.CtorFromAHSL), 1.0, hue, 0.35, 0.58).ToColor());
                string initial = DartString.IsEmpty(name) ? "·" : DartString.ToUpperCase(((string)(object)name.Characters.First));
                var tp = new TextPainter(text: new TextSpan(text: initial, style: new TextStyle(color: _ink, fontSize: 24.0, fontWeight: FontWeight.W700)), textDirection: TextDirection.Ltr);
                tp.Layout();
                tp.Paint(c, new Offset(32L - (tp.Width / 2L), 32L - (tp.Height / 2L)));
                break;
        }
    }
}

/// <summary>Dibuja un ícono del atlas (sin reconstruir nada: un `drawImageRect`).</summary>
public partial class ItemIcon : StatelessWidget
{
    public readonly string Id;
    public readonly double Size;

    public ItemIcon(string id, Key key = null, double size = 40.0) : base(key: key)
    {
        this.Id = id;
        this.Size = size;
    }

    public override Widget Build(BuildContext context)
    {
        var atlas = IconAtlas.Ready;
        if (atlas is null)
        {
            return new SizedBox(default(SizedBox.CtorSquare), dimension: Size);
        }
        return new CustomPaint(size: new global::Worldloom.Interfaz.Size(default(global::Worldloom.Interfaz.Size.CtorSquare), Size), painter: new IconPainter(atlas, Id));
    }
}

public partial class IconPainter : CustomPainter
{
    public readonly IconAtlas Atlas;
    public readonly string Id;

    public IconPainter(IconAtlas atlas, string id)
    {
        this.Atlas = atlas;
        this.Id = id;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        if (Combat.Domain.ForgedBlade.Of(Id) is { } forged) { Combat.Presentation.ForgedDrawing.Icon(canvas, forged, size); return; }
        canvas.DrawImageRect(Atlas.Image, Atlas.RectOf(Id), Offset.Zero & size, D.Also(new global::Worldloom.Interfaz.Paint(), o93_ => { o93_.FilterQuality = FilterQuality.Medium; }));
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        IconPainter old = (IconPainter)old_;
        return (old.Id != Id) || (old.Atlas != Atlas);
    }
}
