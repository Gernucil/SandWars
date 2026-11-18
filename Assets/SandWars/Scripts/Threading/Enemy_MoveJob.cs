using Unity.Burst;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Jobs;

[BurstCompile]
public struct Enemy_MoveJob : IJobParallelForTransform
{    
    [ReadOnly] public NativeArray<float3> InputPositions;
    public NativeArray<float3> OutputPositions;

    [ReadOnly] public NativeParallelMultiHashMap<int, int> Grid;

    public float CellSize;
    public float3 TargetPoint;
    public float Speed;
    public float SpeedMultiplier;
    public float SeparationRadius;
    public float DeltaTime;
    public uint RandomSeed;

    public void Execute(int index, TransformAccess transform)
    {
        float3 currentPos = InputPositions[index];
        var random = new Unity.Mathematics.Random(RandomSeed + (uint)index);

        // --- 1. Движение к цели ---
        float3 toTarget = TargetPoint - currentPos;
        float distToTarget = math.length(toTarget);

        float3 desiredVelocity = float3.zero;
        if (distToTarget > 0.01f)
        {
            desiredVelocity = math.normalize(toTarget) * Speed;
        }

        // --- 2. Избегание соседей через Spatial Hash Grids ---
        float3 separationForce = float3.zero;
        int neighborCount = 0;

        // Координаты текущей ячейки
        int3 cellCoords = (int3)math.floor(currentPos / CellSize);

        // Проходим по 3x3x3 соседним ячейкам
        for (int x = -1; x <= 5; x++)
        {
            for (int y = -1; y <= 5; y++)
            {
                for (int z = -1; z <= 5; z++)
                {
                    int3 neighborCell = cellCoords + new int3(x, y, z);
                    int hash = (int)math.hash(neighborCell);

                    // Получаем итератор по всем юнитам в этой ячейке
                    var bucket = Grid.GetValuesForKey(hash);
                    while (bucket.MoveNext())
                    {
                        int otherIndex = bucket.Current;
                        if (otherIndex == index) break; // Пропускаем себя

                        float3 otherPos = InputPositions[otherIndex];
                        float3 diff = currentPos - otherPos;
                        float distSq = math.lengthsq(diff);

                        // Если сосед слишком близко
                        if (distSq < SeparationRadius * SeparationRadius && distSq > 0.001f)
                        {
                            float dist = math.sqrt(distSq);
                            // Чем ближе, тем сильнее отталкиваемся
                            float strength = (SeparationRadius - dist)  / SeparationRadius;
                            separationForce += math.normalize(diff) * (strength * 2);
                            neighborCount++;
                        }
                    }
                }
            }
        }

        // --- 3. Итоговый расчет позиции ---
        float3 finalVelocity = new(desiredVelocity);

        // Если есть соседи, добавляем силу отталкивания
        if (neighborCount > 0)
        {
            // Усиливаем отталкивание, чтобы оно могло пересилить движение к цели
            finalVelocity += separationForce * (Speed * 5.0f);
        }
        
        // Если скорость получилась 0 (застрял), добавляем случайный шум
        if (math.lengthsq(finalVelocity) < 0.01f)
        {
            finalVelocity = 0.5f * Speed * new float3(random.NextFloat(-1, 1));
        }
        finalVelocity.y = 0;
        float3 newPos = currentPos + finalVelocity * DeltaTime;

        // Ограничение скорости (опционально)
        // newPos = currentPos + math.clamp(finalVelocity, -Speed, Speed) * DeltaTime;

        OutputPositions[index] = newPos;
        transform.rotation.SetLookRotation(TargetPoint);
        transform.position = OutputPositions[index];
    }
}   
