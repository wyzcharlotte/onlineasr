using System;
using System.Drawing;
using System.Windows.Forms;

namespace SouthStandardAudioThread.component
{
    /// <summary>
    /// 不可移动的确认对话框，居中显示在父窗口
    /// </summary>
    public class ConfirmDialog : Form
    {
        public ConfirmDialog(string message, string title)
        {
            this.Text = title;
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ControlBox = false;
            this.ShowInTaskbar = false;
            this.Size = new Size(380, 150);
            this.BackColor = Color.White;
            this.Padding = new Padding(20);

            // 拦截窗口移动消息，禁止拖拽
            this.Move += (s, e) =>
            {
                if (this.Owner != null)
                {
                    int x = this.Owner.Left + (this.Owner.Width - this.Width) / 2;
                    int y = this.Owner.Top + (this.Owner.Height - this.Height) / 2;
                    this.Location = new Point(x, y);
                }
            };

            var lblMsg = new Label
            {
                Text = message,
                Font = new Font("Microsoft YaHei UI", 10F),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill,
                AutoSize = false
            };

            var btnPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Bottom,
                Height = 40,
                Padding = new Padding(0, 0, 0, 0)
            };

            var btnNo = new Button
            {
                Text = "否(&N)",
                Size = new Size(80, 28),
                Font = new Font("Microsoft YaHei UI", 9F),
                DialogResult = DialogResult.No,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(230, 230, 230)
            };
            btnNo.FlatAppearance.BorderColor = Color.FromArgb(180, 180, 180);

            var btnYes = new Button
            {
                Text = "是(&Y)",
                Size = new Size(80, 28),
                Font = new Font("Microsoft YaHei UI", 9F),
                DialogResult = DialogResult.Yes,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(52, 152, 219),
                ForeColor = Color.White
            };
            btnYes.FlatAppearance.BorderSize = 0;

            btnPanel.Controls.Add(btnNo);
            btnPanel.Controls.Add(btnYes);
            this.Controls.Add(lblMsg);
            this.Controls.Add(btnPanel);

            this.AcceptButton = btnYes;
            this.CancelButton = btnNo;
        }
    }
}
