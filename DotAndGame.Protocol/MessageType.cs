namespace DotAndGame.Protocol;

public enum MessageType
{
    Join = 2,
    PlayCard = 3,
    Move = 4,
    Reconnect = 5,
    Welcome = 6,
    Ready = 7,
    Settings = 8,
    StartGame = 9,
    LeaveLobby = 10,
    Lobby = 11,
    LobbyState = 12,
    GameState = 13,
    GamePaused = 14,
    GameOver = 15,
    GameEvent = 16,
    Time = 17,
    Ping = 18,
    Pong = 19,
    Error = 20
}
