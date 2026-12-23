using Music.V1;

namespace MuznetApp
{
    /// <summary>
    ///  One peer of the network: its own songs ("Me") and the ones received from the other ("Him")
    /// </summary>
    public partial class PeerForm : Form
    {
        // A copy of lstMe's content: requests are answered on a network thread, which must not touch the controls
        private readonly List<Song> mySongs;

        public Muznet Net { get; }

        /// <summary>
        ///  The user wants his songs to reach the other peer
        /// </summary>
        public event EventHandler? SendClicked;

        public PeerForm(string name, IEnumerable<Song> songs)
        {
            InitializeComponent();
            Text = name;
            mySongs = songs.ToList();
            lstMe.Items.AddRange(mySongs.ToArray());
            Net = new Muznet(OnRequestAsync);
        }

        /// <summary>
        ///  Asks the peers for their songs, and shows them in "Him"
        /// </summary>
        public async Task FetchFromPeersAsync()
        {
            SearchResponse response = await Net.SendSearchQuery("");
            lstHim.Items.Clear();
            lstHim.Items.AddRange(response.Songs.ToArray());
        }

        // Called by Muznet when a peer questions us
        private Task<Response> OnRequestAsync(Request request)
        {
            SearchResponse found = new();
            if (request.BodyCase == Request.BodyOneofCase.SearchRequest)
            {
                found.Songs.Add(mySongs.Where(song => Matches(song, request.SearchRequest.Query)));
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

        private void btnSend_Click(object sender, EventArgs e)
        {
            SendClicked?.Invoke(this, EventArgs.Empty);
        }

        private void lstSongs_Format(object sender, ListControlConvertEventArgs e)
        {
            if (e.ListItem is Song song)
            {
                e.Value = $"{song.Artist} - {song.Title}";
            }
        }

        private async void PeerForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            await Net.DisposeAsync();
        }
    }
}
