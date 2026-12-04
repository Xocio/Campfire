using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Campfire.Link.Room
{
    /// <summary>
    /// Connection from a joining player to the host's room service, reached through a local port forward.
    /// </summary>
    internal sealed class RoomClient : IDisposable
    {
        /// <summary>Time limit of the requests that carry mod lists and mod files.</summary>
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(64);

        /// <summary>Time limit of the small requests, such as the heartbeat and the player list.</summary>
        private static readonly TimeSpan QuickTimeout = TimeSpan.FromSeconds(10);

        private readonly TcpClient _client;
        private readonly NetworkStream _stream;
        private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
        private volatile bool _closed;

        private RoomClient(TcpClient client)
        {
            _client = client;
            _stream = client.GetStream();
        }

        /// <summary>Whether the connection is closed: disposed, or ended by a failed or expired request.</summary>
        public bool IsClosed => _closed;

        /// <summary>
        /// Connects and confirms that a room service answers. Returns <c>null</c> when nothing usable answers yet.
        /// </summary>
        public static async Task<RoomClient> TryConnectAsync(int localPort, CancellationToken cancellation)
        {
            var client = new TcpClient(AddressFamily.InterNetwork) { NoDelay = true };
            RoomClient room = null;
            try
            {
                var connect = client.ConnectAsync(IPAddress.Loopback, localPort);
                if (await Task.WhenAny(connect, Task.Delay(TimeSpan.FromSeconds(5), cancellation)).ConfigureAwait(false) != connect)
                    return null;
                await connect.ConfigureAwait(false);

                room = new RoomClient(client);
                var response = await room.SendAsync(RoomProtocol.Ping, RoomProtocol.Fingerprint, TimeSpan.FromSeconds(8), cancellation)
                    .ConfigureAwait(false);
                if (response.IsOk && response.Body.SequenceEqual(RoomProtocol.Fingerprint))
                {
                    var result = room;
                    room = null;
                    return result;
                }
                return null;
            }
            catch (Exception ex) when (IsConnectionError(ex))
            {
                return null;
            }
            finally
            {
                if (room != null)
                    room.Dispose();
                else if (!client.Connected)
                    client.Close();
            }
        }

        /// <summary>The host's game port.</summary>
        public async Task<int> GetServerPortAsync(CancellationToken cancellation)
        {
            var response = await SendAsync(RoomProtocol.ServerPort, null, QuickTimeout, cancellation).ConfigureAwait(false);
            if (!response.IsOk || response.Body.Length != 2)
                throw new InvalidDataException("The host has no game running (status " + response.Status + ").");
            return (response.Body[0] << 8) | response.Body[1];
        }

        /// <summary>Tells the host this player is still here.</summary>
        public async Task SendHeartbeatAsync(PlayerProfile self, CancellationToken cancellation)
        {
            string json = Json.Serialize(self.ToJson(includeKind: false));
            var response = await SendAsync(RoomProtocol.PlayerPing, Encoding.UTF8.GetBytes(json), QuickTimeout, cancellation)
                .ConfigureAwait(false);
            if (!response.IsOk)
            {
                string reply = Encoding.UTF8.GetString(response.Body);
                if (reply == RoomServer.RemovedReply || reply == RoomServer.BlockedReply)
                    throw new RoomRejectedException(reply == RoomServer.BlockedReply);
                if (reply == RoomServer.FullReply)
                    throw new RoomRejectedException(false, true);
                if (reply == RoomServer.NotAllowedReply)
                    throw new RoomRejectedException(false, notAllowed: true);
                throw new InvalidDataException("Heartbeat rejected: " + reply);
            }
        }

        /// <summary>Everyone in the room as the host sees it.</summary>
        public async Task<IReadOnlyList<PlayerProfile>> GetPlayersAsync(CancellationToken cancellation)
        {
            var response = await SendAsync(RoomProtocol.PlayerList, null, QuickTimeout, cancellation).ConfigureAwait(false);
            if (!response.IsOk)
                throw new InvalidDataException("Player list rejected.");

            if (!(Json.TryParse(Encoding.UTF8.GetString(response.Body)) is object[] items))
                throw new InvalidDataException("Player list is not an array.");
            return items.Select(item => PlayerProfile.FromJson(item, null)).Where(p => p != null).ToList();
        }

        /// <summary>The request kinds the host's room service answers.</summary>
        public async Task<IReadOnlyList<string>> GetProtocolsAsync(CancellationToken cancellation)
        {
            var response = await SendAsync(RoomProtocol.Protocols, null, QuickTimeout, cancellation).ConfigureAwait(false);
            if (!response.IsOk)
                return Array.Empty<string>();
            return Encoding.UTF8.GetString(response.Body).Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>
        /// The host's mods. The list is <c>null</c> while the host is still reading them, and also when the host has
        /// turned mod sync off, which <c>Off</c> tells.
        /// </summary>
        public async Task<(Mods.ModList List, bool Off)> GetModListAsync(CancellationToken cancellation)
        {
            var response = await SendAsync(RoomProtocol.ModList, null, RequestTimeout, cancellation).ConfigureAwait(false);
            if (!response.IsOk)
            {
                string reply = Encoding.UTF8.GetString(response.Body);
                if (reply == RoomServer.ModsPendingReply || reply == RoomServer.ModsOffReply)
                    return (null, reply == RoomServer.ModsOffReply);
                throw new InvalidDataException("Mod list rejected.");
            }
            return (Mods.ModList.FromJson(Json.TryParse(Encoding.UTF8.GetString(response.Body)))
                    ?? throw new InvalidDataException("Mod list is not an object."), false);
        }

        /// <summary>The room's name, announcement and player limit.</summary>
        public async Task<RoomInfo> GetRoomInfoAsync(CancellationToken cancellation)
        {
            var response = await SendAsync(RoomProtocol.Room, null, QuickTimeout, cancellation).ConfigureAwait(false);
            if (!response.IsOk)
                throw new InvalidDataException("Room request rejected.");
            return RoomInfo.FromJson(Json.TryParse(Encoding.UTF8.GetString(response.Body)))
                   ?? throw new InvalidDataException("Room answer is not an object.");
        }

        /// <summary>The host's voice chat, or <c>null</c> while the host has it off.</summary>
        public async Task<Mods.VoiceOffer> GetVoiceAsync(CancellationToken cancellation)
        {
            var response = await SendAsync(RoomProtocol.Voice, null, QuickTimeout, cancellation).ConfigureAwait(false);
            if (!response.IsOk)
            {
                if (Encoding.UTF8.GetString(response.Body) == RoomServer.VoiceOffReply)
                    return null;
                throw new InvalidDataException("Voice request rejected.");
            }
            return Mods.VoiceOffer.FromJson(Json.TryParse(Encoding.UTF8.GetString(response.Body)))
                   ?? throw new InvalidDataException("Voice answer is not an object.");
        }

        /// <summary>A piece of the host's jar <paramref name="sha1"/> from <paramref name="offset"/>; empty past its end.</summary>
        public async Task<byte[]> GetModChunkAsync(string sha1, long offset, CancellationToken cancellation)
        {
            var body = new byte[48];
            Encoding.ASCII.GetBytes(sha1, 0, 40, body, 0);
            for (int i = 0; i < 8; i++)
                body[47 - i] = (byte)(offset >> (8 * i));
            var response = await SendAsync(RoomProtocol.ModFile, body, RequestTimeout, cancellation).ConfigureAwait(false);
            if (!response.IsOk)
                throw new InvalidDataException("The host did not hand out the file.");
            return response.Body;
        }

        public void Dispose()
        {
            _closed = true;
            _client.Close();
        }

        /// <summary>Whether <paramref name="ex"/> means the connection failed rather than a programming error.</summary>
        public static bool IsConnectionError(Exception ex)
        {
            return ex is IOException || ex is SocketException || ex is ObjectDisposedException || ex is InvalidDataException
                   || ex is TimeoutException || ex is ArgumentException || ex is InvalidOperationException;
        }

        private async Task<RoomFraming.Response> SendAsync(string kind, byte[] body, TimeSpan timeout, CancellationToken cancellation)
        {
            await _lock.WaitAsync(cancellation).ConfigureAwait(false);
            try
            {
                if (_closed)
                    throw new ObjectDisposedException(nameof(RoomClient));
                // Closing the socket ends a stuck request.
                using (var expiry = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
                using (expiry.Token.Register(_client.Close))
                {
                    expiry.CancelAfter(timeout);
                    try
                    {
                        await RoomFraming.WriteRequestAsync(_stream, kind, body, expiry.Token).ConfigureAwait(false);
                        return await RoomFraming.ReadResponseAsync(_stream, expiry.Token).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (expiry.IsCancellationRequested && !cancellation.IsCancellationRequested)
                    {
                        throw new TimeoutException("The host did not answer " + kind + ".", ex);
                    }
                }
            }
            catch (Exception)
            {
                // A request that does not finish closes the connection.
                _closed = true;
                _client.Close();
                throw;
            }
            finally
            {
                _lock.Release();
            }
        }
    }
}

namespace Campfire.Link.Room
{
    /// <summary>The host took this player out of the room, blocked them, or the room is full.</summary>
    internal sealed class RoomRejectedException : Exception
    {
        public RoomRejectedException(bool blocked, bool full = false, bool notAllowed = false)
            : base(full ? "The room is full." : notAllowed ? "The room only takes allowed players."
                : blocked ? "The host blocked this player." : "The host removed this player from the room.")
        {
            Blocked = blocked;
            Full = full;
            NotAllowed = notAllowed;
        }

        public bool Blocked { get; }

        public bool Full { get; }

        /// <summary>The room only takes the players on the host's allowlist.</summary>
        public bool NotAllowed { get; }
    }
}
