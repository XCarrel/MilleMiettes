namespace MuznetApp
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new TwoPeersContext());
        }
    }

    /// <summary>
    ///  Two peers in one process, linked by libp2p over QUIC on the loopback.
    ///  The application ends when both windows are closed.
    /// </summary>
    internal class TwoPeersContext : ApplicationContext
    {
        private readonly PeerForm alice = new("Alice", SampleSongs.Alice);
        private readonly PeerForm bob = new("Bob", SampleSongs.Bob);
        private int openForms = 2;

        public TwoPeersContext()
        {
            alice.Location = new Point(100, 100);
            bob.Location = new Point(100 + alice.Width + 20, 100);

            // The protocol is request/response: "Send" in one window makes the other one ask for the songs
            alice.SendClicked += async (_, _) => await bob.FetchFromPeersAsync();
            bob.SendClicked += async (_, _) => await alice.FetchFromPeersAsync();

            foreach (PeerForm form in new[] { alice, bob })
            {
                form.FormClosed += (_, _) =>
                {
                    if (--openForms == 0) ExitThread();
                };
                form.Show();
            }

            _ = ConnectAsync();
        }

        private async Task ConnectAsync()
        {
            try
            {
                // No mDNS: two instances in the same process would fight for its port
                await alice.Net.StartAsync(discoverLan: false);
                await bob.Net.StartAsync(discoverLan: false);
                // Alice learns about Bob when he connects
                await bob.Net.ConnectAsync(alice.Net.LoopbackAddress);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Connexion P2P impossible", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
