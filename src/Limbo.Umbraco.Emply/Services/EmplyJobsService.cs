using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Limbo.Integrations.Emply;
using Limbo.Integrations.Emply.Extensions;
using Limbo.Integrations.Emply.Models.Data.Values;
using Limbo.Integrations.Emply.Models.Jobs;
using Limbo.Integrations.Emply.Models.Postings;
using Limbo.Integrations.Emply.Responses.Postings;
using Limbo.Umbraco.Emply.Constants;
using Limbo.Umbraco.Emply.Models.Import;
using Limbo.Umbraco.Emply.Models.Settings;
using Limbo.Umbraco.Emply.PropertyEditors;
using Limbo.Umbraco.Tasks.Models;
using Limbo.Umbraco.Tasks.Models.Import;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Skybrud.Essentials.Common;
using Skybrud.Essentials.Strings;
using Skybrud.Essentials.Time;
using Skybrud.Essentials.Umbraco.Search.Indexing;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using TaskStatus = Limbo.Umbraco.Tasks.Models.TaskStatus;

namespace Limbo.Umbraco.Emply.Services;

public class EmplyJobsService {

    private static readonly HashSet<string> _titleProperties = ["title", "headerTitle", "heroTitle", "introTitle"];

    private readonly EmplySettings _settings;
    private readonly IOptions<LoggingSettings> _loggingSettings;
    private readonly IWebHostEnvironment _webHostEnvironment;
    private readonly IContentTypeService _contentTypeService;
    private readonly IContentService _contentService;

    #region Constructors

    public EmplyJobsService(IOptions<EmplySettings> settings, IOptions<LoggingSettings> loggingSettings, IWebHostEnvironment webHostEnvironment, IContentTypeService contentTypeService, IContentService contentService) {
        _settings = settings.Value;
        _loggingSettings = loggingSettings;
        _webHostEnvironment = webHostEnvironment;
        _contentTypeService = contentTypeService;
        _contentService = contentService;
    }

    #endregion

    #region Public member methods

    public virtual async Task<EmplyImportResult> Import(EmplyFeedSettings source, bool write) {
        return await Import(new EmplyImportOptions(source, write));
    }

