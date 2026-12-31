using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Shuttle.Pigeon.Tests;

/// <summary>
///     Accepts a single SMTP connection on the loopback address and records the commands that it receives.
/// </summary>
public sealed class SmtpServerStub : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly Task _session;

    public SmtpServerStub(bool authenticationSupported)
    {
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _session = AcceptAsync(authenticationSupported);
    }

    public List<string> Commands { get; } = [];
    public string Data { get; private set; } = string.Empty;
    public int Port { get; }

    public void Dispose()
    {
        _listener.Dispose();
    }

    public Task WaitAsync()
    {
        return _session.WaitAsync(TimeSpan.FromSeconds(10));
    }

    private async Task AcceptAsync(bool authenticationSupported)
    {
        using var client = await _listener.AcceptTcpClientAsync();
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false));

        writer.NewLine = "\r\n";
        writer.AutoFlush = true;

        await writer.WriteLineAsync("220 localhost");

        while (await reader.ReadLineAsync() is { } command)
        {
            Commands.Add(command);

            switch (command.Split(' ')[0].ToUpperInvariant())
            {
                case "EHLO":
                {
                    await writer.WriteLineAsync(authenticationSupported ? "250-localhost\r\n250 AUTH PLAIN" : "250 localhost");
                    break;
                }
                case "AUTH":
                {
                    await writer.WriteLineAsync("235 authenticated");
                    break;
                }
                case "DATA":
                {
                    await writer.WriteLineAsync("354 continue");

                    var data = new StringBuilder();

                    while (await reader.ReadLineAsync() is { } line && line != ".")
                    {
                        data.AppendLine(line);
                    }

                    Data = data.ToString();

                    await writer.WriteLineAsync("250 accepted");
                    break;
                }
                case "QUIT":
                {
                    await writer.WriteLineAsync("221 bye");
                    return;
                }
                default:
                {
                    await writer.WriteLineAsync("250 ok");
                    break;
                }
            }
        }
    }
}
