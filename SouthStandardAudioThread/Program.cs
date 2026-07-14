using System;
using System.Net;
using System.Windows.Forms;

namespace SouthStandardAudioThread
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            // === Win7 WebSocket 兼容 ===
            // 1. 禁用 Expect: 100-continue
            ServicePointManager.Expect100Continue = false;
            // 2. 启用 TLS 1.2
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            // 3. 禁用系统代理：必须用空 WebProxy，不能用 null（null 会触发懒加载，重新走 IE 的 WPAD 自动检测）
            var noProxy = new WebProxy();
            WebRequest.DefaultWebProxy = noProxy;

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
            {
                MessageBox.Show(e.Exception.ToString(), "UI线程异常", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                MessageBox.Show(ex?.ToString() ?? "未知错误", "未处理异常", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            Application.Run(new MainForm());
        }
    }
}