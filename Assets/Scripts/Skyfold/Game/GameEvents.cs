using System;
using UnityEngine;

namespace Skyfold
{
    /// <summary>게임 이벤트 → SkyfoldAudio(및 이후 연출) 구독용 버스. 이벤트맵: Docs/Skyfold/SOUND/이벤트맵.md</summary>
    public enum SkyEvent
    {
        PinchStart, TargetHover, LockOn, LockOnStack, LockOnCancel, LockRejected,
        PathDragStart, PathDragEnd, FormJet, FormHover, DioramaManipulate,
        CardOpen, CardSelect, CardUse, CardUseFlare, CardUseDetour, CardUseSupport,
        ExecuteStart, VoiceRecognized, MissileLaunch, SwarmFlight, MissileFlyby, MissileHit,
        ExplosionSmall, ExplosionLarge, EnemyDown, BossDown, EnemyMissileWarn,
        JudgeSuccess, JudgeFail, RewardCard, TurnStart, UiClick, UiHover, UiBack,
        BattleStart, PlanPhase, ExecutePhase, BattleEnd,
        BgmSunset, BgmDay, BgmNight, AmbSunset, AmbDay, AmbNight
    }

    public static class GameEvents
    {
        public static event Action<SkyEvent, Vector3, int> Fired;
        public static void Emit(SkyEvent e, Vector3 pos = default, int arg = 0) => Fired?.Invoke(e, pos, arg);
    }
}
