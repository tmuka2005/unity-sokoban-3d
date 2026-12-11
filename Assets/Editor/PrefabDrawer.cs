using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

[CustomPropertyDrawer(typeof(Prefab<>))]
internal sealed class PrefabDrawer : PropertyDrawer
{
  public override VisualElement CreatePropertyGUI(SerializedProperty property) =>
    new PropertyField(property.FindPropertyRelative("asset"), property.displayName);
}
