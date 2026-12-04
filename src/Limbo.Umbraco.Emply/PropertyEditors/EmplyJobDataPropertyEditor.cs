using Limbo.Umbraco.Emply.Factories;
using Umbraco.Cms.Core.PropertyEditors;

namespace Limbo.Umbraco.Emply.PropertyEditors;

[DataEditor(EditorAlias, ValueType = EditorValueType)]
public class EmplyJobDataPropertyEditor : DataEditor {

    private readonly EmplyJobDataPropertyIndexValueFactory _indexValueFactory;

    #region Constants

    public const string EditorAlias = "Limbo.Umbraco.Emply.JobData";

    public const string EditorUiAlias = "Limbo.Umbraco.Emply.PropertyEditorUi.JobData";

    public const string EditorName = "Limbo Emply Job Data";

    public const string EditorIcon = "icon-limbo-emply";

    public const string EditorGroup = "Limbo";

    public const string EditorValueType = ValueTypes.Json;

    #endregion

    #region Constructors

    public EmplyJobDataPropertyEditor(IDataValueEditorFactory dataValueEditorFactory, EmplyJobDataPropertyIndexValueFactory indexValueFactory) : base(dataValueEditorFactory) {
        _indexValueFactory = indexValueFactory;
    }

    #endregion

    #region Member methods

    public override IPropertyIndexValueFactory PropertyIndexValueFactory => _indexValueFactory;

    #endregion

}