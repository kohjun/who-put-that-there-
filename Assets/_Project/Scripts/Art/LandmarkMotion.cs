using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere
{
    internal enum LandmarkJoint
    {
        Winder, Exhaust, Strawberry, Kernel, Tentacle, Bubble, Hand, Bell, Wing, Sand,
        Spoke, Cabin, Gaze, Feather, Pendulum, Fuselage, Propeller, Steam, Nut, Spark, Lava,
        Sway, Procession, Cuckoo, Boil
    }

    // 별도 렌더러나 물리 관절을 만들지 않는다. 생성 시 관절별 정점 범위를 기록하고,
    // 한 개의 메시 안에서 움직이는 부품만 원형으로부터 강체 회전/이동한다.
    internal sealed class LandmarkMotion
    {
        private readonly struct Link
        {
            internal readonly LandmarkJoint Joint;
            internal readonly int Start, End, Id;
            internal readonly Vector3 Pivot;

            internal Link(LandmarkJoint joint, int start, int end, Vector3 pivot, int id)
            {
                Joint = joint;
                Start = start;
                End = end;
                Pivot = pivot;
                Id = id;
            }
        }

        private readonly List<Link> links = new List<Link>();
        private Mesh mesh;
        private Vector3[] rest, restNormals, points, normals;
        private LandmarkSignal previous;
        private bool sampled;

        internal void Add(ToyMould model, int first, LandmarkJoint joint, Vector3 pivot = default, int id = 0) =>
            links.Add(new Link(joint, first, model.VertexCount, pivot, id));

        internal void Bind(Mesh target, bool flying = false)
        {
            mesh = target;
            mesh.MarkDynamic();
            rest = mesh.vertices;
            restNormals = mesh.normals;
            points = (Vector3[])rest.Clone();
            normals = (Vector3[])restNormals.Clone();
            // 가장 큰 궤적(프로펠러, 추, 불꽃)까지 포함한 경계를 배치와 컬링에 함께 사용한다.
            var bounds = mesh.bounds;
            bounds.Expand(flying ? new Vector3(4, 8, 5) : new Vector3(6, 14, 2));
            mesh.bounds = bounds;
        }

        internal void Pose(in LandmarkSignal signal, bool economy)
        {
            // 카운트다운 종료와 첫 스냅샷이 같은 숫자여도 새 자세를 적용한다.
            // 절약 모드의 10 Hz 제한은 로컬 연출에만 적용해 수신한 피격을 놓치지 않는다.
            if (sampled && previous.Networked == signal.Networked)
            {
                int elapsed = signal.Tick - previous.Tick;
                if (elapsed == 0 && previous.Cheer == signal.Cheer && previous.Impact == signal.Impact &&
                    previous.Lean == signal.Lean) return;
                if (economy && !signal.Networked && elapsed > 0 && elapsed < 3) return;
            }
            sampled = true;
            previous = signal;
            foreach (var link in links)
            {
                Sample(link, signal, out var rotation, out var offset);
                var origin = link.Pivot + offset - rotation * link.Pivot;
                for (int i = link.Start; i < link.End; ++i)
                {
                    points[i] = origin + rotation * rest[i];
                    normals[i] = rotation * restNormals[i];
                }
            }
            mesh.SetVertices(points, 0, points.Length, MeshUpdateFlags.DontRecalculateBounds);
            mesh.SetNormals(normals, 0, normals.Length, MeshUpdateFlags.DontRecalculateBounds);
        }

        private static Quaternion Turn(float angle) => Quaternion.AngleAxis(angle, Vector3.forward);

        private static void Sample(in Link link, in LandmarkSignal signal, out Quaternion rotation, out Vector3 offset)
        {
            float t = signal.Seconds, cheer = signal.Cheer, hit = signal.Impact;
            int i = link.Id;
            rotation = Quaternion.identity;
            offset = Vector3.zero;
            switch (link.Joint)
            {
                case LandmarkJoint.Sway:
                    // 매단 짐은 줄이 고정된 곳을 중심으로 흔들린다.
                    rotation = Turn((10 + 13 * cheer) * Mathf.Sin(t * 2.1f + .75f * i));
                    break;
                case LandmarkJoint.Procession:
                    rotation = Quaternion.AngleAxis(t * 48 + 13 * signal.Lean, Vector3.up);
                    break;
                case LandmarkJoint.Cuckoo:
                    offset.z = .31f * Mathf.Sin(t * 4.1f) + .83f * cheer;
                    break;
                case LandmarkJoint.Boil:
                    offset.y = (.86f + .93f * cheer) * (1 + Mathf.Sin(t * 4 + i * 1.91f));
                    break;
                case LandmarkJoint.Winder:
                    rotation = Quaternion.AngleAxis(32 * Mathf.Sin(t * 1.9f) + 71 * cheer, Vector3.up);
                    break;
                case LandmarkJoint.Exhaust:
                    offset.y = .55f * Mathf.Sin(t * 4 + i * 1.5f) + 3 * cheer;
                    offset.x = i * (.37f * Mathf.Cos(t * 4) + hit);
                    break;
                case LandmarkJoint.Strawberry:
                    rotation = Turn(9 * Mathf.Sin(t * 2.1f) + signal.Lean * 15);
                    offset.y = .4f * Mathf.Sin(t * 4.2f) + 3.7f * cheer;
                    break;
                case LandmarkJoint.Kernel:
                    float hop = Mathf.Repeat(t * .69f + i * .32f, 1);
                    offset.y = -1 + (3.2f + 3.7f * cheer) * (4 * hop * (1 - hop));
                    rotation = Turn(360 * hop);
                    break;
                case LandmarkJoint.Tentacle:
                    int side = i > 0 ? 1 : -1;
                    rotation = Turn(side * (6 * Mathf.Sin(t * 3.1f - Mathf.Abs(i) * .84f) + 14 * cheer));
                    break;
                case LandmarkJoint.Bubble:
                    offset = new Vector3(Mathf.Cos(t * 1.6f + i), Mathf.Sin(t * 1.2f + i) + 4 * cheer, 0);
                    break;
                case LandmarkJoint.Hand:
                    rotation = Turn(-t * i);
                    break;
                case LandmarkJoint.Bell:
                    rotation = Turn(i * ((4 + 16 * cheer) * Mathf.Sin(t * 14) + 8 * cheer));
                    break;
                case LandmarkJoint.Wing:
                    rotation = Turn(i * (9 * Mathf.Sin(t * 3) + 21 * cheer));
                    break;
                case LandmarkJoint.Sand:
                    offset.y = 3.7f - 7.4f * Mathf.Repeat(t * .82f, 1);
                    break;
                case LandmarkJoint.Spoke:
                case LandmarkJoint.Cabin:
                    // 10개 객실은 대관람차의 공전만 따르고 좌석은 중력 방향을 유지한다.
                    var roll = Turn(-t * 12);
                    if (link.Joint == LandmarkJoint.Spoke) rotation = roll;
                    else
                    {
                        offset = roll * link.Pivot - link.Pivot;
                        rotation = Turn((4 + 9 * cheer) * Mathf.Sin(t * 3 + i * .63f));
                    }
                    break;
                case LandmarkJoint.Gaze:
                    offset.x = .72f * signal.Lean + .28f * Mathf.Sin(t);
                    offset.y = .56f * cheer - hit;
                    break;
                case LandmarkJoint.Feather:
                    rotation = Turn(i * (8 * Mathf.Sin(t * 2.6f) + 25 * cheer));
                    break;
                case LandmarkJoint.Pendulum:
                    rotation = Turn((14 + 8 * cheer) * Mathf.Sin(t * 1.61f) + 4 * signal.Lean);
                    break;
                case LandmarkJoint.Fuselage:
                case LandmarkJoint.Propeller:
                    rotation = Turn(7 * Mathf.Sin(t * .94f) + 9 * signal.Lean +
                        (link.Joint == LandmarkJoint.Propeller ? t * 204 : 0));
                    offset.y = .74f * Mathf.Sin(t * 1.75f) + 2.5f * cheer;
                    break;
                case LandmarkJoint.Steam:
                    offset.x = -.72f * Mathf.Sin(t * 4.2f - i) - cheer * i;
                    offset.y = .58f * Mathf.Cos(t * 4.2f - i) + (i + 1) * 1.28f * cheer;
                    break;
                case LandmarkJoint.Nut:
                    rotation = Turn(t * i * 32);
                    offset.y = .42f * Mathf.Sin(t * 3 + i) + .95f * cheer;
                    offset.x = (.5f + .5f * cheer) * Mathf.Sin(t * 2 + i) * .38f;
                    break;
                case LandmarkJoint.Spark:
                    offset.x = i * (.53f * Mathf.Sin(t * 8) + 1.5f * cheer);
                    break;
                case LandmarkJoint.Lava:
                    offset.y = 1.42f * Mathf.Sin(t * 3 + i * 1.57f) + 4.1f * cheer;
                    break;
            }
        }
    }
}
