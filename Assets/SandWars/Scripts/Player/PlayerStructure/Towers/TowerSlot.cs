using UnityEngine;

/// <summary>
/// Точка на карте, в которой можно построить башню.
/// <para>
/// Объекты с этим компонентом расставляются по сцене и называются <c>TowerSlot</c>:
/// <see cref="TowerBuildManager"/> находит их лучом из камеры по клику мыши.
/// Слот сам решает, куда именно ставить башню (точка спавна) и в каком повороте,
/// и не даёт построить две башни в одном месте.
/// </para>
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
public class TowerSlot : MonoBehaviour
{
    [Tooltip("Точка, в которой появится башня. Если не задана — используется позиция самого слота.")]
    [SerializeField] private Transform _spawnPoint;

    [Tooltip("Поворачивать башню по повороту слота. Выключите, если башня должна смотреть в мировые оси.")]
    [SerializeField] private bool _useSlotRotation = true;

    [Tooltip("Необязательный контейнер для построенных башен. Если не задан — башня создаётся в корне сцены.")]
    [SerializeField] private Transform _towerParent;

    /// <summary>Занят ли слот постройкой.</summary>
    public bool IsOccupied { get; private set; }

    /// <summary>Построенная башня. <c>null</c>, пока слот свободен.</summary>
    public GameObject Tower { get; private set; }

    /// <summary>Мировая позиция, в которой появится башня.</summary>
    public Vector3 SpawnPosition => _spawnPoint != null ? _spawnPoint.position : transform.position;

    /// <summary>Можно ли строить в этот слот прямо сейчас.</summary>
    public bool CanBuild => !IsOccupied && isActiveAndEnabled;

    /// <summary>
    /// Создаёт башню в слоте.
    /// </summary>
    /// <param name="towerPrefab">Префаб башни. Пустой префаб игнорируется.</param>
    /// <returns>Созданная башня или <c>null</c>, если слот занят или префаб не передан.</returns>
    public GameObject Build(GameObject towerPrefab)
    {
        if (!CanBuild || towerPrefab == null)
            return null;

        Quaternion rotation = _useSlotRotation ? transform.rotation : Quaternion.identity;
        Tower = Instantiate(towerPrefab, SpawnPosition, rotation, _towerParent);
        IsOccupied = true;
        return Tower;
    }

    /// <summary>
    /// Освобождает слот и уничтожает построенную башню.
    /// Нужен для будущей продажи/сноса: сама по себе игра его пока не вызывает.
    /// </summary>
    public void Clear()
    {
        if (Tower != null)
            Destroy(Tower);

        Tower = null;
        IsOccupied = false;
    }

    // Слот должен быть виден лучу даже если его коллайдер настроен как триггер.
    private void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }
}
