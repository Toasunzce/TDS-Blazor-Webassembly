using Microsoft.AspNetCore.SignalR;
using TdsServer.Hubs;
using TdsShared.Contracts;

namespace TdsServer.Game;

public class GameLoop : BackgroundService
{
    private readonly GameLogic _game;
    private readonly IHubContext<GameHub, IGameClient> _hub;

    public GameLoop(GameLogic game, IHubContext<GameHub, IGameClient> hub)
    {
        _game = game;
        _hub = hub;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(16));
        while (await timer.WaitForNextTickAsync(ct))
        {
            _game.Tick(1f / 60f);
            await _hub.Clients.All.Snapshot(_game.GetSnapshot());
        }
    }
}