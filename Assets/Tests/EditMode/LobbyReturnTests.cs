using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Scene.Shared;
using UnityEngine.TestTools;

namespace Tests.EditMode
{
    [TestFixture]
    public class LobbyReturnTests
    {
        [UnityTest]
        public IEnumerator CleanUp_RunsBeforeFlushStarts() => UniTask.ToCoroutine(async () =>
        {
            var order = new List<string>();

            await LobbyReturn.RunAsync(
                () => order.Add("cleanUp"),
                () => { order.Add("flush"); return UniTask.CompletedTask; },
                () => true,
                () => UniTask.CompletedTask);

            CollectionAssert.AreEqual(new[] { "cleanUp", "flush" }, order);
        });

        [UnityTest]
        public IEnumerator GoBack_WaitsForFlush_ThenRunsOnce() => UniTask.ToCoroutine(async () =>
        {
            var flush = new UniTaskCompletionSource();
            var goBackCalls = 0;

            var run = LobbyReturn.RunAsync(
                () => { },
                () => flush.Task,
                () => true,
                () => { goBackCalls++; return UniTask.CompletedTask; });

            Assert.AreEqual(0, goBackCalls);

            flush.TrySetResult();
            await run;

            Assert.AreEqual(1, goBackCalls);
        });

        [UnityTest]
        public IEnumerator GoBack_Skipped_WhenNoLongerWantedAfterFlush() => UniTask.ToCoroutine(async () =>
        {
            var goBackCalls = 0;

            await LobbyReturn.RunAsync(
                () => { },
                () => UniTask.CompletedTask,
                () => false,
                () => { goBackCalls++; return UniTask.CompletedTask; });

            Assert.AreEqual(0, goBackCalls);
        });
    }
}
