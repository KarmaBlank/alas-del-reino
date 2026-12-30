// Traducido de features/coop/data/firestore_rest_codec.dart.
#nullable disable
namespace Worldloom.Features.Coop.Data;


/// <summary>
/// Codificación de valores de la API REST v1 de Firestore ("typed values":
/// `{"stringValue": "x"}`, `{"integerValue": "3"}`, `{"mapValue": ...}`).
/// Dart puro, sin dependencias. Ver `coop.md` §3.
/// </summary>
public static partial class FirestoreRestCodec
{

    /// <summary>Un valor Dart → valor tipado de Firestore.</summary>
    public static DartMap<string, object> EncodeValue(object v)
    {
        return ((DartMap<string, object>)(v switch
        {
            null => new DartMap<string, object> { { "nullValue", null } },
            var c1_ when c1_ is bool b => new DartMap<string, object> { { "booleanValue", b } },
            var c2_ when c2_ is long i => new DartMap<string, object> { { "integerValue", $"{i}" } },
            var c3_ when c3_ is double d => new DartMap<string, object> { { "doubleValue", d } },
            var c4_ when c4_ is string s => new DartMap<string, object> { { "stringValue", s } },
            var c5_ when c5_ is DartDateTime t => new DartMap<string, object> { { "timestampValue", t.ToUtc().ToIso8601String() } },
            var c6_ when D.MapIf<object, object>(c6_) is { } m => new DartMap<string, object>
            {
                { "mapValue", new DartMap<string, DartMap<string, object>> { { "fields", EncodeFields(m) } } },
            },
            var c7_ when D.IterIf(c7_) is { } l => new DartMap<string, object>
            {
                { "arrayValue", new DartMap<string, DartList<DartMap<string, object>>>
                {
                    { "values", D.Build(new DartList<DartMap<string, object>>(), l8_ =>
                    {
                        foreach (var e in l)
                        {
                            l8_.Add(EncodeValue(e));
                        }
                    }) },
                } },
            },
            _ => throw DartArgumentError.Value(v, "v", "tipo no soportado por Firestore"),
        }));
    }

    /// <summary>`{campo: valor}` → `{campo: valorTipado}` (el `fields` de un documento).</summary>
    public static DartMap<string, object> EncodeFields(DartMap<object, object> m)
    {
        return D.Build(new DartMap<string, object>(), l10_ =>
        {
            foreach (var e in m.Entries)
            {
                l10_[$"{D.S(e.Key)}"] = EncodeValue(e.Value);
            }
        });
    }

    /// <summary>
    /// Valor tipado de Firestore → valor Dart. Lo desconocido (referencias,
    /// geopuntos, bytes) se devuelve tal cual llegó.
    /// </summary>
    public static object DecodeValue(object v)
    {
        if (!(D.IsMap(v)))
        {
            return null;
        }
        if (D.AsMap<object, object>(v).ContainsKey("nullValue"))
        {
            return null;
        }
        if (D.AsMap<object, object>(v).ContainsKey("booleanValue"))
        {
            return D.Eq(D.AsMap<object, object>(v)["booleanValue"], true);
        }
        if (D.AsMap<object, object>(v).ContainsKey("integerValue"))
        {
            var i = D.AsMap<object, object>(v)["integerValue"];
            return (D.IsNum(i)) ? (long?)(D.ToInt(D.Num(i))) : (long?)(DartInt.TryParse($"{D.S(i)}"));
        }
        if (D.AsMap<object, object>(v).ContainsKey("doubleValue"))
        {
            var d = D.AsMap<object, object>(v)["doubleValue"];
            // `NaN`/`Infinity` llegan como texto.
            return (D.IsNum(d)) ? (double?)(D.Num(d)) : (double?)(DartDouble.TryParse($"{D.S(d)}"));
        }
        if (D.AsMap<object, object>(v).ContainsKey("stringValue"))
        {
            return (string)D.AsMap<object, object>(v)["stringValue"];
        }
        if (D.AsMap<object, object>(v).ContainsKey("timestampValue"))
        {
            return DartDateTime.TryParse($"{D.S(D.AsMap<object, object>(v)["timestampValue"])}");
        }
        if (D.AsMap<object, object>(v).ContainsKey("mapValue"))
        {
            var m = D.AsMap<object, object>(v)["mapValue"];
            return DecodeFields((D.IsMap(m)) ? D.AsMap<object, object>(m)["fields"] : null);
        }
        if (D.AsMap<object, object>(v).ContainsKey("arrayValue"))
        {
            var a = D.AsMap<object, object>(v)["arrayValue"];
            object values = (D.IsMap(a)) ? D.AsMap<object, object>(a)["values"] : null;
            return D.Build(new DartList<object>(), l11_ =>
            {
                if (D.IsList(values))
                {
                    foreach (var e in D.AsList<object>(values))
                    {
                        l11_.Add(DecodeValue(e));
                    }
                }
            });
        }
        return DartMap<string, object>.From(D.AsMap<object, object>(v));
    }

    /// <summary>El `fields` de un documento → `{campo: valor}`.</summary>
    public static DartMap<string, object> DecodeFields(object fields)
    {
        return D.Build(new DartMap<string, object>(), l12_ =>
        {
            if (D.IsMap(fields))
            {
                foreach (var e in D.AsMap<object, object>(fields).Entries)
                {
                    l12_[$"{D.S(e.Key)}"] = DecodeValue(e.Value);
                }
            }
        });
    }
}
