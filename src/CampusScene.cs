using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CampusConnect
{
    // A scalable, self-contained campus illustration, anchored to the end of the banner.
    static class CampusScene
    {
        public static void Draw(Graphics g, Rectangle bounds)
        {
            // Keep the buildings and trees in the right half even at the minimum window size.
            float scale = Math.Min(bounds.Height / 216f, bounds.Width / 820f);
            if (scale < .55f) return;
            g.TranslateTransform(bounds.Right - 466 * scale, bounds.Bottom - 216 * scale);
            g.ScaleTransform(scale, scale);
            var pale = Theme.Dark ? Color.FromArgb(113, 173, 157) : Color.FromArgb(166, 233, 207);
            var mid = Theme.Dark ? Color.FromArgb(53, 132, 116) : Color.FromArgb(98, 200, 164);
            var deep = Theme.Dark ? Color.FromArgb(24, 89, 81) : Color.FromArgb(29, 146, 119);
            var shade = Theme.Dark ? Color.FromArgb(13, 66, 62) : Color.FromArgb(9, 113, 95);

            using (var glow = new SolidBrush(Color.FromArgb(22, pale)))
            using (var disc = new SolidBrush(Color.FromArgb(Theme.Dark ? 150 : 208, 255, 242, 193)))
            {
                g.FillEllipse(glow, 276, 14, 149, 149);
                g.FillEllipse(glow, 300, 38, 101, 101);
                g.FillEllipse(disc, 321, 59, 59, 59);
            }
            using (var line = new Pen(Color.FromArgb(140, pale), 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(line, 344, 92, 412, 92);
                g.DrawLine(line, 392, 85, 430, 85);
                g.DrawLine(line, 82, 106, 143, 106);
                g.DrawLine(line, 108, 98, 159, 98);
                foreach (var p in new[] { new Point(148, 55), new Point(165, 45), new Point(394, 47) })
                {
                    g.DrawBezier(line, p.X - 6, p.Y, p.X - 3, p.Y, p.X, p.Y + 3, p.X, p.Y + 4);
                    g.DrawBezier(line, p.X, p.Y + 4, p.X, p.Y + 3, p.X + 3, p.Y, p.X + 6, p.Y);
                }
            }
            using (var hills = new GraphicsPath())
            using (var brush = new SolidBrush(Color.FromArgb(79, mid)))
            {
                hills.AddBezier(-185, 216, 15, 210, 68, 56, 246, 153);
                hills.AddBezier(246, 153, 335, 200, 432, 98, 475, 94);
                hills.AddLine(475, 94, 475, 220);
                hills.CloseFigure();
                g.FillPath(brush, hills);
            }
            using (var front = new SolidBrush(shade))
            using (var wall = new SolidBrush(mid))
            using (var trim = new SolidBrush(pale))
            using (var glass = new SolidBrush(deep))
            {
                for (int side = 0; side < 2; side++)
                {
                    int x = side == 0 ? 115 : 292;
                    g.FillRectangle(wall, x, 132, 97, 66);
                    g.FillRectangle(trim, x - 3, 129, 103, 5);
                    g.FillRectangle(glass, x, 134, 97, 4);
                    for (int column = 0; column < 7; column++)
                    {
                        g.FillRectangle(glass, x + column * 13 + 6, 144, 7, 14);
                        g.FillRectangle(glass, x + column * 13 + 6, 165, 7, 14);
                    }
                }
                g.FillRectangle(trim, 233, 79, 38, 62);
                g.FillRectangle(wall, 238, 85, 28, 47);
                g.FillRectangle(trim, 228, 76, 48, 5);
                g.FillPolygon(trim, new[] { new Point(226, 76), new Point(252, 58), new Point(278, 76) });
                g.FillEllipse(trim, 242, 89, 20, 20);
                using (var hand = new Pen(shade, 1.7f))
                    g.DrawLines(hand, new[] { new Point(252, 92), new Point(252, 99), new Point(257, 101) });
                Icons.Draw(g, "wifi", new RectangleF(237, 21, 30, 30), pale);
                g.FillRectangle(front, 202, 137, 100, 63);
                g.FillPolygon(trim, new[] { new Point(190, 137), new Point(252, 112), new Point(314, 137) });
                g.FillPolygon(glass, new[] { new Point(208, 134), new Point(252, 117), new Point(296, 134) });
                g.FillRectangle(trim, 196, 139, 112, 5);
                for (int i = 0; i < 6; i++)
                {
                    int x = 203 + i * 18;
                    g.FillRectangle(trim, x, 146, 8, 41);
                    g.FillRectangle(wall, x - 2, 144, 12, 4);
                }
                g.FillRectangle(trim, 197, 187, 110, 4);
                g.FillRectangle(wall, 192, 192, 120, 4);
                g.FillRectangle(trim, 185, 197, 134, 4);
                DrawTree(g, wall, front, 90, 66);
                DrawTree(g, glass, front, 133, 45);
                DrawTree(g, wall, front, 370, 49);
                DrawTree(g, glass, front, 414, 80);
                g.FillRectangle(front, 80, 201, 390, 16);
                g.FillEllipse(front, -26, 181, 210, 62);
                g.FillEllipse(front, 314, 181, 210, 62);
            }
        }

        static void DrawTree(Graphics g, Brush leaves, Brush trunk, int x, int height)
        {
            g.FillEllipse(leaves, x - 19, 179 - height, 38, height);
            g.FillRectangle(trunk, x - 2, 160, 4, 39);
        }
    }
}
