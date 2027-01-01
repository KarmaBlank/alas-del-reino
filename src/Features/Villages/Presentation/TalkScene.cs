#nullable disable
using System.Collections.Generic;
using M = System.Math;
namespace Worldloom.Features.Villages.Presentation;

/// <summary>Hablar con alguien (`ui.md` §12.6): lo elegido, las teclas, la persona que te atiende y la cámara.</summary>
public partial class VillageController
{
    public readonly TalkMenu Menu = new();
    /// <summary>Cambió lo elegido o se completó la frase.</summary>
    public readonly ValueNotifier<long> MenuTick = new(0);
    /// <summary>Segundos de la entrada y la salida de la cámara.</summary>
    /// <summary>De qué oferta habla el resultado: al elegir otra, se va.</summary>
    public int SaidFor { get; private set; }
    const double CameraIn = 0.45;

    Person _talker, _framed;
    double _lineAt = -1e9, _camAmount, _camSide = 0.28;
    string _line;
    /// <summary>Desde dónde se ve a quien atiende un puesto: de frente, entre los toldos.</summary>
    Vector3 _camFrom;
    public bool LineWhole => _line is null || _clock - _lineAt > _line.Length / TalkMenu.LettersPerSecond;

    static string Small(string item) => DartString.ToLowerCase(Items.Of(item).Name);

    /// <summary>Muestra una página: [page] dice si es la misma de antes.</summary>
    void Present(string page, VillagePanel p, Person who)
    {
        _options = p.Actions;
        Menu.Show(page, [.. System.Linq.Enumerable.Select(p.Actions, o => o.Choice)]);
        string line = p.Deals ? p.Talk : p.Message ?? p.Talk;
        if (line != _line || Panel.Value is null) { _line = line; _lineAt = _clock; }
        if (who is not null && !ReferenceEquals(who, _talker)) { _talker = who; who.Held = false; PickSide(who); }
        SaidFor = Menu.Selected;
        Panel.Value = p;
        MenuTick.Value++;
    }

    /// <summary>La pantalla de comerciar.</summary>
    void OpenDeals(Person s, string message = null)
    {
        var (p, v) = (s.PersonValue, s.Village);
        var inv = Inventory();
        var opts = new DartList<Option>();
        var random = VillageRules.Offers(p, v);
        long seen = VillageRules.VisibleOffers(p, _progress);
        void Add(TradeOffer raw)
        {
            var (o, note) = Towns?.Price(v, raw) ?? (raw, null);
            string why = VillageRules.TradeBlocked(o, _progress, inv, Day);
            int market = note is null ? 0 : note.Contains("falta") ? 1 : -1;
            var deal = new TalkDeal(o.Give, o.GiveCount, inv.Count(o.Give), o.Get, o.GetCount, VillageRules.UsesLeft(o, _progress, Day), market, why);
            opts.Add(new Option(o.Label, () =>
            {
                if (VillageRules.TradeBlocked(o, _progress, inv, Day) is { } no) { OpenDeals(s, no); return; }
                VillageRules.Trade(o, p, _progress, inv, Day);
                Towns?.Traded(v, o);
                _changed();
                GameSounds.Pickup();
                OpenDeals(s, $"Recibes {Items.Of(o.Get).Name} ×{o.GetCount}");
            }, new TalkChoice(raw.Id, Ready: why is null, Deal: deal)));
        }
        for (int i = 0; i < seen; i++) Add(random[i]);
        // Cosecha y pesca por semillas raras y equipo de montura (`pesca_y_cocina.md` §6.6).
        foreach (var o in HarvestBarter.Offers(p)) Add(o);
        Present($"comerciar {p.Id}", Page(s, opts, message, deals: true, more: seen < random.Length), s);
    }

    /// <summary>La cabecera de [s] con sus opciones.</summary>
    VillagePanel Page(Person s, DartList<Option> opts, string message, string talk = null, bool deals = false, bool more = false)
    {
        var (p, v) = (s.PersonValue, s.Village);
        string does = Towns?.Trade(v, p) is { } trade ? $"{trade} en {v.Name}" : $"{char.ToUpper(_roleLabel[p.Role][0])}{_roleLabel[p.Role][1..]} de {v.Name}";
        string folk = _world is null ? "" : $" · {_world.Roster[p.Folk >= 0 ? p.Folk : v.Folk].Name}";
        return new VillagePanel(p.Name, does + folk, talk ?? _talkLine, opts, message) { Friend = _progress.FriendOf(p.Id), Deals = deals, More = more };
    }

    // ── Elegir ─────────────────────────────────────────────────────────
    public void Mark(int i) { if (i != Menu.Selected) { Menu.Mark(i); MenuTick.Value++; } }

    /// <summary>Acepta lo elegido; con la frase a medias, la completa.</summary>
    public void Accept()
    {
        if (!LineWhole) { Whole(); return; }
        Choose(Menu.Selected);
    }

    /// <summary>La frase entera de una vez.</summary>
    public void Whole() { _lineAt = -1e9; MenuTick.Value++; }

