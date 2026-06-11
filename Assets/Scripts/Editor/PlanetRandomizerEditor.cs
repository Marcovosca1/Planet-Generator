using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PlanetRandomizer))]
public class PlanetRandomizerEditor : Editor
{
    PlanetRandomizer randomizer;

    // State for the "save current state" name field
    string saveName = "";

    // Cached list of saved planets (refreshed on demand)
    List<PlanetSaveData> saves;
    bool savesFoldout = true;

    void OnEnable()
    {
        randomizer = (PlanetRandomizer)target;
        RefreshSaves();
    }

    void RefreshSaves() => saves = PlanetSaveManager.LoadAll();

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(serializedObject.FindProperty("planet"));
        EditorGUILayout.Space(6);

        // ── Seed ────────────────────────────────────────────────────────────
        EditorGUILayout.LabelField("Planet Seed", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("currentSeed"), GUIContent.none);
        serializedObject.ApplyModifiedProperties();

        if (GUILayout.Button("Apply", GUILayout.Width(54)))
            randomizer.ApplyCurrentSeed();

        if (GUILayout.Button(new GUIContent("Copy", "Copy seed to clipboard"), GUILayout.Width(44)))
            GUIUtility.systemCopyBuffer = randomizer.currentSeed.ToString();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);
        GUI.backgroundColor = new Color(0.4f, 0.85f, 0.4f);
        if (GUILayout.Button("⟳  Randomize New Planet", GUILayout.Height(30)))
            randomizer.RandomizePlanet();
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(10);

        // ── Cloud controls ──────────────────────────────────────────────────
        EditorGUILayout.LabelField("Clouds", EditorStyles.boldLabel);
        bool hasCloudSettings = randomizer.planet != null
                             && randomizer.planet.cloudSettings != null;

        if (!hasCloudSettings)
        {
            EditorGUILayout.HelpBox(
                "Assign a CloudSettings asset to the Planet to control clouds.",
                MessageType.None);
        }
        else
        {
            CloudSettings cs      = randomizer.planet.cloudSettings;
            bool           active = cs.active;

            EditorGUILayout.BeginHorizontal();

            // Enable / Disable toggle
            GUI.backgroundColor = active
                ? new Color(0.95f, 0.55f, 0.2f)   // orange  → click to disable
                : new Color(0.4f,  0.85f, 0.4f);   // green   → click to enable
            if (GUILayout.Button(active ? "☁  Disable Clouds" : "☁  Enable Clouds",
                                 GUILayout.Height(26)))
            {
                Undo.RecordObject(cs, active ? "Disable Clouds" : "Enable Clouds");
                cs.active = !active;
                EditorUtility.SetDirty(cs);
                randomizer.planet.OnCloudSettingsUpdated();
            }

            // Randomize Clouds — always enables clouds when pressed
            GUI.backgroundColor = new Color(0.4f, 0.7f, 1f);
            if (GUILayout.Button("⟳  Randomize Clouds", GUILayout.Height(26)))
            {
                Undo.RecordObject(cs, "Randomize Clouds");
                randomizer.RandomizeClouds();
                EditorUtility.SetDirty(cs);
            }

            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space(10);

        // ── Vegetation controls ──────────────────────────────────────────────
        EditorGUILayout.LabelField("Vegetation", EditorStyles.boldLabel);
        bool hasVegetationSettings = randomizer.planet != null
                                  && randomizer.planet.vegetationSettings != null;

        if (!hasVegetationSettings)
        {
            EditorGUILayout.HelpBox(
                "Assign a VegetationSettings asset to the Planet to control vegetation.",
                MessageType.None);
        }
        else
        {
            VegetationSettings vs     = randomizer.planet.vegetationSettings;
            bool               active = vs.active;

            EditorGUILayout.BeginHorizontal();

            GUI.backgroundColor = active
                ? new Color(0.95f, 0.55f, 0.2f)   // orange → click to disable
                : new Color(0.4f,  0.85f, 0.4f);   // green  → click to enable
            if (GUILayout.Button(active ? "🌿  Disable Vegetation" : "🌿  Enable Vegetation",
                                 GUILayout.Height(26)))
            {
                Undo.RecordObject(vs, active ? "Disable Vegetation" : "Enable Vegetation");
                vs.active = !active;
                EditorUtility.SetDirty(vs);
                randomizer.planet.OnVegetationSettingsUpdated();
            }

            GUI.backgroundColor = new Color(0.4f, 0.7f, 1f);
            if (GUILayout.Button("⟳  Randomize Vegetation", GUILayout.Height(26)))
            {
                Undo.RecordObject(vs, "Randomize Vegetation");
                randomizer.RandomizeVegetation();
                EditorUtility.SetDirty(vs);
            }

            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space(10);

        // ── Quick save slots (seed-only) ────────────────────────────────────
        EditorGUILayout.LabelField("Quick Seed Slots", EditorStyles.boldLabel);
        for (int i = 0; i < PlanetRandomizer.SaveSlotCount; i++)
        {
            EditorGUILayout.BeginHorizontal();
            bool occupied = randomizer.SlotIsOccupied(i);
            string label  = occupied
                ? $"Slot {i + 1}  [{randomizer.GetSlotSeed(i)}]"
                : $"Slot {i + 1}  [empty]";
            EditorGUILayout.LabelField(label, GUILayout.MinWidth(160));

            GUI.enabled = occupied;
            if (GUILayout.Button("Load", GUILayout.Width(48))) randomizer.LoadFromSlot(i);
            GUI.enabled = true;
            if (GUILayout.Button("Save", GUILayout.Width(48))) randomizer.SaveToSlot(i);

            GUI.enabled = occupied;
            GUI.backgroundColor = new Color(0.9f, 0.4f, 0.4f);
            if (GUILayout.Button("✕", GUILayout.Width(24)))
            {
                if (EditorUtility.DisplayDialog("Clear slot?",
                        $"Remove seed {randomizer.GetSlotSeed(i)} from slot {i + 1}?",
                        "Clear", "Cancel"))
                    randomizer.ClearSlot(i);
            }
            GUI.backgroundColor = Color.white;
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space(10);

        // ── Save current planet state (full snapshot with name) ─────────────
        EditorGUILayout.LabelField("Save Current State", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        saveName = EditorGUILayout.TextField(saveName);
        GUI.enabled = !string.IsNullOrWhiteSpace(saveName);
        GUI.backgroundColor = new Color(0.4f, 0.6f, 1f);
        if (GUILayout.Button("Save", GUILayout.Width(54)))
        {
            bool proceed = true;
            if (PlanetSaveManager.Exists(saveName))
                proceed = EditorUtility.DisplayDialog("Overwrite?",
                    $"\"{saveName}\" already exists. Overwrite it?", "Overwrite", "Cancel");
            if (proceed)
            {
                randomizer.SaveCurrentState(saveName);
                RefreshSaves();
            }
        }
        GUI.backgroundColor = Color.white;
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.HelpBox(
            "Saves ALL current settings (noise, colors, biomes) — not just the seed.\n" +
            $"Files are written to: .../{System.IO.Path.GetFileName(PlanetSaveManager.SaveDirectory)}/",
            MessageType.None);

        EditorGUILayout.Space(10);

        // ── Saved planets list ──────────────────────────────────────────────
        EditorGUILayout.BeginHorizontal();
        savesFoldout = EditorGUILayout.Foldout(savesFoldout, $"Saved Planets  ({saves.Count})", true, EditorStyles.foldoutHeader);
        if (GUILayout.Button("↺", GUILayout.Width(26), GUILayout.Height(18)))
            RefreshSaves();
        EditorGUILayout.EndHorizontal();

        if (savesFoldout)
        {
            if (saves.Count == 0)
            {
                EditorGUILayout.HelpBox("No saved planets yet.", MessageType.None);
            }
            else
            {
                foreach (var save in saves)
                {
                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                    // Name + seed + date on one line
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField(
                        save.planetName,
                        EditorStyles.boldLabel,
                        GUILayout.MinWidth(120));
                    EditorGUILayout.LabelField(
                        $"seed {save.seed}",
                        EditorStyles.miniLabel,
                        GUILayout.Width(90));
                    EditorGUILayout.LabelField(
                        save.savedAt,
                        EditorStyles.miniLabel);
                    EditorGUILayout.EndHorizontal();

                    // Biome count summary
                    int biomeCount = save.colors?.biomes?.biomes?.Length ?? 0;
                    EditorGUILayout.LabelField(
                        $"{biomeCount} biome{(biomeCount != 1 ? "s" : "")}  |  radius {save.shape?.planetRadius:F0}",
                        EditorStyles.miniLabel);

                    EditorGUILayout.BeginHorizontal();
                    GUI.backgroundColor = new Color(0.4f, 0.85f, 0.4f);
                    if (GUILayout.Button("Load", GUILayout.Height(22)))
                        randomizer.LoadFromSave(save);
                    GUI.backgroundColor = Color.white;

                    if (GUILayout.Button(new GUIContent("Copy name", "Copy planet name to the save field above"),
                            GUILayout.Width(80), GUILayout.Height(22)))
                        saveName = save.planetName;

                    GUI.backgroundColor = new Color(0.9f, 0.4f, 0.4f);
                    if (GUILayout.Button("Delete", GUILayout.Width(58), GUILayout.Height(22)))
                    {
                        if (EditorUtility.DisplayDialog("Delete planet?",
                                $"Permanently delete \"{save.planetName}\"?", "Delete", "Cancel"))
                        {
                            PlanetSaveManager.Delete(save.planetName);
                            RefreshSaves();
                        }
                    }
                    GUI.backgroundColor = Color.white;
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    EditorGUILayout.Space(2);
                }
            }
        }

        serializedObject.ApplyModifiedProperties();
    }
}
