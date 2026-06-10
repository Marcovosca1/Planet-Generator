using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PlanetRandomizer))]
public class PlanetRandomizerEditor : Editor
{
    PlanetRandomizer randomizer;

    void OnEnable() => randomizer = (PlanetRandomizer)target;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Planet reference
        EditorGUILayout.PropertyField(serializedObject.FindProperty("planet"));
        EditorGUILayout.Space(6);

        // ── Seed display ────────────────────────────────────────────────────
        EditorGUILayout.LabelField("Planet Seed", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();

        // Editable seed field
        var seedProp = serializedObject.FindProperty("currentSeed");
        EditorGUILayout.PropertyField(seedProp, GUIContent.none);

        if (GUILayout.Button("Apply", GUILayout.Width(54)))
        {
            serializedObject.ApplyModifiedProperties();
            randomizer.ApplyCurrentSeed();
        }

        if (GUILayout.Button(new GUIContent("Copy", "Copy seed to clipboard"), GUILayout.Width(44)))
            GUIUtility.systemCopyBuffer = randomizer.currentSeed.ToString();

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        // Randomize button — most prominent action
        GUI.backgroundColor = new Color(0.4f, 0.8f, 0.4f);
        if (GUILayout.Button("⟳  Randomize New Planet", GUILayout.Height(32)))
            randomizer.RandomizePlanet();
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(10);

        // ── Save slots ──────────────────────────────────────────────────────
        EditorGUILayout.LabelField("Save Slots", EditorStyles.boldLabel);

        for (int i = 0; i < PlanetRandomizer.SaveSlotCount; i++)
        {
            EditorGUILayout.BeginHorizontal();

            bool occupied = randomizer.SlotIsOccupied(i);
            string slotLabel = occupied
                ? $"Slot {i + 1}  [{randomizer.GetSlotSeed(i)}]"
                : $"Slot {i + 1}  [empty]";

            EditorGUILayout.LabelField(slotLabel, GUILayout.MinWidth(160));

            GUI.enabled = occupied;
            if (GUILayout.Button("Load", GUILayout.Width(48)))
                randomizer.LoadFromSlot(i);
            GUI.enabled = true;

            if (GUILayout.Button("Save", GUILayout.Width(48)))
                randomizer.SaveToSlot(i);

            GUI.enabled = occupied;
            GUI.backgroundColor = new Color(0.9f, 0.4f, 0.4f);
            if (GUILayout.Button("✕", GUILayout.Width(24)))
            {
                if (EditorUtility.DisplayDialog("Clear slot?",
                    $"Remove saved seed {randomizer.GetSlotSeed(i)} from slot {i + 1}?",
                    "Clear", "Cancel"))
                    randomizer.ClearSlot(i);
            }
            GUI.backgroundColor = Color.white;
            GUI.enabled = true;

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space(4);
        EditorGUILayout.HelpBox(
            "Save stores the current seed into a slot (persists between sessions).\n" +
            "Load applies that seed and regenerates the planet.",
            MessageType.None);

        serializedObject.ApplyModifiedProperties();
    }
}
