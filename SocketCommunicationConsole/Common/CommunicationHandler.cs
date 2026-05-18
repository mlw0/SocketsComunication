using System;
using System.Threading.Tasks;

namespace SocketCommunication.Common
{
    public delegate Task MessageReceivedDelegate(Message message);
    public delegate Task ConnectionStatusDelegate(bool isConnected, string info);
    public delegate Task ErrorOccurredDelegate(Exception ex, string context);

    public interface ICommunicationHandler
    {
        event MessageReceivedDelegate OnMessageReceived;
        event ConnectionStatusDelegate OnConnectionStatusChanged;
        event ErrorOccurredDelegate OnErrorOccurred;

        bool IsConnected { get; }
        string LocalEndPoint { get; }
        string RemoteEndPoint { get; }

        Task StartAsync();
        Task StopAsync();
        Task SendMessageAsync(Message message);
        Task<Message> ReceiveMessageAsync();
    }

    public abstract class CommunicationHandlerBase : ICommunicationHandler
    {
        public event MessageReceivedDelegate? OnMessageReceived;
        public event ConnectionStatusDelegate? OnConnectionStatusChanged;
        public event ErrorOccurredDelegate? OnErrorOccurred;

        public abstract bool IsConnected { get; }
        public abstract string LocalEndPoint { get; }
        public abstract string RemoteEndPoint { get; }

        public abstract Task StartAsync();
        public abstract Task StopAsync();
        public abstract Task SendMessageAsync(Message message);
        public abstract Task<Message> ReceiveMessageAsync();

        protected async Task RaiseMessageReceivedAsync(Message message)
        {
            try
            {
                if (OnMessageReceived != null)
                    await OnMessageReceived(message).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                await RaiseErrorAsync(ex, "OnMessageReceived");
            }
        }

        protected async Task RaiseConnectionStatusChangedAsync(bool isConnected, string info)
        {
            try
            {
                if (OnConnectionStatusChanged != null)
                    await OnConnectionStatusChanged(isConnected, info).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                await RaiseErrorAsync(ex, "OnConnectionStatusChanged");
            }
        }

        protected async Task RaiseErrorAsync(Exception ex, string context)
        {
            try
            {
                if (OnErrorOccurred != null)
                    await OnErrorOccurred(ex, context).ConfigureAwait(false);
            }
            catch (Exception inner)
            {
                Console.WriteLine($"Error interno: {inner.Message}");
            }
        }
    }
}
