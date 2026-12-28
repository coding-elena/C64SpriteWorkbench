using System.Drawing.Drawing2D;

namespace C64SpriteWorkbench;

sealed partial class Editor
{
    // Draw in a 20-unit square so the toolbar can scale the artwork at high DPI.
    static Bitmap ToolbarIcon(string name)
    {
        var image = new Bitmap(60, 60);
        using var g = Graphics.FromImage(image);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(3, 3);
        using var edge = new Pen(Color.FromArgb(32, 54, 80), 1.65f)
        {
            LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round
        };
        void Shape(Brush fill, params Point[] points)
        {
            g.FillPolygon(fill, points);
            g.DrawPolygon(edge, points);
        }
        void Box(Brush fill, int x, int y, int w, int h)
        {
            g.FillRectangle(fill, x, y, w, h);
            g.DrawRectangle(edge, x, y, w, h);
        }
        switch (name)
        {
            case "Open":
                Shape(Brushes.Goldenrod, new(2, 16), new(2, 4), new(7, 4), new(9, 6), new(17, 6), new(17, 16));
                Shape(Brushes.Gold, new(2, 16), new(5, 9), new(19, 9), new(16, 16));
                break;
            case "Save":
                Shape(Brushes.CornflowerBlue, new(3, 2), new(14, 2), new(17, 5), new(17, 18), new(3, 18));
                Box(Brushes.White, 6, 2, 6, 5);
                Box(Brushes.White, 6, 11, 8, 7);
                break;
            case "Undo":
            case "Redo":
                if (name == "Redo") { g.TranslateTransform(20, 0); g.ScaleTransform(-1, 1); }
                edge.Color = Color.FromArgb(15, 103, 169);
                edge.Width = 2.5f;
                g.DrawBezier(edge, 4, 8, 13, 6, 17, 9, 17, 16);
                g.DrawLines(edge, new Point[] { new(7, 3), new(2, 8), new(7, 13) });
                break;
            case "Pencil":
                Shape(Brushes.Gold, new(2, 18), new(4, 12), new(14, 2), new(18, 6), new(8, 16));
                g.DrawLine(edge, 4, 12, 8, 16);
                g.DrawLine(edge, 11, 5, 15, 9);
                break;
            case "Eraser":
                Shape(Brushes.LightPink, new(2, 12), new(12, 2), new(18, 8), new(9, 17), new(7, 17));
                g.DrawLine(edge, 6, 8, 12, 14);
                g.DrawLine(edge, 8, 17, 18, 17);
                break;
            case "Fill":
                Shape(Brushes.LightSkyBlue, new(2, 10), new(9, 3), new(16, 10), new(9, 17));
                g.DrawLine(edge, 4, 2, 10, 9);
                g.FillEllipse(Brushes.DodgerBlue, 15, 12, 4, 6);
                break;
            case "Picker":
                Shape(Brushes.PaleTurquoise, new(2, 18), new(4, 12), new(12, 4), new(16, 8), new(8, 16));
                g.DrawLine(edge, 9, 4, 16, 11);
                g.FillEllipse(Brushes.MidnightBlue, 12, 1, 7, 7);
                break;
            case "Line":
                g.DrawLine(edge, 4, 16, 16, 4);
                g.FillRectangle(Brushes.DodgerBlue, 1, 13, 5, 5);
                g.FillRectangle(Brushes.DodgerBlue, 13, 1, 5, 5);
                break;
            case "Box":
            case "Solid box":
            case "Select":
                if (name == "Select") edge.DashPattern = [2, 1.5f];
                Box(name == "Solid box" ? Brushes.DodgerBlue : Brushes.Transparent, 2, 4, 16, 12);
                break;
            case "Move ref":
                for (int i = 0; i < 4; i++)
                {
                    g.DrawLine(edge, 10, 10, 10, 2);
                    g.DrawLines(edge, new Point[] { new(7, 5), new(10, 2), new(13, 5) });
                    g.TranslateTransform(20, 0);
                    g.RotateTransform(90);
                }
                break;
            default: throw new ArgumentOutOfRangeException(nameof(name));
        }
        return image;
    }
}
