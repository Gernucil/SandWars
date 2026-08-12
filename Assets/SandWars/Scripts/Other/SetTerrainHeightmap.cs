using UnityEngine;

public class SetTerrainHeightmap : MonoBehaviour
{
   
    [ContextMenu("Force Update Terrain Collider")]
    void ForceUpdateTerrainCollider()
    {
        Terrain terrain = GetComponent<Terrain>();
        if (terrain == null) return;

        TerrainData tData = terrain.terrainData;
        int w = tData.heightmapResolution;
        int h = tData.heightmapResolution;
        float[,] heights = tData.GetHeights(0, 0, w, h);
        tData.SetHeights(0, 0, heights);
    }
}
