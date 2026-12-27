using DotAndGame.Server;
using DotAndGame.Core;

int port = 39740;
if (args.Length > 0 && (!int.TryParse(args[0], out port) || port < 0 || port > 65535))
{
    Console.Error.WriteLine("Укажите порт от 0 до 65535. Ноль означает свободный порт.");
    return 1;
}

try
{
    await using var server = new GameServer(port, lan: args.Contains("--lan"));
    Console.WriteLine(CardCatalog.Label);
    Console.WriteLine($"TCP {server.Port}");
    Console.WriteLine($"SHA256 {server.Pin}");
    Console.WriteLine($"HOST {server.HostKey}");
    Console.WriteLine("HOST вводит только первый игрок. Для остановки нажмите Enter.");
    Console.ReadLine();
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}
