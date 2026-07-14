using System.Drawing;
using System.Windows.Forms;

namespace SouthStandardAudioThread.volume
{
    partial class AudioDeviceSelectForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            lvAudioDevice = new ListView();
            columnDevice = new ColumnHeader();
            columnVolume = new ColumnHeader();
            SuspendLayout();
            // 
            // lvAudioDevice
            // 
            lvAudioDevice.Columns.AddRange(new ColumnHeader[] { columnDevice, columnVolume });
            lvAudioDevice.Dock = DockStyle.Fill;
            lvAudioDevice.FullRowSelect = true;
            lvAudioDevice.GridLines = true;
            lvAudioDevice.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            lvAudioDevice.Location = new Point(5, 5);
            lvAudioDevice.MultiSelect = false;
            lvAudioDevice.Name = "lvAudioDevice";
            lvAudioDevice.OwnerDraw = true;
            lvAudioDevice.Size = new Size(588, 266);
            lvAudioDevice.TabIndex = 0;
            lvAudioDevice.UseCompatibleStateImageBehavior = false;
            lvAudioDevice.View = View.Details;
            lvAudioDevice.DrawColumnHeader += lvAudioDevice_DrawColumnHeader;
            lvAudioDevice.DrawSubItem += lvAudioDevice_DrawSubItem;
            lvAudioDevice.DoubleClick += lvAudioDevice_DoubleClick;
            // 
            // columnDevice
            // 
            columnDevice.Text = "设备";
            // 
            // columnVolume
            // 
            columnVolume.Text = "实时音量";
            columnVolume.TextAlign = HorizontalAlignment.Center;
            // 
            // AudioDeviceSelectForm
            // 
            AutoScaleDimensions = new SizeF(9F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(598, 276);
            Controls.Add(lvAudioDevice);
            Font = new Font("Microsoft YaHei UI", 11.25F, FontStyle.Regular, GraphicsUnit.Point, 134);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            Margin = new Padding(4);
            Name = "AudioDeviceSelectForm";
            Padding = new Padding(5);
            Text = "选择音频设备";
            ResumeLayout(false);
        }

        #endregion

        private ListView lvAudioDevice;
        private ColumnHeader columnDevice;
        private ColumnHeader columnVolume;
    }
}