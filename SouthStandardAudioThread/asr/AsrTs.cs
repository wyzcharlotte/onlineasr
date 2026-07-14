using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace SouthStandardAudioThread.asr
{
    public class AsrTsConverter : JsonConverter<AsrTs>
    {
        public override AsrTs Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartArray)
                throw new JsonException("Expected start of array");

            var ts = new AsrTs();

            reader.Read();
            ts.Start = reader.GetInt32();

            reader.Read();
            ts.End = reader.GetInt32();

            reader.Read();

            return ts;
        }

        public override void Write(Utf8JsonWriter writer, AsrTs value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteNumber("start", value.Start);
            writer.WriteNumber("end", value.End);
            writer.WriteString("text", value.Text);
            writer.WriteEndObject();
        }
    }

    [JsonConverter(typeof(AsrTsConverter))]
    public class AsrTs
    {
        public int Start { get; set; }

        public int End { get; set; }

        public string? Text;
    }
}
