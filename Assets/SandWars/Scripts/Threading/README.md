# Crowd movement на Burst + Job System

Прототип передвижения толпы юнитов без `NavMeshAgent`: каждый юнит держит направление на
цель и расталкивается с соседями по spatial hash grid. Вся математика — в джобах, `Transform`
пишется через `IJobParallelForTransform`.

Взят из отдельного рефакторинг-проекта, где я собирал системы с нуля, чтобы потом переносить
в игру. Здесь код лежит как есть — это исследовательский прототип, а не продакшн-модуль.

## Как это работает (один кадр)

1. `Enemy_BuildGrid` (`IJobParallelFor`, `[BurstCompile]`) — раскладывает позиции юнитов по
   ячейкам `NativeParallelMultiHashMap<int, int>`; ключ — `math.hash(int3)` от координат ячейки.
2. `Enemy_MoveJob` (`IJobParallelForTransform`, `[BurstCompile]`, зависит от `buildHandle`) —
   для каждого юнита: вектор к цели + сила расталкивания от соседей из 3×3×3 ячеек; результат
   пишется в выходной `NativeArray<float3>` и в `TransformAccess`.
3. Двойная буферизация `_posBufferA` / `_posBufferB`: джоб читает один буфер и пишет в другой,
   флаг `_useAAsInput` переключается каждый кадр — нет гонки «читаю то, что сам пишу».

Память выделяется один раз (`Allocator.Domain`) и освобождается в `OnDestroy`:
`NativeParallelMultiHashMap`, два `NativeArray<float3>`, `TransformAccessArray`.
Спавн идёт из `UnityEngine.Pool.ObjectPool<Enemy>` (раньше был самописный `ObjectPool<T>`),
чтобы не дёргать `Instantiate` на каждом юните.

## Зависимости

- `com.unity.burst`
- `com.unity.collections` (нужен `NativeParallelMultiHashMap`, `Allocator.Domain` — Unity 2022.2+)
- `Unity.Mathematics`
- `com.unity.jobs`-часть (`IJobParallelForTransform`) входит в модуль ядра

В проекте SandWars эти пакеты не подключены — код вынесен сюда как образец, а не как
работающая часть сцены.

## Что не сделано / известные проблемы

- Свой NavMesh вместо `NavMeshAgent` — попытка была, компетенции на тот момент не хватило:
  обход препятствий не реализован, юниты идут напрямую и застревают в геометрии.
- `for (x = -1; x <= 5; x++)` в `Enemy_MoveJob` перебирает 216 ячеек вместо 27 — должно быть
  `-1..1`. Это ошибка, найденная после профилирования, исправление в очереди.
- `if (otherIndex == index) break;` выходит из бакета целиком вместо `continue` — часть соседей
  не учитывается.
- `transform.rotation.SetLookRotation(...)` — no-op: `rotation` возвращает копию кватерниона.
  Поворот нужно писать через `transform.rotation = quaternion.LookRotationSafe(...)`.
- `Enemy_Manager` грузит префаб через `Resources.Load` — это демонстрационный вход, не продакшн.

В самой игре этот прототип не используется: юниты ходят через `NavMeshAgent`
(`Enemy_Navigation`), а путь считается один раз на лагерь (`Camp_PathProvider`).
Прототип оставлен как пример работы с Burst и `TransformAccessArray`.

Пункты выше — сознательно оставленный «как было» срез: прототип писался, чтобы разобраться
в Burst, `NativeArray` и `TransformAccessArray` на живом примере.
