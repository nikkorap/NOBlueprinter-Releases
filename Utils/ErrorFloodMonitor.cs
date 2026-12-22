using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Blueprinter
{
    public class ErrorFloodMonitor : MonoBehaviour
    {
        internal float ErrorsPerFrame;

        private int errors;
        private float warningUntil;
        private string warning;
        private GUIStyle warningStyle;

        private void Start()
        {
            if (ErrorsPerFrame <= 0)
                return;

            Application.logMessageReceivedThreaded += OnLog;
            Monitor().Forget();
        }

        private void OnDestroy()
        {
            Application.logMessageReceivedThreaded -= OnLog;
        }

        private void OnLog(string message, string stackTrace, LogType type)
        {
            if (type is LogType.Error or LogType.Exception or LogType.Assert)
                Interlocked.Increment(ref errors);
        }

        private async UniTask Monitor()
        {
            var cancel = destroyCancellationToken;

            while (!cancel.IsCancellationRequested)
            {
                int frame = Time.frameCount;

                if (await UniTask.Delay(5000, ignoreTimeScale: true,
                        cancellationToken: cancel).SuppressCancellationThrow())
                    return;

                int count = Interlocked.Exchange(ref errors, 0);
                float rate = (float)count / Mathf.Max(1, Time.frameCount - frame);

                if (rate < ErrorsPerFrame)
                    continue;

                warning = $"Blueprinter: Error flood detected ({rate:F1} errors/frame)\n" +
                          "A broken or incompatible mod may be causing issues.\n" +
                          "Check the game logs for details.";

                if (Time.realtimeSinceStartup >= warningUntil)
                    Plugin.Log.LogWarning(warning);

                warningUntil = Time.realtimeSinceStartup + 10f;
            }
        }

        private void OnGUI()
        {
            if (GameManager.IsHeadless || Time.realtimeSinceStartup >= warningUntil)
                return;

            warningStyle ??= new GUIStyle(GUI.skin.box)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.85f, 0.4f) }
            };

            GUI.Box(new Rect((Screen.width - 600) / 2f, 10, 600, 85), warning, warningStyle);
        }
    }
}