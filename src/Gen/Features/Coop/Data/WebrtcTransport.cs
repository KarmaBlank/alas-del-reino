// Traducido de features/coop/data/webrtc_transport.dart.
#nullable disable
namespace Worldloom.Features.Coop.Data;


/// <summary>
/// Salas por internet (`coop.md` §3): WebRTC entre las PCs y Firestore
/// solo para presentarse. Basado en la sesión WebRTC de Ecos del Tiempo,
/// con dos canales en vez de uno (§4):
///
/// - `estado` sin orden y sin reenvíos: un estado viejo no sirve, y así
///   nunca se hace cola (en Ecos, un solo canal confiable llegó a 39 s de
///   ping);
/// - `eventos` confiable y ordenado.
///
/// Los dos canales son «negociados» (mismo id en los dos lados): no hace
/// falta esperar a que el otro los anuncie.
/// </summary>
public partial class WebRtcTransport : CoopTransport
{
    public static readonly DartMap<string, object> _config = new DartMap<string, object>
    {
        { "iceServers", DartList<DartMap<string, string>>.Unmodifiable(new DartMap<string, string>[]
        {
            new DartMap<string, string> { { "urls", "stun:stun.l.google.com:19302" } },
        }) },
    };
    /// <summary>Sin 0/O ni 1/I (`coop.md` §3).</summary>
    public const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public static readonly DartDuration JoinTimeout = new DartDuration(seconds: 20L);
    public static readonly DartDuration HostLinkTimeout = new DartDuration(seconds: 30L);
    public const long MaxPending = 6;
    public readonly SignalingService _signaling;
    public readonly DartRandom _random;
    public string _code;
    public bool _host = false;
    public string _clientPeerId;
    public readonly DartSet<RtcLink> _links = new DartSet<RtcLink>();
    public readonly DartList<DartStreamSubscription> _subs = new DartList<DartStreamSubscription>();

    public WebRtcTransport(SignalingService signaling, DartRandom random = null)
    {
        this._signaling = signaling;
        this._random = random ?? new DartRandom();
    }

    public string _randomCode()
    {
        return DartList<string>.Generate(5L, (long _1) => DartString.At(CodeAlphabet, _random.NextInt(DartString.Length(CodeAlphabet)))).Join();
    }

    // ── Anfitrión ─────────────────────────────────────────────────────
    public async Task<string> Host(System.Action<CoopLink> onPeer)
    {
        _host = true;
        string code = default;
        try
        {
            for (long i = 0; i < 8 && (code is null); i++)
            {
                var c = _randomCode();
                if (await _signaling.CreateRoom(c, version: CoopSessionLib.WireVersion))
                {
                    code = c;
                }
            }
        }
        catch (SignalingException e)
        {
            throw new CoopException($"No se pudo crear la sala: {e.Message}");
        }
        catch (System.Exception e)
        {
            throw new CoopException(($"Error de red al crear la sala ({D.S(e)}). " + "¿Tienes internet?"));
        }
        if (code is null)
        {
            throw new CoopException("No se pudo crear la sala. Prueba de nuevo.");
        }
        var room = code;
        _code = room;
        _subs.Add(_signaling.WatchOffers(room).Listen((PeerOffer offer) => { D.Unawaited(_accept(room, offer, onPeer)); }, onError: (object _1) =>
        {
        }));
        return room;
    }

