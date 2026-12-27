namespace Soteo.Main.Gameplay.Communicators;

public interface IShardServerConnector
{
    void ConnectToPeer(Guid id);
}
