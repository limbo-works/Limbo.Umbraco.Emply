using Limbo.Umbraco.Tasks.Models.Definitions;
using static Limbo.Umbraco.Emply.EmplyPackage;

namespace Limbo.Umbraco.Emply;

public class EmplyTasks {

    public static readonly PackageDefinition Package = new() {
        Alias = Alias,
        Name = "Emply",
        Version = InformationalVersion,
        Assembly = typeof(EmplyTasks).Assembly
    };

    public static readonly TaskDefinition UpdateJobs = new(Package, $"Emply{nameof(UpdateJobs)}", "Update jobs");

}