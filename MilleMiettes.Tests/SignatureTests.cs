using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MilleMiettes.Security;

namespace MilleMiettes.Tests
{
    [TestClass]
    public class SignatureTests
    {
        private static readonly string SamplesDir = Path.Combine(AppContext.BaseDirectory, "contracts", "samples");

        private static JsonObject LoadSample(string name)
        {
            return JsonNode.Parse(File.ReadAllText(Path.Combine(SamplesDir, name)))!.AsObject();
        }

        private static string Canonical(JsonObject envelope)
        {
            return Encoding.UTF8.GetString(EnvelopeSigner.Canonicalize(envelope));
        }

        [TestMethod]
        public void TimeV2Sample_IsVerifiedWithSampleKey()
        {
            string publicKey = File.ReadAllText(Path.Combine(SamplesDir, "sample-public.pem"));

            Assert.IsTrue(EnvelopeSigner.Verify(LoadSample("time-v2.json"), publicKey));
        }

        [TestMethod]
        public void TimeV2Sample_ModifiedAfterSigning_IsRejected()
        {
            string publicKey = File.ReadAllText(Path.Combine(SamplesDir, "sample-public.pem"));
            JsonObject sample = LoadSample("time-v2.json");
            sample["to"] = "COM-7777";

            Assert.IsFalse(EnvelopeSigner.Verify(sample, publicKey));
        }

        [TestMethod]
        public void Canonicalize_SortsKeysAtAllLevels_RemovesSpacesAndSig()
        {
            JsonObject envelope = JsonNode.Parse("""
                { "v": 2, "sig": "AAAA", "from": "COM-7777",
                  "payload": { "z": [ 3, { "b": true, "a": null } ], "a": "x" } }
                """)!.AsObject();

            Assert.AreEqual("""{"from":"COM-7777","payload":{"a":"x","z":[3,{"a":null,"b":true}]},"v":2}""", Canonical(envelope));
        }

        [TestMethod]
        public void Canonicalize_KeepsAccentsAndOnlyEscapesQuotesBackslashesAndControls()
        {
            JsonObject envelope = new JsonObject { ["text"] = "Éclair \"au\" \\ chocolat\n\u0001" };

            Assert.AreEqual("{\"text\":\"Éclair \\\"au\\\" \\\\ chocolat\\n\\u0001\"}", Canonical(envelope));
        }

        [TestMethod]
        public void Canonicalize_FormatsNumbersLikeJavaScript()
        {
            JsonObject envelope = JsonNode.Parse("""{ "a": 325, "b": 1.50, "c": 100.0, "d": 1e21, "e": 0.0000001, "f": 0.001, "g": -0.0 }""")!.AsObject();

            Assert.AreEqual("""{"a":325,"b":1.5,"c":100,"d":1e+21,"e":1e-7,"f":0.001,"g":0}""", Canonical(envelope));
        }

        [TestMethod]
        public void Canonicalize_DoesNotDependOnKeyOrderOrSpacing()
        {
            JsonObject a = JsonNode.Parse("""{"v":2,"id":"x","payload":{"timestamp":1}}""")!.AsObject();
            JsonObject b = JsonNode.Parse("""
                {
                  "payload" : { "timestamp" : 1 },
                  "id" : "x",
                  "v" : 2
                }
                """)!.AsObject();

            CollectionAssert.AreEqual(EnvelopeSigner.Canonicalize(a), EnvelopeSigner.Canonicalize(b));
        }

        [TestMethod]
        public void SignThenVerify_RoundTrips_AndFailsWithAnotherKey()
        {
            using RSA key = RSA.Create(2048);
            using RSA otherKey = RSA.Create(2048);
            JsonObject envelope = new JsonObject
            {
                ["v"] = 2,
                ["from"] = "COM-7777",
                ["payload"] = new JsonObject { ["status"] = "open" }
            };

            EnvelopeSigner.Sign(envelope, key);

            Assert.IsTrue(EnvelopeSigner.Verify(envelope, key.ExportSubjectPublicKeyInfoPem()));
            Assert.IsFalse(EnvelopeSigner.Verify(envelope, otherKey.ExportSubjectPublicKeyInfoPem()));

            // The signature survives a trip through the text sent on MQTT
            JsonObject received = JsonNode.Parse(envelope.ToJsonString())!.AsObject();
            Assert.IsTrue(EnvelopeSigner.Verify(received, key.ExportSubjectPublicKeyInfoPem()));
        }

        [TestMethod]
        public void Verify_WithoutSigOrWithGarbage_ReturnsFalse()
        {
            string publicKey = File.ReadAllText(Path.Combine(SamplesDir, "sample-public.pem"));
            JsonObject sample = LoadSample("time-v2.json");

            sample.Remove("sig");
            Assert.IsFalse(EnvelopeSigner.Verify(sample, publicKey));

            sample["sig"] = "not base64!";
            Assert.IsFalse(EnvelopeSigner.Verify(sample, publicKey));

            Assert.IsFalse(EnvelopeSigner.Verify(LoadSample("time-v2.json"), "not a key"));
        }
    }
}
