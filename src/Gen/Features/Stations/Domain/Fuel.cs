// Traducido de features/stations/domain/fuel.dart.
#nullable disable
namespace Worldloom.Features.Stations.Domain;


/// <summary>
/// El combustible del horno, agnóstico (`progresion_y_automatizacion.md`
/// §2): sirve cualquier objeto con valor de combustible. Una unidad del
/// horno cuesta [needOf] de calor; lo que sobra de un objeto queda como
/// calor en la estación para la unidad siguiente (nada se pierde).
/// </summary>
public static partial class Fuel
{
    /// <summary>
    /// Calor de cada objeto, en «maderas». El orden es el de pago: primero
    /// lo que solo sirve para quemar, la madera y lo chico al final.
    /// </summary>
    public static readonly DartMap<string, double> Values = new DartMap<string, double>
    {
        { "carbon_mineral", 4.0 },
        { "carbon", 2.0 },
        { "madera", 1.0 },
        { "resina", 0.5 },
        { "palo", 0.25 },
    };

    public static double ValueOf(string id)
    {
        return Values.Get(id) ?? 0.0;
    }

    public static bool IsFuel(string id)
    {
        return Values.ContainsKey(id);
    }

    /// <summary>
    /// El calor que pide una unidad de [r]: 1 en el horno si la receta no
    /// dice (el carbón vegetal pide 0: la madera se quema a sí misma).
    /// </summary>
    public static double NeedOf(Recipe r)
    {
        return r.Fuel ?? ((r.Station == StationOfRecipes.Kiln) ? 1.0 : 0.0);
    }

    /// <summary>
    /// Los objetos de [have] que cubren [need] de calor, en el orden de
    /// [values], de a uno: lo que se toma y el calor que da. null si no
    /// alcanza.
    /// </summary>
    public static (double Heat, DartMap<string, long> Take)? Cover(double need, DartMap<string, long> have)
    {
        var take = new DartMap<string, long>();
        double heat = 0.0;
        foreach (var e in Values.Entries)
        {
            long n = have.Get(((string)(object)e.Key)) ?? 0;
            while (heat < need - 1e-9 && n > 0)
            {
                heat += D.R(e.Value);
                n--;
                take[((string)(object)e.Key)] = (take.Get(((string)(object)e.Key)) ?? 0) + 1;
            }
        }
        return (heat < need - 1e-9) ? ((double Heat, DartMap<string, long> Take)?)(null) : ((double Heat, DartMap<string, long> Take)?)((Heat: heat, Take: take));
    }

    /// <summary>
    /// Lo que se adelanta de la mochila [inv] para [units] unidades de [r]
    /// (además de los ingredientes): el combustible justo, en el orden.
    /// </summary>
    public static DartMap<string, long> Advance(Recipe r, long units, DartMap<string, long> inv)
    {
        double need = NeedOf(r) * units;
        if (need <= 0L)
        {
            return new DartMap<string, long>();
        }
        var free = D.Build(new DartMap<string, long>(), l1_ =>
        {
            foreach (var e in inv.Entries)
            {
                if (IsFuel(((string)(object)e.Key)))
                {
                    l1_[((string)(object)e.Key)] = D.L(e.Value) - (r.Ingredients.Get(((string)(object)e.Key)) ?? 0) * units;
                }
            }
        });
        var take = new DartMap<string, long>();
        double heat = 0.0;
        foreach (var e in Values.Entries)
        {
            long n = free.Get(((string)(object)e.Key)) ?? 0;
            while (heat < need - 1e-9 && n > 0)
            {
                heat += D.R(e.Value);
                n--;
                take[((string)(object)e.Key)] = (take.Get(((string)(object)e.Key)) ?? 0) + 1;
            }
        }
        return take;
    }
}
