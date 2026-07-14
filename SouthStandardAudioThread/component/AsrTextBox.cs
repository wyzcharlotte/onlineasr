using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SouthStandardAudioThread.component
{
    [DesignerCategory("Code")]
    public class AsrTextBox : TextBox
    {
        private const int WM_SETREDRAW = 11;

        public string online = string.Empty;
        public string offline = string.Empty;

        public int lastSentenceStart = 0;
        public int lastSentenceEnd   = 0;

        public void updateOnline(string txt)
        {
            online = (online == null ? txt : online + txt);
            updateText();
        }

        public void updateOffline(string txt)
        {
            offline = string.IsNullOrEmpty(offline) ? txt : offline + "\r\n\r\n" + txt;
            online = string.Empty;
            updateText();
        }

        public void Reset()
        {
            online = string.Empty;
            offline = string.Empty;
            lastSentenceStart = 0;
            lastSentenceEnd   = 0;
            updateText();
        }

        public void FlushOnline()
        {
            if (!string.IsNullOrEmpty(online))
            {
                offline = string.IsNullOrEmpty(offline) ? online : offline + "\r\n" + online;
                online = string.Empty;
                RefreshText();
            }
        }

        public void ClearOnline()
        {
            online = string.Empty;
            RefreshText();
        }

        public void RefreshText()
        {
            SendMessage(Handle, WM_SETREDRAW, false, 0);
            Text = offline + "\r\n » » » " + online;
            SendMessage(Handle, WM_SETREDRAW, true, 0);
            SelectionStart = TextLength;
            ScrollToCaret();
        }

        /// <summary>将标点追加到离线文本最后一行的末尾（无换行）</summary>
        public void AppendPunctuationToLastOffline(string punc)
        {
            if (!string.IsNullOrEmpty(offline))
            {
                offline += punc;
                RefreshText();
            }
        }

        private void updateText()
        {
            RefreshText();
        }

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int msg, bool wParam, int lParam);
    }
}