    public virtual async Task<EmplyImportResult> Import(EmplyImportOptions options) {

        // Validate the feed
        if (string.IsNullOrWhiteSpace(options.CustomerName)) throw new PropertyNotSetException(nameof(options.CustomerName));
        if (options.ParentContentKey == Guid.Empty) throw new PropertyNotSetException(nameof(options.ParentContentKey));
        if (string.IsNullOrWhiteSpace(options.ContentTypeAlias)) throw new PropertyNotSetException(nameof(options.ContentTypeAlias));

        ImportTask job = new ImportTask($"Importing job items for customer name <code>{options.CustomerName}</code>...").Start();

        // Get the parent content node
        TaskItem task1 = job.AddTask($"Getting parent node by key <code>{options.ParentContentKey}</code>...").Start();
        IContent? parent = _contentService.GetById(options.ParentContentKey);
        if (parent is null) {
            task1.AppendToMessage($"Parent with key <code>{options.ParentContentKey}</code> not found.").Failed();
        } else {
            task1.AppendToMessage($"Found content node with name <strong>{parent.Name}</strong>...").Completed();
        }

        #region Get content type

        TaskItem task2 = job.AddTask("Getting content type...");

        EmplyImportJobsSettings? settings = null;

        if (task1.Status is not TaskStatus.Completed) {
            task2.Aborted();
        } else {
            settings = CreateImportSettings(options, parent, task2);
        }

        #endregion

        #region Get existing content/jobs

        TaskItem task3 = job.AddTask("Getting existing jobs from content service...");

        Dictionary<int, IContent> existing = new();

        if (task2.Status is not TaskStatus.Completed) {

            task3.Aborted();

        } else {

            try {

                // Both should be set by previous tasks if not failed or aborted
                PropertyNotSetException.ThrowIfNull(parent);
                PropertyNotSetException.ThrowIfNull(settings);

                // Get all job pages from the content cache
                IEnumerable<IContent> children = _contentService
                    .GetPagedChildren(parent.Id, 0, int.MaxValue, out long _, null, null, null);

                // Iterate through the
                foreach (IContent content in children) {

                    // Skip the content item if the content type alias doesn't match
                    if (content.ContentType.Alias != options.ContentTypeAlias) continue;

                    // Get the job ID
                    int jobId = content.GetValue<int>(settings.IdProperty.Alias);
                    if (jobId == 0) continue;

                    // Add the job to the dictionary
                    existing[jobId] = content;

                }

                // Append a bit of information to the log
                task3.AppendToMessage($"Found {existing.Count} job pages...");

                // Mark the sub-task as completed
                task3.Completed();

            } catch (Exception ex) {

                task3.Failed(ex);

            }

        }

        #endregion

        #region Get the jobs from the Emply API

        TaskItem task4 = job.AddTask("Getting jobs from the Emply API...");

        IReadOnlyList<EmplyPosting> postings = [];

        if (task3.Status is not TaskStatus.Completed) {

            task4.Aborted();

        } else {

            task3.Start();

            try {

                // Initialize a new HTTP service
                EmplyHttpService emply = string.IsNullOrWhiteSpace(options.ApiKey)
                    ? EmplyHttpService.Create(options.CustomerName)
                    : EmplyHttpService.CreateFromApiKey(options.CustomerName, options.ApiKey);

                // Make the request to the Emply API
                EmplyPostingListResponse response = await emply.Postings.GetPostingsAsync();

                // Get the job postings from the response body
                postings = response.Body;

                // Append a bit of information to the log
                task4.AppendToMessage($"Found {postings.Count} job items...");

                // Mark the sub-task as completed
                task4.Completed();

            } catch (Exception ex) {

                // Mark the sub-task as failed
                task4.Failed(ex);

            }


        }

        #endregion

        #region Add or update the jobs in Umbraco

        TaskItem task5 = job.AddTask("Importing jobs in Umbraco...");

        if (task4.Status is not TaskStatus.Completed) {

            task5.Aborted();

        } else {

            task5.Start();

            try {

                // Shouldn't be null at this point
                ArgumentNullException.ThrowIfNull(settings);

                // Process the job postings
                foreach (EmplyPosting item in postings) {
                    AddOrUpdate(item, settings, task5, existing);
                }

                // Mark the sub-task as completed
                task5.Completed();

            } catch (Exception ex) {

                // Mark the sub-task as failed
                task5.Failed(ex);

            }

        }

        #endregion

        #region Delete jobs no longer in the feed

        TaskItem task6 = job.AddTask("Deleting jobs in Umbraco...");

        if (task5.Status is not TaskStatus.Completed) {

            task6.Aborted();

        } else {

            task6.Start();

            try {

                task6.AppendToMessage(existing.Count == 0
                    ? "Found no jobs to delete."
                    : $"Found {existing.Count} {StringUtils.ToPlural("job", existing.Count)} to delete.");

                foreach (IContent content in existing.Values) {

                    TaskItem deleteTask = task6.AddTask($"Deleting content node with name <code>{content.Name}</code>...");

                    try {

                        if (options.Write) _contentService.Delete(content, _settings.ImportUserId);

                        deleteTask.Completed();

                    } catch (Exception ex) {

                        deleteTask.Failed(ex);

                    }

                }

                task6.Completed();

            } catch (Exception ex) {

                task6.Failed(ex);

            }

        }

        #endregion

        job.Completed();

        return new EmplyImportResult(options, job);

    }

