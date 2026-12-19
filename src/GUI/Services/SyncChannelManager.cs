namespace GUI.Services;

public class SyncChannelManager
{
    readonly Dictionary<string, SyncChannel> _channels = new();

    public SyncChannel GetOrCreate(string id)
    {
        if (!_channels.TryGetValue(id, out SyncChannel? channel))
        {
            channel = new SyncChannel(id);
            _channels[id] = channel;
        }
        return channel;
    }

    public SyncChannel Default => GetOrCreate("default");
}
