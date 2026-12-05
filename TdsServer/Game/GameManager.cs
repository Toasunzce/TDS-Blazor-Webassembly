namespace TdsServer.Game;

// Хранит все комнаты: код комнаты -> игра
public class GameManager
{
    readonly object _lock = new();
    readonly Dictionary<string, GameLogic> _rooms = new();
    readonly Dictionary<string, string> _playerRoom = new(); // connectionId -> код комнаты
    readonly Random _rnd = new();

    // Создаёт комнату и добавляет в неё игрока. Возвращает код (или null, если игрок уже в комнате)
    public string? CreateRoom(string connectionId, string name)
    {
        lock (_lock)
        {
            if (_playerRoom.ContainsKey(connectionId)) return null;

            string code;
            do
            {
                code = new string(Enumerable.Range(0, 4).Select(_ => (char)('A' + _rnd.Next(26))).ToArray());
            } while (_rooms.ContainsKey(code));

            var game = new GameLogic();
            game.AddPlayer(connectionId, name);
            _rooms[code] = game;
            _playerRoom[connectionId] = code;
            return code;
        }
    }

    public bool JoinRoom(string code, string connectionId, string name)
    {
        lock (_lock)
        {
            if (_playerRoom.ContainsKey(connectionId)) return false;
            if (!_rooms.TryGetValue(code, out var game)) return false;

            game.AddPlayer(connectionId, name);
            _playerRoom[connectionId] = code;
            return true;
        }
    }

    // Убирает игрока из комнаты. Возвращает код комнаты (или null, если игрок не был в комнате)
    public string? Leave(string connectionId)
    {
        lock (_lock)
        {
            if (!_playerRoom.Remove(connectionId, out var code)) return null;

            var game = _rooms[code];
            game.RemovePlayer(connectionId);
            if (game.PlayerCount == 0) _rooms.Remove(code); // пустую комнату удаляем
            return code;
        }
    }

    public GameLogic? GetGame(string connectionId)
    {
        lock (_lock)
        {
            return _playerRoom.TryGetValue(connectionId, out var code) ? _rooms[code] : null;
        }
    }

    public List<(string Code, GameLogic Game)> GetRooms()
    {
        lock (_lock)
        {
            return _rooms.Select(r => (r.Key, r.Value)).ToList();
        }
    }
}
