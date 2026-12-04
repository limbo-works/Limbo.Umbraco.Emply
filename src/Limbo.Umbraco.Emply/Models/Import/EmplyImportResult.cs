using Limbo.Umbraco.Emply.Models.Settings;
using Limbo.Umbraco.Tasks.Models.Import;
using Newtonsoft.Json;

#pragma warning disable 1591

namespace Limbo.Umbraco.Emply.Models.Import;

public class EmplyImportResult : ImportResult {

    [JsonIgnore]
    public IEmplyFeedSettings Feed { get; }

    public EmplyImportResult(IEmplyFeedSettings feed, ImportTask task) : base(task) {
        Feed = feed;
    }

}