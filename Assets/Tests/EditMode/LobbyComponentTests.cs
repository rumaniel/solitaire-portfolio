using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    [TestFixture]
    public class LobbyComponentTests
    {
        /// <summary>The list's layout group spaces every active child, so the slot the card leaves has to switch off.</summary>
        [Test]
        public void PlaceDailyTile_SwitchesOnOnlyTheSlotThatHoldsTheCard()
        {
            var host = new GameObject("host");
            host.SetActive(false);
            try
            {
                var active = new GameObject("DailyActiveSlot", typeof(RectTransform)).GetComponent<RectTransform>();
                var expired = new GameObject("DailyExpiredSlot", typeof(RectTransform)).GetComponent<RectTransform>();
                active.SetParent(host.transform, false);
                expired.SetParent(host.transform, false);
                var card = new GameObject("DailyTile", typeof(RectTransform)).AddComponent<Scene.Lobby.View.DailyTileView>();
                card.transform.SetParent(active, false);

                var lobby = host.AddComponent<Scene.Lobby.LobbyComponent>();
                var serialized = new SerializedObject(lobby);
                serialized.FindProperty("dailyTile").objectReferenceValue = card;
                serialized.FindProperty("dailyActiveSlot").objectReferenceValue = active;
                serialized.FindProperty("dailyExpiredSlot").objectReferenceValue = expired;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                lobby.PlaceDailyTile(true);
                Assert.AreEqual(expired, card.transform.parent);
                Assert.IsTrue(expired.gameObject.activeSelf, "the slot holding the card is off");
                Assert.IsFalse(active.gameObject.activeSelf, "the empty slot still takes a gap in the list");

                lobby.PlaceDailyTile(false);
                Assert.AreEqual(active, card.transform.parent);
                Assert.IsTrue(active.gameObject.activeSelf, "the slot holding the card is off");
                Assert.IsFalse(expired.gameObject.activeSelf, "the empty slot still takes a gap in the list");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
