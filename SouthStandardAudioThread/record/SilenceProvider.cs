using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NAudio.Wave;

namespace SouthStandardAudioThread.record
{
    internal class SilenceProvider : IWaveProvider
    {
        private readonly WaveFormat waveFormat;

        public SilenceProvider(WaveFormat waveFormat)
        {
            this.waveFormat = waveFormat;
        }

        public WaveFormat WaveFormat => waveFormat;

        public int Read(byte[] buffer, int offset, int count)
        {
            // 填充0值（静音）
            for (int i = 0; i < count; i++)
            {
                buffer[offset + i] = 0;
            }

            return count;
        }
    }
}
