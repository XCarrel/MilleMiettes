using Google.Protobuf;
using Music.V1;
using Nethermind.Libp2p.Core;
using Nethermind.Libp2p.Core.Exceptions;

namespace MuznetApp
{
    /// <summary>
    ///  /bitruisseau/1.0.0, as agreed between the nodes: one stream per Request / Response pair.
    ///  Each side writes its message as raw protobuf, with no length prefix, then closes its write side:
    ///  the end of the stream (EOF) marks the end of the message.
    ///  (Nethermind's RequestResponseProtocol puts a varint length in front: the other nodes cannot read it.)
    /// </summary>
    public class BitruisseauProtocol : ISessionProtocol<Request, Response>
    {
        public const string ProtocolId = "/bitruisseau/1.0.0";

        // Far above any expected message: protects us from a peer that never stops sending
        private const int MaxMessageSize = 16 * 1024 * 1024;

        private readonly Func<Request, ISessionContext, Task<Response>> handler;

        /// <param name="handler">Answers the requests of other peers</param>
        public BitruisseauProtocol(Func<Request, ISessionContext, Task<Response>> handler)
        {
            this.handler = handler;
        }

        public string Id => ProtocolId;

        // We ask: send the request, close our write side, then read the response until the peer closes its own
        public async Task<Response> DialAsync(IChannel channel, ISessionContext context, Request request)
        {
            await WriteMessageAsync(channel, request);
            byte[] bytes = await ReadToEndAsync(channel);
            Muznet.Trace($"   read {bytes.Length} bytes of response: {Hex(bytes)}");
            return Response.Parser.ParseFrom(bytes);
        }

        // We are asked: read the request until EOF, answer, close our write side
        public async Task ListenAsync(IChannel channel, ISessionContext context)
        {
            try
            {
                byte[] bytes = await ReadToEndAsync(channel);
                Muznet.Trace($"   read {bytes.Length} bytes of request: {Hex(bytes)}");
                Response response = await handler(Request.Parser.ParseFrom(bytes), context);
                await WriteMessageAsync(channel, response);
            }
            catch (Exception ex)
            {
                // Nobody above us to tell: the asking peer will see its stream end without an answer
                Muznet.Trace($"   could not answer {context.State.RemotePeerId}: {ex.GetType().Name}: {ex.Message}");
            }
        }

        private static async Task WriteMessageAsync(IChannel channel, IMessage message)
        {
            byte[] bytes = message.ToByteArray();
            Muznet.Trace($"   writing {bytes.Length} bytes + EOF: {Hex(bytes)}");
            await channel.WriteAsync(bytes, channel.CancellationToken);
            await channel.WriteEofAsync(channel.CancellationToken);
        }

        private static async Task<byte[]> ReadToEndAsync(IChannel channel)
        {
            using MemoryStream message = new();
            try
            {
                await foreach (ReadResult chunk in channel.ReadAllAsync(channel.CancellationToken))
                {
                    using (chunk)
                    {
                        if (chunk.Result != IOResult.Ok)
                        {
                            break; // Ended: the peer closed its write side
                        }
                        if (message.Length + chunk.Length > MaxMessageSize)
                        {
                            throw new InvalidDataException($"message larger than {MaxMessageSize} bytes");
                        }
                        message.Write(chunk.Span);
                    }
                }
            }
            catch (ChannelAbortedException)
            {
                // The peer reset the stream instead of closing its write side (EOF): typically a node that
                // expects a length prefix, or one that gave up waiting
                byte[] received = message.ToArray();
                Muznet.Trace($"   stream aborted by the peer after {received.Length} bytes: {Hex(received)}");
                throw;
            }
            return message.ToArray();
        }

        // The first bytes, to compare with what the other nodes see
        private static string Hex(byte[] bytes)
        {
            const int shown = 32;
            string hex = Convert.ToHexString(bytes, 0, Math.Min(bytes.Length, shown));
            string spaced = string.Join(" ", Enumerable.Range(0, hex.Length / 2).Select(i => hex.Substring(i * 2, 2)));
            return bytes.Length > shown ? spaced + " ..." : spaced;
        }
    }
}
