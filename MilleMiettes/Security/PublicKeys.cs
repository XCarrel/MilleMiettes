using System.Text.RegularExpressions;

namespace MilleMiettes.Security
{
    /// <summary>
    ///  The network of trust: a local copy of the pubkeys folder of the UMDD repository, one PEM public key
    ///  per actor, named after its Id (COM-0112.pub.pem, SERV-coop.pub.pem). An actor without a file is not trusted.
    ///  Files are read at each lookup: an update of the folder (git pull) is taken into account without restarting.
    /// </summary>
    public partial class PublicKeys
    {
        public PublicKeys(string folder)
        {
            Folder = folder;
        }

        public string Folder { get; }

        /// <summary>
        ///  Name of the file holding the public key of a node, e.g. COM-0112.pub.pem
        /// </summary>
        public static string FileName(string node) => node + ".pub.pem";

        public bool TryGetKey(string node, out string publicKeyPem)
        {
            publicKeyPem = "";

            // The node name comes from a received message: it must not be able to point outside the folder
            if (!NodeName().IsMatch(node)) return false;

            string path = Path.Combine(Folder, FileName(node));
            if (!File.Exists(path)) return false;

            try
            {
                publicKeyPem = File.ReadAllText(path);
                return true;
            }
            catch (IOException)
            {
                return false; // e.g. being replaced by git at this very moment
            }
        }

        [GeneratedRegex("^[A-Za-z0-9-]+$")]
        private static partial Regex NodeName();
    }
}
