using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
namespace FocoLocal
{
    public static class Theme
    {
        public static Color Ink = Color.FromArgb(242, 241, 238);
        public static Color Muted = Color.FromArgb(173, 175, 182);
        public static Color Green = Color.FromArgb(218, 220, 225);
        public static Color Paper = Color.FromArgb(17, 18, 21);
        public static Color Surface = Color.FromArgb(27, 28, 32);
        public static Color Hover = Color.FromArgb(43, 45, 51);
        public static Color Line = Color.FromArgb(65, 67, 74);
        public static Color Red = Color.FromArgb(241, 166, 158);
        public static Label Label(string text, int x, int y, int w, int h, float size, bool bold)
        {
            return new Label
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = Ink,
                BackColor = Color.Transparent
            };
        }

        public static Button Button(string text, int x, int y, int w, bool primary)
        {
            return new ActionButton
            {
                Text = text.TrimStart('+', ' '),
                Glyph = ButtonGlyph(text),
                Primary = primary,
                Location = new Point(x, y),
                Size = new Size(w, 40),
                FlatStyle = FlatStyle.Flat,
                BackColor = Paper,
                ForeColor = primary ? Paper : Ink,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                AccessibleName = text
            };
        }

        // One option of a small group (a ready-made duration, an answer). The chosen one is white.
        public static ActionButton Option(string text, int x, int y, int w)
        {
            var option = (ActionButton)Button(text, x, y, w, false);
            option.Glyph = "";
            option.AccessibleRole = AccessibleRole.RadioButton;
            return option;
        }

        public static void Choose(ActionButton option, bool chosen)
        {
            option.Active = chosen;
            option.AccessibleDescription = chosen ? "Selecionado" : "Não selecionado";
        }

