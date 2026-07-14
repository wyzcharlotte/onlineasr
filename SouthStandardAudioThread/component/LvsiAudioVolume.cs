using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SouthStandardAudioThread.component
{
    internal class LvsiAudioVolume : LvsiRender
    {
        private const int BlockCount = 10;
        private const int BlockWidth = 10;
        private const int BlockGap = 2;

        private readonly Color BgColor = Color.White;
        private readonly Color BlockInactiveColor = Color.LightGray;
        private readonly Color BlockActiveColor = Color.FromArgb(0x33, 0x66, 0x99);

        public int GetWidth()
        {
            return (BlockGap + BlockCount * (BlockWidth + BlockGap));
        }

        public override void Draw(DrawListViewSubItemEventArgs e)
        {
            // 绘制背景
            //using (var backBrush = new SolidBrush(Color.Red))
            //{
            //    e.Graphics.FillRectangle(backBrush, e.Bounds);
            //}

            e.Graphics.SetClip(e.Bounds);

            float vFloat = (e.SubItem.Tag is float ? (float)e.SubItem.Tag : 0.0f);
            int vInt = (int)(vFloat * 100);


            int height = e.Bounds.Height - 4;
            int xBase = e.Bounds.X;
            int yBase = e.Bounds.Y;

            for (int i = 0; i < BlockCount; i++)
            {
                int x = xBase + i * (BlockWidth + BlockGap) + BlockGap;
                int y = yBase + 2;


                int vBase = i * 10;
                if (vBase > vInt)
                {
                    // inactive
                    using (var brush = new SolidBrush(BlockInactiveColor))
                    {
                        e.Graphics.FillRectangle(brush, new Rectangle(x, y, BlockWidth, height));
                    }
                }
                else if (vBase + 10 < vInt)
                {
                    // active
                    using (var brush = new SolidBrush(BlockActiveColor))
                    {
                        e.Graphics.FillRectangle(brush, new Rectangle(x, y, BlockWidth, height));
                    }
                }
                else
                {
                    // part
                    using (var brush = new SolidBrush(BlockInactiveColor))
                    {
                        e.Graphics.FillRectangle(brush, new Rectangle(x, y, BlockWidth, height));
                    }
                    using (var brush = new SolidBrush(BlockActiveColor))
                    {
                        e.Graphics.FillRectangle(brush, new Rectangle(x, y, vInt - vBase, height));
                    }
                }

                // e.Graphics.DrawRectangle(Pens.Black, blockRect);
            }

            e.Graphics.ResetClip();
        }
    }
}
