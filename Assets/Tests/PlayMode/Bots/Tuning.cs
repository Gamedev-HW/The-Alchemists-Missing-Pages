using NUnit.Framework;
using UnityEngine;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// Changes a component's Inspector value while the test runs - the same as a designer typing a new value into the
    /// Inspector in Play mode. It goes through Unity's serialization (SerializedObject), so the game's code stays
    /// untouched and has no setter for tests. Changes on scene objects are thrown away when Play mode ends.
    /// Works only in the editor; in a player build the test is skipped.
    /// </summary>
    public static class Tuning
    {
        public static float Get(Object component, string field)
        {
#if UNITY_EDITOR
            return Property(new UnityEditor.SerializedObject(component), component, field).floatValue;
#else
            Assert.Ignore("Tuning works only in the Unity editor.");
            return 0f;
#endif
        }

        public static void Set(Object component, string field, float value)
        {
#if UNITY_EDITOR
            var serialized = new UnityEditor.SerializedObject(component);
            Property(serialized, component, field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
#else
            Assert.Ignore("Tuning works only in the Unity editor.");
#endif
        }

#if UNITY_EDITOR
        static UnityEditor.SerializedProperty Property(UnityEditor.SerializedObject serialized, Object component, string field)
        {
            UnityEditor.SerializedProperty property = serialized.FindProperty(field);
            Assert.IsNotNull(property, $"{component.GetType().Name} has no Inspector field called '{field}'.");
            return property;
        }
#endif
    }
}