    protected virtual EmplyImportJobsSettings? CreateImportSettings(EmplyImportOptions feed, IContent? parent, TaskItem task) {

        IContentType? contentType;

        task.Start();

        try {

            // Shouldn't be null at this point
            ArgumentNullException.ThrowIfNull(parent);

            // Get the content type by the configured alias
            contentType = _contentTypeService.Get(feed.ContentTypeAlias);

            if (contentType is null) {
                task.AppendToMessage($"Content type with alias <code>{feed.ContentTypeAlias}</code> not found...").Failed();
                return null;
            }

            task.AppendToMessage($"ID: <code>{contentType.Id}</code>");
            task.AppendToMessage($"Key: <code>{contentType.Key}</code>");
            task.AppendToMessage($"Alias: <code>{contentType.Alias}</code>");
            task.Completed();

        } catch (Exception ex) {

            task.Failed(ex);
            return null;

        }

        IPropertyType? idProperty = null;
        IPropertyType? dataProperty = null;
        IPropertyType? lastUpdatedProperty = null;
        IPropertyType? titleProperty = null;

        foreach (IPropertyType propertyType in contentType.PropertyTypes) {

            if (propertyType.Alias == EmplyProperties.JobId) {
                idProperty = propertyType;
            }

            switch (propertyType.PropertyEditorAlias) {
                case EmplyJobDataPropertyEditor.EditorAlias: dataProperty = propertyType; break;
                case EmplyLastUpdatedPropertyEditor.EditorAlias: lastUpdatedProperty = propertyType; break;
            }

            if (_titleProperties.Contains(propertyType.Alias)) {
                titleProperty = propertyType;
            }

        }

        if (idProperty == null) {
            task.AppendToMessage($"Required property with property with <code>{EmplyProperties.JobId}</code> not found for content type <code>{contentType.Alias}</code>.");
        } else {
            task.AppendToMessage($"Found Emply job ID property with alias <code>{idProperty.Alias}</code>...");
        }


        if (dataProperty == null) {
            task.AppendToMessage($"Required property with property editor <code>{EmplyJobDataPropertyEditor.EditorAlias}</code> not found for content type <code>{contentType.Alias}</code>.");
        } else {
            task.AppendToMessage($"Found Emply job data property with alias <code>{dataProperty.Alias}</code>...");
        }


        if (lastUpdatedProperty == null) {
            task.AppendToMessage("Emply last updated property not found. Skipping as not mandatory...");
        } else {
            task.AppendToMessage($"Found Emply last updated property with alias <code>{lastUpdatedProperty.Alias}</code>...");
        }

        if (titleProperty == null) {
            task.AppendToMessage("Emply title property not found. Skipping as not mandatory...");
        } else {
            task.AppendToMessage($"Found Emply title property with alias <code>{titleProperty.Alias}</code>...");
        }

        if (idProperty is null || dataProperty is null) {
            task.Failed();
            return null;
        }

        EmplyImportJobsSettings settings = new(feed, parent, contentType, idProperty, dataProperty, lastUpdatedProperty, titleProperty);

        task.Completed();

        return settings;

    }

    public virtual List<IndexValue> GetIndexValues(IProperty property, EmplyPosting item, string? culture, string? segment, bool published) {

        List<IndexValue> list = [];

        list.Add($"{property.Alias}_jobId", item.JobId, culture);

        if (item.TryGetData(x => x.Title.ToString() == EmplyAliases.Stillingskategori, out EmplyJobDataType1? categoryData)) {
            foreach (EmplyDataLocalizedValue category in categoryData.Value) {
                list.Add($"{property.Alias}_category", category.Title.ToString(), culture);
                list.Add($"{property.Alias}_category_search", category.Id.ToString("N"), culture);
            }
        }

        list.Add($"{property.Alias}_title", item.Title.ToString(), culture);

        if (item.DeadlineUtc is not null) {
            list.Add($"{property.Alias}_deadline", item.DeadlineUtc.ToLocalTime().DateTimeOffset, culture);
        }

        return list;

    }

    /// <summary>
    /// Writes the log of the specified <paramref name="job"/> to the disk.
    /// </summary>
    /// <param name="job">The job.</param>
    public virtual void WriteToLog(EmplyImportResult job) {

        string path = Path.Combine(_loggingSettings.Value.Directory, EmplyPackage.Alias, $"{DateTime.UtcNow:yyyyMMddHHmmss}.json");

        string fullPath = _webHostEnvironment.MapPathContentRoot(path);

        // ReSharper disable once AssignNullToNotNullAttribute
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        System.IO.File.AppendAllText(fullPath, JsonConvert.SerializeObject(job), Encoding.UTF8);

    }

    #endregion

    #region Protected member methods

