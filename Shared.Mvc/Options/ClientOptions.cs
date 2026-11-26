namespace Shared.Mvc.Options;

public class ClientOptions
{
    public const string SectionName = "Network";

    public bool PreferCloudflareHeaders { get; set; } = false;
}
