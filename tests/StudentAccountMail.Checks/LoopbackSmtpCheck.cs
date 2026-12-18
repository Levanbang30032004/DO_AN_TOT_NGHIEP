using System.Net;
using System.Net.Sockets;
using System.Text;
using DoAnTotNghiep.Features.Notifications.Services;

namespace StudentAccountMailChecks;

internal static class LoopbackSmtpCheck
{
    public static async Task<bool> RunAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var endpoint = new TcpListener(IPAddress.Loopback, 0);
        endpoint.Start();
        var port = ((IPEndPoint)endpoint.LocalEndpoint).Port;
        var capture = ReadSmtpAsync(endpoint, timeout.Token);
        await new SystemSmtpTransport().SendAsync(
            new("127.0.0.1", port, "fixture@example.invalid", null, null, false),
            new("recipient@example.invalid", "synthetic fixture", "<p>HTML_FIXTURE</p>", "TEXT_FIXTURE"), timeout.Token);
        var (wire, envelopes) = await capture;
        return envelopes.Count == 1 && envelopes[0].Contains("recipient@example.invalid", StringComparison.OrdinalIgnoreCase) &&
            wire.Contains("multipart/alternative", StringComparison.OrdinalIgnoreCase) &&
            wire.Contains("text/html", StringComparison.OrdinalIgnoreCase) &&
            wire.Contains("text/plain", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<(string Wire, List<string> Envelopes)> ReadSmtpAsync(TcpListener endpoint, CancellationToken cancellation)
    {
        using var connection = await endpoint.AcceptTcpClientAsync(cancellation);
        using var stream = connection.GetStream();
        using var input = new StreamReader(stream);
        using var output = new StreamWriter(stream) { AutoFlush = true, NewLine = "\r\n" };
        await output.WriteLineAsync("220 synthetic loopback SMTP");
        var message = new StringBuilder();
        var envelopes = new List<string>();
        while (await input.ReadLineAsync(cancellation) is { } line)
        {
            if (line.StartsWith("RCPT TO:", StringComparison.OrdinalIgnoreCase)) envelopes.Add(line);
            if (line == "DATA")
            {
                await output.WriteLineAsync("354 Write data");
                while (await input.ReadLineAsync(cancellation) is { } content && content != ".")
                    message.AppendLine(content);
            }
            if (line == "QUIT")
            {
                await output.WriteLineAsync("221 Bye");
                break;
            }
            await output.WriteLineAsync("250 OK");
        }
        return (message.ToString(), envelopes);
    }
}
