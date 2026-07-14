using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SouthStandardAudioThread.record
{
    internal class AudioChunk
    {
        public byte[] Buffer;

        public int Length;

        public long Timestamp;

        public int Pos;
    }
}
