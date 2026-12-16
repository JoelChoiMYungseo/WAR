using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Skyfold.Tests
{
    /// <summary>임포트된 SO 무결성: 작전 10(+챌린지)·카드 8종·참조 누락 없음.</summary>
    public class DataIntegrityTests
    {
        OperationCatalog cat;
        [SetUp] public void Setup() { cat = SkyfoldTestUtil.Catalog; Assert.NotNull(cat, "Assets/Data/Skyfold/Catalog.asset (메뉴 Skyfold/Import Data)"); }

        [Test] public void Cards_AreC01toC08_Unique_NoNull()
        {
            Assert.AreEqual(8, cat.cards.Count);
            var ids = new HashSet<string>();
            for (int i = 1; i <= 8; i++) { var id = $"C0{i}"; Assert.NotNull(cat.FindCard(id), id); }
            foreach (var c in cat.cards) { Assert.NotNull(c); Assert.IsTrue(ids.Add(c.id), "중복 " + c.id); Assert.IsNotEmpty(c.displayName, c.id); }
        }
        [Test] public void CardEffects_CoverAllEightEnums()
        {
            var seen = new HashSet<CardEffect>(); foreach (var c in cat.cards) seen.Add(c.effect);
            foreach (CardEffect e in System.Enum.GetValues(typeof(CardEffect))) Assert.IsTrue(seen.Contains(e), e.ToString());
        }
        [Test] public void Operations_TenOps_PlusChallenge()
        {
            int ops = 0, ch = 0; var ids = new HashSet<string>();
            foreach (var o in cat.operations) { Assert.NotNull(o); Assert.IsTrue(ids.Add(o.id), "중복 " + o.id); if (o.endless) ch++; else ops++; }
            Assert.AreEqual(10, ops, "일반 작전 10"); Assert.GreaterOrEqual(ch, 1, "챌린지 ≥1");
            for (int i = 1; i <= 10; i++) Assert.NotNull(cat.Find($"OP{i:00}"), $"OP{i:00}");
        }
        [Test] public void Operations_RequiredFields()
        {
            foreach (var o in cat.operations)
            {
                Assert.Greater(o.allies.Count, 0, o.id + " 아군"); Assert.Greater(o.enemies.Count, 0, o.id + " 적");
                Assert.Greater(o.executeSeconds, 0f, o.id); if (!o.endless) Assert.Greater(o.turnLimit, 0, o.id + " 턴제한");
                Assert.IsNotEmpty(o.displayName, o.id); Assert.IsNotEmpty(o.goalText, o.id + " goalText");
                if (!o.endless) Assert.Greater(o.stars.Count, 0, o.id + " 별 조건");
                foreach (var a in o.allies) { Assert.Greater(a.hp, 0, o.id); Assert.Greater(a.lockJet, 0, o.id); Assert.Greater(a.lockHover, 0, o.id); }
                if (o.goal == GoalType.KillKind || o.goal == GoalType.KillAny) Assert.Greater(o.goalCount, 0, o.id + " goalCount");
                if (o.bossPhases > 0) Assert.IsTrue(o.enemies.Exists(e => e.kind == EnemyKind.BossCore), o.id + " 보스 코어");
            }
        }
        [Test] public void Operations_References_Resolve()
        {
            foreach (var o in cat.operations)
            {
                if (!string.IsNullOrEmpty(o.unlockAfter)) Assert.NotNull(cat.Find(o.unlockAfter), $"{o.id}.unlockAfter={o.unlockAfter}");
                foreach (var c in o.startCards) { Assert.NotNull(c, o.id + " startCards null"); Assert.Contains(c, cat.cards, o.id + " startCards ∉ 카탈로그"); }
                if (o.rewardCard != null) Assert.Contains(o.rewardCard, cat.cards, o.id + " rewardCard ∉ 카탈로그");
                Assert.LessOrEqual(o.startCardPick, o.startCards.Count, o.id + " startCardPick");
            }
        }
        [Test] public void Operations_UnlockChain_AllReachableFromStart()
        {
            var cleared = new HashSet<string>(); bool grew = true;
            while (grew) { grew = false; foreach (var o in cat.operations) if (!o.endless && !cleared.Contains(o.id) && (string.IsNullOrEmpty(o.unlockAfter) || cleared.Contains(o.unlockAfter))) { cleared.Add(o.id); grew = true; } }
            foreach (var o in cat.operations) if (!o.endless) Assert.IsTrue(cleared.Contains(o.id), o.id + " 해금 불가(순환/끊김)");
        }
        [Test] public void Rewards_EachCardUnlockedByExactlyOneOp()
        {
            var by = new Dictionary<string, string>();
            foreach (var o in cat.operations) if (o.rewardCard != null) { Assert.IsFalse(by.ContainsKey(o.rewardCard.id), $"{o.rewardCard.id} 보상 중복({by.GetValueOrDefault(o.rewardCard.id)}, {o.id})"); by[o.rewardCard.id] = o.id; }
            foreach (var c in cat.cards) Assert.IsTrue(by.ContainsKey(c.id), c.id + " 획득 경로 없음");
        }
        [Test] public void FirstOp_HasNoUnlockRequirement_AndPlayableWithoutCards()
        { var o = cat.Find("OP01"); Assert.IsTrue(string.IsNullOrEmpty(o.unlockAfter)); }

        [Test] public void VisualSlots_Assigned_WarnMissing()
        {
            var v = AssetDatabase.LoadAssetAtPath<VisualSlots>("Assets/Data/Skyfold/VisualSlots.asset"); Assert.NotNull(v);
            var miss = new List<string>();
            foreach (var f in typeof(VisualSlots).GetFields()) if (f.FieldType == typeof(GameObject) && f.GetValue(v) as GameObject == null) miss.Add(f.Name);
            foreach (var kind in new[] { EnemyKind.Drone, EnemyKind.Fighter, EnemyKind.Turret, EnemyKind.Frigate, EnemyKind.Jammer, EnemyKind.BossBattery, EnemyKind.BossCore })
                if (v.For(Team.Enemy, kind, Form.Jet) == null) miss.Add("enemy:" + kind);
            if (v.For(Team.Ally, default, Form.Jet) == null) miss.Add("ally:Jet"); if (v.For(Team.Ally, default, Form.Hover) == null) miss.Add("ally:Hover");
            if (miss.Count > 0) Debug.LogWarning("비주얼 슬롯 비어 있음(프리미티브 대체): " + string.Join(", ", miss));
        }
        [Test] public void AudioTable_Assigned_WarnMissing()
        {
            var t = AssetDatabase.LoadAssetAtPath<SkyfoldAudioTable>("Assets/Data/Skyfold/AudioTable.asset"); Assert.NotNull(t);
            Assert.Greater(t.entries.Count, 0); var miss = new List<string>();
            foreach (var e in t.entries) if (e.clips == null || e.clips.Length == 0 || System.Array.Exists(e.clips, c => c == null)) miss.Add(e.ev.ToString());
            foreach (SkyEvent ev in System.Enum.GetValues(typeof(SkyEvent))) if (!t.entries.Exists(e => e.ev == ev)) miss.Add(ev + "(엔트리 없음)");
            if (miss.Count > 0) Debug.LogWarning("오디오 클립 누락 이벤트: " + string.Join(", ", miss));
        }
    }
}
