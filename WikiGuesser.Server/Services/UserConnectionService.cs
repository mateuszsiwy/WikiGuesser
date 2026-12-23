namespace WikiGuesser.Server.Services;

// Tracks open connections per user; one user may have several tabs
public class UserConnectionService
{
    private readonly Dictionary<string, HashSet<string>> _connections = new();

    public void AddConnection(string username, string connectionId)
    {
        lock (_connections)
        {
            if (!_connections.TryGetValue(username, out var ids)) _connections[username] = ids = new HashSet<string>();
            ids.Add(connectionId);
        }
    }

    // Returns true when this was the user's last connection
    public bool RemoveConnection(string username, string connectionId)
    {
        lock (_connections)
        {
            if (!_connections.TryGetValue(username, out var ids)) return false;
            ids.Remove(connectionId);
            return ids.Count == 0 && _connections.Remove(username);
        }
    }

    public bool IsConnected(string username)
    {
        lock (_connections) return _connections.ContainsKey(username);
    }
}
