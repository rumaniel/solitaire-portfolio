using System;
using Cysharp.Threading.Tasks;

namespace Scene.Shared
{
    /// <summary>The order a game screen follows when it leaves for the Lobby: clean up, write the save, and only then go back.</summary>
    public static class LobbyReturn
    {
        /// <param name="cleanUp">Runs first and synchronously.</param>
        /// <param name="flushSave">Awaited before leaving; the Lobby's scan must find the saved game.</param>
        /// <param name="stillWanted">Checked after the save; false means the departure was overtaken and nothing goes back.</param>
        /// <param name="goBack">Runs last, only when <paramref name="stillWanted"/> is true.</param>
        public static async UniTask RunAsync(Action cleanUp, Func<UniTask> flushSave, Func<bool> stillWanted, Func<UniTask> goBack)
        {
            cleanUp();
            await flushSave();

            if (!stillWanted())
                return;

            await goBack();
        }
    }
}
