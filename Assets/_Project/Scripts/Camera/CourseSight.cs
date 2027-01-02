using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere
{
    // 비충돌 장식만 다룬다. 난간, 벽, 함정은 시야를 가려도 지우지 않고 기존 카메라 충돌을 따른다.
    internal sealed class CourseSight
    {
        private readonly List<Renderer> hidden = new(4);
        private Camera lens;
        private CourseTerrain terrain;
        private Transform target;

        internal void Track(Camera camera, CourseTerrain course, Transform runner)
        {
            if (!camera || !runner || course == null || course.Decorations.Count == 0)
            {
                Stop();
                return;
            }
            if (terrain == null)
            {
                RenderPipelineManager.beginCameraRendering += Begin;
                RenderPipelineManager.endCameraRendering += End;
            }
            lens = camera;
            terrain = course;
            target = runner;
        }

        private void Begin(ScriptableRenderContext context, Camera camera)
        {
            if (camera != lens || !target) return;
            Cover(terrain.Decorations, camera.transform.position, target.position);
        }

        private void End(ScriptableRenderContext context, Camera camera)
        {
            if (camera == lens) Restore();
        }

        internal void Cover(List<Renderer> props, Vector3 eye, Vector3 feet)
        {
            // 주자 가슴을 향하는 선분을 머리와 몸통 반폭만큼 확장한다. 시선 뒤의 물체는 그대로 남긴다.
            Vector3 offset = feet + Vector3.up * 1.03f - eye;
            float length = offset.magnitude;
            if (length < .01f) return;
            var ray = new Ray(eye, offset / length);
            foreach (var prop in props)
            {
                if (!prop || prop.forceRenderingOff || !prop.enabled || !prop.gameObject.activeInHierarchy) continue;
                Bounds box = prop.bounds;
                box.Expand(new Vector3(.72f, 1.12f, .72f));
                if (!box.IntersectRay(ray, out float hit) || hit > length) continue;
                prop.forceRenderingOff = true;
                hidden.Add(prop);
            }
        }

        internal void Restore()
        {
            foreach (var prop in hidden) if (prop) prop.forceRenderingOff = false;
            hidden.Clear();
        }

        internal void Stop()
        {
            if (terrain == null) return;
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            Restore();
            terrain = null;
            lens = null;
            target = null;
        }
    }
}
