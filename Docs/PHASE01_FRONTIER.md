# Phase 01 — Frontier Airbase и библиотека окружения

2026-12-09 | Кандидаты для художественного ревью перед интеграцией в кампанию.

## Frontier Airbase

[Сцена ревью](../Assets/_Project/Scenes/Polish/Phase01_M01_FrontierAirbase_Review.unity) · [Скриншот игровой камеры](PHASE01_FRONTIER/FrontierAirbase.png) · [Корневой префаб](../Assets/_Project/Prefabs/Environment/FrontierAirbase/FrontierAirbase.prefab)

Полоса 12/30 длиной 240 и шириной 24 Unity units, две рулёжки, компактный перрон на три Kestrel, одна арочная стоянка, топливный двор и отдельный служебный карман с КПП. Низкая постройка объединяет командный пункт и мастерскую. В заднем ряду находятся казарма, радар и генератор. За лётной зоной поставлены низкие известняковые выходы из существующих мешей CL06.

- В M01 действующая полоса имеет те же размеры. Точка старта расположена в 28 units от порога, скорость взлёта 70 units/s, разбег занимает 2,2 s и проходит около 77 units. Касание при посадке задано в 65 units от точки остановки. Во Frontier точка старта находится в 25 units от порога. Обе траектории укладываются в план полосы. Маркеры старта и встречного порога лежат в префабе `FrontierAirbase`; это ориентиры для будущей интеграции.
- Переиспользованы RADAR01, арочное укрытие и тягач Verdant с утверждёнными материалами, геометрия и ливрея Kestrel, CQ01 Crew Quarters, WH03 Supply Shelter, генератор и паллета ENV04. В стояночном Kestrel геометрия собрана по семи общим материалам в один рендерер и дополнена шасси с колодками. Три стоянки используют один префаб.
- Отдельные префабы в `Assets/_Project/Prefabs/Environment/FrontierAirbase/` включают `FrontierMovementArea`, `FrontierOperations`, `FrontierFuelPoint`, `FrontierFuelTender`, `FrontierCrashTender`, `FrontierFlag`, `FrontierWindsock`, `FrontierGate`, `FrontierParkedKestrel`, `FrontierFlightShelter` и `FrontierTowTractor`.
- Радар использует свою существующую анимацию. Для вентиляторов, маячков и ветровых поворотов используется `SceneryMotion`. Флаг и ветроуказатель деформируют небольшой локальный меш на CPU. Движение декоративное и не требует физики ткани, AI, спавна объектов или дублирования материалов в каждом кадре.

## Rural & Regional Infrastructure

[Сцена ревью](../Assets/_Project/Scenes/Polish/Phase01_RuralInfrastructure_Review.unity) · [Скриншот игровой камеры](PHASE01_FRONTIER/RuralInfrastructure.png) · [Корневой префаб](../Assets/_Project/Prefabs/Environment/RuralInfrastructure/RuralInfrastructure.prefab)

Ферма с посевными рядами, жилой кластер с АЗС и остановкой, промышленный двор с мастерской и электрической подстанцией соединены региональной дорогой. В сцену поставлены существующие WH02, WH03, PG01, PG04 и паллета ENV04.

| Группа | Самостоятельные префабы в `RuralInfrastructure/` |
|---|---|
| Жилые постройки | `SingleStoreyCottage`, `TwoStoreyFarmhouse`, `RoadHouse` |
| Ферма | `GambrelBarn`, `GrainSilo`, `MarketGreenhouse`, `MarketGarden`, `FarmTractor`, `FarmWindpump` |
| Промышленность и дороги | `RegionalRepairShop`, `RegionalWaterTower`, `RegionalWindTurbine`, `RegionalLanesAndYards` |
| Придорожные объекты | `RoadsideFuelStop`, `RoadsideBusShelter`, `CivilHatchback`, `CivilDeliveryVan`, `CivilFlatbed` |

## Dominion Field Props

[Префаб полевого поста](../Assets/_Project/Prefabs/Environment/DominionFieldProps/DominionFieldSite.prefab) · [Просмотр набора](PHASE01_FRONTIER/DominionFieldProps.png)

`DominionFieldTent`, `DominionCommandModule`, `DominionSignalMast` и `DominionLogisticsContainer` доступны по отдельности. `DominionFieldSite` размещает их вместе с существующими генератором, грузовым ящиком и паллетой ENV04. Набор декоративный.

## Авторинг и проверки

Готовые сцены и префабы сохранены. Для повторного авторинга доступны `AirCombat.Phase01FrontierAuthoring.BuildFrontier()`, `BuildRural()` и `BuildDominionProps()` через Unity CLI или **Air Combat → Authoring → Phase 01**. Изменения планировки, сделанные вручную внутри сгенерированных корней, следует перенести в методы авторинга до повторного запуска.

Обе сцены используют производственный URP, камеру, освещение, профиль Daylight Clear и ландшафт из Locked. Новые материалы применены локально в гражданском наборе и наборе Доминиона. Проверены сохранение сцен, экземпляры префабов, компоненты, ссылки на меши и материалы, отсутствие review-сцен в Build Settings и движение в Play Mode. Доминион просмотрен как временный экземпляр префаба из review-сцены с приближением кадра.

Следующий этап после художественного ревью — привязка визуальных элементов Frontier к существующим якорям M01 с проверкой реального взлёта и посадки, коллизий и производительности. Полёт в миссии и сборка Player на этом этапе не запускались.
