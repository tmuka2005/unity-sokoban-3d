using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

[CustomPropertyDrawer(typeof(StageSelectionView.StageButton))]
internal sealed class StageButtonDrawer : PropertyDrawer
{
  public override VisualElement CreatePropertyGUI(SerializedProperty property)
  {
    var row = new VisualElement { style = { flexDirection = FlexDirection.Row } };
    row.Add(Field("button"));
    row.Add(Field("label"));
    return row;

    PropertyField Field(string name) =>
      new(property.FindPropertyRelative(name), label: "")
      {
        style = { flexGrow = 1, flexBasis = 0 },
      };
  }
}
