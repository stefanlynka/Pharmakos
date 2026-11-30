using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Shows a <see cref="CompendiumPageIdAttribute"/> string as a dropdown of the book's pages ("Chapter / Page").</summary>
[CustomPropertyDrawer(typeof(CompendiumPageIdAttribute))]
public class CompendiumPageIdDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        CompendiumBook book = CompendiumBook.Instance;
        if (property.propertyType != SerializedPropertyType.String || book == null)
        {
            EditorGUI.PropertyField(position, property, label);
            return;
        }

        List<string> ids = new List<string> { "" };
        List<string> names = new List<string> { "(last page read)" };
        foreach (CompendiumChapter chapter in book.Chapters.Where(c => c != null))
        {
            foreach (CompendiumPage page in chapter.Pages)
            {
                ids.Add(page.Id);
                names.Add(chapter.Title + "/" + page.Title + "  (" + page.Id + ")");
            }
        }

        int current = ids.IndexOf(property.stringValue);
        if (current < 0)
        {
            ids.Add(property.stringValue);
            names.Add("Missing: " + property.stringValue);
            current = ids.Count - 1;
        }

        EditorGUI.BeginProperty(position, label, property);
        int picked = EditorGUI.Popup(position, label.text, current, names.ToArray());
        if (picked != current) property.stringValue = ids[picked];
        EditorGUI.EndProperty();
    }
}
