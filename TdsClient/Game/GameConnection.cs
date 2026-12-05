using Microsoft.AspNetCore.SignalR.Client;
using TdsShared.Contracts;

namespace TdsClient.Game;

public class GameConnection : IAsyncDisposable
{
    private readonly HubConnection _hub;
    private readonly InputState _input = new();

    public GameSnapshot Snapshot { get; private set; } = new();
    public string? MyId => _hub.ConnectionId;
    public string? ConnectionError { get; private set; }
    public event Action? Updated;

    public GameConnection(string url)
    {
        _hub = new HubConnectionBuilder().WithUrl(url).WithAutomaticReconnect().Build();
        _hub.On<GameSnapshot>(nameof(IGameClient.Snapshot), s =>
        {
            Snapshot = s;
            Updated?.Invoke();
        });
    }

    public async Task<bool> StartAsync()
    {
        try
        {
            await _hub.StartAsync();
            return true;
        }
        catch (Exception ex)
        {
            ConnectionError = ex.Message;
            return false;
        }
    }

    public Task SetKey(string code, bool down)
    {
        switch (code)
        {
            case "KeyW": _input.Up = down; break;
            case "KeyS": _input.Down = down; break;
            case "KeyA": _input.Left = down; break;
            case "KeyD": _input.Right = down; break;
            default: return Task.CompletedTask;
        }
        return SendInput();
    }

    public Task Aim(double x, double y)
    {
        _input.AimX = (float)x;
        _input.AimY = (float)y;
        return SendInput();
    }

    public Task Shoot() =>
        _hub.State == HubConnectionState.Connected ? _hub.SendAsync("Shoot") : Task.CompletedTask;

    private Task SendInput() =>
        _hub.State == HubConnectionState.Connected ? _hub.SendAsync("SendInput", _input) : Task.CompletedTask;

    public ValueTask DisposeAsync() => _hub.DisposeAsync();
}