        // Independent on/off choice, like a day of the week. White while on.
        public static ToggleButton Toggle(string text, int x, int y, int w, int h, bool on)
        {
            return new ToggleButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                FlatStyle = FlatStyle.Flat,
                BackColor = Paper,
                ForeColor = Ink,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                AccessibleName = text,
                Checked = on
            };
        }

        static string ButtonGlyph(string text)
        {
            if (text.Contains("Adicionar") || text.Contains("Nova regra")) return "add";
            if (text == "Editar") return "edit";
            if (text.Contains("Excluir")) return "delete";
            if (text.Contains("Estudar") || text.Contains("Sessão") || text.Contains("hora")
                || text.Contains("Iniciar") || text.Contains("pausa")) return "clock";
            if (text.Contains("Conectar") || text.Contains("navegadores") || text == "Navegadores"
                || text.Contains("Abrir Chrome") || text.Contains("Abrir Edge")) return "link";
            if (text.Contains("permanente")) return "shield";
            if (text.Contains("Salvar")) return "save";
            if (text.Contains("Cancelar")) return "close";
            if (text.Contains("Arquivar")) return "archive";
            return "";
        }

        public static void Prepare(Form form)
        {
            form.AutoScaleDimensions = new SizeF(96, 96);
            form.AutoScaleMode = AutoScaleMode.Dpi;
            form.Font = new Font("Segoe UI", 10.5f);
            form.BackColor = Paper;
            form.ForeColor = Ink;
            try
            {
                form.Icon = new Icon(Path.Combine(Store.Root, @"assets\foco.ico"));
            }
            catch
            {
            }

            form.Shown += (s, e) => Apply(form);
            form.HandleCreated += (s, e) =>
            {
                try
                {
                    int on = 1;
                    DwmSetWindowAttribute(form.Handle, 20, ref on, 4);
                }
                catch
                {
                }
            };
        }

        [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
        // Rounded surface used by cards and fields: corners show the parent color behind them.
        public static void Shape(Graphics g, Control c, float radius, Color fill, Color line)
        {
            g.Clear(c.Parent == null ? Paper : c.Parent.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float k = g.DpiX / 96f;
            using (var path = Artwork.Rounded(new RectangleF(0.5f, 0.5f, c.Width - 1, c.Height - 1), radius * k))
            using (var b = new SolidBrush(fill))
            using (var p = new Pen(line))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
        }

        public static void Apply(Control root)
        {
            foreach (Control c in root.Controls)
            {
                if (c is TextBoxBase || c is ListBox || c is ComboBox || c is NumericUpDown)
                {
                    c.BackColor = Surface;
                    c.ForeColor = Ink;
                }

                var text = c as TextBoxBase;
                if (text != null && !(c.Parent is Field || c.Parent is UpDownBase))
                    text.BorderStyle = BorderStyle.FixedSingle;
                var combo = c as ComboBox;
                if (combo != null)
                    combo.FlatStyle = FlatStyle.Standard;
                var spin = c as UpDownBase;
                if (spin != null)
                    spin.BorderStyle = BorderStyle.FixedSingle;
                var check = c as CheckBox;
                if (check != null)
                {
                    check.ForeColor = Ink;
                    check.FlatStyle = FlatStyle.Flat;
                }

                var link = c as LinkLabel;
                if (link != null)
                {
                    link.LinkColor = Ink;
                    link.ActiveLinkColor = Color.White;
                    link.VisitedLinkColor = Muted;
                    link.BackColor = Color.Transparent;
                }

                Apply(c);
            }
        }
    }

    public class ActionButton : Button
    {
        public bool Primary;
        public string Glyph = "";
        bool hover, pressed, active;
        // Marks the current choice. It is painted like a primary button, so it stands out at a glance.
        public bool Active
        {
            get
            {
                return active;
            }

            set
            {
                if (active == value)
                    return;
                active = value;
                Invalidate();
            }
        }

        bool Filled
        {
            get
            {
                return Primary || active;
            }
        }

        public ActionButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatAppearance.BorderSize = 0;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            pressed = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        Color FillColor()
        {
            if (!Enabled) return Theme.Paper;
            if (Filled)
            {
                if (pressed) return Color.FromArgb(196, 197, 201);
                return hover ? Color.White : Theme.Ink;
            }
            if (pressed) return Theme.Line;
            return hover ? Theme.Hover : Theme.Surface;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent == null ? Theme.Paper : Parent.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = Height / 40f;
            Color fill = FillColor();
            using (var path = Artwork.Rounded(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 6 * scale))
            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(Filled && Enabled ? fill : Active ? Theme.Muted : Theme.Line))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            Color ink = !Enabled ? Color.FromArgb(119, 122, 132) : Filled ? Theme.Paper : Theme.Ink;
            int icon = Glyph == "" ? 0 : (int)(17 * scale), gap = icon == 0 ? 0 : (int)(8 * scale);
            Size text = TextRenderer.MeasureText(Text, Font);
            int left = Math.Max((int)(10 * scale), (Width - text.Width - icon - gap) / 2);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (icon > 0)
                Artwork.Glyph(g, Glyph, new RectangleF(left, (Height - icon) / 2, icon, icon), ink);
            TextRenderer.DrawText(g, Text, Font,
                new Rectangle(left + icon + gap, 0, Width - left - icon - gap - 5, Height), ink,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (Focused && ShowFocusCues)
                using (var focus = Artwork.Rounded(new RectangleF(3.5f, 3.5f, Width - 8, Height - 8), 4 * scale))
                using (var pen = new Pen(Filled ? Theme.Paper : Theme.Ink))
                    g.DrawPath(pen, focus);
        }
    }

    // Checked list where each chosen line is white, instead of a small box on every line.
    public class ChoiceList : CheckedListBox
    {
        public ChoiceList()
        {
            CheckOnClick = true;
            BorderStyle = BorderStyle.FixedSingle;
            IntegralHeight = false;
        }

        public override int ItemHeight
        {
            get
            {
                return Font.Height + 10;
            }

            set
            {
            }
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count)
                return;
            bool chosen = GetItemChecked(e.Index);
            float scale = e.Graphics.DpiX / 96f;
            using (var back = new SolidBrush(Theme.Surface))
                e.Graphics.FillRectangle(back, e.Bounds);
            var state = e.Graphics.Save();
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var shape = Artwork.Rounded(new RectangleF(e.Bounds.X + 3 * scale, e.Bounds.Y + scale, e.Bounds.Width - 6 * scale,
                e.Bounds.Height - 2 * scale), 5 * scale))
            {
                if (chosen)
                    using (var fill = new SolidBrush(Theme.Ink))
                        e.Graphics.FillPath(fill, shape);
                if ((e.State & DrawItemState.Focus) != 0 && (e.State & DrawItemState.NoFocusRect) == 0)
                    using (var pen = new Pen(Theme.Muted))
                        e.Graphics.DrawPath(pen, shape);
            }

            e.Graphics.Restore(state);
            int pad = (int)(12 * scale), icon = (int)(14 * scale);
            if (chosen)
                Artwork.Glyph(e.Graphics, "save", new RectangleF(e.Bounds.X + pad, e.Bounds.Y + (e.Bounds.Height - icon) / 2, icon, icon), Theme.Paper);
            int left = pad + icon + (int)(8 * scale);
            TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, new Rectangle(e.Bounds.X + left, e.Bounds.Y,
                e.Bounds.Width - left - pad, e.Bounds.Height), chosen ? Theme.Paper : Theme.Ink, TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    public class LogoControl : Control
    {
        public LogoControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Artwork.Logo(e.Graphics, new RectangleF(0, 0, Width, Height), false);
        }
    }

    public class StreakControl : Control
    {
        // Header summary: current streak, record and the last 14 days. It only displays data.
        public int Days, Best;
        public string Tracking = "";
        public System.Collections.Generic.Dictionary<string, int> Kinds = new System.Collections.Generic.Dictionary<string, int>();
        readonly ToolTip dayTip = new ToolTip();
        int hovered = -2;
        public static readonly Color NoUseColor = Color.FromArgb(112, 194, 148), WithinColor = Color.FromArgb(151, 156, 165);
        public LinkLabel Record;
        public StreakControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Record = new LinkLabel
            {
                Text = "Registrar uso",
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9),
                LinkColor = Theme.Muted,
                ActiveLinkColor = Theme.Ink,
                BackColor = Color.Transparent,
                AccessibleName = "Registrar uso de um app bloqueado"
            };
            Controls.Add(Record);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            float k = Height / 96f;
            Record.Bounds = new Rectangle(0, (int)(62 * k), Width - (int)(232 * k), (int)(22 * k));
            base.OnLayout(e);
        }

        Rectangle DayRect(int i)
        {
            float k = Height / 96f;
            int box = (int)(11 * k), gap = (int)(5 * k);
            return new Rectangle(Width - (14 - i) * (box + gap) + gap - 1, (int)(68 * k), box, box);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = -1;
            for (int i = 0; i < 14; i++)
                if (DayRect(i).Contains(e.Location))
                {
                    hit = i;
                    break;
                }

            if (hit == hovered)
                return;
            hovered = hit;
            var day = DateTime.Today.AddDays(hit - 13);
            string tooltip = hit < 0
                ? "Verde: sem uso registrado. Cinza: uso dentro da pausa de 10 min. Vermelho: uso fora da regra.\n"
                    + "Traço: uso antigo sem classificação. Contorno: sem acompanhamento."
                : day.ToString("dd/MM/yyyy") + " · " + Streak.KindLabel(Streak.DayKind(Tracking, Kinds, day))
                    + (day == DateTime.Today ? " (hoje, em andamento)" : "");
            dayTip.SetToolTip(this, tooltip);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = -2;
            dayTip.SetToolTip(this, "");
            base.OnMouseLeave(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                dayTip.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float k = Height / 96f;
            var right = TextFormatFlags.Right | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            using (var caption = new Font("Segoe UI", 13 * k, GraphicsUnit.Pixel))
                TextRenderer.DrawText(g, "Dias sem apps bloqueados", caption, new Rectangle(0, (int)(2 * k), Width, (int)(16 * k)), Theme.Muted, right);
            string big = Days == 1 ? "1 dia" : Days + " dias";
            int bigLeft;
            using (var font = new Font("Segoe UI", 30 * k, GraphicsUnit.Pixel))
            {
                var size = TextRenderer.MeasureText(g, big, font, Size.Empty, right);
                bigLeft = Width - size.Width;
                TextRenderer.DrawText(g, big, font, new Rectangle(0, (int)(18 * k), Width, (int)(40 * k)), Theme.Ink, right);
            }

            using (var small = new Font("Segoe UI", 12 * k, GraphicsUnit.Pixel))
                TextRenderer.DrawText(g, "recorde " + Best, small, new Rectangle(0, (int)(36 * k), bigLeft - (int)(14 * k), (int)(18 * k)), Theme.Muted, right);
            DateTime today = DateTime.Today;
            for (int i = 0; i < 14; i++)
            {
                var day = today.AddDays(i - 13);
                var rect = DayRect(i);
                int kind = Streak.DayKind(Tracking, Kinds, day);
                using (var shape = Artwork.Rounded(new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1, rect.Height - 1), 2 * k))
                {
                    if (kind == Streak.NoUse || kind == Streak.WithinPause || kind == Streak.OutsidePause)
                        using (var b = new SolidBrush(kind == Streak.NoUse ? NoUseColor : kind == Streak.WithinPause ? WithinColor : Theme.Red))
                            g.FillPath(b, shape);
                    else
                        using (var p = new Pen(Theme.Line))
                            g.DrawPath(p, shape);
                    if (kind == Streak.LegacyUnknown)
                        using (var p = new Pen(Theme.Muted))
                            g.DrawLine(p, rect.Left + 3, rect.Bottom - 3, rect.Right - 3, rect.Top + 3);
                    if (day == today)
                        using (var p = new Pen(Theme.Ink))
                            g.DrawPath(p, shape);
                }
            }

            using (var legend = new Font("Segoe UI", 10 * k, GraphicsUnit.Pixel))
                TextRenderer.DrawText(g, "Verde: sem uso · Cinza: até 10 min · Vermelho: fora", legend,
                    new Rectangle(0, (int)(83 * k), Width, (int)(13 * k)), Theme.Muted, right);
        }
    }

    public class Field : Panel
    {
        // Single-line input drawn with the same 40 px height and hairline as the buttons.
        public readonly TextBox Box;
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, string lParam);
        public Field(string hint)
        {
            DoubleBuffered = true;
            BackColor = Theme.Surface;
            Padding = new Padding(12, 0, 12, 0);
            Box = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Theme.Surface,
                ForeColor = Theme.Ink,
                Font = new Font("Segoe UI", 10.5f),
                AccessibleName = hint
            };
            Controls.Add(Box);
            Box.HandleCreated += (s, e) => SendMessage(Box.Handle, 0x1501, (IntPtr)1, hint);
            Box.GotFocus += (s, e) => Invalidate();
            Box.LostFocus += (s, e) => Invalidate();
            Click += (s, e) => Box.Focus();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            if (Box != null)
                Box.SetBounds(Padding.Left, (Height - Box.PreferredHeight) / 2, Width - Padding.Horizontal, Box.PreferredHeight);
            base.OnLayout(e);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Theme.Shape(e.Graphics, this, 6, Theme.Surface, Box != null && Box.Focused ? Theme.Ink : Theme.Line);
        }
    }

    public class ToggleButton : ActionButton
    {
        // Two-state button sharing the ActionButton look; Active marks the "on" state.
        public event EventHandler CheckedChanged;
        public ToggleButton()
        {
            AccessibleRole = AccessibleRole.CheckButton;
            AccessibleDescription = "Desativado";
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new ToggleAccessible(this);
        }

        class ToggleAccessible : ButtonBaseAccessibleObject
        {
            readonly ToggleButton owner;
            public ToggleAccessible(ToggleButton o) : base(o)
            {
                owner = o;
            }

            public override AccessibleStates State
            {
                get
                {
                    return owner.Checked ? base.State | AccessibleStates.Checked : base.State;
                }
            }
        }

        public bool Checked
        {
            get
            {
                return Active;
            }

            set
            {
                if (Active == value)
                    return;
                Active = value;
                AccessibleDescription = value ? "Ativado" : "Desativado";
                Invalidate();
                if (CheckedChanged != null)
                    CheckedChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }
    }

    public class Card : Panel
    {
        public Card()
        {
            DoubleBuffered = true;
            BackColor = Theme.Surface;
            Padding = new Padding(18, 12, 18, 12);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Theme.Shape(e.Graphics, this, 10, Theme.Surface, Theme.Line);
        }
    }

    public class TimeInput : UserControl
    {
        NumericUpDown hour, minute;
        bool updating;
        public event EventHandler ValueChanged;
        public TimeInput()
        {
            Size = new Size(140, 34);
            BackColor = Theme.Surface;
            hour = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 23,
                Location = new Point(0, 0),
                Size = new Size(58, 34),
                Font = new Font("Segoe UI", 12),
                AccessibleName = "Hora"
            };
            minute = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 59,
                Location = new Point(78, 0),
                Size = new Size(58, 34),
                Font = new Font("Segoe UI", 12),
                AccessibleName = "Minuto"
            };
            Controls.Add(hour);
            Controls.Add(minute);
            Controls.Add(Theme.Label(":", 61, 3, 16, 28, 12, true));
            hour.ValueChanged += Changed;
            minute.ValueChanged += Changed;
            Theme.Apply(this);
        }

        void Changed(object sender, EventArgs e)
        {
            if (!updating && ValueChanged != null)
                ValueChanged(this, EventArgs.Empty);
        }

        public DateTime Value
        {
            get
            {
                return DateTime.Today.AddHours((int)hour.Value).AddMinutes((int)minute.Value);
            }

            set
            {
                updating = true;
                hour.Value = value.Hour;
                minute.Value = value.Minute;
                updating = false;
                Changed(this, EventArgs.Empty);
            }
        }
    }
}
