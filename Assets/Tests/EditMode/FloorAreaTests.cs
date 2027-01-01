using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;

namespace TFC.Tests
{
    /// <summary>Mřížka celého patra pro pronásledování.</summary>
    public class FloorAreaTests
    {
        [Test]
        public void FloorArea_ReachesEveryRoomButTheStart([Values(1, 2, 3, 4, 5)] int seed)
        {
            var rooms = AssetDatabase.LoadAssetAtPath<RoomSet>("Assets/Data/Rooms/RoomSet.asset");
            var layout = FloorGenerator.Generate(seed, templateCount: rooms.templates.Length, hasWell: false);
            var floor = FloorBuilder.Build(layout, rooms, null);
            try
            {
                var area = RoomArea.ForFloor(floor, layout.Start.Id);
                var start = floor.Rooms[layout.Start.Id];
                Assert.IsFalse(area.IsFree(start.Area.Rect.center), "do startovní místnosti nepřítel nesmí");
                foreach (var r in floor.Rooms.Values.Where(r => r.Id != layout.Start.Id))
                {
                    var corner = r.Area.Rect.min + Vector2.one * 0.5f;
                    Assert.AreEqual(r.Area.IsFree(corner), area.IsFree(corner), "okrajové dlaždice platí jako v místnosti");
                }
                foreach (var c in floor.Passable)
                {
                    var p = new Vector2(c.x + 0.5f, c.y + 0.5f);
                    Assert.AreEqual(!start.Area.Contains(p), area.IsFree(p), "průchozí buňka " + c);
                }
            }
            finally { Object.DestroyImmediate(floor.Root.gameObject); }
        }
    }
}
