using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    internal static class ArchDamageProbe
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        internal static void Run(CombatSandboxEncounter trial, int mode)
        {
            var feedback = Get<CombatHitFeedback>(trial, "hitFeedback");
            var targets = Get<IDictionary>(feedback, "targets");
            var wrecks = Get<IList>(feedback, "wrecks");
            var player = Get<PlayerHitPoints>(trial, "playerHealth");
            int steady = targets.Count;
            Require(steady >= 2 && targets.Contains(player) && wrecks.Count == 0, "Missing initial combat registrations.");
            for (int pass = 0; pass < 3; pass++)
            {
                var target = Enemy(targets, player);
                var tracked = targets[target];
                Require(target.Hp > 1 && target.ApplyDamage(target.transform.position, 1), "Nonfatal damage failed.");
                Require(Get<bool>(tracked, "Flashing"), "Damage flash did not start.");
                Require(target.ApplyDamage(target.transform.position, target.Hp), "Fatal damage failed.");
                Call(trial, "Update");
                Require(!targets.Contains(target) && targets.Count == steady-1 && wrecks.Count == 1, "Normal kill/retirement changed.");
                var wreck = Get<Transform>(wrecks[0], "root");
                var hull = wreck.GetComponentsInChildren<MeshRenderer>().Length;
                var start = wreck.position;
                Require(hull > 0, "Wreck lost its hull.");
                for (int step=0; step<4; step++) Call(feedback, "TickWrecks", 1f/30f);
                Vector3 travel = wreck.position - start;
                Require(wrecks.Count == 1 && travel.y < -.5f, "Wreck no longer falls after its actor retires.");
                Debug.Log($"ARCH D02 nominal {mode}/{pass}: registered={steady}->{targets.Count}; wreckHull={hull}; travel={travel:F4}");
                trial.Restart();
                Require(ActiveCount(targets) == steady && wrecks.Count == 0, "R did not reset registrations/wrecks.");
            }

            var extra = new GameObject("ARCH D02 separate damage source");
            var health = extra.AddComponent<PlayerHitPoints>();
            health.ResetHealth();
            feedback.Track(health, false);
            extra.SetActive(false);
            Call(feedback, "LateUpdate");
            Require(targets.Contains(health), "Temporarily inactive health was untracked.");
            extra.SetActive(true);
            Object.DestroyImmediate(health);
            feedback.Untrack(health);
            Require(!targets.Contains(health), "Explicit untrack retained a destroyed health reference.");
            Object.DestroyImmediate(extra);

            // External scene/object removal bypasses encounter damage and teardown.
            if (mode == 10)
            {
                var surprise = Enemy(targets, player);
                Object.DestroyImmediate(surprise.gameObject);
                Call(trial, "Update");
                Call(feedback, "LateUpdate");
                Require(!targets.Contains(surprise), "External Jackal removal retained a registration.");
                Require(wrecks.Count == 0, "External removal spawned an unrequested wreck.");
                trial.Restart();
            }

            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var renderer = visual.GetComponent<MeshRenderer>();
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            renderer.sharedMaterial = material;
            var before = new MaterialPropertyBlock();
            Color original = new Color(.2f,.3f,.4f);
            before.SetColor("_BaseColor", original);
            renderer.SetPropertyBlock(before, 0);
            for (int pass=0; pass<3; pass++)
            {
                renderer.SetPropertyBlock(before, 0);
                var host = new GameObject("ARCH D02 destroyed health, retained renderer");
                var removed = host.AddComponent<PlayerHitPoints>();
                removed.ResetHealth();
                feedback.Track(removed, false, visual.transform);
                Require(removed.ApplyDamage(Vector3.zero, 1), "Direct damage fixture failed.");
                Object.DestroyImmediate(host);
                Call(feedback, "LateUpdate");
                Require(!targets.Contains(removed), "Destroyed health remained registered.");
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block, 0);
                Require(block.GetColor("_BaseColor")==original, "External removal failed to preserve original material block.");
            }
            int stale = targets.Count - ActiveCount(targets);
            Debug.Log($"ARCH D02 external {mode}: active={ActiveCount(targets)} stale={stale} wrecks={wrecks.Count}");
            Require(ActiveCount(targets)==steady && stale==0, "Repeated removal count differs.");
            Object.DestroyImmediate(visual);
            Object.DestroyImmediate(material);
        }

        private static PlayerHitPoints Enemy(IDictionary targets, PlayerHitPoints player) =>
            targets.Keys.Cast<PlayerHitPoints>().First(health => health && health != player);

        private static int ActiveCount(IDictionary targets) => targets.Keys.Cast<PlayerHitPoints>().Count(health => health);

        private static T Get<T>(object instance,string name) =>
            (T)instance.GetType().GetField(name,Flags).GetValue(instance);

        private static void Call(object instance,string name,params object[] args) =>
            instance.GetType().GetMethod(name,Flags).Invoke(instance,args);

        private static void Require(bool good,string message)
        {
            if (!good) throw new InvalidOperationException(message);
        }
    }
}
