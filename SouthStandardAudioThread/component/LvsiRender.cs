using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SouthStandardAudioThread.component
{
    internal abstract class LvsiRender : ListViewItem.ListViewSubItem
    {
        abstract public void Draw(DrawListViewSubItemEventArgs e);
    }
}
