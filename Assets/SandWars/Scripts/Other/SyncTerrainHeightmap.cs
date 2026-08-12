using UnityEngine;

public class SyncTerrainHeightmap : MonoBehaviour
{
    private void Start()
    {
        Terrain terrain = GetComponent<Terrain>();
        TerrainCollider terrainCollider = GetComponent<TerrainCollider>();
        if (terrain != null && terrainCollider != null)
        {
            terrainCollider.terrainData = terrain.terrainData;
            terrain.terrainData.SyncHeightmap();
        }
    }
    
}
