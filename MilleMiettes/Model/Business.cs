using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace MilleMiettes
{
    public class Business
    {
        public Business(string iD, string name, string logo, string publicKey, Special special)
        {
            ID = iD;
            Name = name;
            Logo = logo;
            PublicKey = publicKey;
            Special = special;
        }

        // Spelled "Id" in the JSON (see contracts\bp.schema.json)
        [JsonPropertyName("Id")]
        public string ID { get; private set; }
        public string Name { get; private set; }
        public string Logo { get; private set; }
        /// <summary>
        ///  PEM public key (SubjectPublicKeyInfo), the one matching our private key
        /// </summary>
        public string PublicKey { get; set; }
        public Special Special { get; private set; }
        /// <summary>
        ///  One entry per day of the week. Null when read from a data file written before opening hours existed.
        /// </summary>
        public List<OpeningDay>? OpeningHours { get; set; }
    }
}