    public async Task _accept(string code, PeerOffer offer, System.Action<CoopLink> onPeer)
    {
        if (_links.Where((RtcLink l) => !l.Opened).Length >= MaxPending)
        {
            return;
        }
        RtcLink built = default;
        try
        {
            var pc = await FactoryImplLib.CreatePeerConnection(_config);
            var link = built = new RtcLink(pc, onClosed: ((a0) => _links.Remove(a0)));
            _links.Add(link);
            var ice = new IceQueue(pc);
            pc.OnIceCandidate = (RTCIceCandidate c) =>
            {
                if (c.Candidate is null)
                {
                    return;
                }
                D.Unawaited(_signaling.AddCandidate(code, offer.PeerId, fromHost: true, candidate: DartMap<string, object>.From(D.AsMap<object, object>(c.ToMap()))).CatchError((object _1) =>
                {
                }));
            };
            await link.OpenChannels(onOpen: () =>
            {
                link.StopSignaling();
                onPeer(link);
            });
            link.ExpireUnlessOpen(HostLinkTimeout);
            await pc.SetRemoteDescription(new RTCSessionDescription(offer.Sdp, offer.Type));
            ice.RemoteReady();
            var answer = await pc.CreateAnswer();
            await pc.SetLocalDescription(answer);
            await _signaling.PublishAnswer(code, offer.PeerId, answer.Sdp ?? "", answer.Type ?? "answer");
            link.AddSubscription(_signaling.WatchCandidates(code, offer.PeerId, fromHost: false).Listen(ice.Add, onError: (object _1) =>
            {
            }));
        }
        catch (System.Exception)
        {
            await (built is { } t1_ ? t1_.Close() : default(Task));
        }
    }

    // ── Invitado ──────────────────────────────────────────────────────
    public async Task<CoopLink> Join(string code)
    {
        var c = code;
        _code = c;
        if (DartString.Length(c) != 5)
        {
            throw new CoopException("El código de la sala tiene 5 letras.");
        }
        try
        {
            if (!(await _signaling.RoomExists(c)))
            {
                throw new CoopException($"Sala {c} no encontrada. ¿El anfitrión sigue con el juego abierto?");
            }
        }
        catch (CoopException)
        {
            throw;
        }
        catch (SignalingException e)
        {
            throw new CoopException(e.Message);
        }
        catch (System.Exception e)
        {
            throw new CoopException($"Error de red: {D.S(e)}");
        }
        var pc = await FactoryImplLib.CreatePeerConnection(_config);
        var link = new RtcLink(pc, onClosed: ((a0) => _links.Remove(a0)));
        _links.Add(link);
        var ice = new IceQueue(pc);
        DartList<DartMap<string, object>> pendingLocal = new DartList<DartMap<string, object>>();
        string peerId = default;
        pc.OnIceCandidate = (RTCIceCandidate cand) =>
        {
            if (cand.Candidate is null)
            {
                return;
            }
            var m = DartMap<string, object>.From(D.AsMap<object, object>(cand.ToMap()));
            var id = peerId;
            if (id is null)
            {
                pendingLocal.Add(m);
            }
            else
            {
                D.Unawaited(_signaling.AddCandidate(c, id, fromHost: false, candidate: m).CatchError((object _1) =>
                {
                }));
            }
        };
        var opened = new DartCompleter<object>();
        await link.OpenChannels(onOpen: () =>
        {
            link.StopSignaling();
            if (!opened.IsCompleted)
            {
                opened.Complete();
            }
        });
        try
        {
            var offer = await pc.CreateOffer();
            await pc.SetLocalDescription(offer);
            var id = await _signaling.CreatePeer(c, offer.Sdp ?? "", offer.Type ?? "offer");
            peerId = id;
            _clientPeerId = id;
            foreach (var m in pendingLocal)
            {
                D.Unawaited(_signaling.AddCandidate(c, id, fromHost: false, candidate: m).CatchError((object _1) =>
                {
                }));
            }
            pendingLocal.Clear();
            link.AddSubscription(_signaling.WatchAnswer(c, id).Listen(async ((string Sdp, string Type) a) =>
            {
                if (ice.Ready)
                {
                    return;
                }
                await pc.SetRemoteDescription(new RTCSessionDescription(a.Sdp, a.Type));
                ice.RemoteReady();
            }, onError: (object _1) =>
            {
            }));
            link.AddSubscription(_signaling.WatchCandidates(c, id, fromHost: true).Listen(ice.Add, onError: (object _1) =>
            {
            }));
            await opened.Future.Timeout(JoinTimeout);
        }
        catch (SignalingException e)
        {
            await link.Close();
            await _cleanupClientDoc();
            throw new CoopException($"No se pudo conectar a la sala {c}: {e.Message}");
        }
        catch (System.Exception)
        {
            await link.Close();
            await _cleanupClientDoc();
            throw new CoopException(($"No se pudo conectar con la sala {c}. Puede ser la " + "red (algunas redes no dejan conectar directo) o que el anfitrión " + "ya no esté."));
        }
        new DartTimer(new DartDuration(seconds: 5L), () => { D.Unawaited(_cleanupClientDoc()); });
        return link;
    }

