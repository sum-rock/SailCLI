// Aligns the CLI frame and command tree without relying on a fixed-width font.
using SailCLI.Util;
using UnityEngine;

namespace SailCLI
{
    internal sealed class HelpTable
    {
        private readonly GUIStyle cell;
        private readonly GUIStyle title;
        private readonly GUIStyle legend;
        private float lastWidth;

        public HelpTable(GUIStyle text)
        {
            cell = new GUIStyle(text);
            title = new GUIStyle(text)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
            };
            legend = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter };
        }

        public void Draw(Rect row, ConsoleLine line)
        {
            if (row.width != lastWidth)
            {
                lastWidth = row.width;
                cell.fontSize = Mathf.Clamp(Mathf.FloorToInt(row.width / 54f), 11, 17);
                title.fontSize = cell.fontSize + 1;
                legend.fontSize = cell.fontSize - 1;
            }

            float left = row.x + 5f;
            float right = row.xMax - 6f;
            float middle = Mathf.Round(row.center.y);
            float split = Mathf.Round(left + (right - left) * 0.55f);
            GUI.color = Color.cyan;
            if (line.Help == HelpRow.Top || line.Help == HelpRow.Bottom)
            {
                bool top = line.Help == HelpRow.Top;
                float gap = top ? 0f : Mathf.Min(row.width * 0.47f, legend.fontSize * 15f);
                float end = top ? row.yMax : row.y;
                // Double rules with plus-shaped corners.
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float edge = sign < 0 ? left : right;
                    float inner = row.center.x + sign * gap;
                    float start = Mathf.Min(edge, inner);
                    float length = Mathf.Abs(edge - inner);
                    Bar(start, middle - 2f, length, 1f);
                    Bar(start, middle + 2f, length, 1f);
                    Bar(edge, Mathf.Min(middle, end), 1f, Mathf.Abs(end - middle));
                    Bar(edge, middle - 5f, 1f, 11f);
                    Bar(edge - 4f, middle, 9f, 1f);
                }
                if (!top)
                    GUI.Label(row, line.Text, legend);
                return;
            }

            Bar(left, row.y, 1f, row.height);
            Bar(right, row.y, 1f, row.height);
            if (line.Help == HelpRow.Welcome)
            {
                Bar(left, row.yMax - 1f, right - left, 1f);
                GUI.Label(row, line.Text, title);
                return;
            }

            Bar(split, row.y, 1f, row.height);
            if (line.Help == HelpRow.Columns)
            {
                GUI.color = new Color(0f, 0.85f, 1f, 0.15f);
                Bar(left, row.y, right - left, row.height);
                GUI.color = Color.cyan;
            }
            else
            {
                GUI.Label(new Rect(left + 5f, row.y, 34f, row.height), line.ThirdColumn, cell);
                GUI.color = Color.white;
            }
            GUI.Label(new Rect(left + 36f, row.y, split - left - 36f, row.height), line.Text, cell);
            GUI.Label(new Rect(split + 8f, row.y, right - split - 8f, row.height), line.Name, cell);
        }

        private static void Bar(float x, float y, float width, float height) =>
            GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
    }
}
