using UnityEngine;

namespace AirCombat
{
    // Presentation contract only: no timers, target ownership, win/fail or retry logic.
    internal enum MissionObjectiveState { Pending, Active, Urgent, Complete, Failed, Incomplete, Unavailable, Skipped }

    internal readonly struct MissionObjectiveRow
    {
        internal readonly string Title, Value;
        internal readonly MissionObjectiveState State;
        internal readonly bool Optional;
        internal bool Visible => !string.IsNullOrEmpty(Title);

        internal MissionObjectiveRow(string title, MissionObjectiveState state, string value = null, bool optional = false)
        { Title = title; State = state; Value = value; Optional = optional; }

        internal static MissionObjectiveRow Counter(string title, int count, int total, bool available,
            bool optional = false, bool failed = false, bool resolved = false, string activeNote = null)
        {
            var state = !available || total <= 0 ? MissionObjectiveState.Unavailable :
                failed ? MissionObjectiveState.Failed : count == total ? MissionObjectiveState.Complete :
                resolved ? MissionObjectiveState.Incomplete : MissionObjectiveState.Active;
            string value = state == MissionObjectiveState.Unavailable ? null : $"{count}/{total}";
            if (state == MissionObjectiveState.Active && !string.IsNullOrEmpty(activeNote)) value += "  " + activeNote;
            return new MissionObjectiveRow(title, state, value, optional);
        }

        internal static MissionObjectiveRow Target(string title, ObjectiveTargetState state, bool optional = true, int? hp = null)
        {
            var presentation = state switch
            {
                ObjectiveTargetState.Destroyed => MissionObjectiveState.Complete,
                ObjectiveTargetState.Escaped => MissionObjectiveState.Failed,
                ObjectiveTargetState.Pending => MissionObjectiveState.Pending,
                ObjectiveTargetState.Charging or ObjectiveTargetState.Escaping => MissionObjectiveState.Urgent,
                _ => MissionObjectiveState.Active
            };
            string detail = state switch
            {
                ObjectiveTargetState.Escaped => "ESCAPED",
                ObjectiveTargetState.Charging => "CHARGING",
                ObjectiveTargetState.Escaping => "ESCAPING",
                ObjectiveTargetState.Patrolling => "PATROL",
                _ => null
            };
            if (hp.HasValue && (presentation == MissionObjectiveState.Active || presentation == MissionObjectiveState.Urgent))
                detail = (string.IsNullOrEmpty(detail) ? "" : detail + " ") + $"HP {hp.Value}";
            return new MissionObjectiveRow(title, presentation, detail, optional);
        }

        internal string StatusText
        {
            get
            {
                string prefix = State switch
                {
                    MissionObjectiveState.Pending => "WAIT",
                    MissionObjectiveState.Active => "ACTIVE",
                    MissionObjectiveState.Urgent => "URGENT",
                    MissionObjectiveState.Complete => "DONE",
                    MissionObjectiveState.Failed => "FAILED",
                    MissionObjectiveState.Incomplete => "PARTIAL",
                    MissionObjectiveState.Skipped => "SKIPPED",
                    _ => "N/A"
                };
                if (string.IsNullOrEmpty(Value)) return prefix;
                if (State == MissionObjectiveState.Active || State == MissionObjectiveState.Urgent || State == MissionObjectiveState.Unavailable) return Value;
                return prefix + "  " + Value;
            }
        }
    }

    // Shared, non-interactive IMGUI view, used by M01-M05. A single renderer
    // keeps layout/style independent of mission-specific serialized references.
    internal static class MissionObjectivesView
    {
        private static GUIStyle header, title, status, guidance;
        private static readonly Color Panel = new Color(.035f, .065f, .080f, .86f);
        private static readonly Color Accent = new Color(.42f, .80f, .84f, .95f);
        private static readonly Color Neutral = new Color(.88f, .94f, .95f);
        private static readonly Color Muted = new Color(.62f, .72f, .75f);
        private static readonly Color Good = new Color(.53f, .94f, .74f);
        private static readonly Color Amber = new Color(1f, .76f, .40f);
        private static readonly Color Bad = new Color(1f, .42f, .36f);

        private static Color Ink(MissionObjectiveState state) => state switch
        {
            MissionObjectiveState.Active => Accent,
            MissionObjectiveState.Urgent => Amber,
            MissionObjectiveState.Complete => Good,
            MissionObjectiveState.Failed => Bad,
            MissionObjectiveState.Incomplete => Amber,
            _ => Muted
        };

