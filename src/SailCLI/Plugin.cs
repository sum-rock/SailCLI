// Captures keyboard input for the console and draws it over Sailwind.
using BepInEx;
using SailCLI.Boat;
using SailCLI.Player;
using SailCLI.Util;
using SailCLI.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SailCLI
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    [DefaultExecutionOrder(-10000)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private readonly ConsoleSession session = new ConsoleSession(
            new SailwindWorld(),
            PluginInfo.Name,
            Debug.LogException
        );
        private bool isOpen;
        private GUIStyle textStyle;
        private HelpTable helpTable;
        private int scrollDirection;
        private float nextScrollTime;

        private void OnEnable() => SceneManager.sceneLoaded += SceneLoaded;

        private static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
                ResetOverrides();
            ShipyardIndex.SceneLoaded(scene, mode);
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            ResetOverrides();
            session.CancelMove();
        }

        private static void ResetOverrides()
        {
            PlayerOverrides.Reset();
            WorldRates.Reset();
            WeatherOverride.Reset();
            DamageOverride.Reset();
            BoatDrive.Set(0);
        }

        private void FixedUpdate()
        {
            if (!isOpen)
                BoatDrive.Step();
        }

        private void LateUpdate() => WorldRates.UpdateWind();

        private void Update()
        {
            session.UpdateMove();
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

        private void DrawOutput(Rect row)
        {
            float idWidth = Mathf.Min(132f, row.width * 0.35f);
            for (int i = 0; i < session.Output.Count; i++)
            {
                var line = session.Output[i];
                if (line.Help != HelpRow.None)
                {
                    if (helpTable == null)
                        helpTable = new HelpTable(textStyle);
                    helpTable.Draw(row, line);
                    row.y += row.height;
                    continue;
                }
                if (line.IsHeader)
                {
                    GUI.color = new Color(0f, 0.85f, 1f, 0.15f);
                    GUI.DrawTexture(row, Texture2D.whiteTexture);
                }

                GUI.color =
                    line.IsError ? Color.red
                    : line.IsHeader ? Color.cyan
                    : Color.white;
                if (line.Name == null)
                {
                    GUI.Label(row, line.Text, textStyle);
                }
                else
                {
                    float remaining = row.width - idWidth;
                    float nameWidth =
                        line.ThirdColumn == null ? remaining
                        : line.FourthColumn == null ? Mathf.Min(420f, remaining * 0.55f)
                        : Mathf.Min(420f, Mathf.Max(remaining * 0.4f, remaining - 260f));
                    GUI.Label(new Rect(row.x, row.y, idWidth, row.height), line.Text, textStyle);
                    GUI.Label(
                        new Rect(row.x + idWidth, row.y, nameWidth, row.height),
                        line.Name,
                        textStyle
                    );
                    if (line.ThirdColumn != null)
                    {
                        float x = row.x + idWidth + nameWidth;
                        float width = remaining - nameWidth;
                        float thirdWidth =
                            line.FourthColumn == null ? width : Mathf.Min(160f, width * 0.57f);
                        GUI.Label(
                            new Rect(x, row.y, thirdWidth, row.height),
                            line.ThirdColumn,
                            textStyle
                        );
                        if (line.FourthColumn != null)
                            GUI.Label(
                                new Rect(x + thirdWidth, row.y, width - thirdWidth, row.height),
                                line.FourthColumn,
                                textStyle
                            );
                    }
                }
                row.y += row.height;
            }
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
                    padding = new RectOffset(4, 4, 0, 0),
                    alignment = TextAnchor.MiddleLeft,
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
            DrawOutput(row: new Rect(30, 32 + line, width - 28, line));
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
