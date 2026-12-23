using System.Collections.Concurrent;
using System.Diagnostics;
using Google.Protobuf;
using Microsoft.Extensions.DependencyInjection;
using Multiformats.Address;
using Music.V1;
using Nethermind.Libp2p;
using Nethermind.Libp2p.Core;
using Nethermind.Libp2p.Core.Discovery;
using Nethermind.Libp2p.Core.Dto;
using Nethermind.Libp2p.Protocols;

namespace MuznetApp
{
    /// <summary>
    ///  P2P exchanges of music.proto messages over libp2p (QUIC).
    ///  Every message travels as one Request / Response pair on its own stream.
    ///  Peers are found on the LAN by mDNS, or added by hand with ConnectAsync.
    /// </summary>
    public class Muznet : IAsyncDisposable
    {
        private const string ListenAddress = "/ip4/0.0.0.0/udp/0/quic-v1";
        private static readonly TimeSpan PeerTimeout = TimeSpan.FromSeconds(5);

        private readonly Func<Request, Task<Response>> onRequest;
        private readonly ServiceProvider services;
        private readonly ILocalPeer localPeer;
        private readonly ConcurrentDictionary<PeerId, byte> knownPeers = new();
        private readonly CancellationTokenSource lifetime = new();

        /// <param name="onRequest">Called when a peer sends us a Request: returns our Response</param>
        /// <param name="identityFile">
        ///  Where our private key is kept, so that our peer id stays the same from one launch to the next.
        ///  Created on first use
        /// </param>
        public Muznet(Func<Request, Task<Response>> onRequest, string identityFile)
        {
            this.onRequest = onRequest;

            services = new ServiceCollection()
                .AddLibp2p(builder => builder
                    .WithQuic()
                    .AddProtocol(new BitruisseauProtocol(HandleRequestAsync)))
                .BuildServiceProvider();

            localPeer = services.GetRequiredService<IPeerFactory>().Create(LoadOrCreateIdentity(identityFile));
            Trace($"local peer {localPeer.Identity.PeerId}, protocol {BitruisseauProtocol.ProtocolId}");

            // Peers we hear of (mDNS, ConnectAsync) and peers that connect to us
            services.GetRequiredService<IPeerStore>().OnNewPeer += addresses =>
            {
                PeerId? peerId = addresses.Select(a => a.GetPeerId()).FirstOrDefault(id => id is not null);
                Trace($"heard of {Short(peerId)} at {string.Join(" ", addresses.Select(a => a.ToString()))}");
                AddPeer(peerId, addresses);
            };
            localPeer.OnConnected += session =>
            {
                Trace($"connected with {Short(session.RemotePeerId)} at {session.RemoteAddress}");
                AddPeer(session.RemotePeerId, [session.RemoteAddress]);
            };
        }

        /// <summary>
        ///  A peer we did not know yet (mDNS, ConnectAsync, or one that connected to us):
        ///  (peer id, its IP addresses as "ip:port", comma-separated; mDNS may announce several).
        ///  Raised on a network thread
        /// </summary>
        public event Action<string, string>? PeerAdded;

        /// <summary>
        ///  A peer answered one of our requests: (peer id, its response).
        ///  Raised on a network thread
        /// </summary>
        public event Action<string, Response>? ResponseReceived;

        /// <summary>
        ///  A request got no answer: (peer id, why). The peer could not be reached, did not answer in time,
        ///  or does not speak our protocol. Raised on a network thread
        /// </summary>
        public event Action<string, Exception>? RequestFailed;

        public string LocalPeerId => localPeer.Identity.PeerId.ToString();

        /// <summary>
        ///  Where other peers can reach us (known after StartAsync)
        /// </summary>
        public IEnumerable<string> Addresses => localPeer.ListenAddresses.Select(a => a.ToString());

        /// <summary>
        ///  Our address seen from this very machine, ready for ConnectAsync (known after StartAsync)
        /// </summary>
        public string LoopbackAddress
        {
            get
            {
                Multiaddress listening = localPeer.ListenAddresses.First();
                int port = int.Parse(listening.ToString().Split('/')[4]); // /ip4/0.0.0.0/udp/<port>/quic-v1
                return $"/ip4/127.0.0.1/udp/{port}/quic-v1/p2p/{LocalPeerId}";
            }
        }

        public int PeerCount => knownPeers.Count;

        /// <param name="discoverLan">
        ///  Looks for peers on the LAN by mDNS.
        ///  Off when several instances share one process: they would fight for the mDNS port
        /// </param>
        public async Task StartAsync(bool discoverLan = true)
        {
            await localPeer.StartListenAsync([Multiaddress.Decode(ListenAddress)], lifetime.Token);
            Trace($"listening at {string.Join(" ", localPeer.ListenAddresses)}");
            if (discoverLan)
            {
                await services.GetRequiredService<MDnsDiscoveryProtocol>()
                    .StartDiscoveryAsync(localPeer.ListenAddresses, lifetime.Token);
                Trace("mDNS discovery started");
            }
        }

        /// <summary>
        ///  Adds a peer by hand, for networks where mDNS does not get through
        /// </summary>
        /// <param name="address">Full multiaddress, ending with /p2p/&lt;peer id&gt;</param>
        public async Task ConnectAsync(string address)
        {
            ISession session = await localPeer.DialAsync(Multiaddress.Decode(address), lifetime.Token);
            AddPeer(session.RemotePeerId, [session.RemoteAddress]);
        }

