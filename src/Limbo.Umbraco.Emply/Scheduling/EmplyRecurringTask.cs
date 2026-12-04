using System.Threading;
using System.Threading.Tasks;
using Limbo.Umbraco.Emply.Models.Import;
using Limbo.Umbraco.Emply.Models.Settings;
using Limbo.Umbraco.Emply.Services;
using Limbo.Umbraco.Tasks;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.HostedServices;

namespace Limbo.Umbraco.Emply.Scheduling;

public class EmplyRecurringTask : RecurringHostedServiceBase {

    private readonly EmplySettings _settings;
    private readonly ILogger<EmplyRecurringTask> _logger;
    private readonly TaskHelper<EmplySettings> _taskHelper;
    private readonly EmplyJobsService _emplyJobsService;

    #region Constructors

    public EmplyRecurringTask(ILogger<EmplyRecurringTask> logger, TaskHelper<EmplySettings> taskHelper, EmplyJobsService emplyJobsService) : base(logger, taskHelper.Settings.Scheduling.Interval, taskHelper.Settings.Scheduling.Delay, taskHelper.TimeProvider) {
        _settings = taskHelper.Settings;
        _logger = logger;
        _taskHelper = taskHelper;
        _emplyJobsService = emplyJobsService;
    }

    #endregion

    #region Member methods

    public override async Task PerformExecuteAsync(CancellationToken stoppingToken) {

        // Technically the task won't be registered if it has been disabled in the app settings,
        // but we still check for it here as the settings may be changed at runtime
        if (!_settings.Scheduling.Enabled) {
            _logger.LogDebug("Emply recurring task skipped: Scheduling is disabled.");
            return;
        }

        // Don't do anything if the site is not running.
        if (_taskHelper.RuntimeLevel != RuntimeLevel.Run) {
            _logger.LogDebug("Emply recurring task skipped: RuntimeLevel is {Level} (not Run).", _taskHelper.RuntimeLevel);
            return;
        }

        // Don't run the import of the current role is "Subscriber"
        if (_taskHelper.CurrentServerRole == ServerRole.Subscriber) {
            _logger.LogDebug("Emply recurring task skipped: ServerRole is {ServerRole}.", _taskHelper.CurrentServerRole);
            return;
        }

        // Do we even have anything to import? If not, we can just skip the import.
        if (_settings.Feeds.Count == 0) {
            _logger.LogDebug("No Emply feeds configured. Nothing to import ¯\\_(ツ)_/¯");
            return;
        }

        // Iterate through the feeds
        foreach (EmplyFeedSettings feed in _settings.Feeds) {

            // Write a bit to the log
            _logger.LogInformation("Starting Emply import from feed with customer name '{CustomerName}'...", feed.CustomerName);

            // Run a new import
            EmplyImportResult result = await _emplyJobsService.Import(feed, true);

            // Save the result via Limbo.Umbraco.Tasks
            if (_settings.LogResults) await _taskHelper.SaveResult(EmplyTasks.UpdateJobs, result);

            // Write a bit to the log
            _logger.LogInformation("Emply import for feed with customer name '{CustomerName}' finished with status '{Status}'.", feed.CustomerName, result.Status);

        }

    }

    #endregion

}