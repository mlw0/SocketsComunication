using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SocketCommunication.Common
{
    public class SocketCommunicationHandler : CommunicationHandlerBase
    {
        private TcpClient? _tcpClient;
        private NetworkStream? _networkStream;
        private CancellationTokenSource _cancellationTokenSource;
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
        private readonly SemaphoreSlim _receiveLock = new SemaphoreSlim(1, 1);
        private bool _isConnected;
        private string _localEndPoint;
        private string _remoteEndPoint;

        public override bool IsConnected => _isConnected;
        public override string LocalEndPoint => _localEndPoint;
        public override string RemoteEndPoint => _remoteEndPoint;

        public SocketCommunicationHandler(TcpClient tcpClient)
        {
            _tcpClient = tcpClient;
            _networkStream = tcpClient.GetStream();
            _localEndPoint = _tcpClient.Client.LocalEndPoint?.ToString() ?? "";
            _remoteEndPoint = _tcpClient.Client.RemoteEndPoint?.ToString() ?? "";
            _isConnected = true;
            _cancellationTokenSource = new CancellationTokenSource();
        }

        public SocketCommunicationHandler()
        {
            _cancellationTokenSource = new CancellationTokenSource();
            _localEndPoint = "";
            _remoteEndPoint = "";
        }

        public async Task ConnectAsync(string host, int port)
        {
            try
            {
                _tcpClient = new TcpClient();
                await _tcpClient.ConnectAsync(host, port).ConfigureAwait(false);
                _networkStream = _tcpClient.GetStream();
                _localEndPoint = _tcpClient.Client.LocalEndPoint?.ToString() ?? "";
                _remoteEndPoint = _tcpClient.Client.RemoteEndPoint?.ToString() ?? "";
                _isConnected = true;
                await RaiseConnectionStatusChangedAsync(true, $"Conectado a {host}:{port}");
            }
            catch (Exception ex)
            {
                await RaiseErrorAsync(ex, $"Error conectando a {host}:{port}");
                throw;
            }
        }

        public override async Task StartAsync()
        {
            if (_isConnected)
            {
                _ = Task.Run(ReceiveMessagesBackgroundAsync);
                await RaiseConnectionStatusChangedAsync(true, "Comunicacion iniciada");
            }
        }

        public override async Task StopAsync()
        {
            try
            {
                _isConnected = false;
                _cancellationTokenSource?.Cancel();
                _networkStream?.Close();
                _networkStream?.Dispose();
                _tcpClient?.Close();
                _tcpClient?.Dispose();
                await RaiseConnectionStatusChangedAsync(false, "Conexion cerrada");
            }
            catch (Exception ex)
            {
                await RaiseErrorAsync(ex, "StopAsync");
            }
        }

        public override async Task SendMessageAsync(Message message)
        {
            if (!_isConnected)
                throw new InvalidOperationException("No hay conexion establecida");

            await _sendLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (_networkStream == null || !_networkStream.CanWrite)
                    throw new InvalidOperationException("Stream no disponible");

                string json = JsonSerializer.Serialize(message);
                byte[] msgBytes = Encoding.UTF8.GetBytes(json);
                byte[] lenBytes = BitConverter.GetBytes(msgBytes.Length);

                await _networkStream.WriteAsync(lenBytes, 0, 4).ConfigureAwait(false);
                await _networkStream.WriteAsync(msgBytes, 0, msgBytes.Length).ConfigureAwait(false);
                await _networkStream.FlushAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _isConnected = false;
                await RaiseErrorAsync(ex, "SendMessageAsync");
                throw;
            }
            finally
            {
                _sendLock.Release();
            }
        }

        public override async Task<Message> ReceiveMessageAsync()
        {
            if (!_isConnected)
                throw new InvalidOperationException("No hay conexion establecida");

            await _receiveLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (_networkStream == null || !_networkStream.CanRead)
                    throw new InvalidOperationException("Stream no disponible");

                byte[] lenBytes = new byte[4];
                int total = 0;
                while (total < 4)
                {
                    int read = await _networkStream.ReadAsync(lenBytes, total, 4 - total).ConfigureAwait(false);
                    if (read == 0) { _isConnected = false; throw new IOException("Conexion cerrada por el remoto"); }
                    total += read;
                }

                int msgLen = BitConverter.ToInt32(lenBytes, 0);
                byte[] msgBytes = new byte[msgLen];
                total = 0;
                while (total < msgLen)
                {
                    int read = await _networkStream.ReadAsync(msgBytes, total, msgLen - total).ConfigureAwait(false);
                    if (read == 0) { _isConnected = false; throw new IOException("Conexion cerrada por el remoto"); }
                    total += read;
                }

                return JsonSerializer.Deserialize<Message>(Encoding.UTF8.GetString(msgBytes))!;
            }
            catch (IOException)
            {
                _isConnected = false;
                throw;
            }
            catch (Exception ex)
            {
                _isConnected = false;
                await RaiseErrorAsync(ex, "ReceiveMessageAsync");
                throw;
            }
            finally
            {
                _receiveLock.Release();
            }
        }

        private async Task ReceiveMessagesBackgroundAsync()
        {
            try
            {
                while (_isConnected && !_cancellationTokenSource.Token.IsCancellationRequested)
                {
                    try
                    {
                        var msg = await ReceiveMessageAsync().ConfigureAwait(false);
                        if (msg != null)
                            await RaiseMessageReceivedAsync(msg).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) { break; }
                    catch (IOException)
                    {
                        _isConnected = false;
                        await RaiseConnectionStatusChangedAsync(false, "Conexion perdida");
                        break;
                    }
                    catch (InvalidOperationException) { break; }
                }
            }
            catch (Exception ex)
            {
                await RaiseErrorAsync(ex, "ReceiveMessagesBackgroundAsync");
            }
        }
    }
}
