using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NAudio.CoreAudioApi;

namespace SouthStandardAudioThread.volume
{
    internal class AudioVolumeMonitor
    {
        private static AudioVolumeMonitor? _instance;

        protected static AudioVolumeMonitor getInstance()
        {
            if (_instance == null)
            {
                _instance = new AudioVolumeMonitor();
            }

            return _instance;
        }
        public static void Monitor(MMDevice device, Action<MMDevice, float> callback)
        {
            if (device == null)
                return;

            AudioVolumeMonitor avm = getInstance();

            avm.MonitorAdd(device, callback);
        }

        public static void UnMonitor(MMDevice device, Action<MMDevice, float> callback)
        {
            if (device == null)
                return;

            AudioVolumeMonitor avm = getInstance();

            avm.MonitorRemove(device, callback);
        }

        private Dictionary<MMDevice, List<Action<MMDevice, float>>> CallbackManager = new Dictionary<MMDevice, List<Action<MMDevice, float>>>();

        private System.Windows.Forms.Timer _updateTimer;

        protected AudioVolumeMonitor()
        {
            _updateTimer = new System.Windows.Forms.Timer { Interval = 100 };
            _updateTimer.Tick += UpdateVolumes;
            _updateTimer.Start();
        }

        ~AudioVolumeMonitor()
        {
            Dispose();
        }

        protected void MonitorAdd(MMDevice device, Action<MMDevice, float> callback)
        {
            if (device == null)
                return;
            if (callback == null)
                return;

            if (CallbackManager.ContainsKey(device) == false)
            {
                CallbackManager[device] = new List<Action<MMDevice, float>>();
            }

            if (CallbackManager[device].Contains(callback) == false)
            {
                CallbackManager[device].Add(callback);
            }

        }

        protected void MonitorRemove(MMDevice device, Action<MMDevice, float> callback)
        {
            if (device == null)
                return;
            if (callback == null)
                return;

            if (CallbackManager.TryGetValue(device, out var callbackList))
            {
                callbackList.Remove(callback);

                if (callbackList.Count <= 0)
                {
                    CallbackManager.Remove(device);
                }
            }
        }

        private void UpdateVolumes(object sender, EventArgs e)
        {
            foreach (MMDevice device in CallbackManager.Keys)
            {

                float logVolume = 0;
                try
                {
                    float volume = device.AudioMeterInformation.MasterPeakValue;
                    logVolume = LinearToLogScale(volume);
                    //int percent = (int)(logVolume * 100);
                    //item.SubItems[1].Text = $"{percent}%";
                }
                catch
                {
                    //item.SubItems[1].Text = "N/A";
                }

                List<Action<MMDevice, float>> callbackList = CallbackManager[device];
                foreach (var callback in callbackList)
                {
                    callback.Invoke(device, logVolume);
                }
            }
        }

        private float LinearToLogScale(float linearValue)
        {
            const float minDb = -60f;
            if (linearValue <= 0) return 0;
            float db = 20 * (float)Math.Log10(linearValue);
            db = Math.Max(minDb, db);
            return (db - minDb) / -minDb;
        }

        public void Dispose()
        {
            _updateTimer?.Stop();
            _updateTimer?.Dispose();
        }
    }
}
