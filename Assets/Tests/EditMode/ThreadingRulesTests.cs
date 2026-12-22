using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// WebGL has no managed threads: a <c>UniTask.RunOnThreadPool</c> call there never completes. Scene code must
    /// go through <c>SolverScheduler</c>, which slices work on the PlayerLoop on WebGL instead.
    /// </summary>
    [TestFixture]
    public class ThreadingRulesTests
    {
        [Test]
        public void SceneCode_NeverQueuesOnTheThreadPool()
        {
            var sceneDir = Path.Combine(Application.dataPath, "Scripts", "Scene");
            var offenders = Directory.GetFiles(sceneDir, "*.cs", SearchOption.AllDirectories)
                .Where(path => File.ReadAllText(path).Contains("RunOnThreadPool"))
                .Select(path => Path.GetFileName(path))
                .ToList();

            Assert.IsEmpty(offenders, "These scene files call RunOnThreadPool directly: " + string.Join(", ", offenders));
        }
    }
}
