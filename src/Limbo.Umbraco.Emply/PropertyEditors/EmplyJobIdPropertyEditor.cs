using Umbraco.Cms.Core.PropertyEditors;

namespace Limbo.Umbraco.Emply.PropertyEditors;

[DataEditor(EditorAlias, ValueType = ValueTypes.Integer)]
public class EmplyJobIdPropertyEditor : DataEditor {

    #region Constants

    public const string EditorAlias = "Limbo.Umbraco.Emply.JobId";

    public const string EditorUiAlias = "Limbo.Umbraco.Emply.PropertyEditorUi.JobId";

    public const string EditorName = "Limbo Emply Job ID";

    public const string EditorIcon = "icon-limbo-emply";

    public const string EditorGroup = "Limbo";

    public const string EditorValueType = ValueTypes.Integer;

    #endregion

    #region Constructors

    public EmplyJobIdPropertyEditor(IDataValueEditorFactory dataValueEditorFactory) : base(dataValueEditorFactory) { }

    #endregion

}