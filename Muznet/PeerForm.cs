using Music.V1;

namespace MuznetApp
{
    /// <summary>
    ///  One peer of the network: shares its songs, and lists the peers found on the LAN by mDNS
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
            // Muznet raises PeerAdded on a network thread: the list is filled on the UI thread
            Net.PeerAdded += peerId =>
            {
                if (!IsDisposed) BeginInvoke(() => lstPeers.Items.Add(peerId));
            };
            try
            {
                await Net.StartAsync(discoverLan: true);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Démarrage P2P impossible", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Called by Muznet when a peer questions us
        private Task<Response> OnRequestAsync(Request request)
        {
            SearchResponse found = new();
            if (request.BodyCase == Request.BodyOneofCase.SearchRequest)
            {
            }
            return Task.FromResult(new Response { SearchResponse = found });
        }

        // An empty query matches everything
        private static bool Matches(Song song, string query)
        {
            return song.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                || song.Artist.Contains(query, StringComparison.OrdinalIgnoreCase)
                || song.Album.Contains(query, StringComparison.OrdinalIgnoreCase);
        }

        private async void PeerForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            await Net.DisposeAsync();
        }
    }
}
