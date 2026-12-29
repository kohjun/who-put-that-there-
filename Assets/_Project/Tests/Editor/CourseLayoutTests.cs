using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseLayoutTests
    {
        [Test]
        public void TemplateAndIndependentCopyCanBecomeTwoCourses()
        {
            var original = CourseLayout.Template();
            Assert.That(original.Validate(out var reason), Is.True, reason);
            var copy = original.Clone();
            Assert.That(copy.RemoveAt(copy.IndexAt(0, 13)), Is.True);
            copy.Devices.Add(new PlacedDevice { Kind = DeviceKind.IceFloor });
            Assert.That(copy.IndexAt(0, 13), Is.EqualTo(-1));
            Assert.That(original.IndexAt(0, 13), Is.GreaterThanOrEqualTo(0));
            Assert.That(original.Devices, Is.Empty);
            Assert.That(copy.Validate(out reason), Is.True, reason);
        }

        [Test]
        public void RotationAffectsBoundsOverlapsAndDeviceHeight()
        {
            var layout = CourseLayout.Empty();
            Assert.That(layout.Put(CourseTile.At(TileKind.Bridge, 0, 9), out _), Is.False);
            Assert.That(layout.Put(CourseTile.At(TileKind.Bridge, 0, 9, 2, 1), out _), Is.True);
            Assert.That(layout.Put(CourseTile.At(TileKind.Step, 0, 11, -2), out _), Is.False);
            Assert.That(layout.Put(CourseTile.At(TileKind.Step, 0, 12, -2), out _), Is.True);
            var field = layout.CreateField();
            var specs = new DeviceSpec[DeviceSpec.Count];
            var request = new PlacedDevice { Kind = DeviceKind.IceFloor, Position = new Vector3(4, 0, 9) };
            specs[(int)request.Kind] = DeviceSpec.Default(request.Kind);
            Assert.That(field.Validate(request, specs, layout.Devices, false, out var placed, out _), Is.True);
            Assert.That(placed.Position.Y, Is.EqualTo(2));
            request.Position = new Vector3(1, 0, 13);
            Assert.That(field.Validate(request, specs, layout.Devices, false, out placed, out _), Is.True);
            Assert.That(placed.Position.Y, Is.EqualTo(-2));
            request.Position = new Vector3(4, 0, 13);
            Assert.That(field.Validate(request, specs, layout.Devices, false, out _, out _), Is.False);
        }

        [Test]
        public void GatesCanMoveButNotBeRemovedOrDuplicated()
        {
            var layout = CourseLayout.Empty();
            var start = CourseTile.At(TileKind.Start, CourseLayout.MaxGateX, 70, 2, 3);
            Assert.That(layout.Put(start, out _), Is.True);
            Assert.That(start.X, Is.EqualTo(CourseLayout.MaxGateX));
            Assert.That(layout.IndexAt(CourseLayout.MaxGateX, 70), Is.EqualTo(0));
            Assert.That(layout.RemoveAt(0), Is.False);
            Assert.That(layout.RemoveAt(-1), Is.False);
            Assert.That(layout.Validate(out _), Is.True);
            layout.Tiles.Add(CourseTile.At(TileKind.Start, CourseLayout.MinGateX, 0));
            Assert.That(layout.Validate(out _), Is.False);
            layout.Tiles.RemoveRange(1, 2);
            layout.Tiles.Add(CourseTile.At(TileKind.Step, 0, 15));
            Assert.That(layout.Validate(out _), Is.False);
        }

        [Test]
        public void ImportedValuesMustMatchEditorLimitsWithoutClamping()
        {
            var layout = CourseLayout.Empty();
            foreach (var tile in new[]
            {
                new CourseTile { Kind = TileKind.Finish, Z = CourseLayout.MaxZ - 7 },
                CourseTile.At((TileKind)255, 0, 20),
                CourseTile.At(TileKind.Step, 0, 20, -3),
                CourseTile.At(TileKind.Plaza, 0, 20, CourseLayout.MaxHeight + 1),
                CourseTile.At(TileKind.Step, 0, 20, 1, -1),
                CourseTile.At(TileKind.Deck, 0, 20, 0, 4),
                CourseTile.At(TileKind.Step, int.MinValue, 20),
                CourseTile.At(TileKind.Step, CourseLayout.MinX + 1, 20),
                CourseTile.At(TileKind.Deck, CourseLayout.MaxX - 2, 20),
                CourseTile.At(TileKind.Deck, 0, CourseLayout.MaxZ - 3)
            })
            {
                Assert.That(layout.CanPut(tile, out _), Is.False);
                layout.Tiles.Add(tile);
                Assert.That(layout.Validate(out _), Is.False);
                layout.Tiles.RemoveAt(2);
            }
            foreach (var name in new[] { null, " ", "<size=9999>", "코스\n명", new string('x', 21) })
            {
                layout.Name = name;
                Assert.That(layout.Validate(out _), Is.False);
            }
            Assert.That(new CourseLayout().Validate(out _), Is.True);
            layout.Name = "안녕! WPTT_1";
            layout.IsCustom = false;
            Assert.That(layout.Validate(out _), Is.False);
        }

        [Test]
        public void FullCourseAcceptsMovingGateButRefusesAdditionalTile()
        {
            var layout = CourseLayout.Empty();
            for (int i = 0; i < CourseLayout.MaxTiles - 2; i++)
                Assert.That(layout.Put(CourseTile.At(TileKind.Step, -20 + 4 * (i % 9), 10 + 4 * (i / 9)), out _), Is.True);
            Assert.That(layout.Put(CourseTile.At(TileKind.Step, 0, 100), out _), Is.False);
            Assert.That(layout.Put(CourseTile.At(TileKind.Finish, 6, 111), out _), Is.True);
            Assert.That(layout.Validate(out _), Is.True);
            layout.Tiles.Add(CourseTile.At(TileKind.Step, 0, 100));
            Assert.That(layout.Validate(out _), Is.False);
        }
    }
}