    protected virtual void AddOrUpdate(EmplyPosting item, EmplyImportJobsSettings settings, TaskItem parentTask, Dictionary<int, IContent> existing) {

        TaskItem task = parentTask.AddTask($"Import job item with name '{item.Title}' and ID '{item.JobId}'...").Start();

        // Determine the node name. Umbraco doesn't support node names longer than 255 characters, and will throw an
        // exception if the node name is longer, so we need to truncate the name. As we add the job ID to the end of
        // the name, we also need to take this into account when truncating as we'd otherwise still end up with a
        // node name that is too long
        int maxLength = 255 - item.JobId.ToString().Length - 3;
        string nodeName = $"{item.Title.ToString().Trim()} ({item.JobId})";
        if (nodeName.Length > maxLength) nodeName = $"{nodeName[..(maxLength - 3)]} ({item.JobId})...";

        try {

            bool isNew = false;

            // If the content doesn't already exist, we create in
            if (!existing.TryGetValue(item.JobId, out IContent? content)) {
                content = _contentService.Create(nodeName, settings.Parent, settings.ContentType.Alias, _settings.ImportUserId);
                isNew = true;
                task.AppendToMessage("Job item not found in Umbraco. Creating new content item...");
            } else {
                task.AppendToMessage($"Job item found in Umbraco with ID '{content.Id}'...");
            }

            // Update the Umbraco properties based on the job item
            bool modified = UpdateProperties(item, content, nodeName, task, settings, content.Id == 0);

            // Save and published the content item if we detected any changes
            if (modified) {
                if (settings.Write) SaveAndPublishContent(content);
                if (isNew) {
                    task.AppendToMessage($"Successfully created and published content item with ID '{content.Id}'...").SetAction(TaskAction.Added);
                } else {
                    task.AppendToMessage("Successfully saved and published changes...").SetAction(TaskAction.Updated);
                }
            } else if (!isNew) {
                task.AppendToMessage("No new changed detected for job item. Skipping for now...").SetAction(TaskAction.NotModified);
            }

            existing.Remove(item.JobId);

            task.Completed();

        } catch (Exception ex) {

            task.Failed(ex);

        }

    }


    protected virtual void SaveAndPublishContent(IContent content) {
        _contentService.Save(content, _settings.ImportUserId);
        _contentService.Publish(content, [], _settings.ImportUserId);
    }

    /// <summary>
    /// Updates the properties of a job to be added or updated.
    /// </summary>
    /// <param name="item">An item representing the job item in the Emply RSS feed.</param>
    /// <param name="content">The <see cref="IContent"/> representing the job in Umbraco.</param>
    /// <param name="nodeName">The node name.</param>
    /// <param name="task">The parent task.</param>
    /// <param name="settings">The settings for this run of the import.</param>
    /// <param name="isNew">Whether <paramref name="content"/> is new - aka the first time the job is being added</param>
    /// <returns><see langword="true"/> if any properties were modified; otherwise, <see langword="false"/>.</returns>
    protected virtual bool UpdateProperties(EmplyPosting item, IContent content, string nodeName, TaskItem task, EmplyImportJobsSettings settings, bool isNew) {

        bool modified = false;

        string? oldName = content.Name;

        if (oldName != nodeName) {
            content.Name = nodeName;
            modified = true;
        }

        if (content.Id == 0) {
            content.SetValue(settings.IdProperty.Alias, item.JobId);
            modified = true;
        }

        string? oldData = isNew ? null : content.GetValue<string>(settings.DataProperty.Alias);
        string newData = $"_{item.JObject.ToString(Formatting.None)}";
        SetValueIfModified(content, settings.DataProperty.Alias, oldData, newData, ref modified);

        if (settings.TitleProperty is not null) {
            string? oldTitle = content.GetValue<string>(settings.TitleProperty.Alias);
            string newTitle = item.Title.ToString().Trim();
            SetValueIfModified(content, settings.TitleProperty, oldTitle, newTitle, ref modified);
        }

        if (modified && settings.LastUpdatedProperty is not null) {
            content.SetValue(settings.LastUpdatedProperty.Alias, $"_{EssentialsTime.UtcNow.Iso8601}");
        }

        return modified || content.Id == 0;

    }

    protected void SetValueIfModified<T>(IContent content, IPropertyType property, T? oldValue, T? newValue, ref bool modified) {
        SetValueIfModified(content, property.Alias, oldValue, newValue, ref modified);
    }

    protected void SetValueIfModified<T>(IContent content, string propertyAlias, T? oldValue, T? newValue, ref bool modified) {
        if (Equals(oldValue, newValue)) {
            return;
        }

        content.SetValue(propertyAlias, newValue);
        modified = true;
    }

    #endregion

}