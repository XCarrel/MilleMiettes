using Music.V1;

namespace MuznetApp
{
    /// <summary>
    ///  Fake libraries, so that each window has something to share
    /// </summary>
    internal static class SampleSongs
    {
        public static Song[] Alice =>
        [
            Make("Daft Punk", "Discovery", "One More Time", 320),
            Make("Daft Punk", "Discovery", "Digital Love", 301),
            Make("Stromae", "Racine carrée", "Formidable", 213),
        ];

        public static Song[] Bob =>
        [
            Make("Radiohead", "OK Computer", "Karma Police", 264),
            Make("Björk", "Homogenic", "Jóga", 305),
            Make("Air", "Moon Safari", "La femme d'argent", 428),
        ];

        private static Song Make(string artist, string album, string title, ulong seconds)
        {
            string fileName = $"{artist} - {title}.mp3";
            return new Song
            {
                Hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(fileName))),
                Title = title,
                Artist = artist,
                Album = album,
                LengthSecs = seconds,
                FileName = fileName,
                SizeBytes = seconds * 16_000, // ~128 kbit/s
            };
        }
    }
}
