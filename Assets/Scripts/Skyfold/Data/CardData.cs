using UnityEngine;

namespace Skyfold
{
    public enum CardEffect { Flare, Detour, Support, Overcharge, Jam, WeakAim, Repair, Boost }
    public enum CardTarget { None, Ally, Enemy }

    /// <summary>카드.csv 한 행 = SO 1개. 효과 구현은 Game.UseCard. 상태가 '신규'(가안)인 카드는 todo=true.</summary>
    [CreateAssetMenu(menuName = "Skyfold/Card", fileName = "Card")]
    public class CardData : ScriptableObject
    {
        public string id = "C00", displayName = "Card";
        public CardEffect effect; public CardTarget target;
        public float value = 1f;           // 플레어 N발 / 한도+N / 회복 비율 / 이동 증가 비율 / 약점 배율 ...
        public int usesPerOperation = 1;   // 0=무제한
        public int usesPerTurn;            // 0=무제한
        [TextArea] public string description;
        public bool todo;                  // 효과 가안(신규 카드) — 기획 확정 시 수치 교체
    }
}
