using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using SocketCommunication.Common;

namespace SocketCommunicationConsole.Client
{
    public class ConsoleClient
    {
        private readonly string _host;
        private readonly int _port;
        private SocketCommunicationHandler? _handler;

        private readonly ConcurrentQueue<(string text, ConsoleColor color)> _outputQueue = new();

        private char[,] _board = new char[3, 3];
        private bool _myTurn;
        private bool _gameOver;
        private int _wins, _losses, _draws;
        private volatile bool _connected;

        public ConsoleClient(string host, int port)
        {
            _host = host;
            _port = port;
        }

        public async Task RunAsync()
        {
            try
            {
                _handler = new SocketCommunicationHandler();
                _handler.OnMessageReceived += OnMessageReceived;
                _handler.OnConnectionStatusChanged += OnConnectionStatusChanged;
                _handler.OnErrorOccurred += OnErrorOccurred;

                Enqueue($"Conectando a {_host}:{_port}...", ConsoleColor.Yellow);
                FlushQueue();

                await _handler.ConnectAsync(_host, _port);
                await _handler.StartAsync();

                _connected = true;

                Enqueue("Conectado al servidor Windows!", ConsoleColor.Green);
                Enqueue("", ConsoleColor.White);
                Enqueue("  Eres [O] Cliente.  El Servidor es [X] y mueve primero.", ConsoleColor.Cyan);
                Enqueue("", ConsoleColor.White);
                Enqueue("  Comandos:", ConsoleColor.DarkGray);
                Enqueue("    fila,col   ->  jugar (ej: 0,2  o  1,1)", ConsoleColor.DarkGray);
                Enqueue("    /reset     ->  reiniciar partida", ConsoleColor.DarkGray);
                Enqueue("    salir      ->  desconectar y salir", ConsoleColor.DarkGray);
                Enqueue("    (texto)    ->  enviar mensaje de chat", ConsoleColor.DarkGray);
                Enqueue("", ConsoleColor.White);

                EnqueueBoard();
                Enqueue("Esperando el primer movimiento del servidor...", ConsoleColor.Yellow);
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"No se pudo conectar: {ex.Message}");
                Console.ResetColor();
                return;
            }

            await InputLoopAsync();
        }

        private async Task InputLoopAsync()
        {
            var readTask = Task.Run(Console.ReadLine);

            while (_connected || !_outputQueue.IsEmpty)
            {
                FlushQueue();
                if (!_connected) break;

                if (readTask.IsCompleted)
                {
                    string? input = readTask.Result;

                    FlushQueue();

                    if (input != null)
                        await ProcessInputAsync(input.Trim());

                    if (_connected)
                    {
                        Console.ForegroundColor = ConsoleColor.DarkCyan;
                        Console.Write("> ");
                        Console.ResetColor();
                        readTask = Task.Run(Console.ReadLine);
                    }
                }

                await Task.Delay(40);
            }

            FlushQueue();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\nConexion terminada. Presiona Enter para salir.");
            Console.ResetColor();
            Console.ReadLine();
        }

        private async Task ProcessInputAsync(string input)
        {
            if (string.IsNullOrEmpty(input)) return;

            if (input.Equals("salir", StringComparison.OrdinalIgnoreCase))
            {
                _connected = false;
                if (_handler != null) await _handler.StopAsync();
                return;
            }

            if (input == "/reset")
            {
                await SendResetAsync();
                return;
            }

            var parts = input.Split(',');
            if (parts.Length == 2 &&
                int.TryParse(parts[0].Trim(), out int row) &&
                int.TryParse(parts[1].Trim(), out int col))
            {
                await TryMakeMoveAsync(row, col);
                return;
            }

            await SendChatAsync(input);
        }

        private async Task TryMakeMoveAsync(int row, int col)
        {
            if (!_myTurn)
            {
                Enqueue("Todavia no es tu turno. Espera al servidor.", ConsoleColor.Yellow);
                return;
            }
            if (_gameOver)
            {
                Enqueue("La partida termino. Usa /reset para reiniciar.", ConsoleColor.Yellow);
                return;
            }
            if (row < 0 || row > 2 || col < 0 || col > 2)
            {
                Enqueue("Posicion invalida. Fila y columna deben ser 0, 1 o 2.", ConsoleColor.Red);
                return;
            }
            if (_board[row, col] != '\0')
            {
                Enqueue("Esa casilla ya esta ocupada. Elige otra.", ConsoleColor.Red);
                return;
            }

            _board[row, col] = 'O';
            _myTurn = false;

            EnqueueBoard();
            _gameOver = CheckResult();

            try
            {
                await _handler!.SendMessageAsync(new Message
                {
                    Sender = "CLIENTE",
                    Content = $"{row},{col}",
                    MessageType = MessageType.GameMove
                });
            }
            catch (Exception ex)
            {
                Enqueue($"Error enviando movimiento: {ex.Message}", ConsoleColor.Red);
            }

            if (!_gameOver)
                Enqueue("Movimiento enviado. Esperando respuesta del servidor...", ConsoleColor.DarkGray);
        }

