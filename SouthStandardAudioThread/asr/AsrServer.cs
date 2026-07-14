using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace SouthStandardAudioThread.asr
{
    internal class AsrServer
    {
        public static AsrServer Resolve(string host, string txtPort, string asrFileNameBase)
        {
            int port;
            if(int.TryParse(txtPort, out port) == false)
                return null;

            AsrServer svrAsr = new AsrServer();
            svrAsr.Host = host;
            svrAsr.Port = port;
            svrAsr.asrFileNameBase = asrFileNameBase;

            return svrAsr;
        }

        public string Host;

        public int Port;

        public string asrFileNameBase;
    }
}
