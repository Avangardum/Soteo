namespace Soteo.Main.Gameplay.Communicators;

public interface IShardServerConnector // todo rename
{
    void ConnectToPeer(Guid id);
}
