using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MilleMiettes.Security
{
    /// <summary>
    ///  Signs and verifies envelopes (see signature.md): RS256 over the envelope without "sig",
    ///  in canonical JSON (RFC 8785). Always works on the JSON object, never on the received text.
    /// </summary>
    public static class EnvelopeSigner
    {
        public const string SigField = "sig";

        /// <summary>
        ///  Adds (or replaces) the "sig" field of the envelope.
        /// </summary>
        public static void Sign(JsonObject envelope, RSA privateKey)
        {
            byte[] signature = privateKey.SignData(Canonicalize(envelope), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            envelope[SigField] = Convert.ToBase64String(signature);
        }

        /// <summary>
        ///  True if the envelope carries a "sig" made with the private key matching this PEM public key.
        ///  False for anything else: no sig, sig not base64, unreadable key, wrong signature.
        /// </summary>
        public static bool Verify(JsonObject envelope, string publicKeyPem)
        {
            if (envelope[SigField] is not JsonValue sigValue || !sigValue.TryGetValue(out string? sig)) return false;

            try
            {
                using RSA key = RSA.Create();
                key.ImportFromPem(publicKeyPem);
                return key.VerifyData(Canonicalize(envelope), Convert.FromBase64String(sig),
                    HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or CryptographicException)
            {
                return false;
            }
        }

        /// <summary>
        ///  The envelope without its "sig" field, as canonical JSON (RFC 8785) encoded in UTF-8.
        /// </summary>
        public static byte[] Canonicalize(JsonObject envelope)
        {
            // Going through JsonElement gives a uniform view of nodes built in code and nodes parsed from text
            JsonElement root = JsonSerializer.SerializeToElement(envelope);

            StringBuilder sb = new StringBuilder();
            sb.Append('{');
            bool first = true;
            foreach (JsonProperty property in SortedProperties(root))
            {
                if (property.Name == SigField) continue; // only the top-level sig is left out
                if (!first) sb.Append(',');
                first = false;
                WriteString(sb, property.Name);
                sb.Append(':');
                WriteValue(sb, property.Value);
            }
            sb.Append('}');
            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        private static void WriteValue(StringBuilder sb, JsonElement value)
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.Object:
                    sb.Append('{');
                    bool first = true;
                    foreach (JsonProperty property in SortedProperties(value))
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        WriteString(sb, property.Name);
                        sb.Append(':');
                        WriteValue(sb, property.Value);
                    }
                    sb.Append('}');
                    break;
                case JsonValueKind.Array:
                    sb.Append('[');
                    bool firstItem = true;
                    foreach (JsonElement item in value.EnumerateArray())
                    {
                        if (!firstItem) sb.Append(',');
                        firstItem = false;
                        WriteValue(sb, item);
                    }
                    sb.Append(']');
                    break;
                case JsonValueKind.String:
                    WriteString(sb, value.GetString()!);
                    break;
                case JsonValueKind.Number:
                    sb.Append(FormatNumber(value));
                    break;
                case JsonValueKind.True:
                    sb.Append("true");
                    break;
                case JsonValueKind.False:
                    sb.Append("false");
                    break;
                default:
                    sb.Append("null");
                    break;
            }
        }

        // RFC 8785 sorts on UTF-16 code units, which is exactly what an ordinal comparison does
        private static IEnumerable<JsonProperty> SortedProperties(JsonElement obj)
        {
            return obj.EnumerateObject().OrderBy(p => p.Name, StringComparer.Ordinal);
        }

        // Only " \ and control characters are escaped: accents and other characters stay as they are
        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                            sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else
                            sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        /// <summary>
        ///  Formats a number the way JavaScript does (Number.prototype.toString): 325, 1.5, 1e+21, 1e-7.
        /// </summary>
        private static string FormatNumber(JsonElement value)
        {
            if (value.TryGetInt64(out long integer)) return integer.ToString(CultureInfo.InvariantCulture);

            double d = value.GetDouble();
            if (d == 0) return "0"; // also turns -0 into 0

            // "R" gives the shortest digits that round-trip, as JavaScript does, but not JavaScript's layout:
            // extract the digits and the position of the decimal point (d = 0.digits × 10^point), then lay them out
            string r = Math.Abs(d).ToString("R", CultureInfo.InvariantCulture);
            int exponent = 0;
            int e = r.IndexOfAny(['E', 'e']);
            if (e >= 0)
            {
                exponent = int.Parse(r[(e + 1)..], CultureInfo.InvariantCulture);
                r = r[..e];
            }
            int dot = r.IndexOf('.');
            string digits = dot >= 0 ? r.Remove(dot, 1) : r;
            int point = (dot >= 0 ? dot : r.Length) + exponent;

            int leadingZeros = digits.Length - digits.TrimStart('0').Length;
            digits = digits.TrimStart('0').TrimEnd('0');
            point -= leadingZeros;

            int k = digits.Length;
            string sign = d < 0 ? "-" : "";
            if (k <= point && point <= 21) return sign + digits + new string('0', point - k);
            if (0 < point && point <= 21) return sign + digits[..point] + "." + digits[point..];
            if (-6 < point && point <= 0) return sign + "0." + new string('0', -point) + digits;

            int exp = point - 1;
            string mantissa = k == 1 ? digits : digits[0] + "." + digits[1..];
            return sign + mantissa + "e" + (exp < 0 ? "-" : "+") + Math.Abs(exp).ToString(CultureInfo.InvariantCulture);
        }
    }
}
