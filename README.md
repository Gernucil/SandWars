# SandWars — Tower Defense + FPS на Unity (URP)

3D-прототип на Unity 6: лагеря спавнят отряды юнитов, отряды маршем идут к точке сбора, башни
ищут цели и стреляют, юниты атакуют строения в ближнем бою. Игрок от первого лица собирает
ресурсы, строит башни, воюет и открывает панель технологий. Цикл замкнут: спавн → марш → бой →
смерть → откат таймера → респавн, без утечек между итерациями.

Последний рефакторинг: ввод собран в `Player_Input`, оружие — в `WeaponController`, башни
ставятся из магазина через `TowerBuildManager`, логика волн отделена от UI (`Data_WaveTimer` /
`UI_ScreenTimer`), враги переведены на композицию и общий маршрут лагеря.

> **Важно:** в репозитории только C#-код (73 игровых скрипта, ~3,9 тыс. строк, и 4
> editor-скрипта, ~1,7 тыс. строк). Сцены, префабы, материалы и текстуры не коммитятся
> (см. `.gitignore`), поэтому проект **не собирается из клона** — это портфолио-срез кода,
> а не дистрибутив.

## Что реализовано

**Игровой цикл Tower Defense**
- Лагеря (`Camp_EnemySpawn`, `Camp_AttackManagment`) спавнят отряды из `ObjectPool<Enemy>` и
  отправляют их к точке сбора; маршрут считается один раз на лагерь (`Camp_PathProvider`), а
  каждый юнит получает готовую цель через `NavMeshAgent` (`Enemy_Navigation`).
- Стоимость юнита считается из его статов (`CalculateUnitCost`), длина волны и фаза штурма —
  в `Data_WaveTimer`.
- Башни: поиск цели (`Tower_SearchTarget`), поворот (`Rotator`), абстрактная атака
  (`Tower_BaseAttack` → `Tower_Archer`).
- Юниты собраны из частей: `Enemy` хранит ссылки, `Enemy_Health` отвечает за урон и смерть,
  `Enemy_Attack` — за ближний бой, `Enemy_Navigation` — за движение, `Enemy_View` — за
  анимацию и партиклы. Атака идёт через state machine, мёртвые юниты возвращаются в пул.
- Постройка башен: `TowerBuildManager` берёт префаб и цену из магазина, показывает призрак
  под курсором (луч по полу обновляется каждый кадр), ставит башню по ЛКМ и отменяет выбор
  по ПКМ или Escape. Клики по UI игнорируются, занятые места проверяются отдельно.

**Игрок**
- `Player_Input` — единственный источник ввода (WASD, Space, LeftShift, ЛКМ, «1», E, Escape):
  остальные скрипты читают готовые значения и события, а не `Keyboard`/`Mouse` напрямую.
- `CharacterController`-движение, рывок по двойному LeftShift (`Player_Dash`), взаимодействие
  с объектами (`Player_Interaction`).
- Панель технологий (`Tech_EnableUI`): E открывает и закрывает, Escape закрывает; на время
  панели движение и обзор выключаются, курсор освобождается.
- Оружие: `WeaponController` хранит слоты, переключает их по «1» и вызывает `Attack` по ЛКМ.
  Пистолет, дробовик и гранатомёт живут отдельными скриптами; гранаты и эффекты попадания
  переиспользуются из пулов.

**Инфраструктура**
- `ObjectPool<T>` из `UnityEngine.Pool` — пул юнитов вместо `Instantiate/Destroy`; у гранат и
  эффектов попадания свои небольшие пулы.
- `EventBus` — статические события для башен, лагерей, экономики и UI; локальные события
  (например, `Enemy_Health.Died`) не тянут глобальные зависимости.
- `Timer` / `TimeInvoker` / `TimeTickSystem` — таймеры с тиками; `Data_WaveTimer` содержит
  логику волн, `UI_ScreenTimer` только рисует прогресс.
- `Store` — хранилище ресурсов сцена: пополнение из руды, `TrySpend` для покупок и откат
  неудачной траты.
- Интерфейсы для развязки: `IDamagable`, `IInteractable`, `ICloseable`, `IReloadScene`,
  `TriggerType_Enum`.

**Производительность (по профайлеру, а не на глаз)**
- Куски руды лежат в яме kinematic и без гравитации, пока руда цела: 21 тело на яму и 13 ям —
  это 273 тела, которые не участвуют в физике до разрушения.
- `AlembicStartPlayer` не двигает время Alembic-анимации, пока лагерь не виден ни одной камерой.
- `Enemy_View` отправляет `Animator.SetFloat("velocity")` только при изменении скорости.
- Пул объектов вместо частых аллокаций; LOD и Occlusion Culling против batches от
  растительности на Terrain; меньше Shadow Casters, GPU instancing для травы
  (`GPU_InctancingEnable`).
- Отдельный исследовательский прототип толпы на Burst + Job System — см.
  [`Assets/SandWars/Scripts/Threading/README.md`](Assets/SandWars/Scripts/Threading/README.md):
  spatial hash grid на `NativeParallelMultiHashMap`, расталкивание соседей в
  `IJobParallelForTransform`, двойная буферизация `NativeArray`.

**Инструменты разработчика**
- `Assets/SandWars/Editor/MapFromScreenshots` — окно `Tools/SandWars/Map From Screenshots`:
  делает орто-снимок карты сверху, нарезает его на тайлы и склеивает обратно; без
  подтверждения ничего не перезаписывает.
- `Assets/SandWars/Editor/BuildPerf` и `Assets/SandWars/Scripts/Dev/PerfBenchmark` — сборка
  Development Build с профайлером и замер кадра по аргументу `-perfbench` с выгрузкой CSV.

## Структура

```
Assets/SandWars/
├── Scripts/
│   ├── Enemy/               юниты, лагеря, спавн, state machine атаки
│   │   └── Enemy Structure/ бараки, точка сбора, маршрут лагеря
│   ├── Player/              ввод, движение, рывок, взаимодействие
│   │   ├── PlayerStructure/ башни, постройка башен, статы ядра
│   │   └── Weapon/          оружие, слоты, гранаты, эффекты попадания
│   ├── Global/              EventBus, Data_WaveTimer, таймеры, тики
│   ├── ResourceSystem/      руда, магазин, экономика
│   ├── UI/                  HUD, HP-бары, таймер волны, панель технологий
│   ├── Threading/           Burst + Jobs прототип толпы (отдельный README)
│   ├── Dev/                 замер производительности в билде
│   └── Other/               утилиты: gizmo, overlap-типы, terrain heightmap
└── Editor/                  Map From Screenshots, BuildPerf
```

## Стек

Unity 6 (6000.0.68f1), URP, C#, Input System, Unity Jobs / Burst / Collections /
Mathematics, TextMeshPro, Git.

## Известные ограничения

- Репозиторий содержит только скрипты: без сцен и префабов проект не запускается.
- `Threading` — исследовательский прототип, в игре не используется: юниты ходят через
  `NavMeshAgent` и общий путь лагеря. В прототипе остались известные баги (перечислены в его
  README): диапазон соседних ячеек, `break` вместо `continue`, no-op поворот через
  `transform.rotation`, загрузка префаба через `Resources.Load`.
- Часть имён с опечатками (`Envirenment`, `ComponentManagment`) — наследие ранних итераций.
- Слои, маски и ссылки на объекты живут в сценах и префабах, а не в коде: при переносе сцены
  их нужно проверять вручную.

## Лицензия

См. [LICENSE](LICENSE).
