using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace RadialLauncher.Models;

public class AppSettings
{

    [JsonRequired]
    public required List<string> OpenRadial { get; set; }
    [JsonRequired]
    public required List<string> CloseApp { get; set; }

    [JsonRequired]
    public required List<AppLink> Apps { get; set; }
}
