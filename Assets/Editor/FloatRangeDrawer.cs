using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

[CustomPropertyDrawer(typeof(FloatRange))]
internal sealed class FloatRangeDrawer : PropertyDrawer
{
  public override VisualElement CreatePropertyGUI(SerializedProperty property)
  {
    var inputs = new VisualElement { style = { flexDirection = FlexDirection.Row } };
    inputs.Add(Field("a", "Min"));
    inputs.Add(Field("b", "Max"));
    var row = new Row(property.displayName, inputs);
    row.AddToClassList(Row.alignedFieldUssClassName);
    return row;

    FloatField Field(string name, string label)
    {
      var field = new FloatField(label)
      {
        style = { flexGrow = 1, flexBasis = 0, marginRight = 0 },
      };
      field.labelElement.style.minWidth = StyleKeyword.Auto;
      field.BindProperty(property.FindPropertyRelative(name));
      return field;
    }
  }

  private sealed class Row : BaseField<FloatRange>
  {
    public Row(string label, VisualElement inputs) : base(label, inputs)
    {
    }
  }
}
