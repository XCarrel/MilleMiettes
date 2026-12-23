using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;
using MilleMiettes.Security;
using MQTTnet;
using MQTTnet.Client;
using SkiaSharp;
using MuznetApp;

namespace MilleMiettes
{
    public partial class Backoffice : Form
    {
        // %AppData%\MilleMiettes\COM-7777.json
        private static readonly string DataFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MilleMiettes",
            "COM-7777.json");

        // %AppData%\MilleMiettes\time.json
        private static readonly string TimeFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MilleMiettes",
            "time.json");

        // %AppData%\MilleMiettes\COM-7777.pem : our private key. Never in git nor on the broker
        private static readonly string PrivateKeyFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MilleMiettes",
            "COM-7777.pem");

        // %AppData%\MilleMiettes\pubkeys : the public keys of the network of trust, one <Id>.pub.pem per actor
        private static readonly string PubKeysFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MilleMiettes",
            "pubkeys");

        // Copied next to the executable at build time
        private static readonly JsonSchema EnvelopeSchema = JsonSchema.FromFile(
            Path.Combine(AppContext.BaseDirectory, "contracts", "envelope.schema.json"));

        private static readonly JsonSchema BusinessSchema = LoadBusinessSchema();

        // Brokers offered in the dropdown, the first one is used at startup
        private static readonly string[] MqttBrokers = { "mqtt.blue.section-inf.ch", "localhost" };
        private const string MqttUsername = "ict";
        private const string MqttPassword = "321";
        private const string TimeTopic = "umddcmid3b/time";
        private const string LogTopic = "umddcmid3b/log";
        private const string CoopTopic = "umddcmid3b/coop";
        private const string CoopNode = "serv-coop";
        private const string BankTopic = "umddcmid3b/bank";
        private const string BankNode = "SERV-bank";

        private readonly MqttFactory mqttFactory = new MqttFactory();
        private readonly IMqttClient mqttClient;

        // The model displayed by the form, kept so it can be saved later
        private readonly Business me;

        // Signs everything we send
        private readonly RSA privateKey;

        // Public keys of the trusted actors, to verify everything we receive
        private readonly PublicKeys publicKeys = new PublicKeys(PubKeysFolder);

        // Commands sent to the cooperative and not answered yet, by envelope id: an answer is only accepted if its ref is here
        private readonly ConcurrentDictionary<Guid, string> pendingRequests = new ConcurrentDictionary<Guid, string>();

        // Deliveries waiting for the cooperative's answer, by envelope id: completed by HandleReply to stop the resends
        private readonly ConcurrentDictionary<Guid, TaskCompletionSource> pendingDeliveries = new ConcurrentDictionary<Guid, TaskCompletionSource>();

        // Exponential backoff of a delivery: wait before each resend, the last one before giving up (1+2+4+8 = 15 s)
        private static readonly int[] DeliveryRetryDelays = { 1, 2, 4, 8 };

        // Open/closed status last displayed, null until the first time is shown
        private bool? wasOpen;

        // Set once the "closed" status has been sent on exit, so that the second Close() really closes
        private bool closingAnnounced;

        // Broker we work with, chosen in comboBoxBroker
        private string mqttBroker = MqttBrokers[0];

        public Backoffice()
        {
            InitializeComponent();

            // First run: seed %AppData% with the copy shipped next to the executable
            string shippedFile = Path.Combine(AppContext.BaseDirectory, "COM-7777.json");
            if (!File.Exists(DataFile))
            {
                SaveBusiness(LoadBusiness(shippedFile));
            }

            me = LoadBusiness(DataFile);

            // Data file written before opening hours existed: take the default ones from the shipped copy
            if (me.OpeningHours == null)
            {
                me.OpeningHours = LoadBusiness(shippedFile).OpeningHours ?? new List<OpeningDay>();
                SaveBusiness(me);
            }

            // The bp must announce the public key matching our private key
            privateKey = LoadPrivateKey();
            string publicKey = privateKey.ExportSubjectPublicKeyInfoPem();
            if (me.PublicKey != publicKey)
            {
                me.PublicKey = publicKey;
                SaveBusiness(me);
            }
            Render(me);

            UMDDTime time = JsonSerializer.Deserialize<UMDDTime>(File.ReadAllText(TimeFile))!;
            ShowTime(time.LocalTime);

            // Subscribed after Render so that displaying the initial price does not trigger a save
            numericUpDownSpecialPrice.ValueChanged += numericUpDownSpecialPrice_ValueChanged;

            // Filled before subscribing so that the initial selection does not trigger a switch
            comboBoxBroker.Items.AddRange(MqttBrokers);
            comboBoxBroker.SelectedItem = mqttBroker;
            comboBoxBroker.SelectedIndexChanged += comboBoxBroker_SelectedIndexChanged;

            mqttClient = mqttFactory.CreateMqttClient();
            mqttClient.ApplicationMessageReceivedAsync += OnMqttMessageReceived;
            Load += Backoffice_Load;
            FormClosing += Backoffice_FormClosing;
        }

        private async void Backoffice_Load(object? sender, EventArgs e)
        {
            await ConnectToBroker();
            WarnAboutPublicKeys();
        }

        /// <summary>
        ///  Leaves the current broker (announcing that we close) and starts again on the one chosen.
        /// </summary>
        private async void comboBoxBroker_SelectedIndexChanged(object? sender, EventArgs e)
        {
            string chosen = (string)comboBoxBroker.SelectedItem!;
            if (chosen == mqttBroker) return;

            comboBoxBroker.Enabled = false;
            if (mqttClient.IsConnected)
            {
                await SetStatus(false);
                try
                {
                    await mqttClient.DisconnectAsync();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Déconnexion de {mqttBroker} impossible : {ex.Message}");
                }
            }

            // Answers from the old broker will never come
            pendingRequests.Clear();
            lblBankAccountBalance.Text = "-";

            mqttBroker = chosen;
            Text = $"{me.Name} - {mqttBroker}";
            await ConnectToBroker();
            comboBoxBroker.Enabled = true;
        }

        /// <summary>
        ///  Connects to the current broker, subscribes to our topics and announces ourselves to the cooperative and the bank.
        /// </summary>
        private async Task ConnectToBroker()
        {
            MqttClientOptions options = new MqttClientOptionsBuilder()
                .WithTcpServer(mqttBroker)
                .WithCredentials(MqttUsername, MqttPassword)
                .Build();
            try
            {
                await mqttClient.ConnectAsync(options, CancellationToken.None);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Connexion à {mqttBroker} impossible : {ex.Message}",
                    "Broker MQTT", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MqttClientSubscribeOptions subscribeOptions = mqttFactory.CreateSubscribeOptionsBuilder()
                .WithTopicFilter(f => f.WithTopic(TimeTopic))
                .WithTopicFilter(f => f.WithTopic(CoopTopic))
                .WithTopicFilter(f => f.WithTopic(BankTopic))
                .Build();
            await mqttClient.SubscribeAsync(subscribeOptions, CancellationToken.None);

            await Register();
            await SetStatus(true);
            await GetBalance();
        }

        /// <summary>
        ///  Warns when the network of trust is not usable: without SERV-coop's and SERV-time's keys nothing received
        ///  is processed (nor SERV-bank's answers without its key), and without our own key (the right one) nobody
        ///  processes what we send.
        /// </summary>
        private void WarnAboutPublicKeys()
        {
            List<string> problems = new List<string>();
            foreach (string node in new[] { "SERV-coop", "SERV-time", BankNode })
            {
                if (!publicKeys.TryGetKey(node, out _))
                {
                    problems.Add($"- {PublicKeys.FileName(node)} manque : ses messages ne seront pas traités.");
                }
            }

            if (!publicKeys.TryGetKey(me.ID, out string ourKey))
            {
                problems.Add($"- {PublicKeys.FileName(me.ID)} manque : personne ne traitera nos messages.");
            }
            else if (!SamePublicKey(ourKey, me.PublicKey))
            {
                problems.Add($"- {PublicKeys.FileName(me.ID)} ne correspond pas à notre clé privée ({PrivateKeyFile}) : nos messages seront rejetés.");
            }

            if (problems.Count == 0) return;
            MessageBox.Show(
                $"Dossier des clés publiques : {PubKeysFolder}{Environment.NewLine}{Environment.NewLine}{string.Join(Environment.NewLine, problems)}",
                "Signature des messages", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // Compares the keys themselves, not the PEM text (line endings, trailing newline)
        private static bool SamePublicKey(string pemA, string pemB)
        {
            try
            {
                using RSA a = RSA.Create();
                using RSA b = RSA.Create();
                a.ImportFromPem(pemA);
                b.ImportFromPem(pemB);
                return a.ExportSubjectPublicKeyInfo().AsSpan().SequenceEqual(b.ExportSubjectPublicKeyInfo());
            }
            catch (Exception ex) when (ex is ArgumentException or CryptographicException)
            {
                return false;
            }
        }

        /// <summary>
        ///  Announces to the cooperative that we close before letting the form close.
        /// </summary>
        private async void Backoffice_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (closingAnnounced || !mqttClient.IsConnected) return;

            // The announcement is asynchronous: cancel this closing, send it, then close for good
            e.Cancel = true;
            closingAnnounced = true;
            await SetStatus(false);
            try
            {
                await mqttClient.DisconnectAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Déconnexion du broker impossible : {ex.Message}");
            }
            Close();
        }

        /// <summary>
        ///  Announces the shop to the cooperative by sending it our bp (see contracts\bp.schema.json).
        /// </summary>
        private Task Register()
        {
            return SendCommand("register", new { bp = me });
        }

        /// <summary>
        ///  Tells the cooperative whether the shop is open or closed.
        /// </summary>
        private Task SetStatus(bool open)
        {
            return SendCommand("setStatus", new { status = open ? "open" : "closed" });
        }

        /// <summary>
        ///  Asks the bank for our account balance. The answer is displayed by HandleReply.
        /// </summary>
        private Task GetBalance()
        {
            return SendCommand(BankTopic, BankNode, "getBalance", null);
        }

        /// <summary>
        ///  Delivers pieces of our specialty to the cooperative's stock. The answer is displayed by HandleReply.
        ///  Without an answer the same request (same envelope id) is sent again after 1, 2 and 4 seconds,
        ///  and the delivery is abandoned 15 seconds after the first send.
        /// </summary>
        /// <returns>True if the cooperative answered (accepted or refused), false if the delivery was abandoned</returns>
        private async Task<bool> Deliver(int quantity)
        {
            Guid id = Guid.NewGuid();
            object args = new { specialty = me.Special.ID, quantity };
            TaskCompletionSource answered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            pendingDeliveries[id] = answered;

            try
            {
                // Sent at 0, 1, 3 and 7 s; the last wait (8 s) is not followed by a resend but by the abandon, at 15 s
                foreach (int seconds in DeliveryRetryDelays)
                {
                    await SendCommand(CoopTopic, CoopNode, "delivery", args, id);

                    Task delay = Task.Delay(TimeSpan.FromSeconds(seconds));
                    if (await Task.WhenAny(answered.Task, delay) == answered.Task) return true;

                    Debug.WriteLine($"delivery {id} sans réponse après {seconds} s");
                }
                return false;
            }
            finally
            {
                // An answer arriving after the abandon is ignored
                pendingDeliveries.TryRemove(id, out _);
                pendingRequests.TryRemove(id, out _);
            }
        }

        /// <summary>
        ///  Sends a command to the cooperative and remembers it, so that its answer can be recognized.
        /// </summary>
        private Task SendCommand(string name, object args)
        {
            return SendCommand(CoopTopic, CoopNode, name, args);
        }

        /// <summary>
        ///  Sends a command to a node and remembers it, so that its answer can be recognized.
        /// </summary>
        /// <param name="id">Envelope id, given to send the same request again; a new one by default</param>
        private Task SendCommand(string topic, string node, string name, object? args, Guid? id = null)
        {
            Guid requestId = id ?? Guid.NewGuid();
            pendingRequests[requestId] = name;
            JsonElement? jsonArgs = args == null ? null : JsonSerializer.SerializeToElement(args);
            Command command = new Command(name, "pending", args: jsonArgs);
            return Publish(topic, node, "command", JsonSerializer.SerializeToElement(command), requestId);
        }

        private Task OnMqttMessageReceived(MqttApplicationMessageReceivedEventArgs e)
        {
            JsonObject? message = ParseValidEnvelope(e.ApplicationMessage.ConvertPayloadToString());
            if (message == null) return Task.CompletedTask; // not a valid v2 envelope (v1 included)

            Envelope envelope = message.Deserialize<Envelope>()!;

            // On the coop topic we also receive our own requests and the exchanges of the other BPs
            if (envelope.To != "*" && !string.Equals(envelope.To, me.ID, StringComparison.OrdinalIgnoreCase))
            {
                return Task.CompletedTask;
            }

            // Only actors whose key is in pubkeys are trusted
            if (!publicKeys.TryGetKey(envelope.From, out string publicKey) || !EnvelopeSigner.Verify(message, publicKey))
            {
                Debug.WriteLine($"Message {envelope.Id} de {envelope.From} ignoré : signature invérifiable");
                return Task.CompletedTask;
            }

            switch (envelope.Type)
            {
                case "time":
                    Time time = JsonSerializer.Deserialize<Time>(envelope.Payload)!;

                    // MQTTnet raises this event on a background thread: the labels must be updated on the UI thread
                    BeginInvoke(() => ShowTime(time.LocalTime));
                    break;
                case "command":
                    HandleReply(JsonSerializer.Deserialize<Command>(envelope.Payload)!);
                    break;
            }
            return Task.CompletedTask;
        }

        /// <summary>
        ///  Handles the answer of the cooperative or the bank to one of our commands. Called on the MQTT thread.
        /// </summary>
        private void HandleReply(Command reply)
        {
            if (reply.Ref == null || !pendingRequests.TryRemove(reply.Ref.Value, out string? request)) return;

            // A delivery that got its answer must not be sent again
            if (pendingDeliveries.TryRemove(reply.Ref.Value, out TaskCompletionSource? delivery))
            {
                delivery.TrySetResult();
            }

            if (reply.Status != "ok")
            {
                Debug.WriteLine($"{request} refusée : {reply.Message}");
                if (request == "getBalance")
                {
                    BeginInvoke(() => lblBankAccountBalance.Text = "indisponible");
                }
                else if (request == "delivery")
                {
                    BeginInvoke(() => MessageBox.Show(this, $"Livraison refusée : {reply.Message}",
                        "Livraison", MessageBoxButtons.OK, MessageBoxIcon.Warning));
                }
                return;
            }

            if (request == "getBalance")
            {
                // args = { "id": "COM-xxxx", "balance": 10000 }, balance in centimes
                if (reply.Args is JsonElement args
                    && args.ValueKind == JsonValueKind.Object
                    && args.TryGetProperty("balance", out JsonElement balance)
                    && balance.TryGetInt64(out long centimes))
                {
                    BeginInvoke(() => lblBankAccountBalance.Text = $"{centimes / 100m:N2} CHF");
                }
                else
                {
                    Debug.WriteLine("getBalanceReply sans solde lisible");
                }
            }
            else if (request == "delivery")
            {
                // args = { "specialty": "PROD-xxxx", "quantity": 12, "stock": 30 }
                string text = reply.Args is JsonElement args
                    && args.ValueKind == JsonValueKind.Object
                    && args.TryGetProperty("quantity", out JsonElement quantity)
                    && args.TryGetProperty("stock", out JsonElement stock)
                        ? $"{quantity} pièces livrées, la coopérative en a maintenant {stock} en stock."
                        : "Livraison acceptée.";
                BeginInvoke(() => MessageBox.Show(this, text, "Livraison", MessageBoxButtons.OK, MessageBoxIcon.Information));

                // The cooperative pays for what it receives: the balance has changed
                _ = GetBalance();
            }
        }

        /// <summary>
        ///  Parses a received message if it is a well-formed envelope (see contracts\envelope.schema.json), null otherwise.
        /// </summary>
        private static JsonObject? ParseValidEnvelope(string payload)
        {
            JsonNode? message;
            try
            {
                message = JsonNode.Parse(payload);
            }
            catch (JsonException)
            {
                return null; // not even JSON
            }

            // In draft 2020-12, "format" (uuid, date-time) is only an annotation unless validation is required explicitly
            EvaluationOptions options = new EvaluationOptions { RequireFormatValidation = true };
            EvaluationResults results = EnvelopeSchema.Evaluate(message, options);
            return results.IsValid ? message as JsonObject : null;
        }

        /// <summary>
        ///  Displays the current time and whether the shop is open at that time.
        /// </summary>
        private void ShowTime(DateTime time)
        {
            labelTime.Text = time.ToString("dd.MM.yyyy HH:mm:ss");

            bool open = IsOpen(time);
            if (open)
            {
                labelOpenStatus.Text = "Nous sommes ouverts";
                labelOpenStatus.BackColor = Color.Green;
            }
            else
            {
                labelOpenStatus.Text = "Nous sommes fermés";
                labelOpenStatus.BackColor = Color.DarkOrange;
            }

            // Only a change is logged: the status known at startup is not an opening or a closing
            if (wasOpen.HasValue && wasOpen.Value != open)
            {
                string text = $"{me.Name} {(open ? "ouvre" : "ferme")} ({time:dd.MM.yyyy HH:mm})";
                _ = PublishLog(new Log("info", text));
                _ = SetStatus(open);
            }
            wasOpen = open;
        }

        /// <summary>
        ///  Wraps a log in an envelope and publishes it on the log topic. Dropped if the broker is not connected.
        /// </summary>
        private Task PublishLog(Log log)
        {
            return Publish(LogTopic, "*", "log", JsonSerializer.SerializeToElement(log));
        }

        /// <summary>
        ///  Wraps a payload in a v2 envelope sent by us, signs it and publishes it. Dropped if the broker is not connected.
        /// </summary>
        private async Task Publish(string topic, string to, string type, JsonElement payload, Guid? id = null)
        {
            if (!mqttClient.IsConnected) return;

            Envelope envelope = new Envelope(
                2,
                id ?? Guid.NewGuid(),
                me.ID,
                to,
                DateTimeOffset.UtcNow,
                type,
                payload);

            // Signed last, on the JSON object: nothing may change in the envelope afterwards
            JsonObject signed = JsonSerializer.SerializeToNode(envelope)!.AsObject();
            EnvelopeSigner.Sign(signed, privateKey);

            MqttApplicationMessage message = new MqttApplicationMessageBuilder()
                .WithTopic(topic)
                .WithPayload(signed.ToJsonString())
                .Build();

            try
            {
                await mqttClient.PublishAsync(message, CancellationToken.None);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Message {type} non envoyé sur {topic} : {ex.Message}");
            }
        }

        private bool IsOpen(DateTime time)
        {
            OpeningDay? day = me.OpeningHours!.FirstOrDefault(d => d.Day == time.DayOfWeek);
            if (day == null) return false;

            TimeOnly now = TimeOnly.FromDateTime(time);
            return day.Slots.Any(s =>
                now >= TimeOnly.ParseExact(s.Open, "HH:mm", CultureInfo.InvariantCulture) &&
                now < TimeOnly.ParseExact(s.Close, "HH:mm", CultureInfo.InvariantCulture));
        }

        private void numericUpDownSpecialPrice_ValueChanged(object? sender, EventArgs e)
        {
            // The form shows francs, the model stores centimes
            me.Special.Price = (int)Math.Round(numericUpDownSpecialPrice.Value * 100);
            SaveBusiness(me);
        }

        private async void buttonDeliver_Click(object? sender, EventArgs e)
        {
            if (!mqttClient.IsConnected)
            {
                MessageBox.Show(this, $"Pas connecté à {mqttBroker} : livraison impossible.",
                    "Livraison", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            // One delivery at a time: the button stays disabled while the cooperative has not answered
            buttonDeliver.Enabled = false;
            int quantity = (int)numericUpDownDeliveryQuantity.Value;
            bool answered = await Deliver(quantity);
            buttonDeliver.Enabled = true;

            if (!answered)
            {
                MessageBox.Show(this, $"La coopérative n'a pas répondu en 15 secondes : livraison de {quantity} pièces abandonnée.",
                    "Livraison", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void buttonOpeningHours_Click(object sender, EventArgs e)
        {
            using OpeningHoursForm form = new OpeningHoursForm(me.OpeningHours!);
            if (form.ShowDialog(this) != DialogResult.OK) return;

            me.OpeningHours = form.OpeningHours;
            SaveBusiness(me); // the open/closed status follows the new hours at the next time received
        }

        /// <summary>
        ///  Reads our private key. It is never created here: it must match our public key in pubkeys.
        /// </summary>
        /// <exception cref="InvalidDataException">The file is missing or does not contain a readable PEM private key</exception>
        private static RSA LoadPrivateKey()
        {
            if (!File.Exists(PrivateKeyFile))
            {
                throw new InvalidDataException($"Clé privée introuvable : {PrivateKeyFile}");
            }
            string pem = File.ReadAllText(PrivateKeyFile);

            // A public key imports without error but cannot sign: Windows then fails with obscure messages
            // ("Unknown error (0xc100000d)", "La clé n'existe pas"), so refuse it here with a clear one
            if (!pem.Contains("PRIVATE KEY-----"))
            {
                throw new InvalidDataException($"{PrivateKeyFile} ne contient pas de clé privée (une clé publique ne peut pas signer).");
            }

            RSA key = RSA.Create();
            try
            {
                key.ImportFromPem(pem);
            }
            catch (Exception ex) when (ex is ArgumentException or CryptographicException)
            {
                key.Dispose();
                throw new InvalidDataException($"{PrivateKeyFile} ne contient pas une clé privée RSA PEM lisible : {ex.Message}", ex);
            }
            return key;
        }

        private static JsonSchema LoadBusinessSchema()
        {
            string dir = Path.Combine(AppContext.BaseDirectory, "contracts");

            // bp.schema.json points to these through "$ref": the registry must know them before evaluation
            SchemaRegistry.Global.Register(JsonSchema.FromFile(Path.Combine(dir, "image.schema.json")));
            SchemaRegistry.Global.Register(JsonSchema.FromFile(Path.Combine(dir, "specialty.schema.json")));
            return JsonSchema.FromFile(Path.Combine(dir, "bp.schema.json"));
        }

        /// <summary>
        ///  Reads a business file, which must comply with contracts\bp.schema.json.
        /// </summary>
        /// <exception cref="InvalidDataException">The file is not valid JSON or does not comply with the schema</exception>
        private static Business LoadBusiness(string path)
        {
            string json = File.ReadAllText(path);

            JsonNode? node;
            try
            {
                node = JsonNode.Parse(json);
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException($"{path} n'est pas un JSON valide : {ex.Message}", ex);
            }

            EvaluationOptions options = new EvaluationOptions { OutputFormat = OutputFormat.List };
            EvaluationResults results = BusinessSchema.Evaluate(node, options);
            if (!results.IsValid)
            {
                IEnumerable<string> errors = results.Details
                    .Prepend(results)
                    .Where(d => d.HasErrors)
                    .SelectMany(d => d.Errors!.Values.Select(msg => $"{d.InstanceLocation} : {msg}"));
                throw new InvalidDataException(
                    $"{path} n'est pas conforme à bp.schema.json :{Environment.NewLine}{string.Join(Environment.NewLine, errors)}");
            }

            return node.Deserialize<Business>()!;
        }

        private static void SaveBusiness(Business business)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DataFile)!);
            JsonSerializerOptions options = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(DataFile, JsonSerializer.Serialize(business, options));
        }

        private void Render(Business business)
        {
            Text = $"{business.Name} - {mqttBroker}";
            pictureBoxLogo.Image = LoadImage(business.Logo);
            labelBusinessName.Text = business.Name;
            labelBusinessId.Text = business.ID;

            Special special = business.Special;
            pictureBoxSpecial.Image = LoadImage(special.Picture);
            labelSpecialName.Text = special.Name;
            labelSpecialId.Text = special.ID;
            numericUpDownSpecialPrice.Value = special.Price / 100m;
        }

        /// <summary>
        ///  Decodes a base64 data URI. SkiaSharp is needed because GDI+ cannot read WebP (the logo format).
        /// </summary>
        private static Image LoadImage(string dataUri)
        {
            byte[] bytes = Convert.FromBase64String(dataUri[(dataUri.IndexOf(',') + 1)..]);
            using SKBitmap bitmap = SKBitmap.Decode(bytes);
            using SKData png = bitmap.Encode(SKEncodedImageFormat.Png, 100);

            // GDI+ keeps reading from the stream as long as the image lives: it must stay open.
            return Image.FromStream(new MemoryStream(png.ToArray()));
        }

        private void cmdMusic_Click(object sender, EventArgs e)
        {
            MuznetApp.PeerForm peerForm = new MuznetApp.PeerForm(me.Name);
            peerForm.Show();
        }
    }
}
