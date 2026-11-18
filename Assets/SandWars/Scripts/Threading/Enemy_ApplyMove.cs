using Unity.Burst;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine.Jobs;

[BurstCompile]
public struct Enemy_ApplyMove : IJobParallelForTransform
{
    [ReadOnly] public NativeArray<float3> OutputPosition;
    public void Execute(int index, TransformAccess transform)
    {
        transform.position = OutputPosition[index];
    }
}