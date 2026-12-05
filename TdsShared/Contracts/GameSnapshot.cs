namespace TdsShared.Contracts;

public class GameSnapshot
{
    public List<PlayerState> Players { get; set; } = new();
    public List<BulletState> Bullets { get; set; } = new();
}