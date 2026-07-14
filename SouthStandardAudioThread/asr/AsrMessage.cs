using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SouthStandardAudioThread.asr
{
    public class AsrMessage
    {
        public static readonly string MODE_ONLINE = "online";
        public static readonly string MODE_OFFLINE = "offline";
        public static readonly string MODE_OFFLINE_2_PASS = "2pass-offline";
        public static readonly string MODE_FILE_OFFLINE = "file-offline";

        public static AsrMessage? ResolveFromJson(string channel, string json)
        {
            try
            {
                //JsonDocument jsonDoc = JsonDocument.Parse(json);
                //JsonElement root = jsonDoc.RootElement;

                var msg = JsonSerializer.Deserialize<AsrMessage>(json);
                msg.Channel = channel;

                if(msg.SentenceList != null)
                {
                    foreach (var sentence in msg.SentenceList)
                    {
                        var arrNode = sentence.Text.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        var cnt = Math.Min(arrNode.Length, sentence.TsList==null ? 0 : sentence.TsList.Count);
                        for (int i = 0; i<cnt; i++)
                        {
                            sentence.TsList[i].Text = arrNode[i];
                        }

                        sentence.Text = sentence.Text.Replace(" ", "");
                    }
                }

                return msg;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ AsrMessage Error ] {ex.Message}");
                return null;
            }
        }

        [JsonPropertyName("channel")]
        public string? Channel { get; set; }

        [JsonPropertyName("role")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Role { get; set; }

        private string? _mode;
        [JsonPropertyName("mode")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? _jsonMode
        {
            get => null;
            set => _mode = value;
        }
        [JsonIgnore]
        public string? Mode {
            get => _mode;
            set => _mode = value;
        }

        private bool _isFinal;
        [JsonPropertyName("is_final")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool _jsonIsFinal
        {
            get => false;
            set => _isFinal = value;
        }
        [JsonIgnore]
        public bool IsFinal {
            get => _isFinal;
            set => _isFinal = value;
        }


        [JsonPropertyName("spk")]
        public int? Spk { get; set; }

        [JsonIgnore]
        public int? EffectiveSpk => Spk ?? SentenceList?.FirstOrDefault(s => s.Spk.HasValue)?.Spk;

        [JsonPropertyName("text")]
        public string? Text { get; set; }

        [JsonIgnore]
        public string? TsList { get; set; }
        [JsonPropertyName("timestamp")]
        [JsonInclude]
        private string? _tsList { set => TsList = value; }

        private List<AsrTsSentence>? _sentenceList;
        [JsonPropertyName("sentence")]
        public List<AsrTsSentence>? SentenceList
        {
            get => _sentenceList;
            set => _sentenceList = value;
        }

        [JsonPropertyName("stamp_sents")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<AsrTsSentence>? _jsonSentenceList {
            get => null;
            set => _sentenceList = value;
        }

        public AsrMessage()
        {
        }

        public bool IsOffline()
        {
            return (this.Mode == MODE_OFFLINE_2_PASS || this.Mode == MODE_OFFLINE || this.Mode == MODE_FILE_OFFLINE);
        }

        public bool IsTimestamp()
        {
            return (this.SentenceList != null);
        }

        public string ToJson()
        {
            return JsonSerializer.Serialize(this, new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
                WriteIndented = true,
            });
        }
    }
}
