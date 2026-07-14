
using System.Drawing;
using System.Windows.Forms;

namespace SouthStandardAudioThread
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            btnStart = new Button();
            btnStop = new Button();
            txtTime = new TextBox();
            lblSavePath = new Label();
            txtSavePath = new TextBox();
            btnSavePath = new Button();
            btnOpenPath = new Button();
            btnSwap = new Button();
            btnSave = new Button();
            lblFolderName = new Label();
            txtFolderName = new TextBox();
            lblFileName = new Label();
            lblAsrSvr = new Label();
            txtAsrSvrHost = new TextBox();
            txtAsrSvrPort = new TextBox();
            txtAsrLeft = new SouthStandardAudioThread.component.AsrTextBox();
            txtAsrRight = new SouthStandardAudioThread.component.AsrTextBox();
            lblAsrLeft = new Label();
            lblAsrRight = new Label();
            tabMode = new TabControl();
            tabStereo = new TabPage();
            tabMono = new TabPage();
            lblDevMono = new Label();
            lblVolMono = new Label();
            lblIgnoreSeconds = new Label();
            numIgnoreSeconds = new NumericUpDown();
            panel2 = new Panel();
            rdRightSeat = new RadioButton();
            rdRightUser = new RadioButton();
            panel1 = new Panel();
            rdLeftSeat = new RadioButton();
            rdLeftUser = new RadioButton();
            btnClearAsr = new Button();
            lblAsrRightFile = new Label();
            lblAsrLeftFile = new Label();
            label1 = new Label();
            label3 = new Label();
            label2 = new Label();
            lblDevLeft = new Label();
            lblDevRight = new Label();
            lblVolLeft = new Label();
            lblVolRight = new Label();
            panel2.SuspendLayout();
            panel1.SuspendLayout();
            SuspendLayout();
            //
            // btnStart
            //
            btnStart.BackColor = Color.FromArgb(39, 174, 96);
            btnStart.Cursor = Cursors.Hand;
            btnStart.Enabled = false;
            btnStart.FlatAppearance.BorderSize = 0;
            btnStart.FlatStyle = FlatStyle.Flat;
            btnStart.Font = new Font("Microsoft YaHei UI", 10F);
            btnStart.ForeColor = Color.White;
            btnStart.Location = new Point(12, 612);
            btnStart.Name = "btnStart";
            btnStart.Size = new Size(90, 32);
            btnStart.TabIndex = 0;
            btnStart.Text = "开始";
            btnStart.UseVisualStyleBackColor = false;
            btnStart.Click += btnStart_Click;
            //
            // btnStop
            //
            btnStop.BackColor = Color.FromArgb(231, 76, 60);
            btnStop.Cursor = Cursors.Hand;
            btnStop.Enabled = false;
            btnStop.FlatAppearance.BorderSize = 0;
            btnStop.FlatStyle = FlatStyle.Flat;
            btnStop.Font = new Font("Microsoft YaHei UI", 10F);
            btnStop.ForeColor = Color.White;
            btnStop.Location = new Point(108, 612);
            btnStop.Name = "btnStop";
            btnStop.Size = new Size(90, 32);
            btnStop.TabIndex = 0;
            btnStop.Text = "停止";
            btnStop.UseVisualStyleBackColor = false;
            btnStop.Click += btnStop_Click;
            //
            // txtTime
            //
            txtTime.BorderStyle = BorderStyle.FixedSingle;
            txtTime.Font = new Font("Microsoft YaHei UI", 10F);
            txtTime.Location = new Point(206, 612);
            txtTime.Name = "txtTime";
            txtTime.ReadOnly = true;
            txtTime.Size = new Size(130, 32);
            txtTime.TabIndex = 1;
            txtTime.TabStop = false;
            txtTime.TextAlign = HorizontalAlignment.Center;
            //
            // lblSavePath
            //
            lblSavePath.AutoSize = true;
            lblSavePath.Font = new Font("Microsoft YaHei UI", 10F);
            lblSavePath.Location = new Point(12, 54);
            lblSavePath.Name = "lblSavePath";
            lblSavePath.Size = new Size(95, 20);
            lblSavePath.TabIndex = 3;
            lblSavePath.Text = "录音文件目录";
            //
            // txtSavePath
            //
            txtSavePath.BorderStyle = BorderStyle.FixedSingle;
            txtSavePath.Font = new Font("Microsoft YaHei UI", 10F);
            txtSavePath.Location = new Point(130, 50);
            txtSavePath.Name = "txtSavePath";
            txtSavePath.ReadOnly = true;
            txtSavePath.Size = new Size(500, 28);
            txtSavePath.TabIndex = 4;
            //
            // btnSavePath
            //
            btnSavePath.BackColor = Color.FromArgb(52, 152, 219);
            btnSavePath.Cursor = Cursors.Hand;
            btnSavePath.FlatAppearance.BorderSize = 0;
            btnSavePath.FlatStyle = FlatStyle.Flat;
            btnSavePath.Font = new Font("Microsoft YaHei UI", 10F);
            btnSavePath.ForeColor = Color.White;
            btnSavePath.Location = new Point(640, 50);
            btnSavePath.Name = "btnSavePath";
            btnSavePath.Size = new Size(100, 28);
            btnSavePath.TabIndex = 0;
            btnSavePath.Text = "选择目录";
            btnSavePath.UseVisualStyleBackColor = false;
            btnSavePath.Click += btnSavePath_Click;
            //
            // btnOpenPath
            //
            btnOpenPath.BackColor = Color.FromArgb(52, 152, 219);
            btnOpenPath.Cursor = Cursors.Hand;
            btnOpenPath.FlatAppearance.BorderSize = 0;
            btnOpenPath.FlatStyle = FlatStyle.Flat;
            btnOpenPath.Font = new Font("Microsoft YaHei UI", 10F);
            btnOpenPath.ForeColor = Color.White;
            btnOpenPath.Location = new Point(748, 50);
            btnOpenPath.Name = "btnOpenPath";
            btnOpenPath.Size = new Size(100, 28);
            btnOpenPath.TabIndex = 0;
            btnOpenPath.Text = "打开目录";
            btnOpenPath.UseVisualStyleBackColor = false;
            btnOpenPath.Click += btnOpenPath_Click;
            //
            // lblFolderName
            //
            lblFolderName.AutoSize = true;
            lblFolderName.Font = new Font("Microsoft YaHei UI", 10F);
            lblFolderName.Location = new Point(580, 16);
            lblFolderName.Name = "lblFolderName";
            lblFolderName.Size = new Size(95, 20);
            lblFolderName.TabIndex = 3;
            lblFolderName.Text = "文件夹";
            //
            // txtFolderName
            //
            txtFolderName.BorderStyle = BorderStyle.FixedSingle;
            txtFolderName.Font = new Font("Microsoft YaHei UI", 10F);
            txtFolderName.Location = new Point(650, 12);
            txtFolderName.Name = "txtFolderName";
            txtFolderName.Size = new Size(130, 28);
            txtFolderName.TabIndex = 5;
            //
            // lblFileName
            //
            lblFileName.BackColor = Color.White;
            lblFileName.BorderStyle = BorderStyle.FixedSingle;
            lblFileName.Font = new Font("Microsoft YaHei UI", 10F);
            lblFileName.Location = new Point(344, 612);
            lblFileName.Name = "lblFileName";
            lblFileName.Size = new Size(430, 32);
            lblFileName.TabIndex = 5;
            lblFileName.TextAlign = ContentAlignment.MiddleCenter;
            //
            // lblAsrSvr
            //
            lblAsrSvr.AutoSize = true;
            lblAsrSvr.Font = new Font("Microsoft YaHei UI", 10F);
            lblAsrSvr.Location = new Point(12, 16);
            lblAsrSvr.Name = "lblAsrSvr";
            lblAsrSvr.Size = new Size(54, 20);
            lblAsrSvr.TabIndex = 6;
            lblAsrSvr.Text = "服务器";
            //
            // txtAsrSvrHost
            //
            txtAsrSvrHost.BorderStyle = BorderStyle.FixedSingle;
            txtAsrSvrHost.Font = new Font("Microsoft YaHei UI", 10F);
            txtAsrSvrHost.Location = new Point(72, 12);
            txtAsrSvrHost.Name = "txtAsrSvrHost";
            txtAsrSvrHost.Size = new Size(160, 28);
            txtAsrSvrHost.TabIndex = 7;
            //
            // txtAsrSvrPort
            //
            txtAsrSvrPort.BorderStyle = BorderStyle.FixedSingle;
            txtAsrSvrPort.Font = new Font("Microsoft YaHei UI", 10F);
            txtAsrSvrPort.Location = new Point(254, 12);
            txtAsrSvrPort.Name = "txtAsrSvrPort";
            txtAsrSvrPort.Size = new Size(70, 28);
            txtAsrSvrPort.TabIndex = 8;
            //
            // txtAsrLeft
            //
            txtAsrLeft.BackColor = Color.White;
            txtAsrLeft.Font = new Font("Microsoft YaHei UI", 11F);
            txtAsrLeft.Location = new Point(12, 224);
            txtAsrLeft.Multiline = true;
            txtAsrLeft.Name = "txtAsrLeft";
            txtAsrLeft.ScrollBars = ScrollBars.Vertical;
            txtAsrLeft.Size = new Size(488, 340);
            txtAsrLeft.TabIndex = 9;
            //
            // txtAsrRight
            //
            txtAsrRight.BackColor = Color.White;
            txtAsrRight.Font = new Font("Microsoft YaHei UI", 11F);
            txtAsrRight.Location = new Point(512, 224);
            txtAsrRight.Multiline = true;
            txtAsrRight.Name = "txtAsrRight";
            txtAsrRight.ScrollBars = ScrollBars.Vertical;
            txtAsrRight.Size = new Size(488, 340);
            txtAsrRight.TabIndex = 9;
            //
            // lblAsrLeft
            //
            lblAsrLeft.AutoSize = true;
            lblAsrLeft.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            lblAsrLeft.Location = new Point(12, 202);
            lblAsrLeft.Name = "lblAsrLeft";
            lblAsrLeft.Size = new Size(54, 20);
            lblAsrLeft.TabIndex = 10;
            lblAsrLeft.Text = "左声道";
            //
            // lblAsrRight
            //
            lblAsrRight.AutoSize = true;
            lblAsrRight.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            lblAsrRight.Location = new Point(512, 202);
            lblAsrRight.Name = "lblAsrRight";
            lblAsrRight.Size = new Size(54, 20);
            lblAsrRight.TabIndex = 10;
            lblAsrRight.Text = "右声道";
            //
            // tabMode
            //
            tabMode.Font = new Font("Microsoft YaHei UI", 10F);
            tabMode.Location = new Point(10, 82);
            tabMode.Name = "tabMode";
            tabMode.Size = new Size(1004, 100);
            tabMode.TabIndex = 18;
            tabMode.SelectedIndexChanged += tabMode_SelectedIndexChanged;
            tabMode.TabPages.Add(tabStereo);
            tabMode.TabPages.Add(tabMono);
            //
            // tabStereo
            //
            tabStereo.Text = "双声道录音";
            tabStereo.Controls.Add(lblDevLeft);
            tabStereo.Controls.Add(lblVolLeft);
            tabStereo.Controls.Add(lblDevRight);
            tabStereo.Controls.Add(lblVolRight);
            //
            // tabMono
            //
            tabMono.Text = "单声道说话人分离";
            tabMono.Controls.Add(lblDevMono);
            tabMono.Controls.Add(lblVolMono);
            tabMono.Controls.Add(lblIgnoreSeconds);
            tabMono.Controls.Add(numIgnoreSeconds);
            //
            // lblDevMono
            //
            lblDevMono.AutoSize = true;
            lblDevMono.Cursor = Cursors.Hand;
            lblDevMono.Font = new Font("Microsoft YaHei UI", 9.5F);
            lblDevMono.Location = new Point(2, 15);
            lblDevMono.Name = "lblDevMono";
            lblDevMono.Size = new Size(200, 22);
            lblDevMono.TabIndex = 16;
            lblDevMono.Text = "录音设备: 未选择";
            lblDevMono.DoubleClick += lblDevMono_DoubleClick;
            //
            // lblVolMono
            //
            lblVolMono.AutoSize = true;
            lblVolMono.Font = new Font("Microsoft YaHei UI", 9F);
            lblVolMono.ForeColor = Color.FromArgb(100, 100, 100);
            lblVolMono.Location = new Point(320, 15);
            lblVolMono.Name = "lblVolMono";
            lblVolMono.Size = new Size(30, 20);
            lblVolMono.TabIndex = 17;
            lblVolMono.Text = "0%";
            //
            // lblIgnoreSeconds
            //
            lblIgnoreSeconds.AutoSize = true;
            lblIgnoreSeconds.Font = new Font("Microsoft YaHei UI", 9F);
            lblIgnoreSeconds.Location = new Point(550, 15);
            lblIgnoreSeconds.Name = "lblIgnoreSeconds";
            lblIgnoreSeconds.Size = new Size(80, 20);
            lblIgnoreSeconds.TabIndex = 18;
            lblIgnoreSeconds.Text = "忽略开头(s):";
            //
            // numIgnoreSeconds
            //
            numIgnoreSeconds.Font = new Font("Microsoft YaHei UI", 9F);
            numIgnoreSeconds.Location = new Point(640, 13);
            numIgnoreSeconds.Name = "numIgnoreSeconds";
            numIgnoreSeconds.Size = new Size(50, 24);
            numIgnoreSeconds.TabIndex = 19;
            numIgnoreSeconds.Minimum = 0;
            numIgnoreSeconds.Maximum = 30;
            numIgnoreSeconds.Value = 8;
            numIgnoreSeconds.TextAlign = HorizontalAlignment.Center;
            //
            // panel2
            //
            panel2.Controls.Add(rdRightSeat);
            panel2.Controls.Add(rdRightUser);
            panel2.Location = new Point(642, 190);
            panel2.Name = "panel2";
            panel2.Size = new Size(88, 30);
            panel2.TabIndex = 14;
            //
            // rdRightSeat
            //
            rdRightSeat.Appearance = Appearance.Button;
            rdRightSeat.AutoSize = true;
            rdRightSeat.Font = new Font("Microsoft YaHei UI", 9F);
            rdRightSeat.Location = new Point(2, 2);
            rdRightSeat.Name = "rdRightSeat";
            rdRightSeat.Size = new Size(42, 26);
            rdRightSeat.TabIndex = 12;
            rdRightSeat.Text = "坐席";
            rdRightSeat.TextAlign = ContentAlignment.MiddleCenter;
            rdRightSeat.UseVisualStyleBackColor = true;
            rdRightSeat.CheckedChanged += rdRightSeat_CheckedChanged;
            rdRightSeat.Click += rdRightSeat_Click;
            //
            // rdRightUser
            //
            rdRightUser.Appearance = Appearance.Button;
            rdRightUser.AutoSize = true;
            rdRightUser.Checked = true;
            rdRightUser.Font = new Font("Microsoft YaHei UI", 9F);
            rdRightUser.Location = new Point(44, 2);
            rdRightUser.Name = "rdRightUser";
            rdRightUser.Size = new Size(42, 26);
            rdRightUser.TabIndex = 12;
            rdRightUser.TabStop = true;
            rdRightUser.Text = "用户";
            rdRightUser.TextAlign = ContentAlignment.MiddleCenter;
            rdRightUser.UseVisualStyleBackColor = true;
            rdRightUser.CheckedChanged += rdRightUser_CheckedChanged;
            rdRightUser.Click += rdRightUser_Click;
            //
            // panel1
            //
            panel1.Controls.Add(rdLeftSeat);
            panel1.Controls.Add(rdLeftUser);
            panel1.Location = new Point(112, 190);
            panel1.Name = "panel1";
            panel1.Size = new Size(88, 30);
            panel1.TabIndex = 13;
            //
            // rdLeftSeat
            //
            rdLeftSeat.Appearance = Appearance.Button;
            rdLeftSeat.AutoSize = true;
            rdLeftSeat.Checked = true;
            rdLeftSeat.Font = new Font("Microsoft YaHei UI", 9F);
            rdLeftSeat.Location = new Point(2, 2);
            rdLeftSeat.Name = "rdLeftSeat";
            rdLeftSeat.Size = new Size(42, 26);
            rdLeftSeat.TabIndex = 12;
            rdLeftSeat.TabStop = true;
            rdLeftSeat.Text = "坐席";
            rdLeftSeat.TextAlign = ContentAlignment.MiddleCenter;
            rdLeftSeat.UseVisualStyleBackColor = true;
            rdLeftSeat.CheckedChanged += rdLeftSeat_CheckedChanged;
            rdLeftSeat.Click += rdLeftSeat_Click;
            //
            // rdLeftUser
            //
            rdLeftUser.Appearance = Appearance.Button;
            rdLeftUser.AutoSize = true;
            rdLeftUser.Font = new Font("Microsoft YaHei UI", 9F);
            rdLeftUser.Location = new Point(44, 2);
            rdLeftUser.Name = "rdLeftUser";
            rdLeftUser.Size = new Size(42, 26);
            rdLeftUser.TabIndex = 12;
            rdLeftUser.Text = "用户";
            rdLeftUser.TextAlign = ContentAlignment.MiddleCenter;
            rdLeftUser.UseVisualStyleBackColor = true;
            rdLeftUser.CheckedChanged += rdLeftUser_CheckedChanged;
            rdLeftUser.Click += rdLeftUser_Click;
            //
            // lblAsrRightFile
            //
            lblAsrRightFile.BackColor = Color.White;
            lblAsrRightFile.BorderStyle = BorderStyle.FixedSingle;
            lblAsrRightFile.Font = new Font("Microsoft YaHei UI", 9F);
            lblAsrRightFile.Location = new Point(512, 566);
            lblAsrRightFile.Name = "lblAsrRightFile";
            lblAsrRightFile.Size = new Size(488, 18);
            lblAsrRightFile.TabIndex = 5;
            lblAsrRightFile.TextAlign = ContentAlignment.MiddleCenter;
            //
            // lblAsrLeftFile
            //
            lblAsrLeftFile.BackColor = Color.White;
            lblAsrLeftFile.BorderStyle = BorderStyle.FixedSingle;
            lblAsrLeftFile.Font = new Font("Microsoft YaHei UI", 9F);
            lblAsrLeftFile.Location = new Point(12, 566);
            lblAsrLeftFile.Name = "lblAsrLeftFile";
            lblAsrLeftFile.Size = new Size(488, 18);
            lblAsrLeftFile.TabIndex = 5;
            lblAsrLeftFile.TextAlign = ContentAlignment.MiddleCenter;
            //
            // label1
            //
            label1.AutoSize = true;
            label1.Font = new Font("Microsoft YaHei UI", 10F);
            label1.Location = new Point(238, 16);
            label1.Name = "label1";
            label1.Size = new Size(12, 20);
            label1.TabIndex = 6;
            label1.Text = ":";
            //
            // btnClearAsr
            //
            btnClearAsr.BackColor = Color.FromArgb(149, 165, 166);
            btnClearAsr.Cursor = Cursors.Hand;
            btnClearAsr.FlatAppearance.BorderSize = 0;
            btnClearAsr.FlatStyle = FlatStyle.Flat;
            btnClearAsr.Font = new Font("Microsoft YaHei UI", 10F);
            btnClearAsr.ForeColor = Color.White;
            btnClearAsr.Location = new Point(790, 12);
            btnClearAsr.Name = "btnClearAsr";
            btnClearAsr.Size = new Size(80, 28);
            btnClearAsr.TabIndex = 11;
            btnClearAsr.Text = "清空";
            btnClearAsr.UseVisualStyleBackColor = false;
            btnClearAsr.Click += btnClearAsr_Click;
            //
            // btnSwap
            //
            btnSwap.BackColor = Color.FromArgb(52, 152, 219);
            btnSwap.Cursor = Cursors.Hand;
            btnSwap.FlatAppearance.BorderSize = 0;
            btnSwap.FlatStyle = FlatStyle.Flat;
            btnSwap.Font = new Font("Microsoft YaHei UI", 10F);
            btnSwap.ForeColor = Color.White;
            btnSwap.Location = new Point(750, 612);
            btnSwap.Name = "btnSwap";
            btnSwap.Size = new Size(120, 32);
            btnSwap.TabIndex = 12;
            btnSwap.Text = "交换说话人";
            btnSwap.UseVisualStyleBackColor = false;
            btnSwap.Visible = false;
            btnSwap.Click += btnSwap_Click;
            //
            // btnSave
            //
            btnSave.BackColor = Color.FromArgb(39, 174, 96);
            btnSave.Cursor = Cursors.Hand;
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.FlatStyle = FlatStyle.Flat;
            btnSave.Font = new Font("Microsoft YaHei UI", 10F);
            btnSave.ForeColor = Color.White;
            btnSave.Location = new Point(880, 612);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(90, 32);
            btnSave.TabIndex = 13;
            btnSave.Text = "保存结果";
            btnSave.UseVisualStyleBackColor = false;
            btnSave.Visible = false;
            btnSave.Click += btnSave_Click;
            //
            // label3
            //
            label3.AutoSize = true;
            label3.Font = new Font("Microsoft YaHei UI", 10F);
            label3.Location = new Point(600, 196);
            label3.Name = "label3";
            label3.Size = new Size(39, 20);
            label3.TabIndex = 10;
            label3.Text = "角色";
            //
            // label2
            //
            label2.AutoSize = true;
            label2.Font = new Font("Microsoft YaHei UI", 10F);
            label2.Location = new Point(70, 196);
            label2.Name = "label2";
            label2.Size = new Size(39, 20);
            label2.TabIndex = 10;
            label2.Text = "角色";
            //
            // lblDevLeft
            //
            lblDevLeft.AutoSize = true;
            lblDevLeft.Cursor = Cursors.Hand;
            lblDevLeft.Font = new Font("Microsoft YaHei UI", 9.5F);
            lblDevLeft.Location = new Point(2, 15);
            lblDevLeft.Name = "lblDevLeft";
            lblDevLeft.Size = new Size(150, 20);
            lblDevLeft.TabIndex = 16;
            lblDevLeft.Text = "扬声器: 未选择";
            lblDevLeft.DoubleClick += lblDevLeft_DoubleClick;
            //
            // lblDevRight
            //
            lblDevRight.AutoSize = true;
            lblDevRight.Cursor = Cursors.Hand;
            lblDevRight.Font = new Font("Microsoft YaHei UI", 9.5F);
            lblDevRight.Location = new Point(502, 15);
            lblDevRight.Name = "lblDevRight";
            lblDevRight.Size = new Size(150, 20);
            lblDevRight.TabIndex = 16;
            lblDevRight.Text = "麦克风: 未选择";
            lblDevRight.DoubleClick += lblDevRight_DoubleClick;
            //
            // lblVolLeft
            //
            lblVolLeft.AutoSize = true;
            lblVolLeft.Font = new Font("Microsoft YaHei UI", 9F);
            lblVolLeft.ForeColor = Color.FromArgb(100, 100, 100);
            lblVolLeft.Location = new Point(300, 15);
            lblVolLeft.Name = "lblVolLeft";
            lblVolLeft.Size = new Size(30, 20);
            lblVolLeft.TabIndex = 17;
            lblVolLeft.Text = "0%";
            //
            // lblVolRight
            //
            lblVolRight.AutoSize = true;
            lblVolRight.Font = new Font("Microsoft YaHei UI", 9F);
            lblVolRight.ForeColor = Color.FromArgb(100, 100, 100);
            lblVolRight.Location = new Point(800, 15);
            lblVolRight.Name = "lblVolRight";
            lblVolRight.Size = new Size(30, 20);
            lblVolRight.TabIndex = 17;
            lblVolRight.Text = "0%";
            //
            // MainForm
            //
            AutoScaleDimensions = new SizeF(9F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(245, 247, 250);
            ClientSize = new Size(1024, 670);
            Controls.Add(lblFileName);
            Controls.Add(lblSavePath);
            Controls.Add(txtSavePath);
            Controls.Add(lblAsrLeftFile);
            Controls.Add(lblAsrRightFile);
            Controls.Add(btnOpenPath);
            Controls.Add(btnSavePath);
            Controls.Add(lblFolderName);
            Controls.Add(txtFolderName);
            Controls.Add(txtTime);
            Controls.Add(btnStop);
            Controls.Add(btnStart);
            Controls.Add(btnClearAsr);
            Controls.Add(btnSwap);
            Controls.Add(btnSave);
            Controls.Add(tabMode);
            Controls.Add(label1);
            Controls.Add(label2);
            Controls.Add(label3);
            Controls.Add(lblAsrSvr);
            Controls.Add(lblAsrLeft);
            Controls.Add(lblAsrRight);
            Controls.Add(txtAsrSvrHost);
            Controls.Add(txtAsrSvrPort);
            Controls.Add(txtAsrLeft);
            Controls.Add(txtAsrRight);
            Controls.Add(panel2);
            Controls.Add(panel1);
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular, GraphicsUnit.Point, 134);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            Name = "MainForm";
            Padding = new Padding(10);
            Text = "ssat";
            FormClosing += MainForm_FormClosing;
            panel2.ResumeLayout(false);
            panel2.PerformLayout();
            panel1.ResumeLayout(false);
            panel1.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Button btnStart;
        private Button btnStop;
        private TextBox txtTime;
        private Label lblSavePath;
        private TextBox txtSavePath;
        private Button btnSavePath;
        private Button btnOpenPath;
        private Label lblFolderName;
        private TextBox txtFolderName;
        private Label lblFileName;
        private Label lblAsrSvr;
        private TextBox txtAsrSvrHost;
        private TextBox txtAsrSvrPort;
        private component.AsrTextBox txtAsrLeft;
        private component.AsrTextBox txtAsrRight;
        private Label lblAsrLeft;
        private Label lblAsrRight;
        private Label label1;
        private Label lblAsrRightFile;
        private Label lblAsrLeftFile;
        private Button btnClearAsr;
        private RadioButton rdLeftSeat;
        private Panel panel1;
        private RadioButton rdLeftUser;
        private Panel panel2;
        private RadioButton rdRightSeat;
        private RadioButton rdRightUser;
        private Label label2;
        private Label label3;
        private TabControl tabMode;
        private TabPage tabStereo;
        private TabPage tabMono;
        private Label lblDevMono;
        private Label lblVolMono;
        private Label lblIgnoreSeconds;
        private NumericUpDown numIgnoreSeconds;
        private Label lblDevLeft;
        private Label lblDevRight;
        private Label lblVolLeft;
        private Label lblVolRight;
        private Button btnSwap;
        private Button btnSave;
    }
}
