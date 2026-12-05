using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using TdsShared.Contracts;

namespace TdsClient.Game;

public class GameConnection : IAsyncDisposable
{
    private readonly HubConnection _hub;
    private readonly InputState _input = new();

    public GameSnapshot Snapshot { get; private set; } = new();
    public GameSnapshot PreviousSnapshot { get; private set; } = new();
    public string? MyId => _hub.ConnectionId;
    public string? ConnectionError { get; private set; }
    public event Action? Updated;

    private DateTime _snapshotTime = DateTime.UtcNow;
    private DateTime _previousSnapshotTime = DateTime.UtcNow;

    public GameConnection(string url)
    {
        _hub = new HubConnectionBuilder()
            .WithUrl(url, options => options.Transports = HttpTransportType.WebSockets)
            .WithAutomaticReconnect()
            .Build();

        _hub.On<GameSnapshot>(nameof(IGameClient.Snapshot), s =>
        {
            PreviousSnapshot = Snapshot;
            _previousSnapshotTime = _snapshotTime;
            Snapshot = s;
            _snapshotTime = DateTime.UtcNow;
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


    public (float X, float Y, float Angle) Interpolate(PlayerState current)
    {
        var previous = PreviousSnapshot.Players.FirstOrDefault(p => p.Id == current.Id);
        var span = (_snapshotTime - _previousSnapshotTime).TotalSeconds;

        if (previous is null || !previous.Alive || span <= 0)
            return (current.X, current.Y, current.Angle);

        var t = (float)Math.Clamp((DateTime.UtcNow - _snapshotTime).TotalSeconds / span, 0, 1);

        float x = previous.X + (current.X - previous.X) * t;
        float y = previous.Y + (current.Y - previous.Y) * t;

        float diff = current.Angle - previous.Angle;
        while (diff > MathF.PI) diff -= 2 * MathF.PI;
        while (diff < -MathF.PI) diff += 2 * MathF.PI;
        float angle = previous.Angle + diff * t;

        return (x, y, angle);
    }

    public ValueTask DisposeAsync() => _hub.DisposeAsync();
}