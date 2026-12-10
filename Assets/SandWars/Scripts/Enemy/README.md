# Враги: что и как переименовано

Рефакторинг группы `Enemy_*`: вместо наследования — композиция из небольших компонентов
на одном префабе. Каждый класс отвечает за одно, комментарии внутри кода объясняют
неочевидные места.

## Состав после рефакторинга

| Компонент | Файл | Ответственность |
|---|---|---|
| `Enemy` | `Enemy.cs` | «паспорт»: ссылки на части, `IsAlive`, сообщает о смерти наружу |
| `Enemy_Health` | `Enemy_Health.cs` | HP, урон, смерть, события `Damaged` / `DeathStarted` / `Died` |
| `Enemy_Attack` | `Enemy_Attack.cs` | цели в триггере, кулдаун, урон по вызову из анимации |
| `Enemy_Navigation` | `Enemy_Navigation.cs` | ведёт `NavMeshAgent` по готовым углам маршрута |
| `Enemy_View` | `Enemy_View.cs` | Animator и партиклы смерти |
| `Camp_PathProvider` | `Enemy Structure/Camp_PathProvider.cs` | один общий путь на весь лагерь |
| `Attack` | `Enemy_StateMachine_Attack.cs` | состояние анимации `Hit`: наносит урон один раз |

Лагерь (`Camp_EnemySpawn`) теперь выдаёт юнитов из `UnityEngine.Pool.ObjectPool<Enemy>`.
Подробная справка по пулу — в [POOLING.md](POOLING.md).

## Переименования

| Было | Стало | Почему |
|---|---|---|
| `Enemy_Stats : Enemy` | `Enemy` + `Enemy_Health` | Наследование ломало базовый `Awake`: Unity вызывал только производный, и путь/`grandParent` в `Enemy` не инициализировались. Теперь части независимы. |
| `Enemy_MeleeAttack` | `Enemy_Attack` | Урон теперь приходит из анимации одним ударом, а не каждый кадр. |
| Логика пути внутри `Enemy` | `Enemy_Navigation` | Движение и путь больше не размазаны по корневому классу. |
| `Enemy_AnimatorController` + `Enemy_ParticleController` | `Enemy_View` | Два визуальных класса слиты в один. |
| — | `Camp_PathProvider` | Путь считается один раз на лагерь, а не каждым юнитом. |
| `ObjectPool<T>` (самописный) | `UnityEngine.Pool.ObjectPool<T>` | Стандартный пул Unity, меньше своего кода. |
| `Enemy_Base` | — | Пустая заглушка, удалена. |
| `Enemy_ApplyMove` | — | Дублировал запись позиции из `Enemy_MoveJob`, не использовался. |
| `EventBus.GoToPoint`, `EventBus.AttackTime` | — | Мёртвые события, заменены прямой передачей цели в `Camp_PathProvider`. |

**Не переименовано:** класс `Attack` в `Enemy_StateMachine_Attack.cs`. На него ссылается
ассет `Skeleton AnimController.controller` по GUID; переименование потребовало бы ручной
правки аниматора, поэтому имя оставлено.

**Не переименовано по той же причине:** `ComponentManagmentEnemySpawn` (лежит на объекте сцены)
и `Camp_EnemySpawn` / `Camp_AttackManagment` / `Camp_OverlapCast` (компоненты префаба `EnemyCamp`).

## Как теперь наносится урон

1. `Enemy_Attack` копит таймер `_attackSpeed`.
2. Когда цель есть и таймер вышел — вызывается `AttackStarted`.
3. `Enemy_View` по этому событию ставит триггер `isAttacking` в Animator.
4. Аниматор входит в состояние `Hit`.
5. `Attack.OnStateUpdate` на 0.9 нормализованного времени один раз вызывает
   `Enemy_Attack.AnimationEvent_Attack()`, и тот бьёт всех `IDamagable` в триггере.

Раньше `TryAttackListMember()` вызывался каждый кадр после 0.9 — один враг наносил
урон примерно 60 раз в секунду. Теперь — один раз за вход в состояние.

Клипы анимации лежат внутри FBX (`единый скелет.fbx`), поэтому настоящий AnimationEvent
кодом не добавить. `StateMachineBehaviour` — тот же по смыслу хук и уже привязан в контроллере.

## Как теперь считается путь

1. `Camp_AttackManagment` раз в тик отдаёт цель в `Camp_PathProvider.SetTarget(...)`.
2. Провайдер пересчитывает путь только если цель реально изменилась (допуск 0.5 м).
3. `NavMesh.CalculatePath` вызывается **один раз** и даёт общий список углов на весь лагерь.
4. Каждый `Enemy_Navigation` подписан на `PathUpdated`, берёт ближайший угол и ведёт по нему
   своего `NavMeshAgent`. Пересчёт пути на каждого юнита не выполняется.

Движение по-прежнему делает `NavMeshAgent` — своих компонентов движения и обхода препятствий нет.

## Что изменено в префабах

- `Assets/Resources/Prefabs/Tyler.prefab`: заменены компоненты на `Enemy_Health` (бывший
  `Enemy_Stats`), `Enemy_Attack` (бывший `Enemy_MeleeAttack`), добавлены `Enemy_Navigation`
  и `Enemy_View`. GUID'ы старых скриптов сохранены, поэтому значения из инспектора не потерялись.
- `Assets/SandWars/LocalPrefabs/Enemy&Structure/EnemyCamp.prefab`: на корень добавлен
  `Camp_PathProvider`.

Ручная правка в редакторе не требуется. Если появится желание перейти на настоящий
AnimationEvent — клип лежит в FBX, его нужно открыть в Unity и добавить событие
`AnimationEvent_Attack` вручную; код к этому готов.