    public async Task _cleanupClientDoc()
    {
        var code = _code;
        var id = _clientPeerId;
        _clientPeerId = null;
        if ((code is null) || (id is null))
        {
            return;
        }
        try
        {
            await _signaling.DeletePeer(code, id);
        }
        catch (System.Exception)
        {
        }
    }

    public async Task Close()
    {
        foreach (var s in _subs)
        {
            await s.Cancel();
        }
        _subs.Clear();
        foreach (var l in D.Build(new DartList<RtcLink>(), l2_ =>
        {
            l2_.AddAll(_links);
        }))
        {
            await l.Close();
        }
        _links.Clear();
        var code = _code;
        if (_host && (code is not null))
        {
            try
            {
                await _signaling.CloseRoom(code);
            }
            catch (System.Exception)
            {
            }
        }
        else
        {
            await _cleanupClientDoc();
        }
    }
}

/// <summary>Candidatos ICE que llegan antes que la descripción remota.</summary>
public partial class IceQueue
{
    public readonly RTCPeerConnection Pc;
    public readonly DartList<RTCIceCandidate> _pending = new DartList<RTCIceCandidate>();
    public bool Ready = false;

    public IceQueue(RTCPeerConnection pc)
    {
        this.Pc = pc;
    }

    public void Add(DartMap<string, object> m)
    {
        var cand = m["candidate"];
        if (!(cand is string))
        {
            return;
        }
        var idx = m["sdpMLineIndex"];
        var c = new RTCIceCandidate(((string)cand), (string)m["sdpMid"], (D.IsNum(idx)) ? (long?)(D.ToInt(D.Num(idx))) : (long?)(null));
        if (Ready)
        {
            D.Unawaited(Pc.AddCandidate(c).CatchError((object _1) =>
            {
            }));
        }
        else
        {
            _pending.Add(c);
        }
    }

    public void RemoteReady()
    {
        Ready = true;
        foreach (var c in _pending)
        {
            D.Unawaited(Pc.AddCandidate(c).CatchError((object _1) =>
            {
            }));
        }
        _pending.Clear();
    }
}

/// <summary>Una `RTCPeerConnection` con sus dos canales, como [CoopLink].</summary>
public partial class RtcLink : CoopLink
{
    public readonly RTCPeerConnection _pc;
    public readonly System.Action<RtcLink> _onClosed;
    public RTCDataChannel _state;
    public RTCDataChannel _events;
    public readonly DartStreamController<byte[]> _statesIn = new DartStreamController<byte[]>();
    public readonly DartStreamController<string> _eventsIn = new DartStreamController<string>();
    public readonly DartCompleter<object> _closed = new DartCompleter<object>();
    public readonly DartList<DartStreamSubscription> _subs = new DartList<DartStreamSubscription>();
    public bool Opened = false;
    public DartTimer _expiry;

    public RtcLink(RTCPeerConnection _pc, System.Action<RtcLink> onClosed)
    {
        this._pc = _pc;
        this._onClosed = onClosed;
        _pc.OnConnectionState = (RTCPeerConnectionState s) =>
        {
            if ((s == RTCPeerConnectionState.RTCPeerConnectionStateFailed) || (s == RTCPeerConnectionState.RTCPeerConnectionStateClosed))
            {
                // («Disconnected» puede ser un corte de un segundo: se espera.)
                D.Unawaited(Close());
            }
        };
    }

