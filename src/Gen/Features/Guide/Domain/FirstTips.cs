// Traducido de features/guide/domain/first_tips.dart.
#nullable disable
namespace Worldloom.Features.Guide.Domain;


/// <summary>
/// Lo que los avisos necesitan saber del juego ahora mismo (`guia.md`
/// §2.1). Lo arma la presentación.
/// </summary>
public partial class TipFacts
{
    /// <summary>Si llevas el objeto (en la barra o la mochila).</summary>
    public readonly System.Func<string, bool> Has;
    /// <summary>Lo que llevas en la mano.</summary>
    public readonly string Held;
    public readonly bool Fighting;
    public readonly bool Riding;
    public readonly bool Flying;
    public readonly bool Night;
    /// <summary>Vida, 0–1.</summary>
    public readonly double Health;
    public readonly long Bonded;
    public readonly long Bases;
    public readonly long Stations;
    public readonly long Villages;
    /// <summary>Los hilos que ya tienes (`santuarios_y_mazmorras.md` §3).</summary>
    public readonly ThreadPowers Powers;

    public TipFacts(System.Func<string, bool> has, string held = null, bool fighting = false, double health = 1.0, long bonded = 0, bool riding = false, bool flying = false, ThreadPowers powers = null, bool night = false, long bases = 0, long stations = 0, long villages = 0)
    {
        powers ??= new ThreadPowers(0L);
        this.Has = has;
        this.Held = held;
        this.Fighting = fighting;
        this.Health = health;
        this.Bonded = bonded;
        this.Riding = riding;
        this.Flying = flying;
        this.Powers = powers;
        this.Night = night;
        this.Bases = bases;
        this.Stations = stations;
        this.Villages = villages;
    }
}

/// <summary>
/// Un aviso de «Primera vez»: por un objeto ([items]) o por un hecho
/// ([when]). Los de [fight] pueden salir en plena pelea.
/// </summary>
public partial class FirstTip
{
    public readonly string Id;
    public readonly string Title;
    public readonly string Body;
    public readonly string Keys;
    public readonly DartList<string> Items;
    public readonly System.Func<TipFacts, bool> When;
    public readonly bool Fight;

    public FirstTip(string id, string title, string body, string keys, DartList<string> items = null, System.Func<TipFacts, bool> when = null, bool fight = false)
    {
        items ??= new DartList<string>();
        this.Id = id;
        this.Title = title;
        this.Body = body;
        this.Keys = keys;
        this.Items = items;
        this.When = when;
        this.Fight = fight;
    }

    /// <summary>Si ya pasó lo que lo dispara (tener el objeto o el hecho).</summary>
    public bool Met(TipFacts f)
    {
        return ((When is { } t1_ ? t1_(f) : default(bool?)) ?? false) || Items.Any(f.Has);
    }
}

/// <summary>La cola de avisos (`guia.md` §2.1): de a uno, sin repetir. Dart puro.</summary>
public partial class FirstTips
{
    /// <summary>
    /// Cuánto dura cada uno, la pausa entre dos y la espera de un objeto
    /// que no tomaste en la mano (s).
    /// </summary>
    public const double ShowFor = 10.0;
    /// <summary>
    /// Cuánto dura cada uno, la pausa entre dos y la espera de un objeto
    /// que no tomaste en la mano (s).
    /// </summary>
    public const double Pause = 3.0;
    /// <summary>
    /// Cuánto dura cada uno, la pausa entre dos y la espera de un objeto
    /// que no tomaste en la mano (s).
    /// </summary>
    public const double BagWait = 5.0;
    public readonly DartList<FirstTip> Tips;
    /// <summary>Los que ya salieron (es lo que se guarda).</summary>
    public readonly DartSet<string> Seen;
    /// <summary>
    /// Partida de antes de los avisos: la primera mirada marca como visto
    /// todo lo que ya tienes.
    /// </summary>
    public bool Prime;
    /// <summary>El que se ve ahora.</summary>
    public FirstTip Current;
    public double _left = 0.0;
    public double _rest = 0.0;
    public readonly DartMap<string, double> _inBag = new DartMap<string, double>();

