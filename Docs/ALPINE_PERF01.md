# ALPINE_PERF01 — аудит сохранённого AlpineFree01FSandbox

12 декабря 2026. **F принят как геометрическая и геймплейная основа массива.** Остаточная неоднозначность высоты при экстремально близких пролётах допустима. Дальность Dotted **33.75u** и sweep **3.5u** сохраняются. Полиш подножий и границ материалов отложен. Этот проход добавляет измерения в F и не продвигает массив в кампанию. [Контракт F](ALPINE_FREE01F.md)

**Диагноз.** На проверенной машине основной постоянный CPU-расход в полёте — построение геометрии радара и обновление Canvas. Стартовый фриз воспроизвёлся при переходе Editor в Play Mode. Основные повторяемые расходы — интеграция сцены, чтение меша препятствия и `GC.Collect`. Первый измеренный `FlightSession.Awake` добавил отдельную задержку, которая почти исчезла на повторе. Кэш Y78 был готов до первого использования. Стабильному полёту у гор отключение Dotted почти ничего не выиграло, а F10 ощутимо увеличил CPU и число отрисовок.

## Условия и источники измерений

- Один открытый редактор **Unity 6000.6.10f1**, Windows, Ryzen 9 9900X3D, RTX 5090, D3D12, Game View **1920×897**, quality **PC**, общий production URP, VSync 0, target FPS −1. Сохранённая сцена открыта чистой. Domain Reload выключен, Scene Reload включён. `Application.isFocused=True` на всех учтённых пролётах. Отдельный флаг активности окна редактора в CLI-записях был False. Play Mode замеры относятся к этому состоянию окна.
- Перед диагностическим патчем записаны два startup Timeline с предварительными Edit Mode кадрами и десять пролётов CPU Timeline. После патча сняты два startup с F-маркерами, три прохода для первой активации Dotted и F10, шесть проходов overhead, минутный непрерывный полёт и захват Timeline вокруг всплеска GC. Подробные captures, статистика и логи лежат в игнорируемом Git `Library/TridentElite/AlpinePerf01/`.
- Прямой коридор — мировые X от **−155 до −60**, Y **78**, курс **90°**. Z **−783** у гор, Z **−1090** вдали. По сохранённому контуру дистанции на коридоре **18.7–27.3u** и **325.7–327.9u** соответственно. Фактическая скорость в учтённых кадрах **70u/s** в cruise и **140u/s** на afterburner. Сравнения предупреждения и F10 идут по одному ближнему коридору. Перестановка самолёта и разгон предшествуют учтённому отрезку. Автоматика подаёт штатный `FlightInput`, использует штатный snap сохранённой камеры и оставляет sweep активным.
- Процентили кадров рассчитаны ближайшим рангом по объединённым двум повторениям каждого случая. CPU Timeline суммирует вызовы маркера за кадр. В его выборку также входит короткий подлёт, поэтому числа кадров Timeline отличаются от счётчиков маршрута. `EditorLoop` включает вложенный `PlayerLoop`. Экспортёр дополнительно вычитает вложенные samples по дереву. `FrameTimingManager` возвращает отложенные данные. GPU сравнивается по диапазону медиан отдельных проходов с валидными значениями. [Unity Profiler markers](https://docs.unity.com/en-us/engine/6000.0/manual/analysis/profiler/markers) · [Unity Frame Timing Manager](https://docs.unity.com/en-us/engine/6000.0/manual/analysis/graphics-performance-profiling/frame-timing-manager/manager)

## Startup

| CPU Timeline и переход Play, мс | Baseline 1 | Baseline 2 | F-маркеры 1 | F-маркеры 2 |
|---|---:|---:|---:|---:|
| Команда Play → `EnteredPlayMode` | 154.48 | 149.21 | 286.27 | 122.21 |
| Длительность кадра с `EnterPlayMode` | 155.65 | 150.27 | 288.06 | 123.24 |
| `EditorLoop` в этом кадре, включая `PlayerLoop` | 155.39 | 150.01 | 287.70 | 122.98 |
| Вложенный `PlayerLoop` | 11.31 | 12.06 | 55.68 | 11.46 |
| `EditorSceneManager.LoadScenes` | 82.18 | 75.16 | 113.67 | 58.99 |
| `RadarTerrainObstacle.OnEnable` | 24.62 | 28.02 | 26.67 | 25.18 |
| `FlightSession.Awake` | 17.64 | 0.43 | 23.98 | 0.40 |
| F `Bind` / создание warning | — | — | 21.04 / 19.78 | 0.34 / 0.31 |
| Регистрация F, с prime / union отдельно | — | — | 1.86 / 0.61 / 0.22 | 0.21 / 0.015 / 0.008 |
| `GC.Collect` на main | 23.01 | 29.21 | 16.08 | 22.62 |

Маркерные интервалы вложены. Вся таблица относится к уже открытому редактору. Первый прогон с F-маркерами сделан после перекомпиляции и показывает дополнительную вариативность первого входа. Прогон с холодного процесса и холодного shader cache требует отдельного измерения.

1. `FlightSession.Awake` связывает игрока, камеру, HUD и F-обработчик. При первом входе с новыми маркерами **19.78 из 23.98 мс** внутри `TerrainCollisionWarning.Create`, включая создание warning-компонента и синтез его аудиоклипа. На повторе **0.31 мс**. Данные выделяют подсистему и не разделяют её первый вызов на JIT, нативную инициализацию и создание аудио.
2. `RadarTerrainObstacle.OnEnable` читает единственный readable native mesh F (**242 352 вершины**, **80 784 треугольника** в трёх submeshes), получает массивы `mesh.vertices` и `mesh.triangles`, разворачивает индексы в world-space `List<Vector3>` и считает bounds. В обоих инструментированных захватах **около 10.17 MB GC.Alloc** внутри этого вызова. Весь переход дал **13.85–13.90 MB GC.Alloc на main** в исходных baseline. В профиле чтение меша и сборка мусора видны как отдельные интервалы. Причинность между конкретными аллокациями и этой сборкой не устанавливалась.
3. Порядок в одном кадре подтверждён по началу samples. `FlightSession.Awake` → `RadarTerrainObstacle.OnEnable` → F `Start` → `PrimeExactSection` → `RegisterSandboxBaked` → первый sweep → первый warning query → первый radar draw. F регистрирует **2 861 сегмент Y78** и **5 724 треугольника заполнения**. `TerrainSectionUnion.Build` отсутствует в captures, и код допускает этот путь только через Edit Mode `TryBakeForAuthoring`. На Y78 `Slice` попадает в primed cache. При другой высоте существует отдельный lazy per-rock slice. Маршруты аудита его не используют.
4. Основной loading interval — `LoadScenes` / `LoadLevelAsync Integrate` (**71.26–76.80 мс** в baseline) с managed lifecycle внутри. В инструментированных переходах `Mesh.AwakeFromLoad` занял **0.019–0.025 мс**, были видны texture uploads на render thread до **1.72 мс** в первых кадрах. Крупный `CreateGPUProgram` либо явный warmup shader в этих captures не найден. Это не изолирует стоимость фактической загрузки GPU resources или D3D12 PSO на первом холодном запуске. Первый записанный `ProjectSurface` в новой Play-сессии занял **0.068 мс / 1 800 B** на main, медиана дальнейших вызовов **0.015 мс**. Ленивая активация Dotted на прогретом процессе не объясняет стартовый стоп.

Файлы baseline `startup-20261212-174635896/` и `startup-20261212-174647846/`. Порядок и scoped allocations в `startup-20261212-175121993/` и `startup-20261212-175148591/`. Первая активация Dotted в `first-warning-20261212-175315351/`.

## Полёт

| Условие | Кадры | P50 / P95 / P99 / max, мс | >16.67 / >33.33 / >50 мс | CPU main / render P50, мс | GPU P50 по прогонам, мс | GC B/кадр P50 |
|---|---:|---:|---:|---:|---:|---:|
| Вдали, cruise, Dotted ON, F10 OFF | 704 | 3.84 / 4.38 / 5.00 / 5.60 | 0 / 0 / 0 | 3.16 / 0.64 | 0.31–0.34 | 12 083 |
| У гор, cruise, Dotted ON, F10 OFF | 358 | 7.49 / 8.61 / 9.54 / 10.51 | 0 / 0 / 0 | 6.67 / 0.68 | 0.40–1.39 | 14 043 |
| У гор, cruise, Dotted OFF, F10 OFF | 361 | 7.43 / 8.66 / 9.74 / 11.46 | 0 / 0 / 0 | 6.61 / 0.68 | 0.39–0.39 | 11 803 |
| У гор, cruise, Dotted ON, F10 ON | 304 | 8.82 / 10.14 / 11.72 / 12.10 | 0 / 0 / 0 | 7.91 / 1.01 | 0.40–1.38 | 14 567 |
| У гор, afterburner, Dotted ON, F10 OFF | 185 | 7.72 / 9.58 / 12.46 / 18.76 | 1 / 0 / 0 | 6.81 / 0.71 | 0.40–1.35 | 14 043 |

| Условие | Draw calls | SetPass | Треугольники | Вершины | Shadow casters | Upload VB / IB, B |
|---|---:|---:|---:|---:|---:|---:|
| Вдали | 99 | 69 | 88 884 | 264 654 | 18 | 116 880 / 10 326 |
| У гор, базовый | 127 | 74 | 577 882 | 1 729 414 | 27 | 408 848 / 33 042 |
| У гор, Dotted OFF | 124 | 73 | 497 098 | 1 487 062 | 27 | 408 848 / 33 042 |
| У гор, F10 ON | 242 | 189 | 578 363 | 1 730 358 | 27 | 420 080 / 34 500 |
| У гор, afterburner | 127 | 74 | 577 885 | 1 729 425 | 27 | 409 200 / 33 060 |

Медианы render counters — объём отправленной геометрии и uploads на кадр по всему Editor capture. Один и тот же меш может учитываться в нескольких проходах. Dotted добавил примерно **80 784 треугольника** и **3 draw calls**. Это соответствует повторной отправке трёх submeshes F с warning-материалом. Количество shadow casters выросло у гор с **18 до 27**. [Unity Rendering Profiler counters](https://docs.unity.com/en-us/engine/6000.0/manual/analysis/graphics-performance-profiling/profile-rendering)

Отдельная серия D3D12 с **GPU Usage** дала валидный `Draw Main Light Shadowmap`. Вдали GPU P50/max **0.016/0.026 мс** (352 кадра), у гор с Dotted **0.041/0.382 мс** (182), у гор без Dotted **0.040/0.319 мс** (190). Это GPU-тайминг вложенного прохода, который нельзя складывать с его дочерними shadow markers. Абсолютный расход на RTX 5090 мал относительно 4.6 мс CPU радара. Записи и выгрузка `profiler_markers --domain gpu` в `gpu-20261212-175937746/`. [Unity GPU Usage Profiler](https://docs.unity.com/en-us/engine/6000.6/manual/analysis/graphics-performance-profiling/profile-rendering/profiler-gpu)

| Маркер CPU на main, медиана в двух повторах | Вдали | У гор | Комментарий |
|---|---:|---:|---|
| `AirCombat.TerrainCollision.Sweep` | ~0.001 мс | ~0.105 мс | Near broad phase пропускает к проходу по сохранённому контуру. Afterburner дал ~0.106 мс. |
| `AirCombat.TerrainWarning.Query` | ~0.029 мс | ~0.030 мс | Близкая стоимость обусловлена проходом по закэшированному контуру в обоих случаях. Off отключает и визуал, и звук, и query. |
| `AirCombat.TerrainWarning02.ProjectSurface` | 0 вызовов | ~0.013 мс | Это CPU submission. Отключение почти не меняет frame time на этой машине. |
| `AirCombat.TerrainRadar.Draw` | 1.93–2.00 мс | 4.62–4.63 мс | Каждый кадр RadarHud помечает mesh dirty. Draw фильтрует, проецирует и клипует запечённые fill/outline примитивы. |
| `CanvasUpdate.PreRender` | 2.19–2.27 мс | 5.47 мс | Включает terrain radar. Повторно складывать их нельзя. |
| `PlayerLoop` / остаток `EditorLoop` | 3.17 / 0.54 мс | 6.67 / 0.64 мс | При F10 ON 7.92 / 0.69 мс. Стартовый сбой относится преимущественно к Edit → Play, а постоянная near-стоимость находится в PlayerLoop. |

F10 добавил **~1.33 мс P50** кадра и **115 draw / 115 SetPass** в тех же координатах. Отдельный F-маркер `ProfileOverlay` в проверочном захвате дал **1.11 мс P50 / 1.24 мс P95**. На исходных 1 912 учтённых кадрах пролётов счётчик gen0 не увеличился. Пиковые **18.76 мс** при afterburner наблюдались один раз, второй проход не повторил выброс. Близкие GPU-медианы между повторами нестабильны, а основной near-рост стабильно повторяется на main thread.

**Tactical map.** В сохранённой F-сцене отсутствует `TacticalMapView`, поэтому нет активного Tab overlay и его потребления кадров. Радар остаётся активным. Canvas tactical map строится при открытии в сценах, где компонент установлен. Тайминг и аллокации tactical map относятся к отдельному профилю M01. Файлы основного сравнения в `routes-20261212-174702259/`.

### Периодические выбросы

| Непрерывный cruise, окружность R170 на Y78, 60.07 с | Результат |
|---|---:|
| Кадры | 13 395 |
| P50 / P95 / P99 / max, мс | 3.93 / 7.09 / 8.05 / 20.08 |
| >16.67 / >33.33 / >50 мс | 1 / 0 / 0 |
| `GC.CollectionCount(0)` delta | 9 |
| Интервал между увеличениями GC-счётчика | 4.8–9.0 с |
| Увеличения GC-счётчика в строках CSV с frame time >10 мс | 6 из 9 |

Маршрут стартует в мире `(-107, 78, -783)` курсом 90°, затем летит штатным cruise с постоянным steer 0.188739. Обычная коллизия активна. Dotted ON, F10 OFF, HUD скрыт. На фазе приближения датчик записал 692 вызова `ProjectSurface`. Самый длинный кадр **20.08 мс** прошёл без увеличения GC-счётчика рядом с ним, Dotted отсутствовал, и `TerrainRadar.Draw` занял **4.34 мс**, близко к соседним кадрам. Для этого выброса Timeline отсутствует.

Повтор с CPU Timeline остановлен по событию `GC.CollectionCount(0)`. В соседних profiler frames **3066–3067** суммарная длительность каждого кадра была **10.92 и 13.98 мс**. В 3066 виден `GC.Collect` **3.02 мс** вне PlayerLoop. В 3067 виден `GarbageCollector.CollectIncremental` **6.09 мс** в PlayerLoop при обычной стоимости радара **4.50 мс**. Это подтверждает вклад GC в часть периодических задержек. Измеренный максимум 20.08 мс и наблюдаемый пользователем рывок требуют сопоставления с их собственным Timeline. `TerrainRadar.Draw` показал **0 scoped GC.Alloc** на этих кадрах. Стабильные **~12–14 KB/кадр** относятся к кадру целиком.

В соседнем обычном кадре **3068** из **13 975 B** на main напрямую отнесено **7 415 B** к Editor `IMGUIContainer/OnGUI`, **2 520 B** к `TerrainCollisionWarning.LateUpdate`, **1 308 B** к существующему `AlpineFree01FReview.OnGUI`, **1 104 B** к `GUIUtility.BeginGUI` и **980 B** к `ProjectSurface`. Остальные **648 B** пришлись на контейнер UI и два метода F review. Это разбивка одного кадра с активным Dotted. Загрузчик Profiler перенумеровал последние 2000 кадров от нуля, поэтому этот кадр в CLI имеет индекс 1998.

Непрерывная серия в `orbit-20261212-175345074/orbit.txt` и `hud/20261212-175345076-orbit.*`. Повтор со стеком samples в `orbit-timeline-20261212-175856743/orbit-spike.data` и соседних CSV.

## HUD и его overhead

В Game View **F9** начинает запись с HUD, повторный **F9** завершает и сохраняет пару CSV/TXT в `Library/TridentElite/AlpinePerf01/hud/`. Та же команда в меню **Air Combat → Diagnostics → ALPINE_PERF01 Toggle HUD**. Остановите запись до выхода из Play Mode. Начальное состояние выключено. Поддерживается до 16 384 последовательных кадров. HUD обновляется дважды в секунду и показывает frame time/FPS, доступные CPU main, CPU render и GPU, P50/P95/P99/max, три счётчика порогов, GC и пять ключевых маркеров. На HUD процентили округлены гистограммой 0.1 мс, в TXT рассчитаны точно. CSV подписывает наносекунды маркеров, байты GC и микросекунды измерителя. `-1` означает отсутствующий recorder, `0` в timing-колонках означает отсутствие валидного timing sample. Capture и его выгрузка доступны только в F Play Mode. Два нажатия F9 проверены через Unity Input System, с 46 записанными кадрами.

Горячий путь пишет в выделенный заранее буфер, refresh форматирует текст отдельно. Файловые операции выполняются при завершении записи. Создание Canvas/текста и первый набор глифов относятся к запуску HUD. Редакторские и глобальные GC/render counters отражают весь измеряемый кадр.

| Режим, ближний cruise, CPU Timeline выключен | Кадры | P50 / P95 / P99 / max, мс | GC B/кадр P50 |
|---|---:|---:|---:|
| HUD и сбор OFF | 379 | 7.09 / 8.28 / 9.34 / 9.78 | 13 981 |
| Только сбор | 384 | 7.00 / 7.97 / 8.95 / 9.68 | 13 981 |
| Сбор + HUD | 381 | 7.05 / 8.34 / 9.18 / 9.90 | 13 981 |

Результаты A/B лежат в пределах разброса этих повторов. Прямая CPU-оценка измерителя **3.68–7.67 µs/кадр** по средним четырёх captures. В сохранённых 2000 кадрах `OrbitTimeline` горячий `Sample` показал **0 B scoped GC.Alloc** во всех кадрах. Видимый refresh **26–163 µs** в среднем на событие в двух повторах, включая первый формат текста. Среднее измерителя не включает последующую работу Canvas. HUD добавил **1 draw call и 2 SetPass** в этой серии. У первого включения был разовый рост GC кадров. Стабильная медиана allocations совпала во всех трёх режимах. Данные в `overhead-20261212-175217459/` и соответствующих `*-near-sampling.*`, `*-near-hud.*` в папке `hud/`.

## Подтверждённые расходы и следующие атомы

1. **ALPINE_RADAR_PERF02.** Радар — крупнейший постоянный расход PlayerLoop. Разделить время перебора, клиппинга и записи Canvas mesh. Затем сравнить пространственный отбор для существующих fill/outline и сохранение геометрии при том же отображении. Цели проверки — P95/P99 на тех же коридорах, объём VB/IB uploads и читаемость радара.
2. **ALPINE_STARTUP_PERF02.** Замерить отдельно копирование managed-массивов меша, world-space разворот и bounds. Проверить чтение в заранее выделенные буферы или готовые world-space данные с точным сохранением фактических треугольников, валидности projectile query и кэша Y78. Первый `WarningSetup` разобрать на C# и нативные samples рядом с первым запуском аудио. Измерить холодный запуск до выбора метода прогрева.
3. **ALPINE_PACING02.** Для периодических задержек подтвердить распределение `GC.Alloc` на большем диапазоне кадров. Начать с существующего F review IMGUI и warning presentation. Масштаб вклада Editor IMGUI проверить сравнением с Player. Сопоставить новый длинный кадр с CPU/Present и GPU.
4. **ALPINE_F10_PERF02.** Если F10 продолжат использовать в полёте, проверить пакетную выдачу экранных линий с теми же цветами и отсечением. В обычном полёте F10 выключен.

Предупреждение и sweep в текущем baseline не являются первыми целями оптимизации. Dotted даёт измеримый прирост отправленной геометрии, поэтому сравнение GPU и теней имеет смысл на целевой машине.

## Воспроизведение

Проверить lock, открыть именно сохранённую F из чистого Edit Mode. Команды запускаются из корня проекта в уже запущенном редакторе. `Startup` требует исходную конфигурацию данного прогона с Scene Reload ON и Domain Reload OFF. Глубокое профилирование для этих результатов выключено.

```bash
python Tools/Geometry/Wall08J/lock_reference.py verify
unity command script eval 'AirCombat.AlpineFree01FAuthoring.Open();'
unity command script run --file Tools/Unity/AlpinePerf01/Capture.cs --entry AlpinePerfCapture.Startup --args '["first"]'
# После остановки Play и сохранения startup.data
unity command script run --file Tools/Unity/AlpinePerf01/Capture.cs --entry AlpinePerfCapture.Startup --args '["repeat"]'

unity command editor.playmode start
unity command script run --file Tools/Unity/AlpinePerf01/Capture.cs --entry AlpinePerfCapture.RouteMatrix --args '[false]'
# Каждый следующий набор запускается в новой Play-сессии.
unity command editor.playmode start
unity command script run --file Tools/Unity/AlpinePerf01/Capture.cs --entry AlpinePerfCapture.RouteMatrix --args '[true]'
unity command editor.playmode start
unity command script run --file Tools/Unity/AlpinePerf01/Capture.cs --entry AlpinePerfCapture.FirstWarningAndOverlay
unity command editor.playmode start
unity command script run --file Tools/Unity/AlpinePerf01/Capture.cs --entry AlpinePerfCapture.Orbit --args '[60]'
unity command editor.playmode start
unity command script run --file Tools/Unity/AlpinePerf01/Capture.cs --entry AlpinePerfCapture.OrbitTimeline --args '[30]'
unity command editor.playmode start
unity command script run --file Tools/Unity/AlpinePerf01/Capture.cs --entry AlpinePerfCapture.GpuPair
```

Для CPU capture утилита сохраняет `.data`, экспортирует `*-frames.csv` и `*-markers.csv` через `RawFrameDataView`, а для коротких сравнений также `*-route.csv`. Готовность серии видна в `status.txt`, для орбиты — в `orbit.txt`. Сохранённую запись можно открыть в Unity Profiler, а затем выгрузить через `AlpinePerfCapture.ExportLoaded` с путём вывода без расширения. Pipeline справка из установленного пакета 1.0.0 — `connectivity.md`, `commands/scripts.md`, `commands/build-and-compilation.md`, `commands/editor-lifecycle-and-observability.md`, `commands/profiling-and-memory.md`.

Финальная проверка прошла в том же редакторе. `VerifySaved()` успешен, F осталась чистой в Edit Mode, URP — `ArcadeCombat_URP.asset`, Unity Console — 0 ошибок и 0 предупреждений. Хеши сцены и native mesh F совпали с исходными, WALL08J lock прошёл до и после.

### Что воспроизвести вручную

- **Холодный вход.** После штатного перезапуска редактора открыть сохранённую F без Play, запустить CPU Timeline до нажатия Play, повторить сразу после Stop. Сохранить `.data` с переходом и первым приближением с Dotted. Зафиксировать состояние Game View, резолюцию и наличие shader/PSO markers. Этот аудит измерил первый и повторный вход внутри уже запущенного процесса.
- **Периодическое подлагивание в обычном полёте.** В Game View запустить F9 и пролететь привычным маршрутом с NoClip OFF, F10 OFF и Dotted в режиме **2**. Сохранять запись повторным F9 каждые 30–60 секунд, учитывая лимит 16 384 кадров. Для заметного рывка повторить маршрут с CPU Timeline, сохранить окно вокруг кадра с Main, Render, GC и Present. Повторить один проход с **0** для Dotted OFF. Пара `.data` и CSV позволит сопоставить этот симптом с его реальным кадром.
- **Репрезентативный Windows Player или целевая машина.** Повторить GPU/теневые passes и pacing с сопоставимыми quality, game resolution и камерой. F9 реализован для Editor sandbox. Standalone Dev Player, production frame pacing, M01 tactical map и полный Windows regression build в этом атоме не запускались.
