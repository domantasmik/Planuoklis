namespace Planuoklis.App;

// Reads and writes ONE client. Which client is fixed when the repository is created,
// so there is no way to reach another client through it.
public interface IClientRepository
{
    bool Exists();
    Client Load();
    void Save(Client client);
}
