// Puente entre libwebrtc (la misma biblioteca del juego de Flutter) y C#:
// funciones sueltas y un solo aviso con todo lo que pasa. Se compila con
// `tools/webrtc.sh`; la especificación es `docs/specs/coop.md` §3.
#include <winsock2.h>

#include <atomic>
#include <cstring>
#include <memory>
#include <mutex>

#include "libwebrtc.h"
#include "rtc_data_channel.h"
#include "rtc_ice_candidate.h"
#include "rtc_mediaconstraints.h"
#include "rtc_peerconnection.h"
#include "rtc_peerconnection_factory.h"

using namespace libwebrtc;
#define API extern "C" __declspec(dllexport)

enum Kind { kPeerState, kCandidate, kChannelState, kMessage, kDone, kFailed };

// `peer`: el número que dio C#. `channel`: el id del canal, o -1.
typedef void (*Event)(int64_t peer, int channel, int kind, int value,
                      const char* a, int a_length, const char* b, int b_length);
static Event g_event = nullptr;
static scoped_refptr<RTCPeerConnectionFactory> g_factory;

static void Tell(int64_t peer, int channel, int kind, int value,
                 const std::string& a = "", const std::string& b = "") {
  if (g_event)
    g_event(peer, channel, kind, value, a.data(), (int)a.size(), b.data(),
            (int)b.size());
}

struct Channel : RTCDataChannelObserver {
  int64_t peer;
  int id;
  scoped_refptr<RTCDataChannel> channel;
  void OnStateChange(RTCDataChannelState s) override {
    Tell(peer, id, kChannelState, s);
  }
  void OnMessage(const char* data, int length, bool binary) override {
    if (g_event) g_event(peer, id, kMessage, binary, data, length, "", 0);
  }
};

struct Peer : RTCPeerConnectionObserver {
  int64_t id;
  scoped_refptr<RTCPeerConnection> pc;
  void OnSignalingState(RTCSignalingState) override {}
  void OnPeerConnectionState(RTCPeerConnectionState s) override {
    Tell(id, -1, kPeerState, s);
  }
  void OnIceGatheringState(RTCIceGatheringState) override {}
  void OnIceConnectionState(RTCIceConnectionState) override {}
  void OnIceCandidate(scoped_refptr<RTCIceCandidate> c) override {
    Tell(id, -1, kCandidate, c->sdp_mline_index(), c->candidate().std_string(),
         c->sdp_mid().std_string());
  }
  void OnAddStream(scoped_refptr<RTCMediaStream>) override {}
  void OnRemoveStream(scoped_refptr<RTCMediaStream>) override {}
  void OnDataChannel(scoped_refptr<RTCDataChannel>) override {}
  void OnRenegotiationNeeded() override {}
  void OnTrack(scoped_refptr<RTCRtpTransceiver>) override {}
  void OnAddTrack(vector<scoped_refptr<RTCMediaStream>>,
                  scoped_refptr<RTCRtpReceiver>) override {}
  void OnRemoveTrack(scoped_refptr<RTCRtpReceiver>) override {}
};

API int wl_rtc_start(Event event) {
  g_event = event;
  if (g_factory.get()) return 1;
  // libwebrtc da por hecho que alguien ya inició los sockets de Windows (en
  // Flutter era Dart); sin esto no encuentra ninguna dirección UDP.
  WSADATA data;
  if (WSAStartup(MAKEWORD(2, 2), &data) != 0) return 0;
  if (!LibWebRTC::Initialize()) return 0;
  g_factory = LibWebRTC::CreateRTCPeerConnectionFactory();
  return g_factory.get() && g_factory->Initialize();
}

// Al salir del juego, con todo ya cerrado: apaga los hilos de libwebrtc. Sin
// esto el proceso queda colgado al terminar.
API void wl_rtc_stop() {
  g_event = nullptr;
  if (!g_factory.get()) return;
  g_factory->Terminate();
  g_factory = nullptr;
  LibWebRTC::Terminate();
}

API Peer* wl_rtc_peer(int64_t id, const char* stun) {
  RTCConfiguration config;
  config.ice_servers[0].uri = string(stun);
  config.offer_to_receive_audio = false;
  config.offer_to_receive_video = false;
  auto pc = g_factory->Create(config, RTCMediaConstraints::Create());
  if (!pc.get()) return nullptr;
  auto* p = new Peer();
  p->id = id;
  p->pc = pc;
  pc->RegisterRTCPeerConnectionObserver(p);
  return p;
}

API Channel* wl_rtc_channel(Peer* p, const char* label, int id, int ordered,
                            int max_retransmits) {
  RTCDataChannelInit init;
  init.negotiated = true;
  init.id = id;
  init.ordered = ordered != 0;
  init.maxRetransmits = max_retransmits;
  init.reliable = max_retransmits < 0;
  auto channel = p->pc->CreateDataChannel(label, &init);
  if (!channel.get()) return nullptr;
  auto* c = new Channel();
  c->peer = p->id;
  c->id = id;
  c->channel = channel;
  channel->RegisterObserver(c);
  return c;
}

API void wl_rtc_create(Peer* p, int request, int offer) {
  const int64_t id = p->id;
  auto ok = [id, request](const string sdp, const string type) {
    Tell(id, -1, kDone, request, sdp.std_string(), type.std_string());
  };
  auto bad = [id, request](const char* e) {
    Tell(id, -1, kFailed, request, e ? e : "");
  };
  if (offer)
    p->pc->CreateOffer(ok, bad, RTCMediaConstraints::Create());
  else
    p->pc->CreateAnswer(ok, bad, RTCMediaConstraints::Create());
}

API void wl_rtc_describe(Peer* p, int request, int local, const char* sdp,
                         const char* type) {
  const int64_t id = p->id;
  auto ok = [id, request]() { Tell(id, -1, kDone, request); };
  auto bad = [id, request](const char* e) {
    Tell(id, -1, kFailed, request, e ? e : "");
  };
  if (local)
    p->pc->SetLocalDescription(sdp, type, ok, bad);
  else
    p->pc->SetRemoteDescription(sdp, type, ok, bad);
}

API void wl_rtc_candidate(Peer* p, const char* mid, int index,
                          const char* candidate) {
  p->pc->AddCandidate(mid, index, candidate);
}

API int64_t wl_rtc_buffered(Channel* c) {
  return (int64_t)c->channel->buffered_amount();
}
API void wl_rtc_send(Channel* c, const uint8_t* data, int length, int binary) {
  c->channel->Send(data, (uint32_t)length, binary != 0);
}
API void wl_rtc_channel_close(Channel* c) { c->channel->Close(); }

// Cierra la conexión y suelta todo. Después, los punteros no valen.
API void wl_rtc_free(Peer* p, Channel** channels, int count) {
  for (int i = 0; i < count; i++) channels[i]->channel->UnregisterObserver();
  p->pc->Close();
  p->pc->DeRegisterRTCPeerConnectionObserver();
  g_factory->Delete(p->pc);
  for (int i = 0; i < count; i++) delete channels[i];
  delete p;
}
