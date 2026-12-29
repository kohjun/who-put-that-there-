using UnityEngine;

namespace WhoPutThatThere.EditorTools
{
    public static class CharacterBuilder
    {
        public static void Build(Transform parent, PlayerMotor motor)
        {
            // 캡슐과 모델을 분리해 관절의 회전이나 장식이 충돌 판정을 바꾸지 않게 한다.
            var body = new GameObject("WindupRunner");
            body.layer = parent.gameObject.layer;
            body.transform.SetParent(parent, false);
            body.transform.localPosition = Vector3.up * .84f;
            var visual = body.AddComponent<RunnerVisual>();
            WindupRig.Install(visual, motor, ProjectSetup.Required<WindupSkin>(WindupBaker.Output));
            visual.PrepareSignal();
        }
    }
}
