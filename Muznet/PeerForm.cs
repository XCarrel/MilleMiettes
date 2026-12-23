using System.Diagnostics;
using Music.V1;

namespace MuznetApp
{
    /// <summary>
    ///  One peer of the network: lists the peers found on the LAN by mDNS, and what they answer to a search
    /// </summary>
    public partial class PeerForm : Form
    {
        public Muznet Net { get; }

        public PeerForm(string name)
        {
            InitializeComponent();
            Net = new Muznet(OnRequestAsync, IdentityFile(name));
            Text = $"{name} - {Net.LocalPeerId}";
        }

        // One key per user name, so that two users of the same machine are two different peers
        private static string IdentityFile(string name)
        {
            string safeName = string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MilleMiettes", $"muznet-{safeName}.key");
        }

        private async void PeerForm_Shown(object sender, EventArgs e)
        {
            // Muznet raises its events on a network thread: the list is filled on the UI thread
            Net.PeerAdded += (peerId, endpoints) =>
            {
                if (!IsDisposed) BeginInvoke(() => OnPeerAdded(peerId, endpoints));
            };
            Net.ResponseReceived += (peerId, response) =>
            {
                if (!IsDisposed) BeginInvoke(() => OnResponseReceived(peerId, response));
            };
            Net.RequestFailed += (peerId, error) =>
            {
                if (!IsDisposed) BeginInvoke(() => OnRequestFailed(peerId, error));
            };
            try
            {
                await Net.StartAsync(discoverLan: true);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"P2P start failed, {ex.GetType().Name}: {ex.Message}");
            }
        }

        // Broadcasts an empty search (which matches everything): the answers come in OnResponseReceived
        private void btnRequest_Click(object sender, EventArgs e)
        {
            Net.SendSearchRequest("");
            lvPeers.Items.Clear();
        }

        // A new peer: shown at once, then asked for its songs
        private void OnPeerAdded(string peerId, string endpoints)
        {
            FindOrAddPeerRow(peerId).SubItems[1].Text = endpoints;
            Net.SendSearchRequest(peerId, "");
        }

        // Every answer to our requests, whichever request it answers
        private void OnResponseReceived(string peerId, Response response)
        {
            switch (response.BodyCase)
            {
                case Response.BodyOneofCase.SearchResponse:
                    ShowAnswer(FindOrAddPeerRow(peerId), response.SearchResponse);
                    break;
                default:
                    Debug.WriteLine($"{peerId}: unexpected response {response.BodyCase}");
                    break;
            }
        }

        // The peer stays listed, without its previous answer
        private void OnRequestFailed(string peerId, Exception error)
        {
            Debug.WriteLine($"{peerId}: no answer, {error.GetType().Name}: {error.Message}");
            ShowAnswer(FindOrAddPeerRow(peerId), null);
        }

        // One row per peer, found again by its full peer id (the row's key)
        private ListViewItem FindOrAddPeerRow(string peerId)
        {
            ListViewItem? row = lvPeers.Items[peerId];
            if (row is null)
            {
                row = new(peerId[^Math.Min(10, peerId.Length)..]) { Name = peerId };
                row.SubItems.Add(""); // IP, filled by OnPeerAdded
                row.SubItems.Add(""); // Name, number of songs and titles, filled by ShowAnswer
                row.SubItems.Add("");
                row.SubItems.Add("");
                lvPeers.Items.Add(row);
            }
            return row;
        }

        // A null answer empties the row
        private static void ShowAnswer(ListViewItem row, SearchResponse? answer)
        {
            row.SubItems[2].Text = answer?.Name ?? "";
            row.SubItems[3].Text = answer?.Songs.Count.ToString() ?? "";
            row.SubItems[4].Text = answer is null ? "" : string.Join(", ", answer.Songs.Select(song => song.Title));
        }

        // Called by Muznet when a peer questions us
        private Task<Response> OnRequestAsync(Request request)
        {
            Response response = new();
            if (request.BodyCase == Request.BodyOneofCase.SearchRequest)
            {
                // Hard-coded for now, whatever the query: our songs, and who we are
                SearchResponse found = new() { Name = "XCL" };
                found.Songs.Add(SampleSongs.Alice);
                response.SearchResponse = found;
            }
            return Task.FromResult(response);
        }

        private async void PeerForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            await Net.DisposeAsync();
        }
    }
}