    public FirstTips(DartSet<string> seen = null, bool prime = false, DartList<FirstTip> tips = null)
    {
        this.Prime = prime;
        this.Seen = seen ?? new DartSet<string>();
        this.Tips = tips ?? FirstTipsLib.FirstTipsOf;
    }

    /// <summary>
    /// Pasan [dt] s. [blocked]: hay otra tarjeta en su lugar. [silent]: la
    /// guía está oculta y lo que pase cuenta como visto. Devuelve si cambió
    /// algo (hay que guardar o repintar).
    /// </summary>
    public bool Update(TipFacts f, double dt, bool blocked = false, bool silent = false)
    {
        if (Prime || silent)
        {
            Prime = false;
            bool had = Current is not null;
            Current = null;
            long before = Seen.Length;
            Seen.AddAll(D.Build(new DartList<string>(), l2_ =>
            {
                foreach (var t in Tips)
                {
                    if (t.Met(f))
                    {
                        l2_.Add(t.Id);
                    }
                }
            }));
            return had || (Seen.Length != before);
        }
        // Lo que llevas en la mochila sigue madurando aunque haya otra tarjeta.
        foreach (var t in Tips)
        {
            if (t.Items.IsEmpty || Seen.Contains(t.Id))
            {
                continue;
            }
            if (t.Items.Any(f.Has))
            {
                _inBag[t.Id] = (_inBag.Get(t.Id) ?? 0.0) + dt;
            }
            else
            {
                _inBag.RemoveOrNull(t.Id);
            }
        }
        var now = Current;
        if (now is not null)
        {
            _left -= dt;
            // Empezó una pelea: el que no es de pelear deja su lugar.
            bool @out = f.Fighting && (!now.Fight);
            if (_left > 0L && (!blocked) && (!@out))
            {
                return false;
            }
            Current = null;
            _rest = @out ? 0.0 : Pause;
            return true;
        }
        if (_rest > 0L)
        {
            _rest -= dt;
        }
        if (blocked || _rest > 0L)
        {
            return false;
        }
        foreach (var t in Tips)
        {
            if (Seen.Contains(t.Id) || (f.Fighting && (!t.Fight)))
            {
                continue;
            }
            bool ready = ((t.When is { } t3_ ? t3_(f) : default(bool?)) ?? false) || t.Items.Contains(f.Held) || (_inBag.Get(t.Id) ?? 0.0) >= BagWait;
            if (!ready)
            {
                continue;
            }
            Seen.Add(t.Id);
            Current = t;
            _left = ShowFor;
            return true;
        }
        return false;
    }
}
public static partial class FirstTipsLib
{
    /// <summary>Los avisos, en orden de prioridad (`guia.md` §2.1).</summary>
    public static readonly DartList<FirstTip> FirstTipsOf = DartList<FirstTip>.Of(new FirstTip[]
    {
        new FirstTip("pelea", "Una pelea", ("Cuando la criatura brille va a pegar: esquiva o bloquea. Nadie muere: " + "se cansa, y rendida se deja domar."), "Clic atacar · clic derecho bloquear · Ctrl esquivar", when: (TipFacts f) => f.Fighting, fight: true),
        new FirstTip("herido", "Te queda poca vida", ("Aléjate: la vida vuelve sola si pasas un rato sin daño. Si te quedas " + "sin vida reapareces en tu fogata sin perder nada."), "Shift correr · Ctrl esquivar", when: (TipFacts f) => f.Health < 0.4, fight: true),
        new FirstTip("espada", "Tu primera arma", ("Tres clics seguidos hacen un combo; mantenerlo carga un golpe fuerte. " + "Practica con los muñecos del claro, cerca de donde empezaste."), "Clic atacar · mantén clic: fuerte · clic derecho bloquear", items: DartList<string>.Unmodifiable(new string[] { "espada", "lanza", "maza" })),
        new FirstTip("escudo", "Espada y escudo", ("El escudo para casi todo el golpe. Si lo levantas justo cuando te van " + "a pegar es un parry y el otro queda abierto."), "Clic atacar · mantén clic derecho: escudo", items: DartList<string>.Unmodifiable(new string[] { "espada_escudo" })),
        new FirstTip("mandoble", "Mandoble", ("Lento, pero barre ancho y rompe la guardia. Pega y sal: gasta mucha " + "estamina."), "Clic atacar · mantén clic: barrido · Ctrl esquivar", items: DartList<string>.Unmodifiable(new string[] { "mandoble" })),
        new FirstTip("arco", "Tu primer arco", ("Cuanto más tensas, más lejos y más fuerte va la flecha. Necesitas " + "flechas en la mochila y no puedes bloquear."), "Mantén clic tensar · suelta disparar · clic derecho cancelar", items: DartList<string>.Unmodifiable(new string[] { "arco", "arco_cobre", "arco_hierro" })),
        new FirstTip("hechizos", "Bastón y varita", ("Lanzan hechizos y gastan maná, que vuelve solo. Mantener el clic carga " + "el hechizo. Se aprenden más con pergaminos."), "Clic lanzar · mantén clic cargar · R cambiar hechizo", items: DartList<string>.Unmodifiable(new string[] { "baston", "varita" })),
        new FirstTip("hacha", "Tu primera hacha", ("Golpea el tronco donde quieras cortarlo. Cuando el árbol caiga, sigue " + "con el tronco del suelo para sacar la madera."), "1–8 llevarla en la mano · clic talar", items: DartList<string>.Unmodifiable(new string[] { "hacha_piedra", "hacha_roca", "hacha_cobre", "hacha_hierro" })),
        new FirstTip("pico", "Tu primer pico", ("Pica la roca y entra a las cuevas: ahí están el cobre y el carbón. El " + "hierro es más duro y pide un pico de cobre."), "1–8 llevarlo en la mano · mantén clic picar", items: DartList<string>.Unmodifiable(new string[] { "pico_piedra", "pico_cobre", "pico_hierro" })),
        new FirstTip("armadura", "Tu primera armadura", ("Póntela para recibir menos daño. En la mochila ves cuánto resta cada " + "una antes de elegir."), "Con ella en la mano, clic · o en la mochila, Ctrl+clic", items: DartList<string>.Unmodifiable(new string[] { "peto_corteza", "cota_cuero", "cota_escamas", "manto_plumas" })),
        new FirstTip("complemento", "Tu primer complemento", ("Da una ventaja pequeña mientras lo llevas. Solo puedes usar uno a la " + "vez: en la mochila ves qué hace."), "Con él en la mano, clic · o en la mochila, Ctrl+clic", items: DartList<string>.Unmodifiable(new string[] { "colmillo", "pluma_ligera", "brote", "lazo", "ojo_halcon" })),
        new FirstTip("cana", "Tu primera caña", ("Apunta al agua y lanza. Cuando el corcho se hunda, clava y recoge. Los " + "peces se cocinan y sirven para domar monturas de agua."), "Mantén clic y suelta: lanzar · clic clavar · mantén clic recoger", items: DartList<string>.Unmodifiable(new string[] { "cana" })),
        new FirstTip("azada", "Tu primera azada", ("Ara la tierra dentro de tu base, siembra y riega. Lo maduro se cosecha " + "y da comida para ti y tus animales."), "Clic y arrastrar: arar · semilla en la mano: clic sembrar", items: DartList<string>.Unmodifiable(new string[] { "azada", "azada_cobre", "azada_hierro" })),
        new FirstTip("regadera", "Tu primera regadera", "Llénala en cualquier agua y riega lo sembrado: seco, no crece.", "Clic en el agua: llenar · clic en el cultivo: regar", items: DartList<string>.Unmodifiable(new string[] { "regadera", "regadera_cobre", "regadera_hierro" })),
        new FirstTip("martillo", "El martillo", ("Con él construyes lo que quieras: paredes, pisos, techos y estaciones. " + "Se construye donde sea, no hace falta terreno plano."), "Clic colocar · Q catálogo · R girar · clic derecho desarmar", items: DartList<string>.Unmodifiable(new string[] { "martillo" })),
        new FirstTip("fogata", "Tu primera fogata", ("Ponla donde quieras vivir y fíjala: si te quedas sin vida, reapareces " + "ahí. También cocina, y es el centro de tu base."), "En la mano, clic poner · R fijar reaparición", items: DartList<string>.Unmodifiable(new string[] { "fogata" })),
        new FirstTip("mena", "Encontraste metal", ("La mena se funde en un horno y sale un lingote. El horno se construye " + "en tu base y quema madera o carbón."), "B construir · E en el horno: encargar", items: DartList<string>.Unmodifiable(new string[] { "mena_cobre", "mena_hierro" })),
        new FirstTip("lingote", "Tu primer lingote", ("Con lingotes y un yunque haces hachas, picos, azadas y arcos mejores. " + "El pico de cobre ya rompe hierro."), "B construir el yunque · E encargar", items: DartList<string>.Unmodifiable(new string[] { "lingote_cobre", "lingote_hierro" })),
        new FirstTip("comida", "Comida para cocinar", ("Junto a una fogata se vuelve un plato que te ayuda un rato. Cruda " + "también sirve: muchas criaturas la quieren."), "Junto a la fogata, Tab · o lánzala con clic a una criatura", items: DartList<string>.Unmodifiable(new string[] { "carne", "huevo" })),
        new FirstTip("bayas", "Bayas", ("Sobre una cumbre, no muy lejos del inicio, da vueltas un ave. Súbele " + "3 bayas a su nido, con riendas de cobre, y aguanta su primer vuelo."), "E junto al ave: darle las bayas", items: DartList<string>.Unmodifiable(new string[] { "baya" })),
        new FirstTip("riendas", "Tus primeras riendas", ("Con ellas en la mochila aguantas criaturas más grandes. Las de fibra " + "sirven para las medianas, las de cobre para las grandes y el ave, y " + "las de hierro para las gigantes."), "J libro: qué pide cada una", items: DartList<string>.Unmodifiable(new string[] { "riendas_fibra", "riendas_cobre", "riendas_hierro" })),
        new FirstTip("domada", "¡Tu primera criatura!", ("Te sigue y pelea a tu lado. Su habilidad se carga en la pelea. En el " + "libro ves qué come, qué sabe hacer y si se monta."), "X llamarla · Z su habilidad · V despedirla o llamarla · J libro", when: (TipFacts f) => f.Bonded >= 1),
        new FirstTip("montar", "Vas montado", ("Tu montura se cansa si corre mucho: déjala respirar y dale de comer. " + "Montado también peleas."), "WASD · Shift correr · E bajarte · clic su técnica", when: (TipFacts f) => f.Riding),
        new FirstTip("volar", "¡Estás volando!", ("Aletear gasta estamina; bajar en picada te da velocidad gratis para " + "volver a subir."), "Espacio aletear · W/S subir y bajar · Shift impulso · E bajarte", when: (TipFacts f) => f.Flying),
        new FirstTip("planear", "Ahora planeas", ("Salta desde un lugar alto y mantén Espacio: se teje una tela de luz " + "entre tus manos. También al bajarte de tu montura en el aire."), "En el aire, mantén Espacio · W más rápido · S frenar", when: (TipFacts f) => f.Powers.Glide > 0),
        new FirstTip("gancho", "Ahora tienes un gancho", ("Se prende de rocas, árboles y techos. Suéltalo a medio camino para " + "salir volando, o tíraselo a tu criatura para montarla de una."), "Mira y mantén Q · suelta Q para salir volando", when: (TipFacts f) => f.Powers.Hook > 0),
        new FirstTip("noche", "Cae la noche", ("Hay criaturas que solo salen de noche y algunas atacan. La luz de una " + "fogata o una antorcha las mantiene lejos."), "T antorcha · E en la fogata: descansar", when: (TipFacts f) => f.Night),
        new FirstTip("base", "Tu primera base", ("Aquí puedes poner estaciones, cofres, huerto y camas. Tus criaturas " + "pueden quedarse a trabajar."), "B vista de obra · Q catálogo · K guardar en los cofres", when: (TipFacts f) => f.Bases >= 1),
        new FirstTip("estacion", "Tu primera estación", ("Encarga aquí y sigue con lo tuyo. Una criatura que sepa el oficio la " + "atiende sola, con lo que haya en los cofres cercanos."), "E abrir la estación", when: (TipFacts f) => f.Stations >= 1),
        new FirstTip("aldea", "Una aldea", ("Aquí puedes comprar, vender y conocer gente. Vuelve cuando tengas algo " + "que cambiar."), "E hablar", when: (TipFacts f) => f.Villages >= 1),
    });
}
