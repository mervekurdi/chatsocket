using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using System;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;
using Tmds.DBus.Protocol;

namespace ChatClientGUI;

public partial class MainWindow : Window
{
    TcpClient? _client;
    StreamReader? _reader;
    StreamWriter? _writer;

    public MainWindow()
    {
        InitializeComponent();

        
        ServerIP.Text = ServerIP.Text?.Length > 0 ? ServerIP.Text : "127.0.0.1";
        ServerPort.Text = ServerPort.Text?.Length > 0 ? ServerPort.Text : "5050";

        ConnectBtn.Click += async (_, _) => await ConnectAsync();
        SendBtn.Click += async (_, _) => await SendAsync();

        
        MessageBox.KeyDown += async (_, e) =>
        {
            if (e.Key == Key.Enter && !e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            {
                e.Handled = true;
                await SendAsync();
            }
        };
    }

    async Task ConnectAsync()
    {
        try
        {
            var ip = string.IsNullOrWhiteSpace(ServerIP.Text) ? "127.0.0.1" : ServerIP.Text!.Trim();
            var port = int.TryParse(ServerPort.Text, out var p) ? p : 5050;

            _client = new TcpClient();
            await _client.ConnectAsync(ip, port);

            var stream = _client.GetStream();
            _reader = new StreamReader(stream);
            _writer = new StreamWriter(stream) { AutoFlush = true };

            Append($"✅ Connected to {ip}:{port}");

            
            var nick = NickBox.Text?.Trim();
            if (!string.IsNullOrEmpty(nick))
            {
                await _writer.WriteLineAsync($"/nick {nick}");
            }

            
            ServerIP.IsEnabled = ServerPort.IsEnabled = NickBox.IsEnabled = false;
            ConnectBtn.IsEnabled = false;

            
            _ = Task.Run(async () =>
            {
                try
                {
                    while (true)
                    {
                        var line = await _reader!.ReadLineAsync();
                        if (line is null) break;
                        Append(line);
                    }
                }
                catch { /* ignore */ }
                finally
                {
                    Append("❌ Disconnected.");
                    Dispatcher.UIThread.Post(() =>
                    {
                        ServerIP.IsEnabled = ServerPort.IsEnabled = NickBox.IsEnabled = true;
                        ConnectBtn.IsEnabled = true;
                    });
                }
            });
        }
        catch (Exception ex)
        {
            Append($"❌ Failed to connect ({ex.Message})");
        }
    }

    async Task SendAsync()
    {
        var text = MessageBox.Text?.Trim();
        if (string.IsNullOrEmpty(text) || _writer is null) return;

        try
        {
            await _writer.WriteLineAsync(text);

            
            Append($"You: {text}");

            MessageBox.Text = string.Empty;
        }
        catch (Exception ex)
        {
            Append($"❌ Send failed ({ex.Message})");
        }
    }

    void Append(string line)
    {
        Dispatcher.UIThread.Post(() =>
        {
            ChatBox.Text += (ChatBox.Text?.Length > 0 ? "\n" : "") + line;
            ChatScroll.ScrollToEnd();
        });
    }
}
