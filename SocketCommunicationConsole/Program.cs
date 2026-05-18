using System;
using System.Threading.Tasks;
using SocketCommunicationConsole.Client;

namespace SocketCommunicationConsole
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("╔══════════════════════════════════════════════╗");
            Console.WriteLine("║    SOCKET COMMUNICATION  -  CLIENTE LINUX    ║");
            Console.WriteLine("║         Chat + Tres en Raya  |  net8.0       ║");
            Console.WriteLine("╚══════════════════════════════════════════════╝");
            Console.ResetColor();
            Console.WriteLine();

            string host = "localhost";
            int port = 5000;

            if (args.Length >= 1) host = args[0];
            if (args.Length >= 2 && int.TryParse(args[1], out int p)) port = p;

            if (args.Length == 0)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write("Host del servidor (Enter = localhost): ");
                Console.ResetColor();
                string? h = Console.ReadLine()?.Trim();
                if (!string.IsNullOrEmpty(h)) host = h;

                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write("Puerto (Enter = 5000): ");
                Console.ResetColor();
                string? ps = Console.ReadLine()?.Trim();
                if (!string.IsNullOrEmpty(ps) && int.TryParse(ps, out int pp)) port = pp;
            }

            Console.WriteLine();
            var client = new ConsoleClient(host, port);
            await client.RunAsync();
        }
    }
}
