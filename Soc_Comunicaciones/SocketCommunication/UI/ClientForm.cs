using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using SocketCommunication.Common;
using Message = SocketCommunication.Common.Message;

namespace SocketCommunication.UI
{
    public class ClientForm : Form
    {
        private readonly string _host;
        private readonly int _port;
        private SocketCommunicationHandler? _handler;

        private RichTextBox _chat = null!;
        private TextBox _input = null!;
        private Button _sendBtn = null!;
        private Label _statusDot = null!;
        private Label _statusText = null!;

        private Button[,] _cells = null!;
        private char[,] _board = new char[3, 3];
        private bool _myTurn;
        private Label _scoreLabel = null!;
        private Label _turnLabel = null!;
        private int _wins, _losses, _draws;

        public ClientForm(string host, int port)
        {
            _host = host;
            _port = port;
            Build();
            Load += async (_, _) => await ConnectAsync();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            _ = _handler?.StopAsync();
        }

        private void Build()
        {
            Text = $"Cliente · {_host}:{_port}";
            Size = new Size(1050, 660);
            MinimumSize = new Size(820, 520);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(40, 44, 52);

            Controls.Add(BuildMainLayout());
            Controls.Add(BuildInputPanel());
            Controls.Add(BuildHeader());

            Resize += (_, _) =>
            {
                _sendBtn.Left = ClientSize.Width - _sendBtn.Width - 12;
                _input.Width = _sendBtn.Left - 20;
            };
        }

        private Panel BuildHeader()
        {
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.FromArgb(33, 37, 43)
            };

            header.Controls.Add(new Label
            {
                Text = $"CLIENTE  ·  {_host}:{_port}",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(14, 14)
            });

            _statusDot = new Label
            {
                Text = "●",
                ForeColor = Color.FromArgb(229, 192, 123),
                Font = new Font("Segoe UI", 11),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(860, 16)
            };
            _statusText = new Label
            {
                Text = "Conectando...",
                ForeColor = Color.FromArgb(229, 192, 123),
                Font = new Font("Segoe UI", 9),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(878, 19)
            };

            header.Controls.Add(_statusDot);
            header.Controls.Add(_statusText);
            return header;
        }

