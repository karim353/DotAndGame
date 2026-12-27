using System.Security.Cryptography;
using System.Text.Json;
using DotAndGame.Core;
using DotAndGame.Protocol;

namespace DotAndGame.Server;

internal sealed class Lobby
{
    private readonly List<LobbyMember> _members = [];
    private readonly int _port;
    private readonly int? _seed;
    private const long ReconnectWindow = 120000;
    private readonly TurnTimer _timer = new();
    private readonly Func<long> _clock;
    private GameEngine? _game;
    private long _revision;
    private int _lastEvent;
    private volatile ServerInfo? _advertisement;
    public string HostKey { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public ServerInfo? Advertisement => _advertisement;
    private bool Paused => _game != null && _game.Winner == null && _members.Any(member => member.Session == null);

    public Lobby(int port, int? seed, Func<long>? clock = null)
    {
        _port = port;
        _seed = seed;
        // Можно подставить часы в тесте, не ожидая реальные две минуты.
        _clock = clock ?? (() => Environment.TickCount64);
    }

    // Вызовы Handle и Tick выполняет один читатель очереди GameServer.
    public void Handle(ClientSession session, NetworkMessage? message)
    {
        int index = _members.FindIndex(member => member.Session == session);
        if (message == null)
        {
            if (index >= 0)
            {
                var member = _members[index];
                member.Session = null;
                member.LostAt = _clock();
                member.Profile = member.Profile with
                {
                    Online = false
                };
                Broadcast();
            }

            return;
        }

        try
        {
            if (index < 0)
            {
                Login(session, message);
                return;
            }

            if (message.Type == MessageType.Ping)
            {
                session.Post(NetworkMessage.Create(MessageType.Pong, message.Read<PingMessage>()));
                return;
            }

            HandleCommand(session, index, message);
        }
        catch (JsonException)
        {
            session.Error("Некорректные данные сообщения");
        }
    }

    private void Login(ClientSession session, NetworkMessage message)
    {
        // Резерв может истечь между двумя вызовами Tick.
        ExpireGuests();
        LobbyMember? member;
        if (message.Type == MessageType.Reconnect)
        {
            var request = message.Read<ReconnectMessage>();
            if (!CheckCatalog(session, request.CatalogHash))
            {
                return;
            }

            member = _members.Find(item => item.Id == request.Session && item.Secret == request.Secret);
            if (member == null || member.Session != null)
            {
                session.Error("Место недоступно или уже занято");
                return;
            }

            member.Session = session;
            member.Profile = member.Profile with
            {
                Online = true
            };
        }
        else if (message.Type == MessageType.Join)
        {
            var request = message.Read<JoinMessage>();
            if (!CheckCatalog(session, request.CatalogHash))
            {
                return;
            }

            if (!PlayerInfo.ValidName(request.Name) || !PlayerInfo.ValidAvatar(request.Avatar))
            {
                session.Error("Проверьте имя и аватар");
                return;
            }

            if (_members.Count == 0 && request.HostKey != HostKey)
            {
                session.Error("Хост ещё не вошёл");
                return;
            }

            if (_members.Count == 4 || _game != null)
            {
                session.Error("Нет свободных мест");
                return;
            }

            if (_members.Any(item => string.Equals(item.Profile.Name, request.Name, StringComparison.OrdinalIgnoreCase)))
            {
                session.Error("Имя уже занято");
                return;
            }

            var profile = new PlayerInfo(request.Name, request.Avatar, false, true);
            member = new LobbyMember(profile, session);
            _members.Add(member);
        }
        else
        {
            session.Error("Сначала войдите в лобби");
            return;
        }

        var welcome = new WelcomeMessage(member.Id, member.Secret, CardCatalog.Fingerprint);
        session.Post(NetworkMessage.Create(MessageType.Welcome, welcome));
        Broadcast();
    }

    private static bool CheckCatalog(ClientSession session, string? hash)
    {
        if (hash == CardCatalog.Fingerprint)
        {
            return true;
        }

        session.Error("Наборы карт не совпадают. Проверьте версии приложения.");
        return false;
    }

    private void HandleCommand(ClientSession session, int index, NetworkMessage message)
    {
        bool accepted;
        switch (message.Type)
        {
            case MessageType.PlayCard:
                var card = message.Read<PlayCardMessage>();
                if (!FirstRequest(index, card.Id))
                {
                    return;
                }

                accepted = Play(index, card.Revision, new Move(MoveType.PlayCard, card.Card, card.Target));
                break;
            case MessageType.Move:
                var command = message.Read<MoveMessage>();
                if (!FirstRequest(index, command.Id))
                {
                    return;
                }

                accepted = command.Move.Type != MoveType.PlayCard && Play(index, command.Revision, command.Move);
                break;
            default:
                var lobby = message.Read<LobbyMessage>();
                if (!FirstRequest(index, lobby.Id))
                {
                    return;
                }

                accepted = ChangeLobby(index, message.Type, lobby.Value);
                break;
        }

        if (!accepted)
        {
            session.Error("Действие недоступно. Проверьте очередь и цель.");
            return;
        }

        Broadcast();
    }

    private bool FirstRequest(int index, Guid id)
    {
        var member = _members[index];
        if (id == Guid.Empty || !member.Seen.Add(id))
        {
            member.Session!.Error("Повтор команды");
            return false;
        }

        return true;
    }

    private bool ChangeLobby(int index, MessageType type, int value)
    {
        var member = _members[index];
        switch (type)
        {
            case MessageType.LeaveLobby when index > 0:
                _members.RemoveAt(index);
                Reset();
                member.Session!.Stop();
                return true;
            case MessageType.Ready when _game == null && value is 0 or 1:
                member.Profile = member.Profile with
                {
                    Ready = value == 1
                };
                return true;
            case MessageType.Settings when _game == null && index == 0:
                return _timer.Configure(value);
            case MessageType.StartGame when _game == null && index == 0:
                if (_members.Count != 4 || _members.Any(item => !item.Profile.Ready || !item.Profile.Online))
                {
                    return false;
                }

                _game = new GameEngine(_seed);
                _lastEvent = 0;
                _timer.Refresh(_game, true);
                return true;
            case MessageType.Lobby when index == 0 && _game?.Winner != null:
                Reset();
                return true;
            default:
                return false;
        }
    }

    private void Reset()
    {
        _game = null;
        foreach (var member in _members)
        {
            member.Profile = member.Profile with
            {
                Ready = false
            };
        }
    }

    private bool Play(int index, long revision, Move move)
    {
        if (_game == null || Paused || revision != _revision)
        {
            return false;
        }

        int round = _game.Round;
        if (!_game.Apply(index, move))
        {
            return false;
        }

        _timer.Refresh(_game, round != _game.Round);
        return true;
    }

    private bool ExpireGuests()
    {
        long now = _clock();
        bool expired = false;

        // Первое место — хост. Остальные проверяем с конца, чтобы индексы не сдвигались.
        for (int i = _members.Count - 1; i >= 1; i--)
        {
            var member = _members[i];
            if (member.Session == null && now - member.LostAt >= ReconnectWindow)
            {
                _members.RemoveAt(i);
                expired = true;
            }
        }

        if (expired)
        {
            Reset();
            Broadcast();
        }

        return expired;
    }

    public void Tick()
    {
        if (ExpireGuests())
        {
            return;
        }

        if (_game == null || Paused || _timer.Seconds <= 0)
        {
            return;
        }

        if (!_timer.Tick())
        {
            var time = NetworkMessage.Create(MessageType.Time, new TimeMessage(_revision, _timer.Seconds));
            foreach (var member in _members)
            {
                member.Session?.Post(time);
            }

            return;
        }

        do
        {
            var moves = _game.View(_game.Actor).Legal;
            var fallback = moves.FirstOrDefault(move => move.Type is MoveType.PassReaction or MoveType.Skip or MoveType.DrawCard);
            Play(_game.Actor, _revision, fallback ?? moves[0]);
        }
        while (_game.Winner == null && _timer.TurnExpired);
        Broadcast();
    }

    private MessageType StateType()
    {
        if (_game == null)
        {
            return MessageType.LobbyState;
        }

        if (_game.Winner != null)
        {
            return MessageType.GameOver;
        }

        return Paused ? MessageType.GamePaused : MessageType.GameState;
    }

    private void Broadcast()
    {
        _revision++;
        var profiles = _members.Select(member => member.Profile).ToArray();
        _advertisement = _game == null && profiles.Length > 0 ? new ServerInfo(profiles[0].Name, profiles.Length, _port) : null;
        int latest = _lastEvent;
        for (int index = 0; index < _members.Count; index++)
        {
            var session = _members[index].Session;
            if (session == null)
            {
                continue;
            }

            var board = _game?.View(index);
            var state = new GameStateMessage(_revision, index, profiles, _timer.Duration, _timer.Seconds, Paused, board);
            session.Post(NetworkMessage.Create(StateType(), state));
            if (board == null)
            {
                continue;
            }

            foreach (var item in board.Log.Reverse())
            {
                if (item.Index > _lastEvent)
                {
                    session.Post(NetworkMessage.Create(MessageType.GameEvent, item));
                    latest = item.Index;
                }
            }
        }

        _lastEvent = latest;
    }
}
