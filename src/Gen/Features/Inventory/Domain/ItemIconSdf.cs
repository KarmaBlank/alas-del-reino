// Traducido de features/inventory/domain/item_icon_sdf.dart.
#nullable disable
namespace Worldloom.Features.Inventory.Domain;


/// <summary>
/// Íconos de equipo por fórmulas (`docs/specs/iconografia.md` §3.4): el
/// mismo sistema de campos de distancia que los del HUD, sin halo porque
/// van sobre papel. Dart puro.
/// </summary>
public static partial class ItemIconSdf
{
    public static readonly DartList<string> Ids = DartList<string>.Unmodifiable(new string[]
    {
        "peto_corteza",
        "cota_cuero",
        "cota_escamas",
        "manto_plumas",
        "colmillo",
        "pluma_ligera",
        "brote",
        "lazo",
        "ojo_halcon",
        "escama",
        "tierra",
        "arena",
        "nieve",
        "barro",
        "arcilla",
        "grava",
        "cemento",
        "harina",
        "sillar",
        "ladrillo",
        "adobe",
        "teja",
        "vidrio",
        "lana",
        "leche",
        "trufa",
        "lazo_ganado",
        "animal_gallina",
        "animal_oveja",
        "animal_cabra",
        "animal_cerdo",
        "animal_uro",
        "animal_ciervo",
        "riendas_fibra",
        "riendas_cobre",
        "riendas_hierro",
    });

    /// <summary>Todos rasterizados a [size] px (para correr en otro isolate).</summary>
    public static DartMap<string, byte[]> RasterAll(long size)
    {
        return D.Build(new DartMap<string, byte[]>(), l1_ =>
        {
            foreach (var id in Ids)
            {
                l1_[id] = HudIconSdfLib.RasterIconLayers(Layers(id), size, halo: 0.0);
            }
        });
    }

    /// <summary>Caja centrada en (cx, cy) de medios lados (a, b).</summary>
    public static double Box(double x, double y, double cx, double cy, double a, double b)
    {
        double dx = System.Math.Abs((x - cx)) - a;
        double dy = System.Math.Abs((y - cy)) - b;
        double ox = System.Math.Max(dx, 0.0);
        double oy = System.Math.Max(dy, 0.0);
        return System.Math.Sqrt(ox * ox + oy * oy) + System.Math.Min(System.Math.Max(dx, dy), 0.0);
    }

    /// <summary>
    /// Hoja (vesica) de la punta A a la B con media anchura [w]: la
    /// intersección de dos círculos iguales que pasan por A y B.
    /// </summary>
    public static double Leaf(double x, double y, double ax, double ay, double bx, double by, double w)
    {
        double dx = bx - ax;
        double dy = by - ay;
        double l = System.Math.Sqrt(dx * dx + dy * dy);
        double ux = dx / l;
        double uy = dy / l;
        double mx = (ax + bx) / 2L;
        double my = (ay + by) / 2L;
        double h = l / 2L;
        double r = (h * h + w * w) / (2L * w);
        double o = r - w;
        double along = (x - mx) * ux + (y - my) * uy;
        double side = (x - mx) * (-uy) + (y - my) * ux;
        return HudIconSdfLib.OpIntersect(HudIconSdfLib.SdCircle(side, along, o, 0.0, r), HudIconSdfLib.SdCircle(side, along, -o, 0.0, r));
    }

    /// <summary>Un trazo de A a B: distancia al segmento, afinado [thin].</summary>
    public static double Line(double x, double y, double ax, double ay, double bx, double by, double thin = 0.35)
    {
        return HudIconSdfLib.SdTaperedSegment(x, y, ax, ay, bx, by, 0.0, 0.0) + thin;
    }

    /// <summary>
    /// El chaleco de las armaduras: caja redondeada menos el escote (un
    /// círculo) y menos las sisas (dos círculos simétricos).
    /// </summary>
    public static double Vest(double x, double y)
    {
        return HudIconSdfLib.OpSubtract(HudIconSdfLib.OpSubtract(HudIconSdfLib.OpRound(Box(x, y, 0.0, -0.6, 6.9, 8.0), 1.6), HudIconSdfLib.SdCircle(x, y, 0.0, 10.4, 4.0)), HudIconSdfLib.SdCircle(System.Math.Abs(x), y, 11.4, 2.6, 4.6));
    }

