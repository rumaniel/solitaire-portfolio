using NUnit.Framework;
using R3;
using UnityEngine;

namespace Tests.EditMode
{
    [TestFixture]
    public class DailyWinPanelViewTests
    {
        /// <summary>Back on the daily result is wired to this call, so it has to do what the third button does.</summary>
        [Test]
        public void TriggerLobby_RaisesTheLobbyAction()
        {
            var host = new GameObject("host");
            try
            {
                var view = host.AddComponent<Scene.Ingame.View.DailyWinPanelView>();
                int raised = 0;
                using var subscription = view.OnLobbyObservable.Subscribe(_ => raised++);

                view.TriggerLobby();

                Assert.AreEqual(1, raised);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
