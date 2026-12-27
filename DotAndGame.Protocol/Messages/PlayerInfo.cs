namespace DotAndGame.Protocol;

public record PlayerInfo(string Name, int Avatar, bool Ready, bool Online)
{
    public const int AvatarCount = 12;

    public static bool ValidAvatar(int index) => index >= 0 && index < AvatarCount;

    public static bool ValidName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 16 || name.Trim() != name)
        {
            return false;
        }

        return name.All(c => char.IsLetterOrDigit(c) || " _-".Contains(c));
    }
}
