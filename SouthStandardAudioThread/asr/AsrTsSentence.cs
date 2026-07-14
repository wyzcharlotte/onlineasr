using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace SouthStandardAudioThread.asr
{
    public class AsrTsSentence
    {
        [JsonPropertyName("start")]
        public int Start { get; set; }

        [JsonPropertyName("end")]
        public int End { get; set; }

        [JsonPropertyName("punc")]
        public string? Punctuation { get; set; }

        [JsonPropertyName("spk")]
        public int? Spk { get; set; }

        private string? _text;
        [JsonPropertyName("text_seg")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? _jsonText
        {
            get => null;
            set => _text = value;
        }
        [JsonPropertyName("text")]
        public string? Text {
            get => _text;
            set => _text = value;
        }

        private List<AsrTs>? _tsList;
        [JsonPropertyName("ts_list")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<AsrTs>? _jsonTsList
        {
            get => null;
            set => _tsList = value;
        }
        [JsonPropertyName("node")]
        public List<AsrTs>? TsList {
            get => _tsList;
            set => _tsList = value;
        }
    }
}
