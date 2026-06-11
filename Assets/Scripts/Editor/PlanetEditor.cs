using Codice.Client.BaseCommands.BranchExplorer;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(Planet))]
public class PlanetEditor : Editor
{
    Planet planet;
    Editor shapeEditor;
    Editor colorEditor;
    Editor atmosphereEditor;
    Editor cloudEditor;
    Editor vegetationEditor;

    public override void OnInspectorGUI()
    {
        using (var check = new EditorGUI.ChangeCheckScope())
        {
            base.OnInspectorGUI();
            if (check.changed)
            {
                planet.GeneratePlanet();
            }
        }

        if (GUILayout.Button("Generate Planet"))
        {
            planet.GeneratePlanet();
        }

        DrawSettingsEditor(planet.shapeSettings,       planet.OnShapeSettingsUpdated,       ref planet.shapeSettingsFoldout,       ref shapeEditor);
        DrawSettingsEditor(planet.colorSettings,       planet.OnColourSettingsUpdated,      ref planet.colorSettingsFoldout,       ref colorEditor);
        DrawSettingsEditor(planet.atmosphereSettings,  planet.OnAtmosphereSettingsUpdated,  ref planet.atmosphereSettingsFoldout,  ref atmosphereEditor);
        DrawSettingsEditor(planet.cloudSettings,       planet.OnCloudSettingsUpdated,       ref planet.cloudSettingsFoldout,       ref cloudEditor);
        DrawSettingsEditor(planet.vegetationSettings,  planet.OnVegetationSettingsUpdated,  ref planet.vegetationSettingsFoldout,  ref vegetationEditor);
    }

    void DrawSettingsEditor(Object settings, System.Action onSettingsUpdated, ref bool foldout, ref Editor editor)
    {
        using (var check = new EditorGUI.ChangeCheckScope())
        {
            if (settings != null)
            {
                foldout = EditorGUILayout.InspectorTitlebar(foldout, settings);
                if (foldout)
                {
                    CreateCachedEditor(settings, null, ref editor);
                    editor.OnInspectorGUI();

                    if (check.changed)
                    {
                        if (onSettingsUpdated != null)
                        {
                            onSettingsUpdated();
                        }
                    }
                }
            }
        }
    }

    private void OnEnable()
    {
        planet = (Planet)target;
    }
}
