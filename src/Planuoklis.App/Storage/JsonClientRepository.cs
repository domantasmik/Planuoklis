using System.Text.Json;
using System.Text.Json.Serialization;

namespace Planuoklis.App;

// Keeps each client in its own file: data/anna.json, data/jonas.json.
// The file path is built once, from the client given here; nothing else can be read or written.
public sealed class JsonClientRepository : IClientRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },   // "High", "Monday" instead of 2, 1
    };

    private readonly string _clientId;
    private readonly string _filePath;

    public JsonClientRepository(string dataFolder, string clientId)
    {
        // Only letters and digits, so a name like "../jonas" can't point at another client's file.
        if (clientId.Length == 0 || !clientId.All(char.IsLetterOrDigit))
            throw new ArgumentException($"Invalid client id: '{clientId}'.");

        _clientId = clientId;
        _filePath = Path.Combine(dataFolder, clientId + ".json");
    }

    public bool Exists() => File.Exists(_filePath);

    public Client Load()
    {
        string json = File.ReadAllText(_filePath);
        Client? client = JsonSerializer.Deserialize<Client>(json, JsonOptions);

        if (client is null)
            throw new InvalidDataException($"{_filePath} is empty.");
        if (client.Id != _clientId)
            throw new InvalidDataException($"{_filePath} belongs to '{client.Id}', not '{_clientId}'.");

        return client;
    }

    public void Save(Client client)
    {
        if (client.Id != _clientId)
            throw new InvalidOperationException($"This repository is for '{_clientId}', not '{client.Id}'.");

        string json = JsonSerializer.Serialize(client, JsonOptions);
        File.WriteAllText(_filePath, json);
    }
}
