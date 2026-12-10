# `UnityEngine.Pool.ObjectPool<T>` — как это работает

Короткая справка по стандартному пулу Unity и по тому, как он используется
в `Camp_EnemySpawn`.

## Зачем пул

`Instantiate` и `Destroy` дорогие: они создают/уничтожают объекты и нагружают GC.
Пул держит готовые экземпляры и просто включает/выключает их.

## Конструктор

```csharp
var pool = new ObjectPool<Enemy>(
    createFunc: CreateUnit,          // как создать новый объект
    actionOnGet: OnTakeFromPool,     // что сделать при выдаче
    actionOnRelease: OnReturnToPool, // что сделать при возврате
    actionOnDestroy: OnDestroyUnit,  // что сделать при уничтожении пула
    collectionCheck: false,          // проверять двойной возврат?
    defaultCapacity: 20,             // стартовый размер внутреннего стека
    maxSize: 40);                    // максимум объектов в пуле
```

| Параметр | Когда вызывается | Что обычно делают |
|---|---|---|
| `createFunc` | пул пуст, а нужен объект | `Instantiate(prefab)` |
| `actionOnGet` | `pool.Get()` | `SetActive(true)`, поставить на точку спавна |
| `actionOnRelease` | `pool.Release(obj)` | `SetActive(false)`, вернуть родителя |
| `actionOnDestroy` | `pool.Clear()` или переполнение `maxSize` | `Destroy(gameObject)` |

## Жизненный цикл в лагере

```
Camp_EnemySpawn.Get()
        │
        ├─ createFunc → Instantiate(prefab)     (только когда запас пуст)
        ├─ actionOnGet → позиция, масштаб, SetActive(true), Initialize(путь)
        ▼
   юнит живёт, ходит, дерётся
        │
   HP <= 0 → Enemy_Health.Died
        │
        ├─ лагерь: EventBus.SendEnemyKill(...)  (если идёт штурм)
        └─ pool.Release(unit)
                 │
                 └─ actionOnRelease → SetActive(false)
```

При следующей волне `pool.Get()` снова включает уже существующий объект —
`Instantiate` не вызывается.

## Важные правила

1. **Не уничтожать объект вручную.** Если вызвать `Destroy` у объекта из пула,
   пул будет хранить «мёртвую» ссылку. Возвращайте через `Release`.
2. **Один `Release` на один `Get`.** При `collectionCheck: true` пул бросит
   исключение при двойном возврате; в игре проверка выключена ради аллокаций,
   поэтому за этим следит `Camp_EnemySpawn.HandleUnitDied`.
3. **Сбрасывать состояние при выдаче.** Пул не очищает поля: HP, аниматор,
   партиклы и подписки нужно вернуть в исходное состояние. Это делают
   `Enemy_Health.ResetHealth()` и `Enemy_View` в `OnEnable`.
4. **`maxSize` — реальный предел.** Если объектов нужно больше, пул начнёт
   уничтожать возвращённые, а `Get` будет создавать новые. В лагере `maxSize`
   с запасом от расчётного количества юнитов.
5. **`defaultCapacity` не создаёт объекты заранее** — он только задаёт размер
   внутреннего стека. Объекты появляются по мере первых `Get`.

## Отличие от старого самописного пула

Старый `ObjectPool<T>` был очередью на `Queue<T>` с теми же `Get` / `Return`.
Стандартный пул даёт те же возможности, но:
- не нужно поддерживать свой код;
- есть `maxSize`, `collectionCheck`, `Clear()`;
- `Release` вместо `Return` — общепринятое имя.

Файл `Scripts/Threading/ObjectPool.cs` удалён.
