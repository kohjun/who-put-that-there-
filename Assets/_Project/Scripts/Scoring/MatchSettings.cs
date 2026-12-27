using UnityEngine;

namespace WhoPutThatThere
{
    // 점수 규칙은 방장만 해석하며 참가자는 정산 결과를 수신한다.
    public sealed class MatchSettings : ScriptableObject
    {
        public ScoreRules Scores = new ScoreRules();
    }
}
