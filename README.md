# SandWars — Tower Defense + FPS на Unity (URP)

![Геймплей](Docs/screenshot.png)

3D-прототип на Unity 6: лагеря спавнят отряды юнитов, отряды маршем идут к точке сбора, башни
ищут цели и стреляют, юниты атакуют строения в ближнем бою. Игрок от первого лица участвует в
бою, собирает ресурсы и отбивает волны. Цикл замкнут: спавн → марш → бой → смерть → откат
таймера → респавн, без утечек между итерациями.

> **Важно:** в репозитории только C#-код (66 файлов, ~2,8 тыс. строк). Сцены, префабы,
> материалы и текстуры не коммитятся (см. `.gitignore`), поэтому проект **не собирается из
> клона** — это портфолио-срез кода, а не дистрибутив. Скриншот выше снят с рабочей
> Windows-сборки.

## Что реализовано

**Игровой цикл Tower Defense**
- Лагеря (`Camp_EnemySpawn`, `Camp_AttackManagment`) спавнят отряды из пула и отправляют их к
  точке сбора; стоимость юнита считается из его статов (`CalculateUnitCost`).
- Башни: поиск цели (`Tower_SearchTarget`), поворот (`Rotator`), абстрактная атака
  (`Tower_BaseAttack` → `Tower_Archer`).
- Юниты: state machine атаки (`Enemy_StateMachine_Attack`), ближний бой, статы, смерть и
  возврат в пул.

**Инфраструктура**
- `ObjectPool<T>` — пул юнитов и оружия вместо `Instantiate/Destroy`, меньше мусора в GC.
- `EventBus` — статические события: башни, лагеря, экономика и UI не держат ссылок друг на друга.
- `Timer` / `TimeInvoker` / `TimeTickSystem` — таймеры с тиками для откатов спавна и игровых событий.
- Интерфейсы для развязки: `IDamagable`, `IInteractable`, `IReloadScene`, `TriggerType_Enum`.

**Игрок**
- `CharacterController`-движение, рывок (`Player_Dash`), взаимодействие (`Player_Interaction`).
- Оружие: пистолет, дробовик, граната с физикой; пул оружия (`WeaponPool`), перезарядка.
- Input System, HUD: HP, ресурсы, таймеры, экран смерти.

**Производительность (по профайлеру, а не на глаз)**
- Движение большого числа юнитов переведено на Burst + Job System — см.
  [`Assets/SandWars/Scripts/Threading/README.md`](Assets/SandWars/Scripts/Threading/README.md):
  spatial hash grid на `NativeParallelMultiHashMap`, расталкивание соседей в
  `IJobParallelForTransform`, двойная буферизация `NativeArray`.
- LOD и Occlusion Culling против batches от растительности на Terrain.
- Меньше Shadow Casters, GPU instancing для травы (`GPU_InctancingEnable`).
- Пул объектов вместо частых аллокаций.

## Структура

```
Assets/SandWars/Scripts/
├── Enemy/               юниты, лагеря, спавн, state machine атаки
│   └── Enemy Structure/ бараки, точка сбора, менеджмент отрядов
├── Player/              движение, рывок, взаимодействие, оружие
│   └── PlayerStructure/ башни, статы ядра
├── Global/              EventBus, таймеры, тики
├── ResourceSystem/      руда, магазин, экономика
├── UI/                  HUD, HP-бары, таймеры, экран смерти
├── Threading/           Burst + Jobs прототип движения толпы (отдельный README)
└── Other/               утилиты: gizmo, overlap-типы, terrain heightmap
```

## Стек

Unity 6 (6000.0.68f1), URP, C#, Input System, Unity Jobs / Burst / Collections /
Mathematics, TextMeshPro, Git.

## Известные ограничения

- Репозиторий содержит только скрипты: без сцен и префабов проект не запускается.
- Попытка написать собственный NavMesh вместо `NavMeshAgent` не доведена до конца — обход
  препятствий не реализован, юниты идут напрямую.
- В `Threading` остались 4 известных бага (перечислены в README рядом с кодом): диапазон
  соседних ячеек, `break` вместо `continue`, no-op поворот через `transform.rotation`,
  неиспользуемый `Enemy_ApplyMove`.
- Часть имён с опечатками (`Envirenment`, `ComponentManagment`) — наследие ранних итераций.

## Лицензия

См. [LICENSE](LICENSE).
