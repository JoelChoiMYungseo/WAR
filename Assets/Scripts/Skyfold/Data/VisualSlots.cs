using UnityEngine;

namespace Skyfold
{
    /// <summary>비주얼 프리팹 슬롯. 비어 있으면 Vis 프리미티브 자리표시를 쓴다. GRAPHIC 프리팹은 임포터가 이름으로 자동 연결.</summary>
    public class VisualSlots : ScriptableObject
    {
        public GameObject allyJet, allyHover, enemyDrone, enemyFighter, enemyTurret, enemyFrigate, enemyJammer, bossBattery, bossCore;
        public GameObject carrier, diorama, missile;

        public GameObject For(Team t, EnemyKind k, Form f)
        {
            if (t == Team.Ally) return f == Form.Hover ? (allyHover != null ? allyHover : allyJet) : allyJet;
            return k switch
            {
                EnemyKind.Drone => enemyDrone, EnemyKind.Fighter => enemyFighter, EnemyKind.Turret => enemyTurret,
                EnemyKind.Frigate => enemyFrigate, EnemyKind.Jammer => enemyJammer, EnemyKind.BossBattery => bossBattery, _ => bossCore
            };
        }
    }
}
