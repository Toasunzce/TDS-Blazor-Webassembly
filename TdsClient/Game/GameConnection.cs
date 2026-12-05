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
    public string? RoomCode { get; private set; }
    public string? ConnectionError { get; private set; }

    private DateTime _snapshotTime = DateTime.UtcNow;
    private DateTime _previousSnapshotTime = DateTime.UtcNow;

    // Ввод отправляем не на каждое событие мыши/клавиатуры, а не чаще чем раз в 33 мс
    private bool _inputChanged;
    private DateTime _lastInputSent = DateTime.MinValue;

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

    // Создать комнату, в RoomCode попадёт сгенерированный код
    public async Task<bool> CreateRoomAsync(string name)
    {
        RoomCode = await _hub.InvokeAsync<string?>("CreateRoom", name);
        return RoomCode != null;
    }

    // Подключиться к комнате по коду
    public async Task<bool> JoinRoomAsync(string code, string name)
    {
        code = code.Trim().ToUpper();
        var ok = await _hub.InvokeAsync<bool>("JoinRoom", code, name);
        if (ok) RoomCode = code;
        return ok;
    }

    // Выйти из комнаты и очистить состояние игры
    public async Task LeaveRoomAsync()
    {
        await _hub.InvokeAsync("LeaveRoom");
        RoomCode = null;
        Snapshot = new();
        PreviousSnapshot = new();
        _input.Up = _input.Down = _input.Left = _input.Right = false;
    }

    public void SetKey(string code, bool down)
    {
        switch (code)
        {
            case "KeyW": _inputChanged |= _input.Up != down; _input.Up = down; break;
            case "KeyS": _inputChanged |= _input.Down != down; _input.Down = down; break;
            case "KeyA": _inputChanged |= _input.Left != down; _input.Left = down; break;
            case "KeyD": _inputChanged |= _input.Right != down; _input.Right = down; break;
        }
    }

    public void Aim(double x, double y)
    {
        _input.AimX = (float)x;
        _input.AimY = (float)y;
        _inputChanged = true;
    }

    public Task Shoot() =>
        _hub.State == HubConnectionState.Connected ? _hub.SendAsync("Shoot") : Task.CompletedTask;

    // Вызывается из игрового цикла: отправляет ввод, если он изменился.
    // Отправки идут строго по очереди, поэтому очередь сообщений не копится
    // (из-за этого на медленном соединении ломалось вращение).
    public async Task FlushInput()
    {
        if (!_inputChanged || _hub.State != HubConnectionState.Connected) return;
        if ((DateTime.UtcNow - _lastInputSent).TotalMilliseconds < 33) return;

        _inputChanged = false;
        _lastInputSent = DateTime.UtcNow;
        await _hub.SendAsync("SendInput", _input);
    }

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