    /// <summary>[d] recortado a [margin] adentro de [shape].</summary>
    public static double _in(double d, double shape, double margin = 1.0)
    {
        return System.Math.Max(d, shape + margin);
    }

    /// <summary>Un montón: tres círculos sobre un piso recto en y = −7,2.</summary>
    public static double _heap(double x, double y)
    {
        return HudIconSdfLib.OpIntersect(DartList<double>.Of(new double[]
        {
            HudIconSdfLib.SdCircle(x, y, -4.6, -5.4, 5.2),
            HudIconSdfLib.SdCircle(x, y, 4.8, -5.8, 4.8),
            HudIconSdfLib.SdCircle(x, y, 0.2, -2.2, 6.6),
        }).Reduce(System.Math.Min), (-7.2) - y);
    }

    public static DartList<HudIconLayer> _pile(long color)
    {
        return DartList<HudIconLayer>.Of(new HudIconLayer[]
        {
            new HudIconLayer(_heap, color, glint: true),
            new HudIconLayer((double x, double y) => DartList<double>.Of(new double[]
            {
                HudIconSdfLib.SdCircle(x, y, -3.4, -3.8, 0.0),
                HudIconSdfLib.SdCircle(x, y, 1.6, -0.6, 0.0),
                HudIconSdfLib.SdCircle(x, y, 4.4, -4.6, 0.0),
            }).Reduce(System.Math.Min), HudIconPalette.Ink),
        });
    }

    /// <summary>Una bolsa: caja redondeada, cuello atado y boca; [mark] adentro.</summary>
    public static DartList<HudIconLayer> _sack(long color, System.Func<double, double, double> mark, long markColor)
    {
        return DartList<HudIconLayer>.Of(new HudIconLayer[]
        {
            new HudIconLayer((double x, double y) => HudIconSdfLib.OpUnion(HudIconSdfLib.OpRound(Box(x, y, 0.0, -3.2, 5.4, 4.2), 2.4), HudIconSdfLib.SdPolygon(x, y, DartList<(double, double)>.Unmodifiable(new (double, double)[]
            {
                (-3.6, 9.0),
                (3.6, 9.0),
                (1.8, 3.0),
                (-1.8, 3.0),
            }))), color, glint: true),
            new HudIconLayer((double x, double y) => Line(x, y, -2.8, 4.6, 2.8, 4.6, 0.0), HudIconPalette.Ink),
            new HudIconLayer(mark, markColor),
        });
    }

    /// <summary>Bloques en perspectiva plana: cada uno (cx, cy, medio ancho, alto).</summary>
    public static DartList<HudIconLayer> _blocks(long color, DartList<(double, double, double, double)> at)
    {
        return D.Build(new DartList<HudIconLayer>(), l2_ =>
        {
            foreach (var it3_ in at)
            {
                double cx = it3_.Item1;
                double cy = it3_.Item2;
                double a = it3_.Item3;
                double b = it3_.Item4;
                l2_.Add(new HudIconLayer((double x, double y) => HudIconSdfLib.OpRound(Box(x, y, cx, cy, a - 0.6, b - 0.6), 0.6), color, glint: true));
            }
        });
    }

    /// <summary>
    /// Una cabeza de frente: [horns] y orejas detrás, la cara (elipse de
    /// semiejes [fw] × [fh]), ojos y hocico. Todo simétrico en |x|.
    /// </summary>
    public static DartList<HudIconLayer> _head(long coat, long muzzle, double fw = 5.2, double fh = 6.8, double earX = 9.2, double earY = 3.6, System.Func<double, double, double> horns = null, long hornColor = 4293582788, System.Func<double, double, double> wool = null, double muzzleY = -4.6, double mw = 3.4)
    {
        return D.Build(new DartList<HudIconLayer>(), l4_ =>
        {
            if (horns is not null)
            {
                l4_.Add(new HudIconLayer(horns, hornColor));
            }
            l4_.Add(new HudIconLayer((double x, double y) => Leaf(System.Math.Abs(x), y, 2.6, 2.4, earX, earY, 1.8), coat));
            l4_.Add(new HudIconLayer((double x, double y) => HudIconSdfLib.SdEllipse(x, y, 0.0, -1.6, fw, fh, 0.0), coat));
            if (wool is not null)
            {
                l4_.Add(new HudIconLayer(wool, 0xFFF5EFE0L));
            }
            l4_.Add(new HudIconLayer((double x, double y) => HudIconSdfLib.SdEllipse(x, y, 0.0, muzzleY, mw, 2.7, 0.0), muzzle));
            l4_.Add(new HudIconLayer((double x, double y) => System.Math.Min(HudIconSdfLib.SdCircle(System.Math.Abs(x), y, 2.7, 0.4, 0.0), HudIconSdfLib.SdCircle(System.Math.Abs(x), y, 1.2, muzzleY, 0.0) + 0.3), HudIconPalette.Ink));
        });
    }