        private void HandleServerMove(string content)
        {
            var parts = content.Split(',');
            if (parts.Length != 2 ||
                !int.TryParse(parts[0], out int row) ||
                !int.TryParse(parts[1], out int col) ||
                row < 0 || row > 2 || col < 0 || col > 2)
            {
                Enqueue("Movimiento invalido recibido del servidor.", ConsoleColor.Red);
                return;
            }

            _board[row, col] = 'X';
            EnqueueBoard();
            _gameOver = CheckResult();

            if (!_gameOver)
            {
                _myTurn = true;
                Enqueue("Tu turno [O]! Ingresa fila,col (ej: 1,2):", ConsoleColor.Cyan);
            }
        }

        private bool CheckResult()
        {
            char winner = GetWinner();
            if (winner != '\0')
            {
                bool iWon = winner == 'O';
                if (iWon) _wins++; else _losses++;
                if (iWon)
                {
                    Enqueue("╔═══════════════════╗", ConsoleColor.Green);
                    Enqueue("║    GANASTE!  :)   ║", ConsoleColor.Green);
                    Enqueue("╚═══════════════════╝", ConsoleColor.Green);
                }
                else
                {
                    Enqueue("╔═══════════════════╗", ConsoleColor.Red);
                    Enqueue("║   PERDISTE!  :(   ║", ConsoleColor.Red);
                    Enqueue("╚═══════════════════╝", ConsoleColor.Red);
                }
                Enqueue($"  Victorias: {_wins}   Derrotas: {_losses}   Empates: {_draws}", ConsoleColor.DarkGray);
                Enqueue("  Usa /reset para jugar de nuevo.", ConsoleColor.DarkGray);
                return true;
            }
            if (IsDraw())
            {
                _draws++;
                Enqueue("╔═══════════════════╗", ConsoleColor.Yellow);
                Enqueue("║     EMPATE!  :|   ║", ConsoleColor.Yellow);
                Enqueue("╚═══════════════════╝", ConsoleColor.Yellow);
                Enqueue($"  Victorias: {_wins}   Derrotas: {_losses}   Empates: {_draws}", ConsoleColor.DarkGray);
                Enqueue("  Usa /reset para jugar de nuevo.", ConsoleColor.DarkGray);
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

        private void DoResetBoard()
        {
            _board = new char[3, 3];
            _myTurn = false;
            _gameOver = false;
        }

        private async Task SendChatAsync(string text)
        {
            if (_handler == null || !_handler.IsConnected)
            {
                Enqueue("Sin conexion al servidor.", ConsoleColor.Red);
                return;
            }
            try
            {
                await _handler.SendMessageAsync(new Message
                {
                    Sender = "CLIENTE",
                    Content = text,
                    MessageType = MessageType.Text
                });
                Enqueue($"[{DateTime.Now:HH:mm:ss}] Tu: {text}", ConsoleColor.Cyan);
            }
            catch (Exception ex)
            {
                Enqueue($"Error al enviar: {ex.Message}", ConsoleColor.Red);
            }
        }

        private async Task SendResetAsync()
        {
            DoResetBoard();
            EnqueueBoard();
            Enqueue("Partida reiniciada. El servidor (X) mueve primero.", ConsoleColor.Yellow);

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

        private Task OnMessageReceived(Message msg)
        {
            switch (msg.MessageType)
            {
                case MessageType.Text:
                    Enqueue($"[{msg.Timestamp:HH:mm:ss}] Servidor: {msg.Content}", ConsoleColor.Green);
                    break;
                case MessageType.GameMove:
                    HandleServerMove(msg.Content);
                    break;
                case MessageType.GameReset:
                    DoResetBoard();
                    Enqueue("El servidor reinicio la partida. El mueve primero.", ConsoleColor.Yellow);
                    EnqueueBoard();
                    break;
            }
            return Task.CompletedTask;
        }

        private Task OnConnectionStatusChanged(bool connected, string info)
        {
            if (!connected)
            {
                _connected = false;
                Enqueue($"[DESCONECTADO] {info}", ConsoleColor.Red);
            }
            return Task.CompletedTask;
        }

        private Task OnErrorOccurred(Exception ex, string context)
        {
            Enqueue($"[ERROR] {context}: {ex.Message}", ConsoleColor.Red);
            return Task.CompletedTask;
        }

        private void EnqueueBoard()
        {
            Enqueue("", ConsoleColor.White);
            Enqueue("  TABLERO   [ X = Servidor Windows ]   [ O = Tu (Ubuntu) ]", ConsoleColor.White);
            Enqueue("", ConsoleColor.White);
            Enqueue("          col 0     col 1     col 2", ConsoleColor.DarkGray);
            Enqueue("       +─────────+─────────+─────────+", ConsoleColor.DarkGray);

            for (int r = 0; r < 3; r++)
            {
                string row = $"  fila {r} |";
                for (int c = 0; c < 3; c++)
                {
                    char cell = _board[r, c];
                    string sym = cell == '\0' ? "   " : (cell == 'X' ? " X " : " O ");
                    row += $"  {sym}   |";
                }
                Enqueue(row, ConsoleColor.White);
                Enqueue("       +─────────+─────────+─────────+", ConsoleColor.DarkGray);
            }
            Enqueue("", ConsoleColor.White);
        }

        private void Enqueue(string text, ConsoleColor color = ConsoleColor.White)
            => _outputQueue.Enqueue((text, color));

        private void FlushQueue()
        {
            while (_outputQueue.TryDequeue(out var item))
            {
                Console.ForegroundColor = item.color;
                Console.WriteLine(item.text);
                Console.ResetColor();
            }
        }
    }
}
