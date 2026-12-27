using System.Security.Cryptography;
using DotAndGame.Protocol;

namespace DotAndGame.Server;

// Место сохраняется при разрыве TCP. При возврате меняется только Session.
internal sealed class LobbyMember
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Secret { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public HashSet<Guid> Seen { get; } = [];
    public PlayerInfo Profile { get; set; }
    public ClientSession? Session { get; set; }
    public long LostAt { get; set; }

    public LobbyMember(PlayerInfo profile, ClientSession session)
    {
        Profile = profile;
        Session = session;
    }
}
