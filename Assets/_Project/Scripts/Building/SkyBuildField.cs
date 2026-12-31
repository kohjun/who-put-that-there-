using UnityEngine;

namespace WhoPutThatThere
{
    public static class SkyBuildField
    {
        public static BuildField Read(RaceCourse course)
        {
            var field = new BuildField();
            foreach (var floor in course.GetComponentsInChildren<BoxCollider>())
            {
                if (floor.isTrigger || !floor.enabled) continue;
                Bounds b = floor.bounds;
                field.AddDeck(b.min.x, b.max.x, b.min.z, b.max.z, b.max.y);
            }
            course.Ribbons?.Register(field);
            return field;
        }
    }
}
