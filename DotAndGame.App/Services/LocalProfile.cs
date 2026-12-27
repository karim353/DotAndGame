using DotAndGame.Protocol;

namespace DotAndGame.App.Services;

internal static class LocalProfile
{
    public static (string Name, int Avatar) Load(string profile)
    {
        bool numbered = int.TryParse(profile, out int seat);
        string name = Preferences.Get("name" + profile, numbered ? "Игрок " + seat : "Луна");
        int avatar = Preferences.Get("avatar" + profile, numbered ? seat - 1 : 0);
        return (name, PlayerInfo.ValidAvatar(avatar) ? avatar : 0);
    }

    public static void Save(string profile, string name, int avatar)
    {
        Preferences.Set("name" + profile, name);
        Preferences.Set("avatar" + profile, avatar);
    }
}
