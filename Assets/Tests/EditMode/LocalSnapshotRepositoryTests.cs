using System;
using System.Collections;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using Gateway.Snapshot;
using Model.Board;
using Model.Game;
using Model.Stats;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.EditMode
{
    [TestFixture]
    public class LocalSnapshotRepositoryTests
    {
        // A mode no game uses, so these files never collide with a real save in persistentDataPath.
        private const string TestMode = "repotest";
        private static readonly SnapshotKey CardKey = new(GameType.Klondike, 1, TestMode);
        private static readonly SnapshotKey BoardKey = new(GameType.Pyramid, 1, TestMode);

        [SetUp]
        [TearDown]
        public void DeleteTestFiles()
        {
            foreach (var file in TestFiles())
                File.Delete(file);
        }

        [UnityTest]
        public IEnumerator CardSave_OverExistingFile_LeavesReadableFile() => UniTask.ToCoroutine(async () =>
        {
            var repository = new LocalGameSnapshotRepository();
            await repository.SaveAsync(CardKey, CardSnapshot(moves: 1));

            await repository.SaveAsync(CardKey, CardSnapshot(moves: 2));

            var loaded = await repository.LoadAsync(CardKey);
            Assert.AreEqual(2, loaded.Stats.MoveCount);
        });

        [UnityTest]
        public IEnumerator CardSave_OverExistingFile_LeavesNoTempFile() => UniTask.ToCoroutine(async () =>
        {
            var repository = new LocalGameSnapshotRepository();
            await repository.SaveAsync(CardKey, CardSnapshot(moves: 1));

            await repository.SaveAsync(CardKey, CardSnapshot(moves: 2));

            CollectionAssert.AreEqual(new[] { $"snapshot_{CardKey}.bin" }, TestFileNames());
        });

        [UnityTest]
        public IEnumerator BoardSave_OverExistingFile_LeavesReadableFile() => UniTask.ToCoroutine(async () =>
        {
            var repository = new LocalBoardSnapshotRepository();
            await repository.SaveAsync(BoardKey, BoardSnapshot(moves: 1));

            await repository.SaveAsync(BoardKey, BoardSnapshot(moves: 2));

            var loaded = await repository.LoadAsync(BoardKey);
            Assert.AreEqual(2, loaded.Stats.MoveCount);
        });

        [UnityTest]
        public IEnumerator BoardSave_OverExistingFile_LeavesNoTempFile() => UniTask.ToCoroutine(async () =>
        {
            var repository = new LocalBoardSnapshotRepository();
            await repository.SaveAsync(BoardKey, BoardSnapshot(moves: 1));

            await repository.SaveAsync(BoardKey, BoardSnapshot(moves: 2));

            CollectionAssert.AreEqual(new[] { $"snapshot_{BoardKey}.bin" }, TestFileNames());
        });

        private static GameSnapshot CardSnapshot(int moves) => new()
        {
            GameType = GameType.Klondike,
            Seed = 42,
            DrawCount = 1,
            Stats = new SessionStatsDto { MoveCount = moves },
        };

        private static BoardSnapshot BoardSnapshot(int moves) => new()
        {
            GameType = GameType.Pyramid,
            Variant = 1,
            Seed = 42,
            Stats = new SessionStatsDto { MoveCount = moves },
        };

        /// <returns>The test saves and any temp files written beside them.</returns>
        private static string[] TestFiles() =>
            Directory.Exists(Application.persistentDataPath)
                ? Directory.GetFiles(Application.persistentDataPath, $"snapshot_*_{TestMode}.bin*")
                : Array.Empty<string>();

        private static string[] TestFileNames() => TestFiles().Select(Path.GetFileName).OrderBy(name => name).ToArray();
    }
}
