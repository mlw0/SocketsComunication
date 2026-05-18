using System;
using System.Drawing;
using System.Windows.Forms;

namespace SocketCommunication.UI
{
    public class StartupForm : Form
    {
        private TextBox _portBox;
        private TextBox _hostBox;

        public StartupForm()
        {
            Build();
        }

        private void Build()
        {
            Text = "Socket Communication";
            Size = new Size(460, 320);
            MinimumSize = Size;
            MaximumSize = Size;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(40, 44, 52);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                BackColor = Color.FromArgb(33, 37, 43)
            };

            header.Controls.Add(new Label
            {
                Text = "●",
                ForeColor = Color.FromArgb(97, 175, 239),
                Font = new Font("Segoe UI", 22),
                AutoSize = true,
                Location = new Point(20, 18)
            });

            header.Controls.Add(new Label
            {
                Text = "Socket Communication",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(54, 22)
            });

            var fields = new Panel
            {
                Location = new Point(24, 88),
                Size = new Size(408, 80)
            };

            fields.Controls.Add(MakeLabel("Puerto", 0));
            _portBox = MakeTextBox("5000", 0, 130);
            fields.Controls.Add(_portBox);

            fields.Controls.Add(MakeLabel("Host (cliente)", 160));
            _hostBox = MakeTextBox("localhost", 160, 240);
            fields.Controls.Add(_hostBox);

            var btnServer = MakeButton("SERVIDOR", Color.FromArgb(46, 134, 193), new Point(24, 188));
            btnServer.Click += (s, e) => Launch(isServer: true);

            var btnClient = MakeButton("CLIENTE", Color.FromArgb(39, 174, 96), new Point(238, 188));
            btnClient.Click += (s, e) => Launch(isServer: false);

            Controls.Add(header);
            Controls.Add(fields);
            Controls.Add(btnServer);
            Controls.Add(btnClient);
        }

        private static Label MakeLabel(string text, int x) => new Label
        {
            Text = text,
            ForeColor = Color.FromArgb(130, 140, 155),
            Font = new Font("Segoe UI", 8.5f),
            AutoSize = true,
            Location = new Point(x, 0)
        };

        private static TextBox MakeTextBox(string value, int x, int width) => new TextBox
        {
            Text = value,
            Font = new Font("Segoe UI", 11),
            BackColor = Color.FromArgb(55, 60, 70),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Location = new Point(x, 20),
            Width = width
        };

        private static Button MakeButton(string text, Color bg, Point loc)
        {
            var btn = new Button
            {
                Text = text,
                Location = loc,
                Size = new Size(195, 58),
                BackColor = bg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void Launch(bool isServer)
        {
            if (!int.TryParse(_portBox.Text.Trim(), out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("Puerto inválido (1-65535).", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string host = _hostBox.Text.Trim();
            if (string.IsNullOrEmpty(host)) host = "localhost";

            Form next = isServer
                ? (Form)new ServerForm(port)
                : new ClientForm(host, port);

            next.FormClosed += (s, e) => Show();
            Hide();
            next.Show();
        }
    }
}