        private Panel BuildInputPanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                BackColor = Color.FromArgb(30, 33, 39)
            };

            _input = new TextBox
            {
                Font = new Font("Segoe UI", 11),
                BackColor = Color.FromArgb(50, 54, 63),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                PlaceholderText = "Escribe un mensaje...",
                Location = new Point(12, 12),
                Height = 36,
                Width = 820,
                Enabled = false
            };
            _input.KeyDown += OnKeyDown;

            _sendBtn = new Button
            {
                Text = "Enviar",
                Location = new Point(844, 10),
                Size = new Size(110, 40),
                BackColor = Color.FromArgb(39, 174, 96),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Enabled = false
            };
            _sendBtn.FlatAppearance.BorderSize = 0;
            _sendBtn.Click += async (_, _) => await SendChatAsync();

            panel.Controls.Add(_input);
            panel.Controls.Add(_sendBtn);
            return panel;
        }

        private TableLayoutPanel BuildMainLayout()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _chat = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(40, 44, 52),
                ForeColor = Color.FromArgb(171, 178, 191),
                Font = new Font("Consolas", 10.5f),
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                ScrollBars = RichTextBoxScrollBars.Vertical,
                Margin = new Padding(0)
            };

            layout.Controls.Add(_chat, 0, 0);
            layout.Controls.Add(BuildGamePanel(), 1, 0);
            return layout;
        }

        private Panel BuildGamePanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(33, 37, 43)
            };

            panel.Controls.Add(new Label
            {
                Text = "TRES EN RAYA",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 18)
            });

            panel.Controls.Add(new Label
            {
                Text = "Jugando como:  O  (Cliente)",
                ForeColor = Color.FromArgb(224, 108, 117),
                Font = new Font("Segoe UI", 9),
                AutoSize = true,
                Location = new Point(20, 50)
            });

            _turnLabel = new Label
            {
                Text = "Esperando conexión...",
                ForeColor = Color.FromArgb(229, 192, 123),
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 70)
            };
            panel.Controls.Add(_turnLabel);
            panel.Controls.Add(BuildGrid());

            _scoreLabel = new Label
            {
                Text = "Victorias: 0   Derrotas: 0   Empates: 0",
                ForeColor = Color.FromArgb(171, 178, 191),
                Font = new Font("Segoe UI", 9),
                AutoSize = true,
                Location = new Point(20, 406)
            };
            panel.Controls.Add(_scoreLabel);

            var resetBtn = new Button
            {
                Text = "Reiniciar Juego",
                Location = new Point(20, 432),
                Size = new Size(200, 40),
                BackColor = Color.FromArgb(39, 174, 96),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            resetBtn.FlatAppearance.BorderSize = 0;
            resetBtn.Click += async (_, _) => await ResetGameAsync();
            panel.Controls.Add(resetBtn);

            return panel;
        }

        private Panel BuildGrid()
        {
            var gridPanel = new Panel
            {
                Location = new Point(20, 100),
                Size = new Size(290, 290),
                BackColor = Color.FromArgb(65, 70, 85)
            };

            _cells = new Button[3, 3];
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    var cell = new Button
                    {
                        Size = new Size(90, 90),
                        Location = new Point(5 + c * 95, 5 + r * 95),
                        BackColor = Color.FromArgb(40, 44, 52),
                        ForeColor = Color.White,
                        FlatStyle = FlatStyle.Flat,
                        Font = new Font("Segoe UI", 28, FontStyle.Bold),
                        Cursor = Cursors.Hand,
                        Enabled = false
                    };
                    cell.FlatAppearance.BorderSize = 0;
                    int row = r, col = c;
                    cell.Click += async (_, _) => await OnCellClickAsync(row, col);
                    _cells[r, c] = cell;
                    gridPanel.Controls.Add(cell);
                }
            }

            return gridPanel;
        }

        private async Task ConnectAsync()
        {
            try
            {
                _handler = new SocketCommunicationHandler();

                _handler.OnMessageReceived += async msg =>
                {
                    switch (msg.MessageType)
                    {
                        case MessageType.Text:
                            AddChat($"Servidor:  {msg.Content}", Color.FromArgb(152, 195, 121));
                            break;
                        case MessageType.GameMove:
                            if (IsHandleCreated && !IsDisposed)
                                Invoke(new Action(() => HandleOpponentMove(msg.Content)));
                            break;
                        case MessageType.GameReset:
                            if (IsHandleCreated && !IsDisposed)
                                Invoke(new Action(() => DoResetBoard(true)));
                            break;
                    }
                    await Task.CompletedTask;
                };

                _handler.OnConnectionStatusChanged += async (connected, _) =>
                {
                    if (!connected)
                    {
                        SetStatus("Desconectado", Color.FromArgb(224, 108, 117));
                        AddChat("Conexión cerrada.", Color.FromArgb(224, 108, 117));
                        SetInputEnabled(false);
                        if (IsHandleCreated && !IsDisposed)
                            BeginInvoke(new Action(() =>
                            {
                                SetGameEnabled(false);
                                SetTurnText("Sin conexión");
                            }));
                    }
                    await Task.CompletedTask;
                };

                _handler.OnErrorOccurred += async (ex, _) =>
                {
                    AddChat($"Error: {ex.Message}", Color.FromArgb(224, 108, 117));
                    await Task.CompletedTask;
                };

                await _handler.ConnectAsync(_host, _port);
                await _handler.StartAsync();

                SetStatus("Conectado", Color.FromArgb(152, 195, 121));
                AddChat($"Conectado a {_host}:{_port}. ¡Empieza el juego!", Color.FromArgb(152, 195, 121));
                SetInputEnabled(true);

                if (IsHandleCreated && !IsDisposed)
                    BeginInvoke(new Action(() => DoResetBoard(false)));
            }
            catch (Exception ex)
            {
                SetStatus("Sin conexión", Color.FromArgb(224, 108, 117));
                AddChat($"No se pudo conectar: {ex.Message}", Color.FromArgb(224, 108, 117));
            }
        }

        private async void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendChatAsync();
            }
        }

        private async Task SendChatAsync()
        {
            if (_handler == null || !_handler.IsConnected) return;
            string text = _input.Text.Trim();
            if (string.IsNullOrEmpty(text)) return;
            _input.Clear();
            AddChat($"Tú:  {text}", Color.FromArgb(97, 175, 239));
            try
            {
                await _handler.SendMessageAsync(new Message
                {
                    Sender = "CLIENTE",
                    Content = text,
                    MessageType = MessageType.Text
                });
            }
            catch (Exception ex)
            {
                AddChat($"Error al enviar: {ex.Message}", Color.FromArgb(224, 108, 117));
            }
        }

        private async Task OnCellClickAsync(int row, int col)
        {
            if (!_myTurn || _board[row, col] != '\0') return;

            _board[row, col] = 'O';
            UpdateCell(row, col, 'O');
            _myTurn = false;
            SetGameEnabled(false);
            SetTurnText("Turno del Servidor (X)...");

            try
            {
                await _handler!.SendMessageAsync(new Message
                {
                    Sender = "CLIENTE",
                    Content = $"{row},{col}",
                    MessageType = MessageType.GameMove
                });
            }
            catch { }

            CheckResult();
        }

        private void HandleOpponentMove(string content)
        {
            var parts = content.Split(',');
            if (parts.Length != 2 ||
                !int.TryParse(parts[0], out int row) ||
                !int.TryParse(parts[1], out int col) ||
                row < 0 || row > 2 || col < 0 || col > 2) return;

            _board[row, col] = 'X';
            UpdateCell(row, col, 'X');

            if (!CheckResult())
            {
                _myTurn = true;
                SetGameEnabled(true);
                SetTurnText("Tu turno (O)");
            }
        }

        private bool CheckResult()
        {
            char winner = GetWinner();
            if (winner != '\0')
            {
                bool iWon = winner == 'O';
                if (iWon) _wins++; else _losses++;
                UpdateScore();
                AddChat(iWon ? "¡Ganaste!" : "¡Perdiste!",
                    iWon ? Color.FromArgb(152, 195, 121) : Color.FromArgb(224, 108, 117));
                SetTurnText(iWon ? "¡Victoria!" : "Derrota");
                SetGameEnabled(false);
                HighlightWin(winner, iWon);
                return true;
            }
            if (IsDraw())
            {
                _draws++;
                UpdateScore();
                AddChat("¡Empate!", Color.FromArgb(229, 192, 123));
                SetTurnText("Empate");
                SetGameEnabled(false);
                return true;
            }
            return false;
        }

        private char GetWinner()
        {
            for (int i = 0; i < 3; i++)
            {
                if (_board[i, 0] != '\0' && _board[i, 0] == _board[i, 1] && _board[i, 1] == _board[i, 2])
                    return _board[i, 0];
                if (_board[0, i] != '\0' && _board[0, i] == _board[1, i] && _board[1, i] == _board[2, i])
                    return _board[0, i];
            }
            if (_board[0, 0] != '\0' && _board[0, 0] == _board[1, 1] && _board[1, 1] == _board[2, 2])
                return _board[0, 0];
            if (_board[0, 2] != '\0' && _board[0, 2] == _board[1, 1] && _board[1, 1] == _board[2, 0])
                return _board[0, 2];
            return '\0';
        }

        private bool IsDraw()
        {
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                    if (_board[r, c] == '\0') return false;
            return true;
        }

        private void HighlightWin(char winner, bool iWon)
        {
            Color bg = iWon ? Color.FromArgb(30, 100, 50) : Color.FromArgb(110, 30, 40);

            for (int r = 0; r < 3; r++)
                if (_board[r, 0] == winner && _board[r, 1] == winner && _board[r, 2] == winner)
                { for (int c = 0; c < 3; c++) ColorCell(r, c, bg); return; }

            for (int col = 0; col < 3; col++)
                if (_board[0, col] == winner && _board[1, col] == winner && _board[2, col] == winner)
                { for (int r = 0; r < 3; r++) ColorCell(r, col, bg); return; }

            if (_board[0, 0] == winner && _board[1, 1] == winner && _board[2, 2] == winner)
            { ColorCell(0, 0, bg); ColorCell(1, 1, bg); ColorCell(2, 2, bg); return; }

            if (_board[0, 2] == winner && _board[1, 1] == winner && _board[2, 0] == winner)
            { ColorCell(0, 2, bg); ColorCell(1, 1, bg); ColorCell(2, 0, bg); }
        }

        private void ColorCell(int r, int c, Color bg)
        {
            if (_cells[r, c].InvokeRequired) { _cells[r, c].BeginInvoke(() => ColorCell(r, c, bg)); return; }
            _cells[r, c].BackColor = bg;
            _cells[r, c].ForeColor = Color.White;
        }

        private async Task ResetGameAsync()
        {
            DoResetBoard(false);
            if (_handler != null && _handler.IsConnected)
            {
                try
                {
                    await _handler.SendMessageAsync(new Message
                    {
                        Sender = "CLIENTE",
                        Content = "reset",
                        MessageType = MessageType.GameReset
                    });
                }
                catch { }
            }
        }

        private void DoResetBoard(bool opponentRequested)
        {
            _board = new char[3, 3];
            _myTurn = false;

            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                {
                    _cells[r, c].Text = "";
                    _cells[r, c].ForeColor = Color.White;
                    _cells[r, c].BackColor = Color.FromArgb(40, 44, 52);
                    _cells[r, c].Enabled = false;
                }

            bool connected = _handler != null && _handler.IsConnected;
            SetTurnText(connected ? "Turno del Servidor (X)..." : "Esperando conexión...");

            if (opponentRequested)
                AddChat("El servidor reinició el juego.", Color.FromArgb(229, 192, 123));
        }

        private void UpdateCell(int row, int col, char player)
        {
            if (_cells[row, col].InvokeRequired) { _cells[row, col].BeginInvoke(() => UpdateCell(row, col, player)); return; }
            _cells[row, col].Text = player.ToString();
            _cells[row, col].ForeColor = player == 'X' ? Color.FromArgb(97, 175, 239) : Color.FromArgb(224, 108, 117);
        }

        private void SetGameEnabled(bool enabled)
        {
            if (_cells[0, 0].InvokeRequired) { _cells[0, 0].BeginInvoke(() => SetGameEnabled(enabled)); return; }
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                    _cells[r, c].Enabled = enabled && _board[r, c] == '\0';
        }

        private void SetTurnText(string text)
        {
            if (_turnLabel.InvokeRequired) { _turnLabel.BeginInvoke(() => SetTurnText(text)); return; }
            _turnLabel.Text = text;
        }

        private void UpdateScore()
        {
            if (_scoreLabel.InvokeRequired) { _scoreLabel.BeginInvoke(UpdateScore); return; }
            _scoreLabel.Text = $"Victorias: {_wins}   Derrotas: {_losses}   Empates: {_draws}";
        }

        private void AddChat(string text, Color color)
        {
            if (_chat.InvokeRequired) { _chat.BeginInvoke(() => AddChat(text, color)); return; }
            _chat.SelectionStart = _chat.TextLength;
            _chat.SelectionColor = Color.FromArgb(80, 88, 100);
            _chat.AppendText($"[{DateTime.Now:HH:mm:ss}]  ");
            _chat.SelectionColor = color;
            _chat.AppendText(text + "\n");
            _chat.ScrollToCaret();
        }

        private void SetStatus(string text, Color color)
        {
            if (_statusText.InvokeRequired) { _statusText.BeginInvoke(() => SetStatus(text, color)); return; }
            _statusDot.ForeColor = color;
            _statusText.ForeColor = color;
            _statusText.Text = text;
        }

        private void SetInputEnabled(bool enabled)
        {
            if (_input.InvokeRequired) { _input.BeginInvoke(() => SetInputEnabled(enabled)); return; }
            _input.Enabled = enabled;
            _sendBtn.Enabled = enabled;
        }
    }
}
