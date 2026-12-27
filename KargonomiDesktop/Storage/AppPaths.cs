namespace KargonomiDesktop.Storage;

public sealed class AppPaths
{
    public AppPaths()
    {
        Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kargonomi Desktop");
        Directory.CreateDirectory(Data);
        Directory.CreateDirectory(Logs);
    }

    public string Root { get; }
    public string Data => Path.Combine(Root, "Data");
    public string Logs => Path.Combine(Root, "Logs");
    public string WebView => Path.Combine(Root, "WebView2");
    public string Updates => Path.Combine(Root, "Updates");
    public string ApiKeyFile => Path.Combine(Data, "api-key.bin");
    public string SettingsFile => Path.Combine(Data, "settings.json");
    public string DatabaseFile => Path.Combine(Data, "local.db");
}
