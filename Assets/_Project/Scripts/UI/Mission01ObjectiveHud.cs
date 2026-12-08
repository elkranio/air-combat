using UnityEngine;

namespace AirCombat
{
    // M01 adapter; preserves the existing runtime attach point and script GUID.
    [DisallowMultipleComponent]
    public sealed class Mission01ObjectiveHud : MonoBehaviour
    {
        private Mission01LaunchSequence mission;
        private OverlordTarget secondary;

        internal static void Attach(Mission01LaunchSequence owner)
        {
            var view = owner.GetComponent<Mission01ObjectiveHud>();
            if (view == null) view = owner.gameObject.AddComponent<Mission01ObjectiveHud>();
            view.mission = owner;
            view.secondary = owner.OptionalTarget;
        }

        private void OnGUI()
        {
            if (!mission || !mission.isActiveAndEnabled || mission.State != Mission01LaunchSequence.Phase.Flight ||
                Event.current.type != EventType.Repaint || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            var progress = mission.PrimaryProgress;
            var primary = new MissionObjectiveRow("Destroy Watchers", progress.Complete ? MissionObjectiveState.Complete :
                progress.IsReady ? MissionObjectiveState.Active : MissionObjectiveState.Unavailable,
                progress.IsReady ? $"{progress.Destroyed}/{progress.Total}" : null);
            var optional = secondary != null && secondary.ObjectiveState != ObjectiveTargetState.Pending
                ? MissionObjectiveRow.Target("Destroy Overlord", secondary.ObjectiveState) : default;
            var recovery = progress.Complete ? new MissionObjectiveRow("Return to base", MissionObjectiveState.Active) : default;
            MissionObjectivesView.Draw(null, false, primary, optional, recovery);
        }
    }
}
