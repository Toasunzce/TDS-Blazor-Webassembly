using Microsoft.AspNetCore.SignalR;
using TdsServer.Game;
using TdsShared.Contracts;

namespace TdsServer.Hubs;

public class GameHub : Hub<IGameClient>
{
    private readonly GameManager _manager;

    public GameHub(GameManager manager) => _manager = manager;

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _manager.Leave(Context.ConnectionId); // из группы SignalR удалит сам
        return base.OnDisconnectedAsync(exception);
    }

    // Создать комнату. Возвращает код комнаты
    public async Task<string?> CreateRoom(string name)
    {
        var code = _manager.CreateRoom(Context.ConnectionId, CleanName(name));
        if (code != null) await Groups.AddToGroupAsync(Context.ConnectionId, code);
        return code;
    }

    // Подключиться к комнате по коду. Возвращает true, если получилось
    public async Task<bool> JoinRoom(string code, string name)
    {
        code = (code ?? "").Trim().ToUpper();
        if (!_manager.JoinRoom(code, Context.ConnectionId, CleanName(name))) return false;

        await Groups.AddToGroupAsync(Context.ConnectionId, code);
        return true;
    }

    // Выйти из комнаты (соединение остаётся, можно создать/войти в другую)
    public async Task LeaveRoom()
    {
        var code = _manager.Leave(Context.ConnectionId);
        if (code != null) await Groups.RemoveFromGroupAsync(Context.ConnectionId, code);
    }

    public void SendInput(InputState input) => _manager.GetGame(Context.ConnectionId)?.SetInput(Context.ConnectionId, input);

    public void Shoot() => _manager.GetGame(Context.ConnectionId)?.Shoot(Context.ConnectionId);

    private static string CleanName(string? name)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0) return "Player";
        return name.Length > 16 ? name[..16] : name;
    }
}
