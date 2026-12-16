using NUnit.Framework;

namespace Skyfold.Tests
{
    /// <summary>TC-07 턴 상태 전이(순수 TurnManager) + Game 레벨 흐름.</summary>
    public class TurnStateTests
    {
        TurnManager t;
        [SetUp] public void Setup() { t = new TurnManager(); t.Begin(5, 5f); }

        [Test] public void Begin_StartsInPlan_Turn1() { Assert.AreEqual(Phase.Plan, t.Phase); Assert.AreEqual(1, t.Turn); }

        [Test] public void NormalCycle_Plan_Execute_Resolve_Reward_Plan()
        {
            Assert.IsTrue(t.RequestExecute()); Assert.AreEqual(Phase.Execute, t.Phase);
            t.Tick(5f); Assert.AreEqual(Phase.Resolve, t.Phase);
            t.Resolve(Outcome.Continue); Assert.AreEqual(Phase.Reward, t.Phase);
            t.NextTurn(); Assert.AreEqual(Phase.Plan, t.Phase); Assert.AreEqual(2, t.Turn);
        }
        [Test] public void DuplicateExecute_OnlyOnce()
        {
            int n = 0; t.ExecuteStarted += () => n++;
            Assert.IsTrue(t.RequestExecute()); Assert.IsFalse(t.RequestExecute()); Assert.AreEqual(1, n);
        }
        [Test] public void Plan_NoAutoTransition_WithTime() { t.Tick(9999f); Assert.AreEqual(Phase.Plan, t.Phase); }
        [Test] public void Execute_FiresFinishedOnce_AndClampsAtDuration()
        {
            int n = 0; t.ExecuteFinished += () => n++; t.RequestExecute(); t.Tick(2f); Assert.AreEqual(Phase.Execute, t.Phase);
            t.Tick(10f); t.Tick(10f); Assert.AreEqual(1, n); Assert.AreEqual(Phase.Resolve, t.Phase);
        }
        [Test] public void ForbiddenTransitions_AreRejected()
        {
            // Plan 에서: Resolve/NextTurn 무시
            t.Resolve(Outcome.Victory); Assert.AreEqual(Phase.Plan, t.Phase);
            t.NextTurn(); Assert.AreEqual(Phase.Plan, t.Phase); Assert.AreEqual(1, t.Turn);
            // Execute 중: 재출격/NextTurn/Resolve 무시
            t.RequestExecute();
            Assert.IsFalse(t.RequestExecute()); t.NextTurn(); t.Resolve(Outcome.Victory); Assert.AreEqual(Phase.Execute, t.Phase);
            // Resolve 중: 출격/NextTurn 무시
            t.Tick(5f); Assert.AreEqual(Phase.Resolve, t.Phase);
            Assert.IsFalse(t.RequestExecute()); t.NextTurn(); Assert.AreEqual(Phase.Resolve, t.Phase);
        }
        [Test] public void Victory_And_Defeat_Branches()
        {
            t.RequestExecute(); t.Tick(5f); t.Resolve(Outcome.Victory); Assert.AreEqual(Phase.Victory, t.Phase);
            Assert.IsFalse(t.RequestExecute(), "종료 후 출격 불가"); t.NextTurn(); Assert.AreEqual(Phase.Victory, t.Phase);
            t.Begin(5, 5f); t.RequestExecute(); t.Tick(5f); t.Resolve(Outcome.Defeat); Assert.AreEqual(Phase.Defeat, t.Phase);
        }
        [Test] public void TurnLimit_ForcesDefeat_ButZeroIsUnlimited()
        {
            t.Begin(2, 1f);
            t.RequestExecute(); t.Tick(1f); t.Resolve(Outcome.Continue); Assert.AreEqual(Phase.Reward, t.Phase); t.NextTurn();
            t.RequestExecute(); t.Tick(1f); t.Resolve(Outcome.Continue); Assert.AreEqual(Phase.Defeat, t.Phase, "마지막 턴 미달성=패배");
            t.Begin(0, 1f);
            for (int i = 0; i < 20; i++) { t.RequestExecute(); t.Tick(1f); t.Resolve(Outcome.Continue); Assert.AreEqual(Phase.Reward, t.Phase); t.NextTurn(); }
        }

        // ---------------- Game 레벨 ----------------
        Game g;
        void GameUp(string op) { SkyfoldTestUtil.BackupSave(); g = SkyfoldTestUtil.NewGame(); g.StartOperation(SkyfoldTestUtil.Op(op)); }
        [TearDown] public void Down() { if (g != null) { SkyfoldTestUtil.Dispose(g); g = null; SkyfoldTestUtil.RestoreSave(); } }

        [Test] public void Game_StartOperation_EntersBattlePlan() { GameUp("OP01"); Assert.AreEqual(Flow.Battle, g.flow); Assert.AreEqual(Phase.Plan, g.turn.Phase); Assert.IsTrue(g.PlanVisible); }

        [Test] public void Game_ExecuteDuringExecute_Ignored_AndPlanCommandsRejected()
        {
            GameUp("OP01"); var a = g.sim.allies[0]; a.ClearPlan();
            g.RequestExecute(); Assert.AreEqual(Phase.Execute, g.turn.Phase);
            int before = a.locks.Count;
            // 실행 중 입력 명령은 Handle에서 무시된다(InputLayer.Command 경유)
            var tgt = SkyfoldTestUtil.FirstAlive(g.sim.enemies);
            var h = typeof(Game).GetMethod("Handle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            h.Invoke(g, new object[] { new GameCommand(CommandType.LockOn, a, tgt) });
            Assert.AreEqual(before, a.locks.Count, "실행 중 락온 무시");
            h.Invoke(g, new object[] { new GameCommand(CommandType.SetPath, a, null, a.transform.position + UnityEngine.Vector3.right * .1f) });
            Assert.IsFalse(a.hasPath, "실행 중 경로 변경 불가");
        }

        [Test] public void Game_FullTurn_ContinuesToNextPlan_AndClearsPlans()
        {
            GameUp("OP03"); var a = g.sim.allies[0]; var tgt = SkyfoldTestUtil.FirstAlive(g.sim.enemies);
            g.TryLock(a, tgt); g.RequestExecute();
            g.turn.Tick(100f);   // 실행 종료 → 판정 → (미달 시) 보상 → 계획
            if (g.flow == Flow.Battle) { Assert.AreEqual(Phase.Plan, g.turn.Phase); Assert.AreEqual(2, g.turn.Turn); foreach (var u in g.sim.allies) Assert.AreEqual(0, u.locks.Count, "계획 복귀 시 예약 초기화"); }
            else Assert.AreEqual(Flow.Result, g.flow);
        }
    }
}
