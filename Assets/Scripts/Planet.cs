using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Planet : MonoBehaviour
{
    [Range(2, 256)]
    public int resolution = 10;
    public bool autoUpdate = true;
    public enum FaceRenderMask { All, Top, Bottom, Left, Right, Front, Back }
    public FaceRenderMask faceRenderMask;

    public ShapeSettings       shapeSettings;
    public ColorSettings       colorSettings;
    public AtmosphereSettings  atmosphereSettings;
    public CloudSettings       cloudSettings;
    public VegetationSettings  vegetationSettings;

    [HideInInspector] public bool shapeSettingsFoldout;
    [HideInInspector] public bool colorSettingsFoldout;
    [HideInInspector] public bool atmosphereSettingsFoldout;
    [HideInInspector] public bool cloudSettingsFoldout;
    [HideInInspector] public bool vegetationSettingsFoldout;

    ShapeGenerator shapeGenerator = new ShapeGenerator();
    ColorGenerator colorGenerator = new ColorGenerator();

    // Exposed so PlanetVegetation can read elevation + biome data after mesh generation.
    public ShapeGenerator ShapeGen => shapeGenerator;
    public ColorGenerator ColorGen => colorGenerator;

    [SerializeField, HideInInspector]
    MeshFilter[] meshFilters;
    TerrainFace[] terrainFaces;

    //// ------ Ocean Initialization ------
    //[SerializeField] float oceanLevel = 1.02f;
    //[SerializeField] Material oceanMaterial;
    //GameObject ocean;

    //// ------ Cloud Initialization ------
    //[SerializeField] float cloudLevel = 1.05f;
    //[SerializeField] Material cloudMaterial;
    //GameObject clouds;

    void Initialize()
    {
        shapeGenerator.UpdateSettings(shapeSettings);
        colorGenerator.UpdateSettings(colorSettings);

        if (meshFilters == null || meshFilters.Length == 0)
        {
            meshFilters = new MeshFilter[6];
        }

        terrainFaces = new TerrainFace[6];
        Vector3[] directions = 
        { 
            Vector3.up, 
            Vector3.down, 
            Vector3.left, 
            Vector3.right, 
            Vector3.forward, 
            Vector3.back 
        };

        for (int i = 0; i < 6; i++)
        {
            if (meshFilters[i] == null)
            {
                GameObject meshObj = new GameObject("mesh");
                meshObj.transform.parent = transform;

                meshObj.AddComponent<MeshRenderer>();
                meshFilters[i] = meshObj.AddComponent<MeshFilter>();
                meshFilters[i].sharedMesh = new Mesh();
            }
            meshFilters[i].GetComponent<MeshRenderer>().sharedMaterial = colorSettings.planetMaterial;

            terrainFaces[i] = new TerrainFace(shapeGenerator, meshFilters[i].sharedMesh, resolution, directions[i]);
            bool renderFace = faceRenderMask == FaceRenderMask.All || (int)faceRenderMask - 1 == i;
            meshFilters[i].gameObject.SetActive(renderFace);
        }
    }

    public void GeneratePlanet()
    {
        Initialize();
        GenerateMesh();
        GenerateColors();
        GetComponent<PlanetVegetation>()?.Generate();
        //GenerateOcean();
        //GenerateClouds();
    }

    public void OnShapeSettingsUpdated() 
    { 
        if (autoUpdate)
        {
            Initialize();
            GenerateMesh();
        }
    }

    public void OnColourSettingsUpdated()
    {
        if (autoUpdate)
        {
            Initialize();
            GenerateColors();
        }
    }

    public void OnAtmosphereSettingsUpdated()
    {
        if (autoUpdate)
            GetComponent<AtmosphereController>()?.PushToShader();
    }

    public void OnCloudSettingsUpdated()
    {
        if (autoUpdate)
            GetComponent<CloudController>()?.PushToShader();
    }

    public void OnVegetationSettingsUpdated()
    {
        if (autoUpdate)
            GetComponent<PlanetVegetation>()?.Generate();
    }

    void GenerateMesh()
    {
        for (int i = 0; i < 6; i++)
        {
            if (meshFilters[i].gameObject.activeSelf)
            {
                terrainFaces[i].ConstructMesh();
            }
        }
        colorGenerator.UpdateElevation(shapeGenerator.elevationMinMax);
    }

    void GenerateColors()
    {
        colorGenerator.UpdateColours();
        for (int i = 0; i < 6; i++)
        {
            if (meshFilters[i].gameObject.activeSelf)
            {
                terrainFaces[i].UpdateUVs(colorGenerator);
            }
        }
    }

    //void GenerateOcean()
    //{
    //    if (ocean == null)
    //    {
    //        ocean = GameObject.CreatePrimitive(PrimitiveType.Sphere);
    //        StripCollider(ocean);
    //        ocean.transform.parent = transform;
    //        ocean.name = "Ocean";
    //    }

    //    ocean.transform.localPosition = Vector3.zero;
    //    ocean.transform.localScale = Vector3.one * oceanLevel * shapeGenerator.planetRadius * 2f;

    //    ocean.GetComponent<MeshRenderer>().sharedMaterial = oceanMaterial;
    //}

    //void GenerateClouds()
    //{
    //    if (clouds == null)
    //    {
    //        clouds = GameObject.CreatePrimitive(PrimitiveType.Sphere);
    //        StripCollider(clouds);
    //        clouds.transform.parent = transform;
    //        clouds.name = "Clouds";
    //    }
    //    clouds.transform.localPosition = Vector3.zero;
    //    clouds.transform.localScale = Vector3.one * cloudLevel * shapeGenerator.planetRadius * 2f;
    //    clouds.GetComponent<MeshRenderer>().sharedMaterial = cloudMaterial;
    //}

    //static void StripCollider(GameObject obj)
    //{
    //    var col = obj.GetComponent<Collider>();
    //    if (col == null) return;
    //    if (Application.isPlaying)
    //        Destroy(col);
    //    else
    //        DestroyImmediate(col);
    //}
}
