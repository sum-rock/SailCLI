// Captures keyboard input for the console and draws it over Sailwind.
using BepInEx;
using UnityEngine;

namespace SailCLI
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    [DefaultExecutionOrder(-10000)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private readonly ConsoleSession session = new ConsoleSession();
        private bool isOpen;
        private GUIStyle textStyle;
        private int scrollDirection;
        private float nextScrollTime;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.BackQuote))
            {
                isOpen = !isOpen;
                scrollDirection = 0;
            }
            else if (isOpen)
            {
                HandleScrolling();
                session.Read(text: Input.inputString);
            }
            else
                return;

            // Consume this frame's input before gameplay shortcuts can react.
            Input.ResetInputAxes();
        }

        private void HandleScrolling()
        {
            int direction =
                Input.GetKey(KeyCode.UpArrow) ? -1
                : Input.GetKey(KeyCode.DownArrow) ? 1
                : 0;
            bool changed = direction != scrollDirection;
            scrollDirection = direction;
            if (direction == 0 || (!changed && Time.unscaledTime < nextScrollTime))
                return;

            session.Scroll(delta: direction);
            nextScrollTime = Time.unscaledTime + (changed ? 0.35f : 0.06f);
        }

        private void OnGUI()
        {
            if (!isOpen || Event.current.type != EventType.Repaint)
                return;

            if (textStyle == null)
            {
                textStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 17,
                    richText = false,
                    wordWrap = false,
                    clipping = TextClipping.Clip,
                    normal = { textColor = Color.white },
                };
            }

            float width = Mathf.Min(1280f, Screen.width - 32f);
            float line = textStyle.lineHeight + 2f;
            float height = Mathf.Min(
                (ConsoleSession.OutputLines + 2) * line + 64f,
                Screen.height - 32f
            );
            float promptY = height - line + 4f;
            float outputHeight = height - 2 * line - 32f;
            session.SetVisibleLines(
                count: Mathf.Clamp(
                    Mathf.FloorToInt(outputHeight / line),
                    1,
                    ConsoleSession.OutputLines
                )
            );
            int previousDepth = GUI.depth;
            Color previousColor = GUI.color;
            GUI.depth = -1000;
            GUI.color = new Color(0.03f, 0.07f, 0.1f, 0.72f);
            GUI.DrawTexture(new Rect(16, 16, width, height), Texture2D.whiteTexture);
            GUI.color = Color.cyan;
            GUI.Label(
                new Rect(30, 24, width - 28, line + 6),
                PluginInfo.Name
                    + "    ~  toggle console    Up/Down  scroll"
                    + session.ScrollPosition,
                textStyle
            );
            GUI.color = Color.white;
            GUI.Label(new Rect(30, 32 + line, width - 28, outputHeight), session.Output, textStyle);
            GUI.color = Color.cyan;
            GUI.Label(
                new Rect(30, promptY, width - 28, line + 6),
                "> " + session.InputLine + "_",
                textStyle
            );
            GUI.color = previousColor;
            GUI.depth = previousDepth;
        }
    }
}
