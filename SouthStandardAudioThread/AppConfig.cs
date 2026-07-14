using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace SouthStandardAudioThread
{
    public enum RecordingMode
    {
        Stereo = 0,
        Mono = 1
    }

    public class AppConfig
    {
        private static AppConfig _config;

        public static bool SaveConfig(string pathBase, AppConfig config)
        {
            try
            {
                string json = JsonSerializer.Serialize(config);
                File.WriteAllText(pathBase+"/config.json", json);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static AppConfig LoadConfig(string pathBase)
        {
            try
            {
                string json = File.ReadAllText(pathBase + "/config.json");
                AppConfig config = JsonSerializer.Deserialize<AppConfig>(json);

                if (config.DeviceLeft == null) config.DeviceLeft = String.Empty;
                if (config.DeviceRight == null) config.DeviceRight = String.Empty;
                if (config.SavePath == null) config.SavePath = String.Empty;
                if (config.AsrServerHost == null) config.AsrServerHost = String.Empty;
                if (config.AsrServerPort == null) config.AsrServerPort = String.Empty;
                if (config.AsrLeftRole == null) config.AsrLeftRole = String.Empty;
                if (config.AsrRightRole == null) config.AsrRightRole = String.Empty;

                return config;
            }
            catch
            {
                return new AppConfig
                {
                    DeviceLeft = String.Empty,
                    DeviceRight = String.Empty,
                    SavePath = pathBase,
                    AsrServerHost = String.Empty,
                    AsrServerPort = String.Empty,
                    AsrMode = RecordingMode.Stereo,
                    AsrLeftRole = String.Empty,
                    AsrRightRole = String.Empty,
                };
            }
        }

        public string DeviceLeft { get; set; }

        public string DeviceRight { get; set; }

        public string SavePath { get; set; }

        public string AsrServerHost { get; set; }

        public string AsrServerPort { get; set; }

        [JsonPropertyName("AsrModeMono")]
        public bool _legacyAsrModeMono { set { if (value) AsrMode = RecordingMode.Mono; } }

        public RecordingMode AsrMode { get; set; }
        public string AsrLeftRole { get; set; }

        public string AsrRightRole { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }
}
