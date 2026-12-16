using NUnit.Framework;
using UnityEngine;

namespace Skyfold.Tests
{
    /// <summary>TC-03 락온 한도: 한도 초과 핀치는 거부(예약 불변, LockRejected, stats.lockRejects).</summary>
    public class LockOnTests
    {
        Game g; Unit ally, A, B;
        [SetUp] public void Setup()
        {
            SkyfoldTestUtil.BackupSave(); g = SkyfoldTestUtil.NewGame(); g.StartOperation(SkyfoldTestUtil.Op("OP01"));
            ally = g.sim.allies[0]; A = SkyfoldTestUtil.FirstAlive(g.sim.enemies); B = g.sim.enemies.Find(e => e != A && e.Alive);
            Assert.NotNull(ally); Assert.NotNull(A); Assert.NotNull(B, "OP01에 적 2기 이상 필요");
            ally.ClearPlan(); ally.SetForm(Form.Jet);
        }
        [TearDown] public void Teardown() { SkyfoldTestUtil.Dispose(g); SkyfoldTestUtil.RestoreSave(); }

        [TestCase(Form.Jet)] [TestCase(Form.Hover)]
        public void FillToCap_ThenNextRejected(Form f)
        {
            ally.SetForm(f); int cap = ally.LockCap; Assert.GreaterOrEqual(cap, 1);
            for (int i = 0; i < cap; i++) Assert.IsTrue(g.TryLock(ally, A), $"{i + 1}번째");
            Assert.AreEqual(cap, ally.locks.Count);
            Assert.IsFalse(g.TryLock(ally, A), "한도+1 거부");
            Assert.AreEqual(cap, ally.locks.Count, "거부는 예약 수 불변");
            Assert.AreEqual(1, g.stats.lockRejects);
        }
        [Test] public void SameEnemyTwice_IsTwoShots()
        {
            Assert.IsTrue(g.TryLock(ally, A)); Assert.IsTrue(g.TryLock(ally, A));
            Assert.AreEqual(2, ally.locks.FindAll(x => x == A).Count); Assert.AreEqual(2, ally.locks.Count);
        }
        [Test] public void TwoEnemies_OneEach()
        {
            ally.SetForm(Form.Hover);
            Assert.IsTrue(g.TryLock(ally, A)); Assert.IsTrue(g.TryLock(ally, B));
            Assert.AreEqual(1, ally.locks.FindAll(x => x == A).Count); Assert.AreEqual(1, ally.locks.FindAll(x => x == B).Count);
        }
        [Test] public void RejectedLock_EmitsLockRejectedEvent()
        {
            int n = 0; System.Action<SkyEvent, Vector3, int> h = (e, p, v) => { if (e == SkyEvent.LockRejected) n++; };
            GameEvents.Fired += h;
            try
            {
                for (int i = 0; i < ally.LockCap; i++) g.TryLock(ally, A);
                Assert.AreEqual(0, n, "한도 내에서는 이벤트 없음");
                g.TryLock(ally, A);
            }
            finally { GameEvents.Fired -= h; }
            Assert.AreEqual(1, n); Assert.Greater(g.rejectFlash, 0f, "HUD 경고 플래시");
        }
        [Test] public void FormSwitch_HoverToJet_TrimsExcess_AndCapFollowsForm()
        {
            ally.SetForm(Form.Hover); int hc = ally.LockCap;
            for (int i = 0; i < hc; i++) g.TryLock(ally, A);
            ally.SetForm(Form.Jet);
            Assert.AreEqual(ally.LockCap, ally.locks.Count, "한도 감소 시 초과분은 뒤에서 제거(현재 규칙)");
            Assert.Less(ally.LockCap, hc);
        }
        [Test] public void Unlock_RemovesOne()
        {
            g.TryLock(ally, A); g.TryLock(ally, A); Assert.IsTrue(ally.RemoveLock(A)); Assert.AreEqual(1, ally.locks.Count);
            Assert.IsFalse(ally.RemoveLock(B));
        }
        [Test] public void ClearPlan_ZeroesLocks() { g.TryLock(ally, A); ally.ClearPlan(); Assert.AreEqual(0, ally.locks.Count); }
        [Test] public void CapsAreIndependentPerAlly()
        {
            if (g.sim.allies.Count < 2) Assert.Inconclusive("OP01 아군 1기");
            var a2 = g.sim.allies[1]; a2.ClearPlan();
            for (int i = 0; i < ally.LockCap; i++) g.TryLock(ally, A);
            Assert.IsTrue(g.TryLock(a2, A), "다른 기체는 영향 없음");
        }
        [Test] public void DeadTarget_PrunedAtExecuteStart()
        {   // TC-03(e) 고아 예약 없음: 실행 시작 시 죽은 표적 예약 제거
            g.TryLock(ally, A); g.TryLock(ally, B); A.TakeDamage(999f);
            g.sim.BeginExecute(5f);
            Assert.AreEqual(0, ally.locks.FindAll(x => x == A).Count); Assert.AreEqual(1, ally.locks.Count);
        }
    }
}
