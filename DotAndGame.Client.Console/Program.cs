using DotAndGame.Client;
using DotAndGame.Client.Console;
using DotAndGame.Server;

if (args is ["--bots"])
{
    try
    {
        await using var server = new GameServer();
        GameClient Client(string name, int seat) =>
            new("127.0.0.1", server.Port, server.Pin, name, seat, seat == 0 ? server.HostKey : null);

        await using var host = Client("Игрок", 0);
        await using var first = new Bot(Client("Луна", 1));
        await using var second = new Bot(Client("Веста", 2));
        await using var third = new Bot(Client("Орион", 3));
        await new ConsoleTable(host).RunAsync(first, second, third);
        return 0;
    }
    catch (Exception error)
    {
        Console.Error.WriteLine(error.Message);
        return 1;
    }
}

if (args.Length != 4 || !int.TryParse(args[1], out int port) || port < 1 || port > 65535)
{
    Console.Error.WriteLine("Для игры с ботами укажите --bots. Для сети укажите адрес, порт, SHA256 и имя.");
    return 1;
}

Console.WriteLine("Ключ HOST для первого места, Enter для гостя");
string? key = Console.ReadLine();
await using var client = new GameClient(args[0], port, args[2], args[3], 0, string.IsNullOrEmpty(key) ? null : key);
var table = new ConsoleTable(client);
try
{
    await table.RunAsync();
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}
