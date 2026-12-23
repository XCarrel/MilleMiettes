using System.Collections.Concurrent;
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
        private const string ProtocolId = "/millemiettes/music/1.0.0";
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
                    .AddRequestResponseProtocol<Request, Response>(ProtocolId, HandleRequestAsync))
                .BuildServiceProvider();

            localPeer = services.GetRequiredService<IPeerFactory>().Create(LoadOrCreateIdentity(identityFile));

            // Peers we hear of (mDNS, ConnectAsync) and peers that connect to us
            services.GetRequiredService<IPeerStore>().OnNewPeer += addresses =>
            {
                PeerId? peerId = addresses.Select(a => a.GetPeerId()).FirstOrDefault(id => id is not null);
                AddPeer(peerId);
            };
            localPeer.OnConnected += session => AddPeer(session.RemotePeerId);
        }

        /// <summary>
        ///  A peer we did not know yet (mDNS, ConnectAsync, or one that connected to us), with its peer id.
        ///  Raised on a network thread
        /// </summary>
        public event Action<string>? PeerAdded;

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
            if (discoverLan)
            {
                await services.GetRequiredService<MDnsDiscoveryProtocol>()
                    .StartDiscoveryAsync(localPeer.ListenAddresses, lifetime.Token);
            }
        }

        /// <summary>
        ///  Adds a peer by hand, for networks where mDNS does not get through
        /// </summary>
        /// <param name="address">Full multiaddress, ending with /p2p/&lt;peer id&gt;</param>
        public async Task ConnectAsync(string address)
        {
            ISession session = await localPeer.DialAsync(Multiaddress.Decode(address), lifetime.Token);
            AddPeer(session.RemotePeerId);
        }

        /// <summary>
        ///  Asks every known peer, and gathers the songs of all who answered in time
        /// </summary>
        public async Task<SearchResponse> SendSearchQuery(string query)
        {
            Request request = new() { SearchRequest = new SearchRequest { Query = query } };
            Response?[] responses = await Task.WhenAll(knownPeers.Keys.Select(peer => AskAsync(peer, request)));

            SearchResponse result = new();
            foreach (Response? response in responses)
            {
                if (response?.BodyCase == Response.BodyOneofCase.SearchResponse)
                {
                    result.Songs.Add(response.SearchResponse.Songs);
                }
            }
            return result;
        }

        /// <returns>null if the peer could not be reached or did not answer in time</returns>
        private async Task<Response?> AskAsync(PeerId peerId, Request request)
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
            timeout.CancelAfter(PeerTimeout);
            try
            {
                ISession session = await localPeer.DialAsync(peerId, timeout.Token);
                return await session.DialAsync<RequestResponseProtocol<Request, Response>, Request, Response>(request, timeout.Token);
            }
            catch (Exception)
            {
                // One silent peer must not spoil the answers of the others
                return null;
            }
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

        private Task<Response> HandleRequestAsync(Request request, ISessionContext context) => onRequest(request);

        private void AddPeer(PeerId? peerId)
        {
            if (peerId is not null && peerId != localPeer.Identity.PeerId && knownPeers.TryAdd(peerId, 0))
            {
                PeerAdded?.Invoke(peerId.ToString());
            }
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
