using Microsoft.AspNetCore.SignalR;
using TdsServer.Hubs;
using TdsShared.Contracts;

namespace TdsServer.Game;

public class GameLoop : BackgroundService
{
    private readonly GameManager _manager;
    private readonly IHubContext<GameHub, IGameClient> _hub;

    public GameLoop(GameManager manager, IHubContext<GameHub, IGameClient> hub)
    {
        _manager = manager;
        _hub = hub;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(16));
        while (await timer.WaitForNextTickAsync(ct))
        {
            foreach (var (code, game) in _manager.GetRooms())
            {
                game.Tick(1f / 60f);
                // отправляем снимок только игрокам этой комнаты (Group)
                await _hub.Clients.Group(code).Snapshot(game.GetSnapshot());
            }
        }
    }
}
