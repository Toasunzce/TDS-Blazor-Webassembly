namespace TdsShared.Contracts;

public interface IGameClient
{
    Task Snapshot(GameSnapshot snapshot);
}