using Microsoft.AspNetCore.SignalR;
using TdsServer.Game;
using TdsShared.Contracts;

namespace TdsServer.Hubs;

public class GameHub : Hub<IGameClient>
{
    private readonly GameLogic _game;

    public GameHub(GameLogic game) => _game = game;

    public override Task OnConnectedAsync()
    {
        _game.AddPlayer(Context.ConnectionId);
        return base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _game.RemovePlayer(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }

    public void SendInput(InputState input) => _game.SetInput(Context.ConnectionId, input);

    public void Shoot() => _game.Shoot(Context.ConnectionId);
}