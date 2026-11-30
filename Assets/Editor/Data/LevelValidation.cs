using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PotionLab.EditorTools
{
    /// <summary>
    /// "Potion Lab > Validate Levels": checks that every level can be finished (LevelChecker, in Scripts/Core) -
    /// its recipes use ingredients on its shelf and spells those ingredients allow, and their order keeps its laws.
    /// Also runs after the level scene is built.
    /// </summary>
    public static class LevelValidation
    {
        /// <summary>Logs every problem and returns how many there are.</summary>
        public static int Run(bool showDialog)
        {
            List<LevelData> levels = AssetFiles.FindAll<LevelData>();
            var problems = new List<string>();
            foreach (LevelData level in levels) problems.AddRange(level.Problems());

            string summary = problems.Count == 0
                ? $"All {levels.Count} levels can be finished."
                : $"{problems.Count} problem(s) found - see the Console.";
            foreach (string problem in problems) Debug.LogWarning("[Potion Lab] " + problem);
            Debug.Log("[Potion Lab] " + summary);
            if (showDialog) EditorUtility.DisplayDialog("Potion Lab", summary, "OK");
            return problems.Count;
        }
    }
}
