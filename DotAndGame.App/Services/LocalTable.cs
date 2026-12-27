namespace DotAndGame.App.Services;

// Процессы одного приложения видят общий временный каталог Mac Catalyst.
// В приглашении только порт loopback и публичный отпечаток сертификата.
internal static class LocalTable
{
    private static string Ticket(Guid table, int seat) =>
        Path.Combine(Path.GetTempPath(), $"dotandgame-{table:N}-{seat}.txt");

    public static async Task InviteAsync(Guid table, int seat, int port, string pin)
    {
        string path = Ticket(table, seat);
        await File.WriteAllTextAsync(path + ".tmp", $"{port} {pin}");
        File.Move(path + ".tmp", path);
    }

    public static async Task<(int Port, string Pin)> WaitAsync(Guid table, int seat)
    {
        string path = Ticket(table, seat);
        long deadline = Environment.TickCount64 + 60000;
        while (!File.Exists(path))
        {
            if (Environment.TickCount64 >= deadline)
            {
                throw new TimeoutException($"Игрок {seat - 1} не подключился. Проверьте предыдущее окно.");
            }
            await Task.Delay(150);
        }

        var fields = (await File.ReadAllTextAsync(path)).Split(' ');
        File.Delete(path);
        if (fields.Length != 2 || !int.TryParse(fields[0], out int port) || port is < 1 or > 65535 ||
            fields[1].Length != 64 || !fields[1].All(Uri.IsHexDigit))
        {
            throw new InvalidDataException("Проверьте параметры локального стола.");
        }
        return (port, fields[1]);
    }
}
