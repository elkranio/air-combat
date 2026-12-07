using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Fictional arcade weapon. Reuse the game's existing swept projectile and
    // damage contract, without changing AC01 or the exhibition weapon.
    [DisallowMultipleComponent]
    public sealed class GaussWeapon : MonoBehaviour, ITriggeredWeapon, IWeaponHudStatus
    {
        [SerializeField] private Material coreMaterial;
        [SerializeField] private Material trailMaterial;
        [SerializeField, Min(.1f)] private float cooldown = 2.5f;
        [SerializeField, Min(1f)] private float range = 320f;
        [SerializeField, Min(1f)] private float visualTravelRate = 460f;
        [SerializeField, Min(1)] private int hitDamage = 20;
        private float nextReady;
        private bool heldLastTick;
        private BallisticProjectile activeRound;
        private bool opponentVisual;

        public string HudName => "GAUSS";
        public int FiredCount { get; private set; }
        public int HitCount { get; private set; }
        public float Range => range;
        public float Readiness01(float now) => isActiveAndEnabled
            ? Mathf.Clamp01(1f - (nextReady - now) / Mathf.Max(.1f, cooldown)) : 0f;

#if UNITY_EDITOR
        public void ConfigureArt(Material core, Material trail)
        {
            coreMaterial = core;
            trailMaterial = trail;
        }
#endif

        // A sandbox-only opponent may reuse the accepted arcade shot visual.
        // Never mutate the source weapon or its shared material assets.
        internal Material TrialTrailMaterial => trailMaterial;

        internal void ConfigureTrialOpponent(GaussWeapon source, Material opponentTrail)
        {
            coreMaterial = source.coreMaterial;
            opponentVisual = true;
            trailMaterial = opponentTrail;
            range = source.range;
            visualTravelRate = source.visualTravelRate * 2f; // VTOL04b arcade balance trial
            cooldown = source.cooldown;
            hitDamage = 4; // provisional arcade practice damage, not player balance
        }

        public Vector3 AimPoint(float distance) =>
            transform.position + transform.forward * (7f + distance);

        public void TickTrigger(bool held, float now)
        {
            if (!isActiveAndEnabled || Time.timeScale <= 0f) return;
            // Deliberate individual shots; holding the button through reload
            // does not fire the next shot or queue an early press.
            bool pressed = held && !heldLastTick;
            heldLastTick = held;
            if (!pressed || now < nextReady || !coreMaterial || !trailMaterial) return;
            nextReady = now + Mathf.Max(.1f, cooldown);
            EmitVisualRound();
        }

        public void CeaseFire(float now) => heldLastTick = false;

        public void ResetForTrial(float now)
        {
            if (activeRound)
            {
                activeRound.gameObject.SetActive(false);
                Destroy(activeRound.gameObject);
                activeRound = null;
            }
            FiredCount = HitCount = 0;
            nextReady = now;
            // Do not fire on retry until the trigger has been released.
            heldLastTick = true;
        }

        private void EmitVisualRound()
        {
            var direction = transform.forward;
            var round = new GameObject("GAUSS / arcade round");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(round, gameObject.scene);
            round.transform.SetPositionAndRotation(AimPoint(0f), Quaternion.LookRotation(direction));
            // Visible solid slug, not a continuous beam. Temporary art for GAUSS01a.
            var slug = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            slug.name = "Solid visual core";
            slug.transform.SetParent(round.transform, false);
            slug.transform.localScale = opponentVisual
                ? new Vector3(1.15f, 1.15f, 8.4f) : new Vector3(.8f, .8f, 8.4f);
            var collider = slug.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            var renderer = slug.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = coreMaterial;
            if (opponentVisual)
            {
                // Pale solid core contrasts with the warm trail. Render-only,
                // no shared material mutation and no change to the player shot.
                var paint = new MaterialPropertyBlock();
                paint.SetColor("_BaseColor", new Color(.95f, .94f, .88f, 1f));
                renderer.SetPropertyBlock(paint);
            }
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var trail = round.AddComponent<LineRenderer>();
            trail.sharedMaterial = trailMaterial;
            trail.useWorldSpace = true;
            trail.positionCount = 2;
            trail.startWidth = .16f;
            trail.endWidth = .75f;
            trail.startColor = new Color(.8f, .9f, 1f, .12f);
            trail.endColor = Color.white;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            activeRound = round.AddComponent<BallisticProjectile>();
            activeRound.BindOwner(transform);
            activeRound.Configure(direction, visualTravelRate, range, 13f, trail, null,
                () => HitCount++, hitDamage, impactFx: point => ArcadeCannonImpactFx.Spawn(point, trailMaterial, 1.4f));
            FiredCount++;
        }

        private void OnDisable()
        {
            CeaseFire(Time.time);
            if (activeRound)
            {
                activeRound.gameObject.SetActive(false);
                Destroy(activeRound.gameObject);
                activeRound = null;
            }
        }
    }
}
