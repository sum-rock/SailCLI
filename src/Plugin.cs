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

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.BackQuote))
                isOpen = !isOpen;
            else if (isOpen)
                session.Read(text: Input.inputString);
            else
                return;

            // Consume this frame's input before gameplay shortcuts can react.
            Input.ResetInputAxes();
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
            int previousDepth = GUI.depth;
            Color previousColor = GUI.color;
            GUI.depth = -1000;
            GUI.color = new Color(0.03f, 0.07f, 0.1f, 0.72f);
            GUI.DrawTexture(new Rect(16, 16, width, height), Texture2D.whiteTexture);
            GUI.color = Color.cyan;
            GUI.Label(
                new Rect(30, 24, width - 28, line + 6),
                PluginInfo.Name + "    ~  toggle console",
                textStyle
            );
            GUI.color = Color.white;
            GUI.Label(
                new Rect(30, 32 + line, width - 28, height - 2 * line - 32f),
                session.Output,
                textStyle
            );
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