    /// <summary>De comerciar o mudarse, a la charla; de la charla, a jugar.</summary>
    public void Back()
    {
        if (_talker is { } s && Panel.Value is { Root: false }) _open(s);
        else Close();
    }

    /// <summary>Una tecla con la charla abierta: todas son suyas.</summary>
    public void TalkKey(LogicalKeyboardKey key)
    {
        if (key == LogicalKeyboardKey.Escape) Back();
        else if (key == LogicalKeyboardKey.ArrowUp || key == LogicalKeyboardKey.KeyW) { Menu.Move(-1); MenuTick.Value++; }
        else if (key == LogicalKeyboardKey.ArrowDown || key == LogicalKeyboardKey.KeyS) { Menu.Move(1); MenuTick.Value++; }
        else if (key == LogicalKeyboardKey.KeyE || key == LogicalKeyboardKey.Enter || key == LogicalKeyboardKey.NumpadEnter || key == LogicalKeyboardKey.Space) Accept();
    }

    // ── La persona y la cámara ─────────────────────────────────────────
    /// <summary>Quien habla se queda donde estaba; al terminar vuelve a lo suyo andando.</summary>
    void Attend(Person s, VillagerPose o, double dt)
    {
        if (ReferenceEquals(s, _talker))
        {
            if (!s.Held) (s.Held, s.HeldU, s.HeldV, s.HeldH) = (true, o.U + s.LagU, o.V + s.LagV, o.H + s.LagH);
            (s.LagU, s.LagV, s.LagH) = (s.HeldU - o.U, s.HeldV - o.V, s.HeldH - o.H);
            (o.U, o.V, o.H, o.Moving, o.Working, o.Visible) = (s.HeldU, s.HeldV, s.HeldH, false, false, true);
            return;
        }
        s.Held = false;
        double far = M.Sqrt(s.LagU * s.LagU + s.LagV * s.LagV);
        if (far < 1e-4) { s.LagU = s.LagV = s.LagH = 0; return; }
        double k = s.Village.Scale;
        if (far > 2.5 * k || !o.Visible)
        {
            // Lejos: cruzaría casas. Se va con fundido y aparece en lo suyo.
            o.Visible = false;
            if (s.Fade <= 0) s.LagU = s.LagV = s.LagH = 0;
        }
        else
        {
            double left = M.Max(0, far - 2 * Routine.Speed * k * dt) / far;
            o.Heading = M.Atan2(-s.LagV, -s.LagU);
            o.Moving = true;
            s.LagU *= left; s.LagV *= left; s.LagH *= left;
        }
        o.U += s.LagU; o.V += s.LagV; o.H += s.LagH;
    }

    (Vector3 Eye, Vector3 View) Framing(Person s, double side) =>
        TalkCamera.Frame(s.At, 0.2 * s.Village.Scale, _camFrom ?? Game.LocalState.Active.Position, 16.0 / 9, side);

    /// <summary>El lado desde donde nada tapa.</summary>
    void PickSide(Person s)
    {
        _camSide = 0.28;
        _camFrom = null;
        if (s.At.Length2 < 1) return;
        if (s.PersonValue.Role == VillagerRole.Trader)
            foreach (var b in s.Village.Buildings)
            {
                if (b.Kind != BuildingKind.Market) continue;
                double r = Game.Config.Radius;
                var out_ = s.At - (s.Village.Direction + (s.E1 * b.U + s.E2 * b.V) / r) * r;
                out_.AddScaled(s.At.Normalized(), -out_.Dot(s.At.Normalized()));
                // Solo si está en su puesto.
                if (out_.Length < b.Depth + 0.3 * s.Village.Scale) { _camFrom = s.At + out_; _camSide = 0.12; return; }
                break;
            }
        foreach (double side in (double[])[0.28, -0.28, 0.0, 0.8, -0.8, 1.5, -1.5])
        {
            var eye = Framing(s, side).Eye;
            var from = s.At + s.At.Normalized() * (0.15 * s.Village.Scale);
            bool free = true;
            for (double k = 0.45; k <= 1.15 && free; k += 0.1) free = Game.FlightWorld.ObstaclePush(from + (eye - from) * k, 0.06) is null;
            if (free) { _camSide = side; return; }
        }
    }

    void StepTalk(double dt)
    {
        if (_talker is not null && (Panel.Value is null || _talker.At.Length2 > 1 && (_talker.Distance > 5 || _talker.Fade <= 0))) { Close(); _talker = null; }
        if (_talker is { } t && t.At.Length2 > 1) _framed = t;
        bool on = _talker is not null && ReferenceEquals(_framed, _talker);
        _camAmount = on ? M.Min(1, _camAmount + dt / CameraIn) : M.Max(0, _camAmount - dt / CameraIn);
        if (_camAmount <= 0 || _framed is null) { Game.TalkCam = null; return; }
        var (eye, view) = Framing(_framed, _camSide);
        Game.TalkCam = (eye, view, _camAmount);
    }
}
