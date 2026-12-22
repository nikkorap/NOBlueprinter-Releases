using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using NuclearOption.SceneLoading;

namespace Blueprinter;

internal static class MainMenuResourceLoad
{
    // Servers must finish before vanilla publishes Loaded or initializes Steam.
    [HarmonyPatch(typeof(MainMenuResourceLoader), nameof(MainMenuResourceLoader.FinishLoadTasks), typeof(CancellationToken))]
    private static class ServerLoad
    {
        private static void Postfix(ref UniTask __result, CancellationToken __0)
        {
            __result = FinishServerLoad(__result, __0);
        }
    }

    // Clients may need a temporary offline host, which requires Steam initialization.
    [HarmonyPatch(typeof(MainMenuResourceLoader), nameof(MainMenuResourceLoader.FinishLoad), typeof(CancellationToken))]
    private static class ClientLoad
    {
        private static void Postfix(ref UniTask __result, CancellationToken __0)
        {
            __result = FinishClientLoad(__result, __0);
        }
    }

    private static async UniTask FinishServerLoad(UniTask original, CancellationToken cancel)
    {
        await original;
        if (cancel.IsCancellationRequested || !Plugin.IsServerStartup)
            return;

        await RunBlueprinter();
        if (Api.CurrentState != Api.State.Ready)
            throw new InvalidOperationException("Blueprinter initialization failed; refusing to start the server with incomplete mods.");
    }

    private static async UniTask FinishClientLoad(UniTask original, CancellationToken cancel)
    {
        await original;
        if (!cancel.IsCancellationRequested && !Plugin.IsServerStartup)
            await RunBlueprinter();
    }

    private static async UniTask RunBlueprinter()
    {
        var plugin = Plugin.Instance;
        if (Api.CurrentState == Api.State.NotStarted)
            plugin.StartCoroutine(plugin.RunRoutine(Encyclopedia.i));

        if (Api.CurrentState is not Api.State.Ready and not Api.State.Failed)
        {
            // The temporary mission destroys the original MainMenu, but not the plugin.
            await UniTask.WaitUntil(() => Api.CurrentState is Api.State.Ready or Api.State.Failed,
                cancellationToken: plugin.destroyCancellationToken);
        }
    }
}
