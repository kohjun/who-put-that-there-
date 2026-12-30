#if UNITY_EDITOR
using System;
using System.IO;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseShelfTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void SlotNumbersStaySeparateFromNamesAndOnlyReadableMapsCanLoad(bool english)
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            bool before = UiLanguage.English;
            try
            {
                UiLanguage.English = english;
                var library = new CourseLibrary(root);
                var map = CourseLayout.Empty();
                map.Name = new string('가', CourseLayout.MaxNameLength);
                int last = CourseLibrary.Slots - 1;
                Assert.That(library.Save(last, map, false, out string reason), Is.True, reason);
                File.WriteAllText(Path.Combine(root, "Courses", "Course2.wptt"), "broken");
                var shelf = new CourseShelf(library);
                Assert.That(shelf.Labels[0], Is.EqualTo(english ? "Empty slot" : "빈 슬롯"));
                Assert.That(shelf.Labels[1], Is.EqualTo(english ? "Unreadable map" : "읽을 수 없는 맵"));
                Assert.That(shelf.Available[0] || shelf.Available[1], Is.False);
                shelf.Turn(-1);
                Assert.That(shelf.First + CourseShelf.PageSize, Is.EqualTo(CourseLibrary.Slots));
                Assert.That(shelf.Available[last], Is.True);
                Assert.That(shelf.Labels[last], Is.EqualTo(map.Name));
                Assert.That(shelf.Numbers[last], Is.EqualTo(CourseLibrary.Slots.ToString()));
                shelf.Turn(1);
                Assert.That(shelf.First, Is.Zero);
            }
            finally
            {
                UiLanguage.English = before;
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
#endif
