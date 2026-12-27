using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace DotAndGame.Protocol;

public record ServerInfo(string Name, int Count, int Port, string Address = "", long Delay = 0)
{
    public const int DiscoveryPort = 39741;

    public static async Task<List<ServerInfo>> FindAsync()
    {
        using var udp = new UdpClient(0)
        {
            EnableBroadcast = true
        };
        using var stop = new CancellationTokenSource(1300);
        long start = Environment.TickCount64;
        var found = new List<ServerInfo>();
        foreach (var address in new[] { IPAddress.Broadcast, IPAddress.Loopback })
        {
            try
            {
                await udp.SendAsync("DAG3"u8.ToArray(), new IPEndPoint(address, DiscoveryPort));
            }
            catch (SocketException) when (address.Equals(IPAddress.Broadcast))
            {
                // Даже без маршрута рассылки можно найти стол на этом компьютере.
            }
        }

        try
        {
            while (true)
            {
                var response = await udp.ReceiveAsync(stop.Token);
                if (response.Buffer.Length > 512)
                {
                    continue;
                }

                try
                {
                    var info = JsonSerializer.Deserialize<ServerInfo>(response.Buffer);
                    if (info == null || !PlayerInfo.ValidName(info.Name) || info.Port < 1 || info.Port > 65535 || info.Count is < 0 or > 4)
                    {
                        continue;
                    }
                    var ip = response.RemoteEndPoint.Address.ToString();
                    if (!found.Any(server => server.Address == ip && server.Port == info.Port))
                    {
                        found.Add(info with { Address = ip, Delay = Environment.TickCount64 - start });
                    }
                }
                catch (JsonException ex)
                {
                    System.Diagnostics.Trace.WriteLine(ex.Message);
                }
            }
        }
        catch (OperationCanceledException)
        {
            return found;
        }
    }
}
