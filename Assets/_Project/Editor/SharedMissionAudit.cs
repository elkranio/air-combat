using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // Read-only guard against accidentally copying settings into a new mission.
    internal static class SharedMissionAudit
    {
        private const string Root = "Assets/_Project/";
        [MenuItem("Air Combat/Missions/Audit Shared Settings (open scene)")]
        private static void Audit()
        {
            var scene = SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            T[] Find<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
            int problems = 0;
            void Check(bool ok, string text)
            {
                if (ok) return;
                problems++; Debug.LogWarning(scene.name + ": " + text);
            }
            bool sandbox = Find<CombatSandboxEncounter>().Length != 0;
            var light = Find<CombatLightingRig>();
            var cameras = Find<CombatCameraRig>();
            var hud = Find<CombatHud>();
            var session = Find<FlightSession>();
            bool IsShared(Component c, string path) => c != null &&
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(c.gameObject) == Root + path;
            Check(light.Length == 1 && IsShared(light.FirstOrDefault(), "Prefabs/Environment/CombatLightingRig.prefab"), "Expected one shared lighting prefab.");
            Check(cameras.Length == 1 && IsShared(cameras.FirstOrDefault(), "Prefabs/Camera/ArcadeCameraRig.prefab"), "Expected one shared camera prefab.");
            Check(hud.Length == 1 && IsShared(hud.FirstOrDefault(), "Prefabs/UI/CombatHUD.prefab"), "Expected one shared combat HUD prefab.");
            Check(session.Length == 1, "Expected one FlightSession.");
            if (light.Length == 1)
            {
                var so = new SerializedObject(light[0]);
                foreach (string name in new[] { "pipeline", "azimuth", "elevationOffset", "ambientMultiplier", "timeOfDay" })
                    Check(!so.FindProperty(name).prefabOverride, "Lighting override: " + name);
            }
            var audio = Find<Mission01EngineAudio>();
            var player = Find<MissionCheats>();
            Check(player.Length == 1 &&
                (IsShared(player.FirstOrDefault(), "Prefabs/Aircraft/PlayerLynx_Combat.prefab") ||
                 (sandbox && IsShared(player.FirstOrDefault(), "Prefabs/Aircraft/PlayerKestrel_Combat.prefab"))),
                "Expected one shared player aircraft with MissionCheats.");
            void CheckPlayer(GameObject aircraft, string label, bool exhibition = false)
            {
                if (aircraft == null) { Check(false, label + ": missing player root."); return; }
                var flight = aircraft.GetComponent<FlightController>();
                var boost = aircraft.GetComponent<Afterburner>();
                var jet = aircraft.GetComponent<JetAssembly>();
                var mix = aircraft.GetComponent<Mission01EngineAudio>();
                var trigger = aircraft.GetComponent<PlayerWeaponTrigger>();
                var team = aircraft.GetComponent<AircraftTeam>();
                var cheats = aircraft.GetComponent<MissionCheats>();
                Check(jet != null && jet.IsConfigured, label + ": missing configured chassis.");
                Check(flight != null && flight.enabled == !exhibition && boost != null && boost.enabled,
                    label + ": incorrect authored flight/boost state.");
                Check(flight != null && flight.Visual != null && flight.Visual.GetComponent<AfterburnerVfx>() != null,
                    label + ": missing afterburner VFX.");
                Check(cheats != null && cheats.enabled, label + ": missing or disabled MissionCheats.");
                Check(aircraft.GetComponent<PlayerHitPoints>() != null && aircraft.GetComponent<AircraftRadar>() != null &&
                    team != null && team.Side == AircraftSide.Player, label + ": incomplete health/radar/team.");
                Check(trigger != null && (exhibition ? !trigger.enabled : trigger.enabled &&
                    aircraft.GetComponentsInChildren<AutocannonWeapon>(true)
                    .Any(g => g.Preset != null && g.enabled && g.gameObject.activeSelf)),
                    label + ": incorrect combat trigger/primary weapon state.");
                var mixProfile = mix != null ? new SerializedObject(mix).FindProperty("profile").objectReferenceValue as MissionEngineAudioProfile : null;
                Check(mix != null && mix.enabled && mixProfile != null &&
                    AssetDatabase.GetAssetPath(mixProfile) == Root + "Settings/Lynx_EngineAudio.asset" &&
                    mixProfile.cruiseLoop != null && mixProfile.boostLoop != null, label + ": missing shared cockpit audio.");
            }
            foreach (string model in new[] { "PlayerLynx_Combat", "PlayerKestrel_Combat" })
                CheckPlayer(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Aircraft/" + model + ".prefab"), model);
            if (player.Length == 1) CheckPlayer(player[0].gameObject, "Scene player", Find<Mission05Airshow>().Length == 1);
            Check(audio.Length == 1 && player.Length == 1 && audio[0].gameObject == player[0].gameObject,
                "Expected exactly one engine mixer on the player root, not on the mission.");
            if (!sandbox)
            {
                var maps = Find<TacticalMapView>();
                if (player.Length == 1)
                {
                    var flight = player[0].GetComponent<FlightController>();
                    var boost = player[0].GetComponent<Afterburner>();
                    Check(flight != null && boost != null, "Missing common flight or boost controller.");
                    if (flight != null)
                    {
                        var so = new SerializedObject(flight);
                        foreach (string name in new[] { "minSpeed", "cruiseSpeed", "maxSpeed", "turnRate", "precisionTurnMultiplier", "maxBank", "bankRate", "tightSpeed", "boostTurnMultiplier", "tightTurnMultiplier", "maneuverResponse" })
                            Check(!so.FindProperty(name).prefabOverride, "Player flight override: " + name);
                    }
                    if (boost != null)
                    {
                        var so = new SerializedObject(boost);
                        foreach (string name in new[] { "boostSpeed", "boostAcceleration", "capacitySeconds", "rechargeSeconds", "rechargeDelay" })
                            Check(!so.FindProperty(name).prefabOverride, "Player boost override: " + name);
                    }
                }
                Check(maps.Length == 1, "Expected one TacticalMapView.");
                if (maps.Length == 1)
                {
                    Check(maps[0].AutoBakeMap, "Auto Bake Map disabled (may be intentional).");
                    Check(MissionAutoMap.TryResolve(scene, out var ground, out var runway, out _) && ground != null && (runway != null || MissionAutoMap.IsM04(scene)), "Unresolved map inputs.");
                }
                var shows = Find<Mission05Airshow>();
                if (shows.Length != 0)
                {
                    Check(shows.Length == 1, "Expected one M05 lifecycle owner.");
                    Check(Find<Camera>().Length == 1 && Find<AudioListener>().Length == 1 &&
                        Find<ArcadeCameraFollow>().Length == 1, "M05: expected one shared camera/listener/follow.");
                    if (shows.Length == 1 && session.Length == 1 && hud.Length == 1 &&
                        player.Length == 1 && cameras.Length == 1)
                    {
                        var showData = new SerializedObject(shows[0]);
                        var sessionData = new SerializedObject(session[0]);
                        Check(shows[0].gameObject == session[0].gameObject &&
                            showData.FindProperty("hud").objectReferenceValue == hud[0] &&
                            sessionData.FindProperty("combatHud").objectReferenceValue == hud[0],
                            "M05: encounter and session must share the same HUD.");
                        Check(sessionData.FindProperty("player").objectReferenceValue == player[0].GetComponent<JetAssembly>() &&
                            sessionData.FindProperty("cameraRig").objectReferenceValue == cameras[0],
                            "M05: invalid shared player/camera binding.");
                        Check(!sessionData.FindProperty("showCombatWeapons").boolValue,
                            "M05: combat weapon HUD must be off during the exhibition.");
                        if (maps.Length == 1)
                        {
                            Check(maps[0].gameObject == session[0].gameObject &&
                                new SerializedObject(maps[0]).FindProperty("player").objectReferenceValue == player[0].transform,
                                "M05: invalid shared tactical map binding.");
                            Check(maps[0].GeographyData != null && maps[0].GeographyData.Geography != null &&
                                maps[0].GeographyData.HasBakedTerrainSection, "M05: missing baked map/terrain data.");
                        }
                    }
                }
                if (cameras.Length == 1)
                {
                    var follow = cameras[0].GetComponent<ArcadeCameraFollow>();
                    if (follow == null) Check(false, "Missing camera follow.");
                    else
                    {
                        var so = new SerializedObject(follow);
                        foreach (string name in new[] { "pitch", "yaw", "orthographicSize", "cruiseLead", "boostExtraLead", "leadTransitionSeconds", "aircraftViewportMargin", "positionSmoothTime" })
                            Check(!so.FindProperty(name).prefabOverride, "Camera override: " + name);
                    }
                }
            }
            foreach (var m03 in Find<Mission03Flight>())
                Check(m03.MapRunway != null && Vector3.Angle(m03.MapRunway.forward, Quaternion.Euler(0f,Mission03FriendlyAirfieldAuthoring.RunwayHeading,0f) * Vector3.forward) < .1f,
                    "M03 friendly runway is not northeast (45 degrees). No automatic rotation performed.");
            Debug.Log($"Shared mission audit: {scene.name}, {problems} warning(s). Read-only; scene unchanged.");
        }
    }
}
