using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SouthStandardAudioThread.asr
{
    internal class AsrMessageEventArgs : EventArgs
    {
        public string Channel;

        public string Json;

        public string asrFileNameBase;

        public AsrMessageEventArgs()
        {
        }
    }
}
