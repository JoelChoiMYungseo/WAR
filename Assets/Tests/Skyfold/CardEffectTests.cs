using NUnit.Framework;
using UnityEngine;

namespace Skyfold.Tests
{
    /// <summary>카드 8종 기본 동작(Game.ApplyCard 직접 호출, 계획 단계). 대상 오류/횟수 소진/비계획 단계 거부도 확인.</summary>
    public class CardEffectTests
    {
        Game g; Unit ally, foe;
        [SetUp] public void Setup()
        {
            SkyfoldTestUtil.BackupSave(); g = SkyfoldTestUtil.NewGame(); g.StartOperation(SkyfoldTestUtil.Op("OP01"));
            ally = g.sim.allies[0]; ally.ClearPlan(); foe = SkyfoldTestUtil.FirstAlive(g.sim.enemies);
        }
        [TearDown] public void Teardown() { SkyfoldTestUtil.Dispose(g); SkyfoldTestUtil.RestoreSave(); }

        CardState Card(string id) { var c = SkyfoldTestUtil.Catalog.FindCard(id); Assert.NotNull(c, id); return new CardState { data = c, usesLeft = c.usesPerOperation }; }

        [Test] public void C01_Flare_AddsFlares_ConsumesUse()
        {
            var c = Card("C01"); Assert.IsTrue(g.ApplyCard(c, ally, null)); Assert.AreEqual(Mathf.RoundToInt(c.data.value), ally.flares); Assert.AreEqual(0, c.usesLeft);
            Assert.IsFalse(g.ApplyCard(c, ally, null), "1회/작전 소진 후 거부"); Assert.AreEqual(Mathf.RoundToInt(c.data.value), ally.flares);
        }
        [Test] public void C02_Detour_AddsWaypoint() { int b = ally.MaxWaypoints; Assert.IsTrue(g.ApplyCard(Card("C02"), ally, null)); Assert.AreEqual(b + 1, ally.MaxWaypoints); }
        [Test] public void C03_Support_NeedsEnemy_AndIgnoresLockCap()
        {
            Assert.IsFalse(g.ApplyCard(Card("C03"), null, null), "표적 없으면 거부");
            int cap = ally.LockCap; Assert.IsTrue(g.ApplyCard(Card("C03"), null, foe)); Assert.AreEqual(cap, ally.LockCap, "한도 소모 없음");
        }
        [Test] public void C04_Overcharge_RaisesLockCap_ThisTurnOnly()
        {
            int b = ally.LockCap; Assert.IsTrue(g.ApplyCard(Card("C04"), ally, null)); Assert.AreEqual(b + 2, ally.LockCap);
            ally.ClearPlan(); Assert.AreEqual(b, ally.LockCap, "턴 종료 후 복귀");
        }
        [Test] public void C05_Jam_SetsJamTurns() { Assert.IsTrue(g.ApplyCard(Card("C05"), null, foe)); Assert.GreaterOrEqual(foe.jamTurns, 1); }
        [Test] public void C06_WeakAim_DoublesLargeOrWeak()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;   // SpawnEnemy → Vis.Prim Destroy 로그(CR-02)
            var big = g.sim.SpawnEnemy(new EnemySpawn { kind = EnemyKind.Frigate, position = Vector3.zero });
            float before = g.sim.DamageAgainst(big, 1f);
            Assert.IsTrue(g.ApplyCard(Card("C06"), null, null)); Assert.AreEqual(before * 2f, g.sim.DamageAgainst(big, 1f), 1e-4f);
            Assert.AreEqual(1f, g.sim.DamageAgainst(foe, 1f), 1e-4f, "소형 표적은 배율 없음(OP01 적=소형 가정)");
        }
        [Test] public void C07_Repair_HealsHalf_RejectsWhenFull()
        {
            Assert.IsFalse(g.ApplyCard(Card("C07"), ally, null), "체력 가득이면 거부");
            ally.hp = 1f; Assert.IsTrue(g.ApplyCard(Card("C07"), ally, null)); Assert.Greater(ally.hp, 1f); Assert.LessOrEqual(ally.hp, ally.maxHp);
        }
        [Test] public void C08_Boost_OnlyInJet()
        {
            ally.SetForm(Form.Hover); Assert.IsFalse(g.ApplyCard(Card("C08"), ally, null), "호버에서 거부");
            ally.SetForm(Form.Jet); float r = ally.Range; Assert.IsTrue(g.ApplyCard(Card("C08"), ally, null)); Assert.Greater(ally.Range, r);
        }
        [Test] public void Card_RejectedOutsidePlanPhase()
        {
            g.RequestExecute(); Assert.IsFalse(g.ApplyCard(Card("C01"), ally, null));
        }
        [Test] public void Card_DeadAllyRejected() { ally.TakeDamage(999f); Assert.IsFalse(g.ApplyCard(Card("C01"), ally, null)); }
    }
}
