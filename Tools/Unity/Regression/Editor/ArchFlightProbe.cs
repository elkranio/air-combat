using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    internal static class ArchFlightProbe
    {
        private delegate bool TerrainSweep(Scene scene, Vector3 start, Vector3 end, out float fraction, out Vector3 point);
        private const BindingFlags Methods = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        internal static void RadarTerrain(Scene mission)
        {
            Type type = typeof(RadarTerrainObstacle);
            var sweep = (TerrainSweep)type.GetMethod("TryProjectileHit", BindingFlags.Static | BindingFlags.NonPublic)
                .CreateDelegate(typeof(TerrainSweep));
            Vector3 center = new Vector3(10000, 500, 10000);
            Vector3 start = center - 10f*Vector3.forward, end = center + 10f*Vector3.forward;
            Scene additive = SceneManager.CreateScene("ARCH added radar terrain");

            var primary = MakeRock(mission, center);
            var outside = MakeRock(additive, center - 5f*Vector3.forward);
            try
            {
                var previous = ReadRevision(type);
                var obstacle = primary.GetComponent<RadarTerrainObstacle>();
                type.GetMethod("Slice", Methods).Invoke(obstacle, new object[]{center.y});
                var contour = (System.Collections.ICollection)type.GetField("Edges", Methods).GetValue(obstacle);
                Require(contour.Count > 0, "Closed terrain obstacle lost its radar contour.");
                Require(sweep(mission,start,end,out float mainHit,out _) && Mathf.Abs(mainHit-.45f)<.001f,
                    "Mission sweep selected an additive rock.");
                Require(sweep(additive,start,end,out float additiveHit,out _) && Mathf.Abs(additiveHit-.2f)<.001f,
                    "Additive terrain sweep did not find its own obstacle.");
                Require(sweep(mission,center,end,out float embedded,out _) && embedded==0f,
                    "A segment starting inside a rock did not register a hit.");
                primary.SetActive(false);
                Require(ReadRevision(type)>previous && !sweep(mission,start,end,out _,out _),
                    "Disabling a rock did not invalidate its registration.");
                primary.SetActive(true);
                Require(sweep(mission,start,end,out _,out _), "Re-enabled rock did not register.");
                Debug.Log("ARCH FLIGHT terrain: slice, scene scope, embedded start, disable and re-enable PASS.");
            }
            finally
            {
                Object.DestroyImmediate(primary);
                Object.DestroyImmediate(outside);
                SceneManager.UnloadSceneAsync(additive);
            }
        }

        internal static void Landing()
        {
            var jet = new GameObject("ARCH landing disposable aircraft");
            var visual = new GameObject("ARCH landing visual").transform;
            visual.SetParent(jet.transform);
            var origin = new Vector3(12000f, 4f, 12000f);
            var code = typeof(FlightController).Assembly;
            Type runwayType = code.GetType("AirCombat.LandingRunway", true);
            Type landingType = code.GetType("AirCombat.ScriptedLanding", true);
            object runway = Activator.CreateInstance(runwayType, Methods, null,
                new object[]{origin, Vector3.forward, 30f, 80f, origin.y}, null);
            object landing = Activator.CreateInstance(landingType, Methods, null, new object[]
            {
                jet.transform, runway, Quaternion.identity, new Rect(origin.x-400, origin.z-400, 800, 800),
                70f, 140f, 1f, 200f, 15f, .35f, 18f, 40f
            }, null);
            try
            {
                MethodInfo approach = landingType.GetMethod("TickApproach", Methods);
                bool Approach(float dt) =>
                    (bool)approach.Invoke(landing, new object[]{jet.transform, visual, 65f, true, dt});
                Vector3 aligned = origin + new Vector3(0, 62, 115);
                jet.transform.SetPositionAndRotation(aligned, Quaternion.identity);
                Require(!Approach(1f), "Landing accepted an outbound heading.");
                jet.transform.rotation = Quaternion.Euler(0, 180, 0);
                Require(!Approach(1f), "Landing counted the entry frame toward capture.");
                Require(!Approach(.2f), "Landing accepted an incomplete dwell.");
                jet.transform.position += Vector3.right*35f;
                Require(!Approach(1f), "Landing accepted lateral drift.");
                jet.transform.position = aligned;
                Require(!Approach(1f) && !Approach(.2f) && Approach(.2f), "Landing did not require a new continuous dwell.");

                MethodInfo tick = landingType.GetMethod("TickLanding", Methods);
                bool stopped = false;
                for (int i=0; i<200 && !stopped; i++)
                    stopped = (bool)tick.Invoke(landing, new object[]{jet.transform, visual, .03f});
                Require(stopped && Vector3.Distance(jet.transform.position,origin)<.001f &&
                    Quaternion.Angle(visual.localRotation,Quaternion.identity)<.01f, "Landing did not settle on its runway.");
                Debug.Log("ARCH FLIGHT landing: outbound and drift rejected, continuous capture, eased rollout PASS.");
            }
            finally
            {
                landingType.GetMethod("Dispose", Methods).Invoke(landing, null);
                Object.DestroyImmediate(jet);
            }
        }

        private static GameObject MakeRock(Scene scene, Vector3 center)
        {
            var rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SceneManager.MoveGameObjectToScene(rock, scene);
            rock.transform.SetPositionAndRotation(center, Quaternion.identity);
            rock.transform.localScale = Vector3.one * 2f;
            rock.AddComponent<RadarTerrainObstacle>();
            return rock;
        }

        private static int ReadRevision(Type type) =>
            (int)type.GetProperty("Revision", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

        private static void Require(bool good, string message)
        {
            if (!good) throw new InvalidOperationException(message);
        }
    }
}
