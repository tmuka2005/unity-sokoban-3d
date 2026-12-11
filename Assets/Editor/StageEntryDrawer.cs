using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

[CustomPropertyDrawer(typeof(StageSelectionView.StageEntry))]
internal sealed class StageEntryDrawer : PropertyDrawer
{
  public override VisualElement CreatePropertyGUI(SerializedProperty property)
  {
    var row = new VisualElement { style = { flexDirection = FlexDirection.Row } };
    row.Add(Field("button"));
    row.Add(Field("stage"));
    return row;

    PropertyField Field(string name) =>
      new(property.FindPropertyRelative(name), label: "")
      {
        style = { flexGrow = 1, flexBasis = 0 },
      };
  }
}
