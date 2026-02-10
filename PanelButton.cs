using System.Drawing.Drawing2D;

namespace RefreshRateSwitcher
{
    public class PanelButton : Control
    {
        private bool _hover;
        private bool _pressed;

        public int CornerRadius { get; set; } = 10;
        public Color BorderColor { get; set; } = Color.FromArgb(90, 90, 90);
        public int BorderThickness { get; set; } = 1;

        public Color NormalBackColor { get; set; } = Color.FromArgb(45, 45, 45);
        public Color HoverBackColor { get; set; } = Color.FromArgb(50, 50, 50);
        public Color PressedBackColor { get; set; } = Color.FromArgb(55, 55, 55);

        public PanelButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);

            Size = new Size(200, 46);
            Font = new Font("Segoe UI", 11f, FontStyle.Regular);
            ForeColor = Color.White;
            Cursor = Cursors.Hand;
            TabStop = false; // avoids focus rectangle artifacts
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool wasPressed = _pressed;
            _pressed = false;
            Invalidate();

            if (wasPressed && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
            {
                OnClick(EventArgs.Empty);
            }

            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle fillRect = new Rectangle(1, 1, Width - 3, Height - 3);
            Rectangle regionRect = new Rectangle(0, 0, Width, Height);

            Color bg = _pressed ? PressedBackColor : _hover ? HoverBackColor : NormalBackColor;

            using GraphicsPath fillPath = GetRoundedRectPath(fillRect, CornerRadius);
            using GraphicsPath regionPath = GetRoundedRectPath(regionRect, CornerRadius);
            using SolidBrush brush = new SolidBrush(bg);
            using Pen pen = new Pen(BorderColor, BorderThickness);

            Region = new Region(regionPath);

            e.Graphics.FillPath(brush, fillPath);
            e.Graphics.DrawPath(pen, fillPath);

            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                ClientRectangle,
                ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private static GraphicsPath GetRoundedRectPath(Rectangle rect, int radius)
        {
            int r = Math.Max(0, radius);
            int d = r * 2;

            GraphicsPath path = new GraphicsPath();
            if (r == 0)
            {
                path.AddRectangle(rect);
                path.CloseFigure();
                return path;
            }

            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