        /// <summary>
        ///  Sends a SearchRequest to every known peer, without waiting: answers come by ResponseReceived
        /// </summary>
        public void SendSearchRequest(string query)
        {
            foreach (PeerId peer in knownPeers.Keys)
            {
                Send(peer, SearchRequestFor(query));
            }
        }

        /// <summary>
        ///  Sends a SearchRequest to one known peer, without waiting: the answer comes by ResponseReceived
        /// </summary>
        /// <param name="peerId">As given by PeerAdded</param>
        public void SendSearchRequest(string peerId, string query)
        {
            PeerId? peer = knownPeers.Keys.FirstOrDefault(p => p.ToString() == peerId);
            if (peer is not null)
            {
                Send(peer, SearchRequestFor(query));
            }
        }

        private static Request SearchRequestFor(string query) => new() { SearchRequest = new SearchRequest { Query = query } };

        // Off the caller's thread: dialing and waiting can take up to PeerTimeout
        private void Send(PeerId peerId, Request request)
        {
            _ = Task.Run(() => AskAsync(peerId, request));
        }

        // Raises ResponseReceived or RequestFailed: never throws
        private async Task AskAsync(PeerId peerId, Request request)
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
            timeout.CancelAfter(PeerTimeout);
            Stopwatch elapsed = Stopwatch.StartNew();
            string step = "dial";
            Response response;
            try
            {
                Trace($"-> {Short(peerId)} {request.BodyCase}: dialing");
                ISession session = await localPeer.DialAsync(peerId, timeout.Token);
                Trace($"-> {Short(peerId)} {request.BodyCase}: session at {session.RemoteAddress} after {elapsed.ElapsedMilliseconds} ms, sending");
                step = "request";
                response = await session.DialAsync<BitruisseauProtocol, Request, Response>(request, timeout.Token);
            }
            catch (Exception ex)
            {
                // One silent peer must not spoil the answers of the others
                string why = timeout.IsCancellationRequested && !lifetime.IsCancellationRequested ? $"timeout ({PeerTimeout.TotalSeconds} s)" : "error";
                Trace($"<- {Short(peerId)} {request.BodyCase}: {why} at step {step} after {elapsed.ElapsedMilliseconds} ms\n{ex}");
                RequestFailed?.Invoke(peerId.ToString(), ex);
                return;
            }
            Trace($"<- {Short(peerId)} {response.BodyCase} after {elapsed.ElapsedMilliseconds} ms ({response.CalculateSize()} bytes)");
            ResponseReceived?.Invoke(peerId.ToString(), response);
        }

        // The peer id is derived from the public key: same key, same peer id
        private static Identity LoadOrCreateIdentity(string path)
        {
            if (File.Exists(path))
            {
                return new Identity(PrivateKey.Parser.ParseFrom(File.ReadAllBytes(path)));
            }

            Identity identity = new(); // A new Ed25519 key
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllBytes(path, identity.PrivateKey!.ToByteArray());
            return identity;
        }

        private async Task<Response> HandleRequestAsync(Request request, ISessionContext context)
        {
            string from = $"{Short(context.State.RemotePeerId)} at {context.State.RemoteAddress}";
            Trace($"<= {request.BodyCase} from {from}");
            try
            {
                Response response = await onRequest(request);
                Trace($"=> {response.BodyCase} to {from} ({response.CalculateSize()} bytes)");
                return response;
            }
            catch (Exception ex)
            {
                Trace($"=> failed to answer {from}\n{ex}");
                throw;
            }
        }

        private void AddPeer(PeerId? peerId, IEnumerable<Multiaddress> addresses)
        {
            if (peerId is not null && peerId != localPeer.Identity.PeerId && knownPeers.TryAdd(peerId, 0))
            {
                string endpoints = string.Join(", ", addresses.Select(Endpoint).Where(e => e is not null).Distinct());
                Trace($"new peer {Short(peerId)} ({peerId}) at {endpoints}");
                PeerAdded?.Invoke(peerId.ToString(), endpoints);
            }
        }

        // "/ip4/10.0.0.5/udp/51405/quic-v1/p2p/..." -> "10.0.0.5:51405"; null if there is no IP in it
        private static string? Endpoint(Multiaddress address)
        {
            string[] parts = address.ToString().Split('/'); // "", "ip4", "10.0.0.5", "udp", "51405", ...
            if (parts.Length < 3 || parts[1] is not ("ip4" or "ip6"))
            {
                return null;
            }
            string ip = parts[1] == "ip6" ? $"[{parts[2]}]" : parts[2];
            return parts.Length >= 5 && parts[3] is "udp" or "tcp" ? $"{ip}:{parts[4]}" : ip;
        }

        // In Visual Studio's Output window, when run in Debug.
        // -> / <- : our requests and their answers; <= / => : requests from others and our answers
        internal static void Trace(string message)
        {
            Debug.WriteLine($"[Muznet {DateTime.Now:HH:mm:ss.fff}] {message}");
        }

        // The last 10 characters, as in the list
        private static string Short(PeerId? peerId)
        {
            string id = peerId?.ToString() ?? "(no peer id)";
            return id[^Math.Min(10, id.Length)..];
        }

        public async ValueTask DisposeAsync()
        {
            lifetime.Cancel();
            await localPeer.DisposeAsync();
            await services.DisposeAsync();
            lifetime.Dispose();
        }
    }
}
