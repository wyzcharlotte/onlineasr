using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using NAudio.CoreAudioApi;

namespace SouthStandardAudioThread.volume
{
    public partial class AudioDeviceSelectForm : Form
    {
        private MMDevice _selectedDevice;

        public MMDevice SelectedDevice => _selectedDevice;

        public AudioDeviceSelectForm()
        {
            InitializeComponent();
        }

        public DialogResult selectInputDevice()
        {
            MMDeviceEnumerator enumerator = new MMDeviceEnumerator();
            var arrDevice = enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);
            var defaultDevice = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Console);

            foreach (var device in arrDevice)
            {
                var IsDefault = string.Equals(device.ID, defaultDevice.ID, StringComparison.OrdinalIgnoreCase);

                var item = new ListViewItem(device.FriendlyName + (IsDefault ? " [ 默认设备 ]" : ""));
                item.SubItems.Add(new component.LvsiAudioVolume());
                item.Tag = device;
                lvAudioDevice.Items.Add(item);

                AudioVolumeMonitor.Monitor(device, OnVolumeChanged);
            }

            defaultDevice.Dispose();
            enumerator.Dispose();

            var lvsiAudioVolumn = new component.LvsiAudioVolume();
            columnDevice.AutoResize(ColumnHeaderAutoResizeStyle.ColumnContent);
            columnVolume.Width = lvsiAudioVolumn.GetWidth();

            return this.ShowDialog();
        }

        public DialogResult selectOutputDevice()
        {
            MMDeviceEnumerator enumerator = new MMDeviceEnumerator();
            var arrDevice = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
            var defaultDevice = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console);

            foreach (var device in arrDevice)
            {
                var IsDefault = string.Equals(device.ID, defaultDevice.ID, StringComparison.OrdinalIgnoreCase);

                var item = new ListViewItem(device.FriendlyName + (IsDefault ? " [ 默认设备 ]" : ""));
                item.SubItems.Add(new component.LvsiAudioVolume());
                item.Tag = device;
                lvAudioDevice.Items.Add(item);

                AudioVolumeMonitor.Monitor(device, OnVolumeChanged);
            }

            defaultDevice.Dispose();
            enumerator.Dispose();

            var lvsiAudioVolumn = new component.LvsiAudioVolume();
            columnDevice.AutoResize(ColumnHeaderAutoResizeStyle.ColumnContent);
            columnVolume.Width = lvsiAudioVolumn.GetWidth();

            return this.ShowDialog();
        }

        public DialogResult selectDevice()
        {
            MMDeviceEnumerator enumerator = new MMDeviceEnumerator();

            ListViewItem item;

            item = new ListViewItem("输入设备");
            lvAudioDevice.Items.Add(item);

            var arrInputDevice = enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);
            MMDevice? defaultInputDevice = null;
            try
            {
                defaultInputDevice = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Console);
            }
            catch
            {
            }
            foreach (var device in arrInputDevice)
            {
                var IsDefault = (defaultInputDevice==null ? false : string.Equals(device.ID, defaultInputDevice.ID, StringComparison.OrdinalIgnoreCase));

                item = new ListViewItem(device.FriendlyName + (IsDefault ? " [ 默认设备 ]" : ""));
                item.SubItems.Add(new component.LvsiAudioVolume());
                item.Tag = device;

                lvAudioDevice.Items.Add(item);
            }

            item = new ListViewItem("输出设备");
            lvAudioDevice.Items.Add(item);

            var arrOutputDevice = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
            MMDevice? defaultOutputDevice = null;
            try
            {
                defaultOutputDevice = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console);
            }
            catch
            {
            }
            foreach (var device in arrOutputDevice)
            {
                var IsDefault = (defaultOutputDevice==null ? false : string.Equals(device.ID, defaultOutputDevice.ID, StringComparison.OrdinalIgnoreCase));

                item = new ListViewItem(device.FriendlyName + (IsDefault ? " [ 默认设备 ]" : ""));
                item.SubItems.Add(new component.LvsiAudioVolume());
                item.Tag = device;
                lvAudioDevice.Items.Add(item);

                AudioVolumeMonitor.Monitor(device, OnVolumeChanged);
            }

            defaultInputDevice?.Dispose();
            defaultOutputDevice?.Dispose();
            enumerator.Dispose();

            var lvsiAudioVolumn = new component.LvsiAudioVolume();
            columnDevice.AutoResize(ColumnHeaderAutoResizeStyle.ColumnContent);
            columnVolume.Width = lvsiAudioVolumn.GetWidth();

            return this.ShowDialog();
        }

        protected void OnVolumeChanged(MMDevice device, float volume)
        {
            foreach (ListViewItem item in lvAudioDevice.Items)
            {
                if(item.Tag == null)
                    continue;

                MMDevice itemDevice = item.Tag as MMDevice;
                if (itemDevice.ID != device.ID)
                    continue;

                int percent = (int)(volume * 100);
                item.SubItems[1].Text = $"{percent}%";
                item.SubItems[1].Tag = volume;
            }

            lvAudioDevice.Invalidate();
        }

        private void lvAudioDevice_DoubleClick(object sender, EventArgs e)
        {
            if (lvAudioDevice.SelectedItems.Count == 0) return;

            var selectedItem = lvAudioDevice.SelectedItems[0];
            _selectedDevice = selectedItem.Tag as MMDevice;

            if (_selectedDevice != null)
            {
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
        }

        private void lvAudioDevice_DrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            e.DrawDefault = true;
        }

        private void lvAudioDevice_DrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            if (e.SubItem is component.LvsiAudioVolume lvsiCustom)
            {
                lvsiCustom.Draw(e);
            }
            else
            {
                e.DrawDefault = true;
            }
        }
    }
}