    /// <summary>Crea los dos canales negociados; [onOpen] cuando los dos abren.</summary>
    public async Task OpenChannels(System.Action onOpen)
    {
        var state = _state = await _pc.CreateDataChannel("estado", D.Also(new RTCDataChannelInit(), o3_ =>
        {
            o3_.Negotiated = true;
            o3_.Id = 1L;
            o3_.Ordered = false;
            o3_.MaxRetransmits = 0L;
        }));
        var events = _events = await _pc.CreateDataChannel("eventos", D.Also(new RTCDataChannelInit(), o4_ =>
        {
            o4_.Negotiated = true;
            o4_.Id = 2L;
            o4_.Ordered = true;
        }));
        void check()
        {
            if (Opened || _closed.IsCompleted)
            {
                return;
            }
            if ((state.State == RTCDataChannelState.RTCDataChannelOpen) && (events.State == RTCDataChannelState.RTCDataChannelOpen))
            {
                Opened = true;
                onOpen();
            }
        }
        state.OnMessage = (RTCDataChannelMessage m) =>
        {
            if (m.IsBinary && (!_statesIn.IsClosed))
            {
                _statesIn.Add(m.Binary);
            }
        };
        events.OnMessage = (RTCDataChannelMessage m) =>
        {
            if ((!m.IsBinary) && (!_eventsIn.IsClosed))
            {
                _eventsIn.Add(m.Text);
            }
        };
        foreach (var ch in DartList<RTCDataChannel>.Of(new RTCDataChannel[] { state, events }))
        {
            ch.OnDataChannelState = (RTCDataChannelState s) =>
            {
                if (s == RTCDataChannelState.RTCDataChannelOpen)
                {
                    check();
                }
                if (s == RTCDataChannelState.RTCDataChannelClosed)
                {
                    D.Unawaited(Close());
                }
            };
        }
        check();
    }

    public void AddSubscription(DartStreamSubscription s)
    {
        if (_closed.IsCompleted || Opened)
        {
            D.Unawaited(s.Cancel());
        }
        else
        {
            _subs.Add(s);
        }
    }

    public void StopSignaling()
    {
        if (_expiry is { } t5_) t5_.Cancel();
        foreach (var s in _subs)
        {
            D.Unawaited(s.Cancel());
        }
        _subs.Clear();
    }

    public void ExpireUnlessOpen(DartDuration after)
    {
        if (_expiry is { } t6_) t6_.Cancel();
        _expiry = new DartTimer(after, () =>
        {
            if (!Opened)
            {
                D.Unawaited(Close());
            }
        });
    }

    public DartStream<byte[]> States
    {
        get => _statesIn.Stream;
    }

    public DartStream<string> Events
    {
        get => _eventsIn.Stream;
    }

    public Task Closed
    {
        get => _closed.Future;
    }

    public void SendState(byte[] bytes)
    {
        var ch = _state;
        if ((!Opened) || _closed.IsCompleted || (ch is null))
        {
            return;
        }
        // Si el canal acumula (red lenta), se salta este: llega otro en 50 ms.
        if ((ch.BufferedAmount ?? 0) > 16L * 1024L)
        {
            return;
        }
        D.Unawaited(ch.Send(new RTCDataChannelMessage(default(RTCDataChannelMessage.CtorFromBinary), bytes)).CatchError((object _1) =>
        {
        }));
    }

    public void SendEvent(string text)
    {
        var ch = _events;
        if ((!Opened) || _closed.IsCompleted || (ch is null))
        {
            return;
        }
        D.Unawaited(ch.Send(new RTCDataChannelMessage(text)).CatchError((object _1) =>
        {
        }));
    }

    public async Task Close()
    {
        if (_closed.IsCompleted)
        {
            return;
        }
        _closed.Complete();
        if (_expiry is { } t7_) t7_.Cancel();
        foreach (var s in _subs)
        {
            D.Unawaited(s.Cancel());
        }
        _subs.Clear();
        foreach (var ch in DartList<RTCDataChannel>.Of(new RTCDataChannel[] { _state, _events }))
        {
            try
            {
                await (ch is { } t8_ ? t8_.Close() : default(Task));
            }
            catch (System.Exception)
            {
            }
        }
        try
        {
            await _pc.Close();
            await _pc.Dispose();
        }
        catch (System.Exception)
        {
        }
        if (!_statesIn.IsClosed)
        {
            D.Unawaited(_statesIn.Close());
        }
        if (!_eventsIn.IsClosed)
        {
            D.Unawaited(_eventsIn.Close());
        }
        _onClosed(this);
    }
}