        private static GUIStyle MakeStyle(TextAnchor alignment, FontStyle weight)
        {
            return new GUIStyle(GUI.skin.label) { alignment = alignment, fontStyle = weight,
                clipping = TextClipping.Clip, padding = new RectOffset(0,0,0,0), richText = false };
        }

        private static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        internal static void Draw(string instruction, bool warning, params MissionObjectiveRow[] rows)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (header == null)
            {
                header = MakeStyle(TextAnchor.MiddleLeft, FontStyle.Bold);
                title = MakeStyle(TextAnchor.MiddleLeft, FontStyle.Normal);
                status = MakeStyle(TextAnchor.MiddleRight, FontStyle.Bold);
                guidance = MakeStyle(TextAnchor.UpperLeft, FontStyle.Normal);
                guidance.wordWrap = true;
            }
            float s = Mathf.Clamp(Screen.height / 1080f, .85f, 1.30f);
            header.fontSize = Mathf.RoundToInt(13f * s);
            title.fontSize = Mathf.RoundToInt(16f * s);
            status.fontSize = Mathf.RoundToInt(14f * s);
            guidance.fontSize = Mathf.RoundToInt(14f * s);
            float margin = 12f * s, pad = 10f * s, rowHeight = 24f * s, headerHeight = 23f * s;
            // One width and value rail in all missions, independent of the current count.
            float width = Mathf.Min(370f * s, Screen.width - margin * 2f);
            if (width <= pad * 4f) return;
            float valueWidth = Mathf.Min(132f * s, width * .44f);
            int count = 0;
            foreach (var row in rows) if (row.Visible) count++;
            bool hasGuide = !string.IsNullOrEmpty(instruction);
            float guideHeight = hasGuide ? guidance.CalcHeight(new GUIContent(instruction), width - pad * 2f) + 10f * s : 0f;
            float height = headerHeight + count * rowHeight + guideHeight + 4f * s;
            Color oldColor = GUI.color, oldContent = GUI.contentColor;
            int oldDepth = GUI.depth;
            GUI.depth = -5;
            GUI.color = GUI.contentColor = Color.white;
            try
            {
                Fill(new Rect(margin, margin, width, height), Panel);
                Fill(new Rect(margin, margin, width, 2f * s), Accent);
                header.normal.textColor = Accent;
                GUI.Label(new Rect(margin + pad, margin + 2f*s, width - 2*pad, headerHeight - 2f*s), "OBJECTIVES", header);
                float y = margin + headerHeight;
                foreach (var row in rows)
                {
                    if (!row.Visible) continue;
                    Color ink = Ink(row.State);
                    if (row.State == MissionObjectiveState.Active || row.State == MissionObjectiveState.Urgent)
                        Fill(new Rect(margin + 1f*s, y + 3f*s, 2f*s, rowHeight - 6f*s), ink);
                    Fill(new Rect(margin + pad, y + rowHeight*.5f - 2f*s, 4f*s, 4f*s), ink);
                    title.normal.textColor = row.State == MissionObjectiveState.Active ? Neutral :
                        row.State == MissionObjectiveState.Urgent ? Amber : row.State == MissionObjectiveState.Complete ? Good : row.State == MissionObjectiveState.Failed ? Bad : Muted;
                    status.normal.textColor = ink;
                    float nameX = margin + pad + 11f*s;
                    float valueX = margin + width - pad - valueWidth;
                    GUI.Label(new Rect(nameX, y, Mathf.Max(0, valueX - nameX - 6f*s), rowHeight),
                        row.Optional ? "OPT  " + row.Title : row.Title, title);
                    GUI.Label(new Rect(valueX, y, valueWidth, rowHeight), row.StatusText, status);
                    y += rowHeight;
                }
                if (hasGuide)
                {
                    if (count > 0) Fill(new Rect(margin + pad, y + 1f*s, width - 2f*pad, 1f*s), new Color(.45f,.68f,.70f,.25f));
                    guidance.normal.textColor = warning ? Bad : Muted;
                    GUI.Label(new Rect(margin + pad, y + 5f*s, width - 2f*pad, guideHeight - 5f*s), instruction, guidance);
                }
            }
            finally { GUI.color = oldColor; GUI.contentColor = oldContent; GUI.depth = oldDepth; }
        }
    }
}
