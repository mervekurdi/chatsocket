using System.Net.Sockets;
using System.Text;

string host = "127.0.0.1";
int port = 5000;

if (args.Length >= 1) host = args[0];
if (args.Length >= 2 && int.TryParse(args[1], out var p)) port = p;

Console.WriteLine($"Connecting to {host}:{port} ...");
using var client = new TcpClient();

try { await client.ConnectAsync(host, port); }
catch (Exception ex) { Console.WriteLine($"Failed to connect: {ex.Message}"); return; }

using var stream = client.GetStream();
using var reader = new StreamReader(stream, Encoding.UTF8);
using var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

Console.WriteLine("Connected. Type messages and press Enter.");
Console.WriteLine("Commands: /nick <name>, /quit");

var receiveTask = Task.Run(async () =>
{
    try
    {
        while (true)
        {
            var line = await reader.ReadLineAsync();
            if (line == null) break;
            Console.WriteLine(line);
        }
    }
    catch (IOException) { }
});

while (true)
{
    var line = Console.ReadLine();
    if (line == null) break;

    await writer.WriteLineAsync(line);

    if (line.Equals("/quit", StringComparison.OrdinalIgnoreCase))
        break;
}

try { client.Close(); } catch { }
Console.WriteLine("Disconnected.");
