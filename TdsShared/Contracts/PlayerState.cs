namespace TdsShared.Contracts;

public class PlayerState
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Kills { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Angle { get; set; }
    public bool Alive { get; set; }
    public short Health { get; set; }
}
