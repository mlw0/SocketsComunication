using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using SocketCommunication.Common;

namespace SocketCommunication.Server
{
    public class SocketServer
    {
        private TcpListener _tcpListener;
        private CancellationTokenSource _cancellationTokenSource;
        private readonly int _port;
        private bool _isRunning;

        public delegate Task ClientConnectedDelegate(SocketCommunicationHandler clientHandler);
        public event ClientConnectedDelegate OnClientConnected;

        public delegate Task ServerErrorDelegate(Exception ex, string context);
        public event ServerErrorDelegate OnServerError;

        public bool IsRunning => _isRunning;
        public int Port => _port;

        public SocketServer(int port)
        {
            _port = port;
            _cancellationTokenSource = new CancellationTokenSource();
        }

        public async Task StartAsync()
        {
            try
            {
                _tcpListener = new TcpListener(IPAddress.Any, _port);
                _tcpListener.Start();
                _isRunning = true;
                _ = AcceptClientsBackgroundAsync();
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                await RaiseServerErrorAsync(ex, "StartAsync");
                throw;
            }
        }

        public async Task StopAsync()
        {
            try
            {
                _isRunning = false;
                _cancellationTokenSource?.Cancel();
                _tcpListener?.Stop();
                _tcpListener = null;
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                await RaiseServerErrorAsync(ex, "StopAsync");
            }
        }

        private async Task AcceptClientsBackgroundAsync()
        {
            try
            {
                while (_isRunning && !_cancellationTokenSource.Token.IsCancellationRequested)
                {
                    try
                    {
                        TcpClient tcpClient = await _tcpListener.AcceptTcpClientAsync().ConfigureAwait(false);
                        var handler = new SocketCommunicationHandler(tcpClient);
                        if (OnClientConnected != null)
                            await OnClientConnected(handler).ConfigureAwait(false);
                    }
                    catch (ObjectDisposedException) { break; }
                    catch (Exception ex)
                    {
                        await RaiseServerErrorAsync(ex, "AcceptClient");
                    }
                }
            }
            catch (Exception ex)
            {
                await RaiseServerErrorAsync(ex, "AcceptClientsBackgroundAsync");
            }
        }

        private async Task RaiseServerErrorAsync(Exception ex, string context)
        {
            try
            {
                if (OnServerError != null)
                    await OnServerError(ex, context).ConfigureAwait(false);
            }
            catch (Exception inner)
            {
                Console.WriteLine($"Error interno servidor: {inner.Message}");
            }
        }
    }
}
