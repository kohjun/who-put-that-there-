using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class ThemeMeshTests
    {
        [Test]
        public void DistrictDecksHaveDistinctRoofsAndBodiesAndFitTheCollisionEnvelope()
        {
            var surfaces = new List<Vector3[]>();
            var sides = new List<Vector3[]>();
            var tile = CourseTile.At(TileKind.Deck, 0, 0).Sized(6, 8);
            for (int i = 1; i <= OfficialCourses.Count; i++)
            {
                var shape = new CourseTileMesh().Make(tile, (CourseTheme)i);
                try
                {
                    var roof = shape.vertices.Where(v => v.y > 0).ToArray();
                    var body = shape.vertices.Where(v => v.y < -.2f).ToArray();
                    Assert.That(roof.Length, Is.Positive);
                    Assert.That(body.Length, Is.Positive);
                    Assert.That(surfaces.Any(previous => previous.SequenceEqual(roof)), Is.False);
                    Assert.That(sides.Any(previous => previous.SequenceEqual(body)), Is.False);
                    surfaces.Add(roof);
                    sides.Add(body);
                    Assert.That(shape.bounds.size.x, Is.EqualTo(6).Within(.001f));
                    Assert.That(shape.bounds.size.z, Is.EqualTo(8).Within(.001f));
                    Assert.That(shape.bounds.min.y, Is.GreaterThanOrEqualTo(-tile.Underhang));
                    Assert.That(shape.bounds.max.y, Is.LessThan(.05f));
                }
                finally { Object.Destroy(shape); }
            }
        }

        [TestCase(CourseTheme.Candy)]
        [TestCase(CourseTheme.Clockwork)]
        [TestCase(CourseTheme.Bubble)]
        [TestCase(CourseTheme.Midnight)]
        [TestCase(CourseTheme.Express)]
        [TestCase(CourseTheme.Scrap)]
        public void ResizedSlopesAndNarrowTilesStayInsideTheirLayer(CourseTheme theme)
        {
            foreach (var kind in new[] { TileKind.Ramp, TileKind.Stairs, TileKind.Truss, TileKind.Step })
            foreach (int width in new[] { 2, 16 })
            {
                var tile = CourseTile.At(kind, 0, 0).Sized(width, width == 2 ? 16 : 6);
                var shape = new CourseTileMesh().Make(tile, theme);
                try
                {
                    Assert.That(shape.subMeshCount, Is.EqualTo(4));
                    Assert.That(shape.vertexCount, Is.LessThan(8000));
                    var points = shape.vertices;
                    foreach (var p in points)
                    {
                        float y = p.y - tile.SurfaceHeight(p.x, p.z);
                        if (!(Mathf.Abs(p.x) < width / 2f + .001f && Mathf.Abs(p.z) < tile.Length / 2f + .001f &&
                            y <= (kind == TileKind.Stairs ? .115f : .05f) && y >= -tile.Underhang - .001f))
                            Assert.Fail($"{theme} {kind} {width}m at {p} exceeds the tile");
                    }
                    var indices = shape.triangles;
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        var a = points[indices[i]];
                        var b = points[indices[i + 1]];
                        var c = points[indices[i + 2]];
                        if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-12f)
                            Assert.Fail($"{theme} {kind} degenerate triangle {i / 3}");
                    }
                }
                finally { Object.Destroy(shape); }
            }
        }

        [Test]
        public void LaunchGridKeepsOneSmallLayerAtEveryPlayerSlot()
        {
            for (int i = 0; i <= OfficialCourses.Count; ++i)
            {
                var mesh = new CourseTileMesh().Make(CourseTile.At(TileKind.Start, 0, 0), (CourseTheme)i);
                try
                {
                    var vertices = mesh.vertices;
                    var marked = new HashSet<int>();
                    for (int part = 0; part < mesh.subMeshCount; ++part)
                    foreach (int index in mesh.GetTriangles(part))
                    {
                        var p = vertices[index];
                        if (p.y <= .001f || Mathf.Abs(p.x) > 3.85f || p.z > -.21f || p.z < -5.5f) continue;
                        int x = Mathf.RoundToInt((p.x + 3) / 2);
                        int z = Mathf.RoundToInt((-p.z - .53f) / 1.55f);
                        Assert.AreEqual(3, part, ((CourseTheme)i).ToString());
                        Assert.That(Mathf.Abs(p.x - 2 * x + 3), Is.LessThan(.45f));
                        Assert.That(Mathf.Abs(p.z + .53f + 1.55f * z), Is.LessThan(.25f));
                        Assert.That(p.y, Is.EqualTo(.018f).Within(.0001f));
                        marked.Add(x + 4 * z);
                    }
                    Assert.AreEqual(RoomSession.Capacity, marked.Count, ((CourseTheme)i).ToString());
                }
                finally { Object.Destroy(mesh); }
            }
        }

        [Test]
        public void LaunchAndFinishShareTheirCourseSymbolAndKeepTheViewOpen()
        {
            var badges = new List<Vector3[]>();
            for (int i = 0; i < OfficialCourses.Count + ChallengeCourses.Count + KineticCourses.Count; i++)
            {
                int j = i - OfficialCourses.Count;
                var map = j < 0 ? OfficialCourses.Create((CourseTheme)(i + 1)) :
                    j < ChallengeCourses.Count ? ChallengeCourses.Create(j) : KineticCourses.Create(j - ChallengeCourses.Count);
                var profile = CourseTerrain.ProfileFor(map);
                map.Name = "My copy";
                Assert.That(CourseTerrain.ProfileFor(map), Is.EqualTo(profile));
                var launch = new CourseTileMesh().Make(CourseTile.At(TileKind.Start, 0, 0), map.Theme, profile);
                var goal = new CourseTileMesh().Make(CourseTile.At(TileKind.Finish, 0, 0), map.Theme, profile);
                try
                {
                    foreach (var mesh in new[] { launch, goal })
                    {
                        Assert.That(mesh.vertexCount, Is.LessThan(8000));
                        Assert.That(mesh.subMeshCount, Is.EqualTo(4));
                        Assert.That(mesh.bounds.min.y, Is.GreaterThanOrEqualTo(-1.001f));
                        Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                        Assert.That(mesh.tangents.Length, Is.EqualTo(mesh.vertexCount));
                        Assert.That(mesh.triangles.Distinct().Count(), Is.EqualTo(mesh.vertexCount));
                    }
                    Assert.That(launch.bounds.max.y, Is.LessThan(.05f));
                    Assert.That(goal.bounds.max.y, Is.LessThan(7f));
                    Assert.IsFalse(goal.vertices.Any(p => Mathf.Abs(p.x) < 7.5f && p.y > .05f && p.y < 4.5f));
                    // 표장 맨 앞의 도안만 비교해 팔레트나 좌우 지지대만 바뀌면 실패하게 한다.
                    var icon = goal.vertices.Where(p => p.z < -.72f && p.y > 4.5f && Mathf.Abs(p.x) < 1).ToArray();
                    Assert.That(icon.Length, Is.GreaterThan(10));
                    Assert.IsFalse(badges.Any(previous => previous.SequenceEqual(icon)), $"{map.Theme} {profile}");
                    badges.Add(icon);
                }
                finally
                {
                    Object.Destroy(launch);
                    Object.Destroy(goal);
                }
            }
        }

        [Test]
        public void ShuttleRailKeepsTheWheelContactAndClearance()
        {
            var train = CourseTile.At(TileKind.Train, 0, 0);
            var mesh = new CourseTileMesh().Make(train, CourseTheme.Express);
            try
            {
                Assert.AreEqual(4, mesh.subMeshCount);
                Assert.Less(mesh.vertexCount, 8000);
                Assert.AreEqual(-7f, mesh.bounds.max.y, .001f);
                Assert.That(mesh.bounds.min.y, Is.GreaterThanOrEqualTo(-train.Underhang));
                Assert.That(mesh.bounds.size.x, Is.LessThanOrEqualTo(train.Breadth));
                Assert.That(mesh.bounds.size.z, Is.EqualTo(train.Length).Within(.001f));
            }
            finally { Object.Destroy(mesh); }
        }

        [Test]
        public void ReskinningTheSameThemePreservesPaintAndCollisionAndRecoversCachedGeometry()
        {
            var root = new GameObject("CourseProfileFixture");
            var course = root.AddComponent<RaceCourse>();
            var original = new GameObject("Original");
            original.transform.SetParent(root.transform, false);
            course.Configure(original.transform, original.AddComponent<BoxCollider>());
            using var terrain = new CourseTerrain(course);
            try
            {
                var map = CourseLayout.Empty();
                map.Theme = CourseTheme.Clockwork;
                var tile = CourseTile.At(TileKind.Deck, 0, 24, tint: 5);
                map.Tiles.Add(tile);
                terrain.Apply(map);
                var part = root.transform.Find("CourseWorkshop").Cast<Transform>()
                    .Single(t => t.name == "Tile" && t.localPosition.z == tile.Z);
                var floor = part.GetComponentInChildren<BoxCollider>();
                var renderer = part.GetComponent<MeshRenderer>();
                var filter = part.GetComponent<MeshFilter>();
                var firstMesh = filter.sharedMesh;
                var firstInk = renderer.sharedMaterials;
                var size = floor.size;
                var goal = map.Tiles[1];
                map.Tiles[1] = CourseTile.At(TileKind.Finish, goal.X, goal.Z, 96);
                terrain.Apply(map);
                Assert.AreEqual(CourseProfile.Ascent, CourseTerrain.ProfileFor(map));
                Assert.AreNotSame(firstMesh, filter.sharedMesh);
                Assert.AreNotSame(firstInk[1], renderer.sharedMaterials[1]);
                Assert.AreEqual(firstInk[0].GetColor("_BaseColor"), renderer.sharedMaterials[0].GetColor("_BaseColor"));
                Assert.AreSame(floor, part.GetComponentInChildren<BoxCollider>());
                Assert.AreEqual(size, floor.size);
                terrain.Preview(tile, false);
                Assert.AreSame(filter.sharedMesh, root.transform.Find("CourseWorkshop/Preview").GetComponent<MeshFilter>().sharedMesh);
                map.Tiles[1] = goal;
                terrain.Apply(map);
                Assert.AreSame(firstMesh, filter.sharedMesh);
                Assert.AreSame(firstInk[0], renderer.sharedMaterial);
            }
            finally
            {
                terrain.Restore();
                root.SetActive(false);
                Object.Destroy(root);
            }
        }

        [Test]
        public void SwitchingOnlyThemeReplacesPreviewAndPaintButPreservesTheSurface()
        {
            var root = new GameObject("DistrictFixture");
            root.transform.position = Vector3.right * 520;
            var course = root.AddComponent<RaceCourse>();
            var original = new GameObject("Original");
            original.transform.SetParent(root.transform, false);
            course.Configure(original.transform, original.AddComponent<BoxCollider>());
            using var terrain = new CourseTerrain(course);
            try
            {
                var data = CourseLayout.Empty();
                var deck = CourseTile.At(TileKind.Deck, 0, 20, 2, 1).Sized(4, 8);
                data.Tiles.Add(deck);
                var ray = new Ray(root.transform.TransformPoint(0, 7, 20), Vector3.down);
                var seen = new HashSet<Mesh>();
                var colors = new HashSet<Material>();
                for (int i = 0; i <= OfficialCourses.Count; i++)
                {
                    data.Theme = (CourseTheme)i;
                    terrain.Apply(data);
                    terrain.Preview(deck, true);
                    var preview = root.transform.Find("CourseWorkshop/Preview");
                    Assert.That(preview.GetComponentsInChildren<Collider>(), Is.Empty);
                    Assert.That(terrain.Pick(ray, true), Is.EqualTo(2));
                    Assert.That(Physics.Raycast(ray, out var hit, 9, 1, QueryTriggerInteraction.Ignore), Is.True);
                    Assert.That(hit.point.y, Is.EqualTo(2).Within(.001f));
                    var filter = hit.collider.GetComponentInParent<MeshFilter>();
                    var mesh = filter.sharedMesh;
                    Assert.That(seen.Add(mesh), Is.True);
                    Assert.That(colors.Add(filter.GetComponent<MeshRenderer>().sharedMaterial), Is.True);
                    Assert.That(preview.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(mesh));
                    terrain.Apply(data);
                    Assert.That(filter.sharedMesh, Is.SameAs(mesh));
                    Assert.That(preview.gameObject.activeSelf, Is.False);
                }
            }
            finally
            {
                terrain.Restore();
                root.SetActive(false);
                Object.Destroy(root);
            }
        }
    }
}
