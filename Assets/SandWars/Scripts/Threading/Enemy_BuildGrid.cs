using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

[BurstCompile]
public struct Enemy_BuildGrid : IJobParallelFor
{
    [ReadOnly] public NativeArray<float3> Positions;
    
    public NativeParallelMultiHashMap<int, int>.ParallelWriter GridWriter;
    
    public float CellSize;
    public void Execute(int index)
    {        
        float3 pos = Positions[index];

        int x = (int)math.floor(pos.x / CellSize);
        int y = (int)math.floor(pos.y / CellSize);
        int z = (int)math.floor(pos.z / CellSize);
        
        var hash = (int)math.hash(new int3(x, y, z));
        
        GridWriter.Add(hash, index);
    }
}
