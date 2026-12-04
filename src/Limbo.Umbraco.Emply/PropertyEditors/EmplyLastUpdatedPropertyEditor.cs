using Umbraco.Cms.Core.PropertyEditors;

namespace Limbo.Umbraco.Emply.PropertyEditors;

[DataEditor(EditorAlias, ValueType = ValueTypes.String)]
public class EmplyLastUpdatedPropertyEditor : DataEditor {

    #region Constants

    public const string EditorAlias = "Limbo.Umbraco.Emply.LastUpdated";

    public const string EditorUiAlias = "Limbo.Umbraco.Emply.PropertyEditorUi.LastUpdated";

    public const string EditorName = "Limbo Emply Last Updated";

    public const string EditorIcon = "icon-limbo-emply";

    public const string EditorGroup = "Limbo";

    public const string EditorValueType = ValueTypes.String;

    #endregion

    #region Constructors

    public EmplyLastUpdatedPropertyEditor(IDataValueEditorFactory dataValueEditorFactory) : base(dataValueEditorFactory) { }

    #endregion

}