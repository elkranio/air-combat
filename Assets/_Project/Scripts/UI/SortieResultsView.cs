using UnityEngine;

namespace AirCombat
{
    // Shared presentation only. Mission supplies a frozen result; retry is
    // still handled by the existing mission input, not a second GUI handler.
    internal static class SortieResultsView
    {
        private static readonly Color Panel = new Color(.035f, .055f, .075f, .97f);
        private static readonly Color Edge = new Color(.25f, .37f, .44f, 1f);
        private static readonly Color White = new Color(.93f, .96f, .98f);
        private static readonly Color Muted = new Color(.58f, .68f, .76f);
        private static readonly Color Green = new Color(.50f, .92f, .72f);
        private static readonly Color Amber = new Color(.96f, .76f, .45f);
        private static readonly Color Blue = new Color(.39f, .74f, .90f);
        private static GUIStyle label;

        internal static void Draw(SortieResult result)
        {
            const float width = 520f;
            const float left = 24f, right = 496f;
            const float objectiveY = 171f;
            float killsY = objectiveY + result.Objectives.Length * 28f + 12f;
            float weaponY = killsY + 75f;
            float footerY = weaponY + (result.Weapons.Length > 0 ? 27f + 30f * result.Weapons.Length : 0f) + 10f;
            float height = footerY + 34f;
            float scale = Mathf.Min(1.25f, Screen.width * .92f / width, Screen.height * .90f / height);
            float x = (Screen.width - width * scale) * .5f;
            float y = (Screen.height - height * scale) * .5f;
            var oldMatrix = GUI.matrix;
            var oldColor = GUI.color;
            var oldDepth = GUI.depth;
            GUI.depth = -100;
            GUI.matrix = Matrix4x4.TRS(new Vector3(x, y, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));
            if (label == null) label = new GUIStyle(GUI.skin.label) { wordWrap = false, clipping = TextClipping.Clip };
            try
            {
                Fill(new Rect(4f, 6f, width, height), new Color(0f, 0f, 0f, .42f));
                Fill(new Rect(0f, 0f, width, height), Panel);
                Fill(new Rect(0f, 0f, width, 3f), result.Success ? Blue : Amber);
                Text(left, 15f, right - left, 19f, "TRIDENT ELITE   /   " + result.Mission, 12, Muted, true);
                Text(left, 36f, right - left, 37f, result.Success ? "MISSION COMPLETE" : "LANDING TEST COMPLETE", 27, White, true);
                Line(81f);

                Text(left, 91f, 220f, 17f, "SORTIE TIME", 12, Muted, true);
                Text(left, 108f, 220f, 37f, FormatTime(result.Seconds), 27, White, true);
                Text(280f, 91f, 216f, 17f, "DAMAGE TAKEN", 12, Muted, true);
                Text(280f, 108f, 216f, 37f, result.Damage >= 0 ? result.Damage + " HP" : "--", 27, White, true);
                Line(151f);
                Text(left, 153f, right - left, 18f, "OBJECTIVES", 12, Muted, true);

                for (int i = 0; i < result.Objectives.Length; i++)
                {
                    var objective = result.Objectives[i];
                    float rowY = objectiveY + i * 28f;
                    bool done = objective.Outcome == SortieObjectiveOutcome.Complete;
                    Color ink = done ? Green : objective.Optional ? Muted : Amber;
                    // A colored check indicator plus explicit outcome; no rank or score.
                    Fill(new Rect(left, rowY + 8f, 4f, 13f), ink);
                    Text(left + 10f, rowY, 278f, 27f, objective.Name + (objective.Optional ? "  /  OPTIONAL" : ""), 14, White, false);
                    string status = done ? "COMPLETE" : objective.Outcome == SortieObjectiveOutcome.Escaped ? "ESCAPED" :
                        objective.Outcome == SortieObjectiveOutcome.Unavailable ? "UNAVAILABLE" : "NOT COMPLETE";
                    string count = objective.Total > 0 ? $"{objective.Done}/{objective.Total}   " : "";
                    Text(298f, rowY, right - 298f, 27f, count + status, 13, ink, true, TextAnchor.MiddleRight);
                }
                Line(killsY - 5f);
                Text(left, killsY, right - left, 19f, "TARGETS DESTROYED", 12, Muted, true);
                Metric(left, killsY + 20f, "AIR", result.Air);
                Metric(left + 160f, killsY + 20f, "GROUND", result.Ground);
                Metric(left + 320f, killsY + 20f, "STRUCTURES", result.Structures);

                if (result.Weapons.Length > 0)
                {
                    Line(weaponY - 5f);
                    Text(left, weaponY, right - left, 20f, "WEAPON EFFECTIVENESS", 12, Muted, true);
                    for (int i = 0; i < result.Weapons.Length; i++)
                    {
                        var weapon = result.Weapons[i];
                        float rowY = weaponY + 22f + i * 30f;
                        Text(left, rowY, 242f, 26f, weapon.Name, 15, White, false);
                        float ratio = Mathf.Clamp01(weapon.Ratio);
                        Fill(new Rect(268f, rowY + 11f, 100f, 5f), Edge);
                        Fill(new Rect(268f, rowY + 11f, 100f * ratio, 5f), Blue);
                        Text(378f, rowY, 118f, 26f, $"{Mathf.RoundToInt(ratio * 100f)}%  /  {weapon.Effective}/{weapon.Attacks}",
                            14, White, true, TextAnchor.MiddleRight);
                    }
                }
                Line(footerY);
                Text(left, footerY + 4f, right - left, 24f, "R  /  RETRY SORTIE", 12, Muted, true, TextAnchor.MiddleCenter);
            }
            finally
            {
                GUI.matrix = oldMatrix;
                GUI.color = oldColor;
                GUI.depth = oldDepth;
            }
        }

        private static string FormatTime(double seconds)
        {
            long total = (long)System.Math.Max(0d, seconds);
            return $"{total / 60:00}:{total % 60:00}";
        }

        private static void Metric(float x, float y, string name, int count)
        {
            Text(x, y, 148f, 27f, count.ToString(), 22, White, true);
            Text(x, y + 26f, 148f, 17f, name, 12, Muted, true);
        }

        private static void Line(float y) => Fill(new Rect(24f, y, 472f, 1f), Edge);

        private static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }

        private static void Text(float x, float y, float w, float h, string content, int size,
            Color color, bool bold, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            GUI.color = Color.white;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.alignment = alignment;
            label.normal.textColor = color;
            GUI.Label(new Rect(x, y, w, h), content, label);
        }
    }
}
