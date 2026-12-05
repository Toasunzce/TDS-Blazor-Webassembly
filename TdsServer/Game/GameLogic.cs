using TdsShared.Contracts;

namespace TdsServer.Game;

public class GameLogic
{
    public const float Width = 800, Height = 600;
    const float PlayerRadius = 15, BulletRadius = 4;
    const short MaxHealth = 3;
    const float PlayerSpeed = 200, BulletSpeed = 800, RespawnSeconds = 2;
    const short BulletDamage = 1;

    class Player
    {
        public string Id = "";
        public string Name = "";
        public int Kills;
        public float X, Y;
        public float Angle, RespawnIn;
        public bool Alive = true;
        public short Health = MaxHealth;
        public InputState Input = new();
    }

    class Bullet
    {
        public string OwnerId = "";
        public float X, Y;
        public float Vx, Vy;
    }

    readonly object _lock = new();
    readonly Dictionary<string, Player> _players = new();
    readonly List<Bullet> _bullets = new();
    readonly Random _rnd = new();
    readonly List<string> _killFeed = new(); // последние убийства

    public int PlayerCount
    {
        get { lock (_lock) return _players.Count; }
    }

    public void AddPlayer(string id, string name)
    {
        lock (_lock)
        {
            var p = new Player { Id = id, Name = name };
            Spawn(p);
            _players[id] = p;
        }
    }

    public void RemovePlayer(string id)
    {
        lock (_lock)
        {
            _players.Remove(id);
        }
    }

    public void SetInput(string id, InputState input)
    {
        lock (_lock)
        {
            if (_players.TryGetValue(id, out var p)) p.Input = input;
        }
    }

    public void Shoot(string id)
    {
        lock (_lock)
        {
            if (!_players.TryGetValue(id, out var p) || !p.Alive) return;

            float dx = MathF.Cos(p.Angle);
            float dy = MathF.Sin(p.Angle);

            _bullets.Add(new Bullet
            {
                OwnerId = id,
                X = p.X + dx * (PlayerRadius + 5),
                Y = p.Y + dy * (PlayerRadius + 5),
                Vx = dx * BulletSpeed,
                Vy = dy * BulletSpeed
            });
        }
    }

    public void Tick(float dt)
    {
        lock (_lock)
        {
            foreach (var p in _players.Values)
            {
                if (!p.Alive)
                {
                    p.RespawnIn -= dt;
                    if (p.RespawnIn <= 0) Spawn(p);
                    continue;
                }

                float mx = (p.Input.Right ? 1 : 0) - (p.Input.Left ? 1 : 0);
                float my = (p.Input.Down ? 1 : 0) - (p.Input.Up ? 1 : 0);
                float len = MathF.Sqrt(mx * mx + my * my);
                if (len > 0)
                {
                    p.X += mx / len * PlayerSpeed * dt;
                    p.Y += my / len * PlayerSpeed * dt;
                }
                p.X = Math.Clamp(p.X, PlayerRadius, Width - PlayerRadius);
                p.Y = Math.Clamp(p.Y, PlayerRadius, Height - PlayerRadius);
                p.Angle = MathF.Atan2(p.Input.AimY - p.Y, p.Input.AimX - p.X);
            }

            _bullets.RemoveAll(b =>
            {
                b.X += b.Vx * dt;
                b.Y += b.Vy * dt;
                if (b.X < 0 || b.X > Width || b.Y < 0 || b.Y > Height) return true;

                foreach (var p in _players.Values)
                {
                    if (!p.Alive || p.Id == b.OwnerId) continue;
                    float dx = p.X - b.X, dy = p.Y - b.Y;
                    float r = PlayerRadius + BulletRadius;
                    if (dx * dx + dy * dy < r * r)
                    {
                        p.Health -= BulletDamage;
                        if (p.Health <= 0)
                        {
                            p.Health = 0;
                            p.Alive = false;
                            p.RespawnIn = RespawnSeconds;

                            if (_players.TryGetValue(b.OwnerId, out var killer))
                            {
                                killer.Kills++;
                                _killFeed.Add($"{killer.Name} убил {p.Name}");
                                if (_killFeed.Count > 5) _killFeed.RemoveAt(0);
                            }
                        }
                        return true;
                    }
                }
                return false;
            });
        }
    }

    public GameSnapshot GetSnapshot()
    {
        lock (_lock)
        {
            return new GameSnapshot
            {
                Players = _players.Values.Select(p => new PlayerState
                {
                    Id = p.Id,
                    Name = p.Name,
                    Kills = p.Kills,
                    X = p.X,
                    Y = p.Y,
                    Angle = p.Angle,
                    Alive = p.Alive,
                    Health = p.Health,
                }).ToList(),
                Bullets = _bullets.Select(b => new BulletState { X = b.X, Y = b.Y }).ToList(),
                KillFeed = _killFeed.ToList()
            };
        }
    }

    void Spawn(Player p)
    {
        p.X = _rnd.Next(50, (int)Width - 50);
        p.Y = _rnd.Next(50, (int)Height - 50);
        p.Alive = true;
        p.Health = MaxHealth;
    }
}



// при спавне нового игрока давать ему max health