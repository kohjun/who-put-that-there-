using UnityEngine;

namespace WhoPutThatThere
{
    // Setup에서 원본 메시를 한 번만 읽어 공용 리소스로 저장한다.
    public sealed class WindupSkin : ScriptableObject
    {
        public const string Resource = "Windup023";
        public string[] joints;
        public Vector3[] pivots;
        public Mesh frame, suit, frameFar, suitFar, visor, mark, signal;
        public Mesh[] eyes, hats, patches;
        public Material paint, enamel, ink, honey, lamp;
        public string sourceHash;

        public bool Ready => joints?.Length == 15 && pivots?.Length == joints.Length &&
            frame && suit && frameFar && suitFar && visor && mark && signal &&
            paint && enamel && ink && honey && lamp && eyes?.Length == RoomOutfit.EyeCount &&
            hats?.Length == RoomOutfit.HeadCount && patches?.Length == RoomOutfit.SuitCount &&
            eyes[0] && eyes[1] && eyes[2] && hats[1] && hats[2] && hats[3] && patches[1] && patches[2];
    }
}
