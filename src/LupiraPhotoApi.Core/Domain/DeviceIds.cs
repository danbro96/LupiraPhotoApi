namespace LupiraPhotoApi.Core.Domain;

/// <summary>An import's device id is <c>import:&lt;source&gt;</c>; any other is a phone's.</summary>
public static class DeviceIds
{
    public const string ImportPrefix = "import:";

    public static bool IsPhone(string deviceId) => !deviceId.StartsWith(ImportPrefix, StringComparison.Ordinal);
}