    /// <summary>Las capas de [id], de abajo arriba (§3.4).</summary>
    public static DartList<HudIconLayer> Layers(string id)
    {
        const long ink = 4282199583;
        const long gold = 4292912698;
        switch (id)
        {
            case "peto_corteza":
                // Vetas verticales de la corteza, de largos distintos.
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer(Vest, 0xFFA0704AL, fillRight: 0xFF85593AL),
                    new HudIconLayer((double x, double y) => _in(DartList<double>.Of(new double[]
                    {
                        Line(x, y, -4.6, -8.0, -4.6, -2.0),
                        Line(x, y, -1.6, -4.5, -1.6, 3.5),
                        Line(x, y, 1.8, -8.0, 1.8, -0.5),
                        Line(x, y, 4.8, -6.0, 4.8, -2.5),
                    }).Reduce(System.Math.Min), Vest(x, y)), ink),
                });
            case "cota_cuero":
                // Costura al medio con tres cruces, y cinturón con hebilla.
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer(Vest, 0xFFC98F55L, fillRight: 0xFFB07A45L),
                    new HudIconLayer((double x, double y) => _in(D.Build(new DartList<double>(), l5_ =>
                    {
                        foreach (double cy in DartList<double>.Unmodifiable(new double[] { 4.0, 1.2, -1.6 }))
                        {
                            l5_.Add(Line(System.Math.Abs(x), y, 0.0, cy, 1.9, cy + 1.2));
                        }
                    }).Reduce(System.Math.Min), Vest(x, y), 0.4), ink),
                    new HudIconLayer((double x, double y) => _in(Box(x, y, 0.0, -5.8, 12.0, 1.5), Vest(x, y), 0.0), 0xFF7A4E2CL),
                    new HudIconLayer((double x, double y) => Box(x, y, 0.0, -5.8, 1.6, 1.9), gold),
                });
            case "cota_escamas":
                // Tres filas de arcos que se comban hacia abajo, corridas media
                // escama una de otra (paso 4,6).
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer(Vest, 0xFF6FA39BL, fillRight: 0xFF568880L),
                    new HudIconLayer((double x, double y) =>
                    {
                        double d = DartDouble.Infinity;
                        for (long row = 0; row < 4; row++)
                        {
                            double top = 4.6 - row * 3.6;
                            double off = D.IsEven(row) ? 0.0 : 2.3;
                            for (long i = -2; i <= 2; i++)
                            {
                                double c = i * 4.6 + off;
                                d = System.Math.Min(d, HudIconSdfLib.SdArc(x, y, c - 2.3, top, c + 2.3, top, 2.2) + 0.35);
                            }
                        }
                        return _in(d, Vest(x, y), 0.6);
                    }, ink),
                });
            case "manto_plumas":
                // Capa: trapecio de hombros angostos y tres puntas de pluma
                // abajo (hojas), con broche.
                double cape(double x, double y)
                {
                    return HudIconSdfLib.OpUnion(HudIconSdfLib.OpRound(HudIconSdfLib.SdPolygon(x, y, DartList<(double, double)>.Unmodifiable(new (double, double)[]
                    {
                        (-2.6, 8.4),
                        (2.6, 8.4),
                        (7.8, -4.4),
                        (-7.8, -4.4),
                    })), 0.8), D.Build(new DartList<double>(), l6_ =>
                    {
                        foreach (double c in DartList<double>.Unmodifiable(new double[] { -5.8, 0.0, 5.8 }))
                        {
                            l6_.Add(Leaf(x, y, c, 2.0, c, -10.0, 3.2));
                        }
                    }).Reduce(System.Math.Min));
                }
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer(cape, 0xFF7C93C4L, fillRight: 0xFF657BABL),
                    new HudIconLayer((double x, double y) => _in(DartList<double>.Of(new double[]
                    {
                        Line(x, y, -1.2, 5.5, -5.8, -8.0),
                        Line(x, y, 0.0, 4.5, 0.0, -8.0),
                        Line(x, y, 1.2, 5.5, 5.8, -8.0),
                    }).Reduce(System.Math.Min), cape(x, y), 0.6), ink),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdCircle(x, y, 0.0, 6.6, 1.9), gold),
                });
            case "colmillo":
                // Medialuna: círculo menos otro corrido, cortada arriba; y el
                // cordón que lo cuelga.
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdArc(-System.Math.Abs((x - 5.6)), y, -4.6, 10.0, 0.0, 5.4, 1.4), ink),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.OpRound(HudIconSdfLib.OpIntersect(HudIconSdfLib.OpSubtract(HudIconSdfLib.SdCircle(x, y, -0.8, 3.2, 8.4), HudIconSdfLib.SdCircle(x, y, -3.6, 6.6, 8.0)), y - 3.2), 0.5), 0xFFF3E9CFL),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.OpRound(Box(x, y, 5.6, 4.2, 2.3, 1.0), 0.6), gold),
                });
            case "pluma_ligera":
                // Hoja a 45° con el raquis y dos cortes en la barba.
                double vane(double x, double y)
                {
                    return HudIconSdfLib.OpSubtract(Leaf(x, y, -5.0, -5.6, 9.0, 9.4, 4.6), HudIconSdfLib.OpUnion(HudIconSdfLib.SdTaperedSegment(x, y, 6.6, -1.2, 2.6, 1.4, 0.9, 0.1), HudIconSdfLib.SdTaperedSegment(x, y, -5.4, 4.4, -1.6, 1.8, 0.9, 0.1)));
                }
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) => Line(x, y, -9.0, -9.6, 5.6, 5.8, 0.0), ink),
                    new HudIconLayer(vane, 0xFFDCE8F2L),
                    new HudIconLayer((double x, double y) => Line(x, y, -9.0, -9.6, 5.6, 5.8), ink),
                });
            case "brote":
                // Tallo y dos hojas que salen del mismo punto, sobre una semilla.
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) => Line(x, y, 0.0, -7.0, 0.0, 0.5, 0.0), ink),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdEllipse(x, y, 0.0, -7.4, 4.2, 2.6, 0.0), 0xFFA06A34L),
                    new HudIconLayer((double x, double y) => Leaf(x, y, 0.0, -0.5, -9.0, 6.2, 3.1), 0xFF7BC25AL, glint: true),
                    new HudIconLayer((double x, double y) => Leaf(x, y, 0.0, -0.5, 8.0, 9.2, 3.3), 0xFF5FA648L, glint: true),
                });
            case var c7_ when (c7_ == "lazo" || c7_ == "lazo_ganado"):
                long knot = (id == "lazo") ? 0xFFB5563CL : 0xFF4F7FA8L;
                // Aro de cuerda (anillo), la punta que cuelga y el nudo.
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdTaperedSegment(x, y, 2.4, -3.6, 7.6, -8.6, 1.5, 1.5), 0xFFC9A15EL),
                    new HudIconLayer((double x, double y) => System.Math.Abs(HudIconSdfLib.SdEllipse(x, y, -1.4, 2.2, 7.0, 5.8, 0.5)) - 1.5, 0xFFDDB873L),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdCircle(x, y, 2.4, -3.4, 2.6), knot),
                });
            case var c8_ when ((c8_ == "riendas_fibra" || c8_ == "riendas_cobre") || c8_ == "riendas_hierro"):
                var (strap, ring) = (((long, long))(id switch
                {
                    "riendas_fibra" => (0xFFC9B26AL, 0xFF9C8A4EL),
                    "riendas_cobre" => (0xFF7A4E2EL, 0xFFD08A4AL),
                    _ => (0xFF4A3A30L, 0xFFAEB8C2L),
                }));
                // Las dos correas (media elipse abierta abajo), el bocado y las
                // argollas en las puntas.
                double loop(double x, double y)
                {
                    return System.Math.Max(System.Math.Abs(HudIconSdfLib.SdEllipse(x, y, 0.0, 0.6, 6.4, 7.6, 0.0)) - 1.15, -(y + 4.6));
                }
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer(loop, strap),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdTaperedSegment(x, y, -4.6, -5.4, 4.6, -5.4, 1.0, 1.0), ring),
                    new HudIconLayer((double x, double y) => System.Math.Min(System.Math.Abs(HudIconSdfLib.SdCircle(x, y, -5.8, -5.4, 2.3)) - 0.95, System.Math.Abs(HudIconSdfLib.SdCircle(x, y, 5.8, -5.4, 2.3)) - 0.95), ring),
                });
            case "ojo_halcon":
                // Hoja horizontal, iris y pupila; la ceja del halcón encima.
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) => Leaf(x, y, -10.0, -1.4, 10.0, -1.4, 5.8), 0xFFF3E9CFL),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdCircle(x, y, 0.0, -1.4, 4.0), gold),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdCircle(x, y, 0.0, -1.4, 1.2), ink),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdTaperedSegment(x, y, -9.4, 5.2, 7.4, 8.2, 0.4, 1.5), 0xFF8B5E3CL),
                });
            case "escama":
                // Gota al revés (la del maná con la punta abajo) y dos anillos
                // de crecimiento: arcos de la misma comba.
                (double Cy, double R, DartList<(double, double)> Wedge) drop = HudIconSdfLib.HudDropShape(cy: -2.2, r: 7.2, tipY: 9.4);
                double scale(double x, double y)
                {
                    return HudIconSdfLib.OpRound(HudIconSdfLib.OpUnion(HudIconSdfLib.SdCircle(x, -y, 0.0, drop.Cy, drop.R), HudIconSdfLib.SdPolygon(x, -y, drop.Wedge)), 0.6);
                }
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer(scale, 0xFF7FB8AEL, fillRight: 0xFF66A096L),
                    new HudIconLayer((double x, double y) => _in(System.Math.Min(HudIconSdfLib.SdArc(x, y, 5.2, 2.6, -5.2, 2.6, 3.2) + 0.35, HudIconSdfLib.SdArc(x, y, 4.0, -1.6, -4.0, -1.6, 2.4) + 0.35), scale(x, y)), ink),
                });
            case "tierra":
                return _pile(0xFF8A6242L);
            case "arena":
                return _pile(0xFFE6CB8BL);
            case "nieve":
                return _pile(0xFFEFF6FBL);
            case "barro":
                return _pile(0xFF5E4636L);
            case "arcilla":
                return _pile(0xFFC77B58L);
            case "grava":
                // Piedras sueltas: cinco círculos apilados.
                return D.Build(new DartList<HudIconLayer>(), l10_ =>
                {
                    foreach (var it11_ in DartList<(double, double, double, long)>.Unmodifiable(new (double, double, double, long)[]
                    {
                        (-6.0, -5.4, 3.4, 0xFF9A958CL),
                        (0.4, -5.8, 3.2, 0xFFB4AEA3L),
                        (6.4, -5.2, 3.5, 0xFF87827AL),
                        (-2.8, -0.4, 3.3, 0xFFB4AEA3L),
                        (3.4, -0.2, 3.5, 0xFF9A958CL),
                        (0.2, 5.0, 3.0, 0xFFC4BEB3L),
                    }))
                    {
                        double cx = it11_.Item1;
                        double cy = it11_.Item2;
                        double r = it11_.Item3;
                        long c = it11_.Item4;
                        l10_.Add(new HudIconLayer((double x, double y) => HudIconSdfLib.SdCircle(x, y, cx, cy, r), c));
                    }
                });
            case "cemento":
                return _sack(0xFFB9B4AAL, (double x, double y) => Box(x, y, 0.0, -3.4, 2.6, 1.8), 0xFF7E7A73L);
            case "harina":
                // Una espiga: tres hojas.
                return _sack(0xFFEFE3C6L, (double x, double y) => HudIconSdfLib.OpUnion(Leaf(x, y, 0.0, -6.6, 0.0, 0.4, 1.4), Leaf(System.Math.Abs(x), y, 0.0, -6.0, 3.4, -1.6, 1.2)), gold);
            case "sillar":
                var o12_ = _blocks(0xFFA9A49AL, DartList<(double, double, double, double)>.Unmodifiable(new (double, double, double, double)[]
                {
                    (0.0, -0.4, 8.6, 6.2),
                }));
                o12_.Add(new HudIconLayer((double x, double y) => System.Math.Min(Line(x, y, -4.6, 1.6, -1.4, 1.6), Line(x, y, 2.0, -3.4, 5.0, -3.4)), ink));
                return o12_;
            case "ladrillo":
                // Dos abajo y uno arriba, a soga.
                return _blocks(0xFFC4603FL, DartList<(double, double, double, double)>.Unmodifiable(new (double, double, double, double)[]
                {
                    (-4.7, -4.4, 4.6, 3.3),
                    (4.7, -4.4, 4.6, 3.3),
                    (0.0, 2.6, 4.6, 3.3),
                }));
            case "adobe":
                // Un bloque con briznas de paja.
                var o13_ = _blocks(0xFFC79A66L, DartList<(double, double, double, double)>.Unmodifiable(new (double, double, double, double)[]
                {
                    (0.0, -0.4, 8.6, 5.4),
                }));
                o13_.Add(new HudIconLayer((double x, double y) => DartList<double>.Of(new double[]
                {
                    Line(x, y, -5.4, 1.4, -2.6, 2.4),
                    Line(x, y, -1.4, -2.4, 1.6, -1.4),
                    Line(x, y, 3.0, 1.8, 5.6, 0.6),
                }).Reduce(System.Math.Min), ink));
                return o13_;
            case "teja":
                // Medio caño: anillo cortado por y > −4.
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) => HudIconSdfLib.OpIntersect(HudIconSdfLib.OpSubtract(HudIconSdfLib.SdCircle(x, y, 0.0, -4.0, 9.0), HudIconSdfLib.SdCircle(x, y, 0.0, -4.0, 5.0)), (-4.6) - y), 0xFFC96F47L, glint: true),
                });
            case "vidrio":
                double pane(double x, double y)
                {
                    return HudIconSdfLib.OpRound(Box(x, y, 0.0, 0.0, 6.6, 7.6), 0.8);
                }
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer(pane, 0xFFBFE3EAL),
                    new HudIconLayer((double x, double y) => System.Math.Max(System.Math.Min(Line(x, y, -4.0, -1.4, 1.4, 5.0, 0.5), Line(x, y, -2.4, -4.8, 4.0, 2.6, 0.5)), pane(x, y) + 1.2), HudIconPalette.Paper),
                });
            case "lana":
                // Copo: seis círculos en ronda y uno al medio.
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) =>
                    {
                        double d = HudIconSdfLib.SdCircle(x, y, 0.0, 0.0, 5.4);
                        for (long i = 0; i < 6; i++)
                        {
                            double a = (i * System.Math.PI) / 3L;
                            d = System.Math.Min(d, HudIconSdfLib.SdCircle(x, y, 5.2 * System.Math.Cos(a), 4.6 * System.Math.Sin(a), 3.6));
                        }
                        return d;
                    }, 0xFFF5EFE0L),
                    new HudIconLayer((double x, double y) => System.Math.Min(HudIconSdfLib.SdArc(x, y, -3.6, 1.4, 0.4, 1.4, 1.6) + 0.35, HudIconSdfLib.SdArc(x, y, 0.2, -2.2, 4.2, -2.2, 1.6) + 0.35), ink),
                });
            case "leche":
                // Botella: cuerpo, cuello y tapa.
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) => HudIconSdfLib.OpUnion(HudIconSdfLib.OpRound(Box(x, y, 0.0, -3.6, 3.6, 4.2), 1.6), Box(x, y, 0.0, 4.0, 2.2, 3.6)), 0xFFFBF8F0L),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.OpRound(Box(x, y, 0.0, 8.2, 2.4, 0.7), 0.4), 0xFF5C8FBFL),
                });
            case "trufa":
                // Bola con verrugas, de la tierra.
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) => DartList<double>.Of(new double[]
                    {
                        HudIconSdfLib.SdCircle(x, y, 0.0, -0.6, 7.0),
                        HudIconSdfLib.SdCircle(x, y, -4.8, 3.2, 2.8),
                        HudIconSdfLib.SdCircle(x, y, 4.4, 3.6, 2.6),
                        HudIconSdfLib.SdCircle(x, y, 5.6, -3.4, 2.6),
                    }).Reduce(System.Math.Min), 0xFF6B4A3AL, glint: true),
                    new HudIconLayer((double x, double y) => DartList<double>.Of(new double[]
                    {
                        HudIconSdfLib.SdCircle(x, y, -2.4, -1.4, 0.0),
                        HudIconSdfLib.SdCircle(x, y, 1.6, 0.8, 0.0),
                        HudIconSdfLib.SdCircle(x, y, 1.4, -4.2, 0.0),
                    }).Reduce(System.Math.Min), ink),
                });
            case "animal_gallina":
                // De perfil: cresta, cabeza, pico y barbilla.
                return DartList<HudIconLayer>.Of(new HudIconLayer[]
                {
                    new HudIconLayer((double x, double y) => DartList<double>.Of(new double[]
                    {
                        HudIconSdfLib.SdCircle(x, y, -3.4, 6.6, 2.0),
                        HudIconSdfLib.SdCircle(x, y, 0.0, 7.8, 2.2),
                        HudIconSdfLib.SdCircle(x, y, 3.0, 6.4, 1.8),
                    }).Reduce(System.Math.Min), 0xFFD9473FL),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdPolygon(x, y, DartList<(double, double)>.Unmodifiable(new (double, double)[] { (4.0, 3.0), (10.0, 0.4), (4.0, -1.6) })), gold),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdEllipse(x, y, 4.6, -4.4, 1.7, 2.4, 0.0), 0xFFD9473FL),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.OpUnion(HudIconSdfLib.SdCircle(x, y, 0.0, 1.4, 5.4), HudIconSdfLib.OpIntersect(HudIconSdfLib.SdEllipse(x, y, -2.4, -7.0, 6.6, 7.6, 0.0), (-9L) - y)), 0xFFF5EFE0L),
                    new HudIconLayer((double x, double y) => HudIconSdfLib.SdCircle(x, y, 1.8, 2.2, 0.0), ink),
                });
            case "animal_oveja":
                return _head(coat: 0xFF6B5B50L, muzzle: 0xFF86756AL, fw: 4.6, fh: 6.6, earX: 9.6, earY: 0.4, wool: (double x, double y) => System.Math.Min(HudIconSdfLib.SdCircle(x, y, 0.0, 6.0, 3.4), HudIconSdfLib.SdCircle(System.Math.Abs(x), y, 3.8, 4.4, 2.8)));
            case "animal_cabra":
                return _head(coat: 0xFFE9DEC8L, muzzle: 0xFFCDB99AL, fw: 4.4, earX: 9.4, earY: -0.4, horns: (double x, double y) => HudIconSdfLib.SdTaperedSegment(System.Math.Abs(x), y, 1.8, 3.6, 4.2, 9.4, 1.5, 0.4), hornColor: 0xFF9C8A70L);
            case "animal_cerdo":
                return _head(coat: 0xFFEFA9A0L, muzzle: 0xFFD98379L, fw: 7.2, earX: 7.4, earY: 8.6, muzzleY: -3.4, mw: 3.8);
            case "animal_uro":
                return _head(coat: 0xFF7A5238L, muzzle: 0xFFD8C3A5L, fw: 5.8, earX: 9.4, earY: 0.2, horns: (double x, double y) => System.Math.Min(HudIconSdfLib.SdTaperedSegment(System.Math.Abs(x), y, 2.4, 4.2, 7.8, 5.4, 1.7, 1.3), HudIconSdfLib.SdTaperedSegment(System.Math.Abs(x), y, 7.8, 5.4, 9.2, 9.6, 1.3, 0.3)));
            case "animal_ciervo":
                return _head(coat: 0xFFB9814FL, muzzle: 0xFFE8D3B0L, fw: 4.4, earX: 9.0, earY: 1.6, horns: (double x, double y) => DartList<double>.Of(new double[]
                {
                    HudIconSdfLib.SdTaperedSegment(System.Math.Abs(x), y, 1.6, 3.6, 5.2, 9.8, 0.7, 0.3),
                    HudIconSdfLib.SdTaperedSegment(System.Math.Abs(x), y, 3.2, 6.4, 8.8, 8.0, 0.5, 0.2),
                }).Reduce(System.Math.Min), hornColor: 0xFF8A6A48L);
            default:
                throw DartArgumentError.Value(id, "id", "sin fórmula");
        }
    }
}
