using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace FocoLocal
{
    // Starts a temporary restriction or, when one is already running, adds time to it.
    public class TemporaryDialog : Form
    {
        readonly Rule running;
        readonly List<ActionButton> presets = new List<ActionButton>();
        CheckedListBox sites;
        TextBox others, reason;
        NumericUpDown days, hours;
        Label ending;
        Button begin;

        public TemporaryDialog(Rule running, string selected)
        {
            this.running = running;
            Text = running == null ? "Vigília | Restrição temporária" : "Vigília | Prolongar restrição";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            Theme.Prepare(this);
            int y = running == null ? CreateSiteFields(selected) : CreateRunningSummary();
            y = CreateDuration(y);
            CreateButtons(y);
            UpdateEnding();
        }

        int CreateSiteFields(string selected)
        {
            Controls.Add(Theme.Label("Fique um tempo sem.", 24, 20, 562, 38, 21, false));
            Controls.Add(Theme.Label("Os sites ficam bloqueados até o fim do prazo e a restrição sai sozinha.\n" +
                "Depois, voltam a valer as suas regras de sempre.", 24, 66, 562, 44, 10, false));
            Controls.Add(Theme.Label("Sites das suas regras", 24, 120, 562, 24, 10, true));
            sites = new ChoiceList
            {
                Location = new Point(24, 148),
                Size = new Size(562, 130),
                AccessibleName = "Sites das suas regras"
            };
            var rules = Store.With(s => s.rules.Where(r => r.temporaryUntil == 0).ToArray(), false);
            var marked = rules.Where(r => r.id == selected).SelectMany(r => r.domains).ToArray();
            foreach (string domain in rules.SelectMany(r => r.domains).Distinct().OrderBy(d => d, StringComparer.Ordinal))
                sites.Items.Add(domain, marked.Contains(domain));
            Controls.Add(sites);
            Controls.Add(Theme.Label("Outros sites · um por linha", 24, 290, 562, 24, 10, true));
            others = new TextBox
            {
                Location = new Point(24, 318),
                Size = new Size(562, 56),
                Multiline = true,
                AcceptsReturn = true,
                ScrollBars = ScrollBars.Vertical,
                AccessibleName = "Outros sites"
            };
            Controls.Add(others);
            Controls.Add(Theme.Label("Motivo (opcional)", 24, 386, 562, 24, 10, true));
            reason = new TextBox
            {
                Location = new Point(24, 414),
                Size = new Size(562, 30),
                MaxLength = 80,
                AccessibleName = "Motivo"
            };
            Controls.Add(reason);
            return 458;
        }

        int CreateRunningSummary()
        {
            Controls.Add(Theme.Label("Prolongar a restrição.", 24, 20, 562, 38, 21, false));
            var summary = Theme.Label(running.name + "\n" + String.Join(", ", running.domains) + "\nFim atual: " +
                LongTime(running.temporaryUntil) + ".", 24, 66, 562, 70, 10, false);
            summary.AutoEllipsis = true;
            Controls.Add(summary);
            return 150;
        }

        int CreateDuration(int y)
        {
            Controls.Add(Theme.Label(running == null ? "Por quanto tempo?" : "Quanto tempo a mais?", 24, y, 562, 24, 10, true));
            y += 30;
            AddPreset("1 dia", 24, y, 1);
            AddPreset("3 dias", 134, y, 3);
            AddPreset("1 semana", 244, y, 7);
            days = Number(374, y + 4, 1, 90, "Dias");
            Controls.Add(Theme.Label("dias", 438, y + 8, 44, 24, 10, false));
            hours = Number(486, y + 4, 0, 23, "Horas");
            Controls.Add(Theme.Label("horas", 550, y + 8, 50, 24, 10, false));
            days.ValueChanged += (s, e) => UpdateEnding();
            hours.ValueChanged += (s, e) => UpdateEnding();
            y += 54;
            ending = Theme.Label("", 24, y, 562, 46, 10, false);
            ending.ForeColor = Theme.Green;
            Controls.Add(ending);
            return y + 58;
        }

        void AddPreset(string text, int x, int y, int amount)
        {
            var preset = Theme.Option(text, x, y, 102);
            preset.Tag = amount;
            preset.Click += (s, e) =>
            {
                days.Value = amount;
                hours.Value = 0;
            };
            presets.Add(preset);
            Controls.Add(preset);
        }

        NumericUpDown Number(int x, int y, int value, int maximum, string name)
        {
            var number = new NumericUpDown
            {
                Location = new Point(x, y),
                Size = new Size(58, 30),
                Minimum = 0,
                Maximum = maximum,
                Value = value,
                AccessibleName = name
            };
            Controls.Add(number);
            return number;
        }

        void CreateButtons(int y)
        {
            var cancel = Theme.Button("Cancelar", 220, y, 138, false);
            begin = Theme.Button(running == null ? "Iniciar restrição" : "Prolongar", 376, y, 210, true);
            cancel.Click += (s, e) => Close();
            begin.Click += (s, e) => Confirm();
            Controls.Add(cancel);
            Controls.Add(begin);
            CancelButton = cancel;
            ClientSize = new Size(610, y + 62);
        }

        int TotalHours()
        {
            return (int)days.Value * 24 + (int)hours.Value;
        }

        double End()
        {
            double from = running == null ? Engine.Stamp(DateTime.UtcNow) : running.temporaryUntil;
            return from + TotalHours() * 3600.0;
        }

        static string LongTime(double stamp)
        {
            return Engine.Epoch.AddSeconds(stamp).ToLocalTime().ToString("dddd, dd/MM 'às' HH:mm", new CultureInfo("pt-BR"));
        }

        // An early end waits 24 hours, so a restriction of up to one day simply runs to its end.
        string EarlyEndNotice()
        {
            return Changes.CanEndEarly(End(), DateTime.UtcNow.AddMinutes(1)) ?
                "Não dá para desligar na hora: pedir o fim antes do prazo espera 24 horas." : "Não dá para encerrar antes do prazo.";
        }

        void UpdateEnding()
        {
            // The numbers decide which option is white, so typing 7 days also lights "1 semana".
            foreach (var preset in presets)
                Theme.Choose(preset, TotalHours() == (int)preset.Tag * 24);
            bool valid = TotalHours() > 0;
            begin.Enabled = valid;
            ending.Text = valid ? (running == null ? "Termina: " : "Novo fim: ") + LongTime(End()) + ".\n" + EarlyEndNotice() :
                "Escolha pelo menos 1 hora.";
        }

        string[] ChosenDomains()
        {
            var typed = others.Text.Split(new[] { '\r', '\n', ',' }, StringSplitOptions.RemoveEmptyEntries).Select(d => d.Trim()).Where(d => d.Length > 0);
            return sites.CheckedItems.Cast<string>().Concat(typed).Select(Engine.Normalize).Distinct().ToArray();
        }

        void Confirm()
        {
            try
            {
                string[] domains = running == null ? ChosenDomains() : running.domains;
                if (domains.Length == 0)
                    throw new Exception("Marque ou digite pelo menos um site.");
                string question = (running == null ? "Bloquear " : "Manter bloqueado ") + String.Join(", ", domains) + " até " + LongTime(End()) +
                    "?\n\nA restrição sai sozinha nesse horário. " + EarlyEndNotice();
                if (MessageBox.Show(this, question, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
                Store.With(s => running == null ? Changes.StartTemporary(s, reason.Text, domains, TotalHours(), DateTime.UtcNow) :
                    Changes.ExtendTemporary(s, running.id, TotalHours(), DateTime.UtcNow), true);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Revise a restrição");
            }
        }
    }
}
