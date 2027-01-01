using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere
{
    // 전시 받침과 시상대, 이동 구조물, 항구 조형물이 같은 도막을 쓴다.
    // 사용자가 교체한 셰이더와 무화면 실행은 원래 경로에 둔다.
    internal static class StageEnamel
    {
        internal static Shader Select(Shader source = null)
        {
            if (!source) source = Shader.Find("Universal Render Pipeline/Lit");
            if (!source || source.name != "Universal Render Pipeline/Lit" ||
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return source;
            var finish = Resources.Load<Shader>("Factory/StageEnamel");
            return finish && finish.isSupported ? finish : source;
        }
    }
}
