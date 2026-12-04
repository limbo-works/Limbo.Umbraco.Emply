using System;

namespace Limbo.Umbraco.Emply.Models.Settings;

public interface IEmplyFeedSettings {

    string CustomerName { get; }

    string? ApiKey { get; }

    Guid ParentContentKey { get; }

    string ContentTypeAlias { get; }

}