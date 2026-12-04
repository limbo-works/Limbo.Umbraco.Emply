using System;
using System.Diagnostics.CodeAnalysis;
using Skybrud.Essentials.Strings.Extensions;

namespace Limbo.Umbraco.Emply.Models.Settings;

public class EmplyFeedSettings : IEmplyFeedSettings {

    public required string CustomerName { get; set; }

    public string? ApiKey { get; set; }

    public required Guid ParentContentKey { get; set; }

    public required string ContentTypeAlias { get; set; }

    public EmplyFeedSettings() { }

    [SetsRequiredMembers]
    public EmplyFeedSettings(string customerName, string? apiKey, string? parentContentKey, string contentTypeAlias) {
        CustomerName = customerName;
        ApiKey = apiKey.NullIfWhiteSpace();
        if (!Guid.TryParse(parentContentKey, out Guid parentContentKeyGuid)) throw new ArgumentException("Value is not a valid GUID.", nameof(parentContentKey));
        ParentContentKey = parentContentKeyGuid;
        ContentTypeAlias = contentTypeAlias;
    }

    [SetsRequiredMembers]
    public EmplyFeedSettings(string customerName, string? apiKey, Guid parentContentKey, string contentTypeAlias) {
        CustomerName = customerName;
        ApiKey = apiKey;
        ParentContentKey = parentContentKey;
        ContentTypeAlias = contentTypeAlias;
    }

}