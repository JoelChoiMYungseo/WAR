using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Skyfold.EditorTools
{
    /// <summary>메뉴 Skyfold/Import Data: 카드.csv·작전표.csv → CardData/OperationData SO, 오디오 테이블, 비주얼 슬롯 자동 연결.
    /// 기획 CSV가 원본. 재실행하면 같은 경로의 에셋을 덮어쓴다(GUID 유지).</summary>
    public static class SkyfoldDataImporter
    {
        const string CsvDir = "Docs/Skyfold/기획/";
        const string DataDir = "Assets/Data/Skyfold";
        const string AudioDir = "Assets/Audio/Skyfold";
        const string PrefabDir = "Assets/Art/Skyfold/Prefabs";

        [MenuItem("Skyfold/Import Data")]
        public static void Import()
        {
            Directory.CreateDirectory(DataDir + "/Cards"); Directory.CreateDirectory(DataDir + "/Operations");
            AssetDatabase.Refresh();
            var cat = LoadOrCreate<OperationCatalog>(DataDir + "/Catalog.asset");
            cat.cards.Clear(); cat.operations.Clear();
            ImportCards(cat); ImportOps(cat);
            EditorUtility.SetDirty(cat);
            BuildAudioTable(); LinkVisuals();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log($"[Skyfold] Import Data 완료: 카드 {cat.cards.Count} · 작전 {cat.operations.Count} → {DataDir}");
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        // ---------------- CSV ----------------
        static List<string[]> ReadCsv(string rel)
        {
            var rows = new List<string[]>(); var text = File.ReadAllText(CsvDir + rel).Replace("\r", "");
            var row = new List<string>(); var sb = new System.Text.StringBuilder(); bool q = false;
            foreach (char c in text + "\n")
            {
                if (q) { if (c == '"') q = false; else sb.Append(c); }
                else if (c == '"') q = true;
                else if (c == ',') { row.Add(sb.ToString()); sb.Clear(); }
                else if (c == '\n') { row.Add(sb.ToString()); sb.Clear(); if (row.Any(x => x.Length > 0)) rows.Add(row.ToArray()); row = new List<string>(); }
                else sb.Append(c);
            }
            return rows;
        }

        // ---------------- 카드 ----------------
        static void ImportCards(OperationCatalog cat)
        {
            // id → 효과/표적. 수치는 CSV '수치(가안)' 열에서 숫자 추출, 없으면 기본값.
            var meta = new Dictionary<string, (CardEffect e, CardTarget t, float v)>
            {
                ["C01"] = (CardEffect.Flare, CardTarget.Ally, 3), ["C02"] = (CardEffect.Detour, CardTarget.Ally, 1), ["C03"] = (CardEffect.Support, CardTarget.Enemy, 1),
                ["C04"] = (CardEffect.Overcharge, CardTarget.Ally, 2), ["C05"] = (CardEffect.Jam, CardTarget.Enemy, 1), ["C06"] = (CardEffect.WeakAim, CardTarget.None, 2),
                ["C07"] = (CardEffect.Repair, CardTarget.Ally, .5f), ["C08"] = (CardEffect.Boost, CardTarget.Ally, .5f),
            };
            foreach (var r in ReadCsv("카드.csv"))
            {
                if (!Regex.IsMatch(r[0], @"^C\d+$") || !meta.TryGetValue(r[0], out var m)) continue;
                var c = LoadOrCreate<CardData>($"{DataDir}/Cards/{r[0]}_{r[1]}.asset");
                c.id = r[0]; c.displayName = r[1]; c.effect = m.e; c.target = m.t; c.value = m.v;
                c.description = r[4] + (r[5].Length > 0 ? $" ({r[5]})" : ""); c.todo = r[2] != "SPEC확정";
                string use = r[6]; var mo = Regex.Match(use, @"(\d+)회/작전|작전당\s*(\d+)회"); c.usesPerOperation = mo.Success ? int.Parse(mo.Groups[1].Success ? mo.Groups[1].Value : mo.Groups[2].Value) : 0;
                var mt = Regex.Match(use, @"(\d+)회/턴"); c.usesPerTurn = mt.Success ? int.Parse(mt.Groups[1].Value) : 0;
                if (r[0] == "C02") c.usesPerOperation = 0;   // "1회/턴" — 작전 전체 횟수 제한 없음
                EditorUtility.SetDirty(c); cat.cards.Add(c);
            }
        }

        // ---------------- 작전 ----------------
        static readonly Dictionary<string, EnemyKind> Kinds = new() { ["E1"] = EnemyKind.Drone, ["E2"] = EnemyKind.Fighter, ["E3"] = EnemyKind.Turret, ["E4"] = EnemyKind.Frigate, ["E5"] = EnemyKind.Jammer };

        static void ImportOps(OperationCatalog cat)
        {
            int idx = 0; string prev = "";
            foreach (var r in ReadCsv("작전표.csv"))
            {
                if (!Regex.IsMatch(r[0], @"^(OP|CH)\d+$")) continue;
                string id = r[0]; bool ch = id.StartsWith("CH");
                var o = LoadOrCreate<OperationData>($"{DataDir}/Operations/{id}_{Regex.Replace(r[1], @"[^\w가-힣]+", "_").Trim('_')}.asset");
                o.id = id; o.displayName = r[1]; o.intent = r[13]; o.goalText = r[3]; o.difficulty = Regex.IsMatch(r[11], @"^\d+$") ? int.Parse(r[11]) : 5; o.recommendedLock = int.TryParse(r[10], out var rl) ? rl : 4;
                o.unlockAfter = ch ? "OP04" : prev;   // 순차 해금, 챌린지는 OP04 이후
                var tods = r[2].Split('→'); o.timeOfDay = Tod(tods[0]); o.timeOfDayEnd = Tod(tods[tods.Length - 1]);
                o.turnLimit = int.TryParse(r[4], out var tl) ? tl : 0; o.endless = ch; o.executeSeconds = 5f;
                // 목표
                string g = r[3]; o.goalCount = 0;
                if (ch) o.goal = GoalType.Score;
                else if (Regex.Match(g, @"(\d+)기 중 (\d+)기") is { Success: true } m1) { o.goal = GoalType.KillAny; o.goalCount = int.Parse(m1.Groups[2].Value); }
                else if (Regex.Match(g, @"^(E\d) (\d+)기 격추") is { Success: true } m2) { o.goal = GoalType.KillKind; o.goalKind = Kinds[m2.Groups[1].Value]; o.goalCount = int.Parse(m2.Groups[2].Value); }
                else if (g.Contains("요새 포대")) o.goal = GoalType.BossBatteries;
                else if (g.Contains("공중 요새")) o.goal = GoalType.BossCore;
                else if (g.Contains("호위함")) { o.goal = GoalType.KillAllKind; o.goalKind = EnemyKind.Frigate; }
                else if (Regex.Match(g, @"^(E\d) .*전멸") is { Success: true } m3 && !g.Contains("후")) { o.goal = GoalType.KillAllKind; o.goalKind = Kinds[m3.Groups[1].Value]; }
                else o.goal = GoalType.Annihilate;   // 전멸 / E5 격추 후 전멸(E5 먼저는 별 조건)
                o.bossPhases = r[6].Contains("1페이즈") ? 1 : r[6].Contains("전 페이즈") ? 3 : 0;
                BuildSpawns(o, r[5], idx);
                // 카드
                o.startCards.Clear(); o.startCardPick = 0; o.rewardCard = null;
                ParseStartCards(o, r[7], cat);
                var rc = Regex.Match(r[8], @"C\d+"); if (rc.Success) o.rewardCard = cat.FindCard(rc.Value);
                ParseUpgrade(o, r[9]);
                o.stars.Clear(); if (!ch) foreach (var s in r[12].Split('/')) o.stars.Add(ParseStar(s.Trim()));
                EditorUtility.SetDirty(o); cat.operations.Add(o);
                if (!ch) prev = id; idx++;
            }
        }

        static TimeOfDay Tod(string s) => s.Contains("낮") ? TimeOfDay.Day : s.Contains("밤") ? TimeOfDay.Night : TimeOfDay.Sunset;

        static void BuildSpawns(OperationData o, string comp, int seed)
        {
            o.allies.Clear(); o.enemies.Clear();
            string[] n = { "Alpha", "Bravo", "Charlie" };
            for (int i = 0; i < 3; i++) o.allies.Add(new AllySpawn { label = n[i], position = new Vector3(-.7f + i * .12f, .2f + i * .03f, -.5f + i * .15f) });
            var rng = new System.Random(1000 + seed); var used = new List<Vector3>();
            Vector3 Pos(EnemyKind k)
            {
                for (int t = 0; t < 40; t++)
                {
                    float y = k == EnemyKind.Frigate ? .05f : k == EnemyKind.Turret ? .08f : .2f + (float)rng.NextDouble() * .25f;
                    var p = new Vector3(.05f + (float)rng.NextDouble() * .75f, y, -.65f + (float)rng.NextDouble() * 1.3f);
                    if (used.All(u => (u - p).sqrMagnitude > .012f)) { used.Add(p); return p; }
                }
                return new Vector3(.4f, .3f, 0f);
            }
            var tokens = new List<(EnemyKind k, int n)>();
            foreach (Match m in Regex.Matches(comp, @"(E\d)x(\d+)")) tokens.Add((Kinds[m.Groups[1].Value], int.Parse(m.Groups[2].Value)));
            bool reinforce = o.bossPhases >= 3;   // OP10 "(페이즈별 증원)": 토큰 순서대로 페이즈 1/2/3에 배정(가안)
            for (int ti = 0; ti < tokens.Count; ti++)
                for (int i = 0; i < tokens[ti].n; i++)
                    o.enemies.Add(new EnemySpawn { kind = tokens[ti].k, position = Pos(tokens[ti].k), phase = reinforce ? Mathf.Min(3, 1 + ti) : 1 });
            if (o.bossPhases > 0)
            {   // 공중 요새 B1: 좌/우 포대 + 코어(약점 3부위)
                var c = new Vector3(.6f, .33f, .25f);
                o.enemies.Add(new EnemySpawn { kind = EnemyKind.BossBattery, position = c + new Vector3(0, 0, -.16f) });
                o.enemies.Add(new EnemySpawn { kind = EnemyKind.BossBattery, position = c + new Vector3(0, 0, .16f) });
                o.enemies.Add(new EnemySpawn { kind = EnemyKind.BossCore, position = c + new Vector3(0, .03f, 0) });
            }
            if (o.endless) for (int i = 0; i < 5; i++) o.enemies.Add(new EnemySpawn { kind = EnemyKind.Drone, position = Pos(EnemyKind.Drone) });   // 웨이브 1
        }

        static void ParseStartCards(OperationData o, string s, OperationCatalog cat)
        {
            s = s.Trim(); if (s == "-" || s.Length == 0) return;
            var range = Regex.Match(s, @"C(\d+)-C?(\d+)(?:\s*중\s*(\d+))?");
            if (range.Success)
            {
                for (int i = int.Parse(range.Groups[1].Value); i <= int.Parse(range.Groups[2].Value); i++) { var c = cat.FindCard($"C{i:00}"); if (c != null) o.startCards.Add(c); }
                if (range.Groups[3].Success) o.startCardPick = int.Parse(range.Groups[3].Value);   // TODO: 선택 UI. 지금은 앞에서 N장
                return;
            }
            foreach (Match m in Regex.Matches(s, @"C\d+")) { var c = cat.FindCard(m.Value); if (c != null) o.startCards.Add(c); }
        }

        static void ParseUpgrade(OperationData o, string s)
        {
            o.upgradeText = s; o.upgradeValue = 0; o.upgrade = UpgradeKind.None; s = s.Trim();
            float Pct() { var m = Regex.Match(s, @"(\d+)%"); return m.Success ? int.Parse(m.Groups[1].Value) / 100f : 0f; }
            if (s.Contains("호버 한도")) o.upgrade = UpgradeKind.LockHover;
            else if (s.Contains("제트 한도")) o.upgrade = UpgradeKind.LockJet;
            else if (s.Contains("락온 한도")) o.upgrade = UpgradeKind.LockAll;
            else if (s.Contains("경로 길이")) { o.upgrade = UpgradeKind.PathLen; o.upgradeValue = Pct(); }
            else if (s.Contains("제트 속도")) { o.upgrade = UpgradeKind.JetSpeed; o.upgradeValue = Pct(); }
            else if (s.Contains("체력")) { o.upgrade = UpgradeKind.HpMul; o.upgradeValue = Pct(); }
            else if (s.Contains("엔딩")) o.upgrade = UpgradeKind.Ending;
        }

        static StarCond ParseStar(string t)
        {
            var s = new StarCond { text = t, type = StarType.Manual };
            Match m;
            if (t.Contains("무피해")) s.type = StarType.NoDamage;
            else if ((m = Regex.Match(t, @"(\d+)턴 이내")).Success) { s.type = StarType.TurnsWithin; s.n = int.Parse(m.Groups[1].Value); }
            else if ((m = Regex.Match(t, @"한 표적 2발 이상 (\d+)회")).Success) { s.type = StarType.StackTimes; s.n = int.Parse(m.Groups[1].Value); }
            else if ((m = Regex.Match(t, @"광역 1발 (\d+)표적")).Success) { s.type = StarType.SpreadTargets; s.n = int.Parse(m.Groups[1].Value); }
            else if (t.Contains("플레어 0회")) s.type = StarType.NoFlare;
            else if (t.Contains("아군 전원 생존")) s.type = StarType.AllAlive;
            else if ((m = Regex.Match(t, @"카드 (\d+)장 이하")).Success) { s.type = StarType.CardsAtMost; s.n = int.Parse(m.Groups[1].Value); }
            else if (t.Contains("E5 먼저")) { s.type = StarType.KillKindFirst; s.kind = EnemyKind.Jammer; }
            else if (t.Contains("포대 전파괴")) s.type = StarType.BatteriesDestroyed;
            else if (t.Contains("클리어")) s.type = StarType.Clear;
            return s;
        }

        // ---------------- 오디오 테이블 (이벤트맵.md) ----------------
        static void BuildAudioTable()
        {
            var t = LoadOrCreate<SkyfoldAudioTable>(DataDir + "/AudioTable.asset"); t.entries.Clear();
            void Add(SkyEvent ev, AudioBus bus, bool spatial, float vol, float jitter, float minI, bool loop, params string[] names)
            {
                var clips = names.Select(FindClip).ToArray();
                foreach (var (n, c) in names.Zip(clips, (n, c) => (n, c))) if (c == null) Debug.LogWarning($"[Skyfold] 오디오 클립 없음: {n} ({ev})");
                t.entries.Add(new SkyfoldAudioTable.Entry { ev = ev, bus = bus, spatial = spatial, volume = vol, pitchJitter = jitter, minInterval = minI, loop = loop, clipNames = names, clips = clips.Where(c => c != null).ToArray() });
            }
            var W = AudioBus.World; var U = AudioBus.UI;
            Add(SkyEvent.PinchStart, U, false, .8f, 0, 0, false, "sfx_pinch_01");
            Add(SkyEvent.TargetHover, W, true, .6f, 0, .08f, false, "sfx_target_hover_01");
            Add(SkyEvent.LockOn, W, true, 1, 0, 0, false, "sfx_lockon_confirm_01");
            Add(SkyEvent.LockOnStack, W, true, 1, 0, 0, false, "sfx_lockon_stack_01");
            Add(SkyEvent.LockOnCancel, W, true, 1, 0, 0, false, "sfx_lockon_cancel_01");
            Add(SkyEvent.LockRejected, W, true, 1, 0, .15f, false, "sfx_lockon_cancel_01");   // 한도 초과도 cancel 클립(이벤트맵)
            Add(SkyEvent.PathDragStart, W, true, .6f, 0, 0, true, "sfx_path_draw_loop_01");
            Add(SkyEvent.PathDragEnd, W, true, 1, 0, 0, false, "sfx_path_commit_01");
            Add(SkyEvent.FormJet, W, true, 1, 0, 0, false, "sfx_form_jet_01");
            Add(SkyEvent.FormHover, W, true, 1, 0, 0, false, "sfx_form_hover_01");
            Add(SkyEvent.DioramaManipulate, U, false, .7f, 0, .5f, false, "sfx_diorama_grab_01");
            Add(SkyEvent.CardOpen, U, false, 1, 0, 0, false, "sfx_card_open_01");
            Add(SkyEvent.CardSelect, U, false, 1, 0, 0, false, "sfx_card_select_01");
            Add(SkyEvent.CardUse, U, false, 1, 0, 0, false, "sfx_card_use_01");
            Add(SkyEvent.CardUseFlare, W, true, 1, 0, 0, false, "sfx_card_use_flare_01");
            Add(SkyEvent.CardUseDetour, W, true, 1, 0, 0, false, "sfx_card_use_detour_01");
            Add(SkyEvent.CardUseSupport, W, true, 1, 0, 0, false, "sfx_card_use_support_01");
            Add(SkyEvent.ExecuteStart, U, false, 1, 0, 0, false, "sfx_ui_execute_01");
            Add(SkyEvent.VoiceRecognized, U, false, 1, 0, 0, false, "sfx_ui_voice_ok_01");
            Add(SkyEvent.MissileLaunch, W, true, .8f, .05f, .05f, false, "sfx_missile_launch_01", "sfx_missile_launch_02", "sfx_missile_launch_03");
            Add(SkyEvent.SwarmFlight, W, false, 1, 0, 0, true, "sfx_missile_swarm_loop_01");
            Add(SkyEvent.MissileFlyby, W, true, 1, 0, 0, false, "sfx_missile_flyby_01");   // TODO: 청자 접근 감지(실기기)
            Add(SkyEvent.MissileHit, W, true, 1, .05f, .04f, false, "sfx_missile_hit_01", "sfx_missile_hit_02");
            Add(SkyEvent.ExplosionSmall, W, true, 1, 0, .05f, false, "sfx_explosion_small_01");
            Add(SkyEvent.ExplosionLarge, W, true, 1, 0, 0, false, "sfx_explosion_large_01");
            Add(SkyEvent.EnemyDown, W, true, 1, 0, .05f, false, "sfx_enemy_down_01");
            Add(SkyEvent.BossDown, W, true, 1, 0, 0, false, "sfx_enemy_down_boss_01");
            Add(SkyEvent.EnemyMissileWarn, U, false, .8f, 0, .3f, false, "sfx_enemy_missile_warn_01");
            Add(SkyEvent.JudgeSuccess, U, false, 1, 0, 0, false, "sfx_judge_success_01");
            Add(SkyEvent.JudgeFail, U, false, 1, 0, 0, false, "sfx_judge_fail_01");
            Add(SkyEvent.RewardCard, U, false, 1, 0, 0, false, "sfx_reward_card_01");
            Add(SkyEvent.TurnStart, U, false, 1, 0, 0, false, "sfx_ui_turn_start_01");
            Add(SkyEvent.UiClick, U, false, 1, 0, 0, false, "sfx_ui_click_01");
            Add(SkyEvent.UiHover, U, false, 1, 0, 0, false, "sfx_ui_hover_01");
            Add(SkyEvent.UiBack, U, false, 1, 0, 0, false, "sfx_ui_back_01");
            Add(SkyEvent.BgmSunset, AudioBus.Bgm, false, 1, 0, 0, true, "bgm_sunset_01");
            Add(SkyEvent.BgmDay, AudioBus.Bgm, false, 1, 0, 0, true, "bgm_day_01");
            Add(SkyEvent.BgmNight, AudioBus.Bgm, false, 1, 0, 0, true, "bgm_night_01");
            Add(SkyEvent.AmbSunset, AudioBus.Amb, false, 1, 0, 0, true, "amb_plan_sunset_01");
            Add(SkyEvent.AmbDay, AudioBus.Amb, false, 1, 0, 0, true, "amb_plan_day_01");
            Add(SkyEvent.AmbNight, AudioBus.Amb, false, 1, 0, 0, true, "amb_plan_night_01");
            EditorUtility.SetDirty(t);
        }

        static AudioClip FindClip(string name)
        {
            foreach (var g in AssetDatabase.FindAssets(name + " t:AudioClip", new[] { AudioDir }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g); if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<AudioClip>(p);
            }
            return null;
        }

        // ---------------- 비주얼 슬롯: Assets/Art/Skyfold/Prefabs 의 프리팹을 이름으로 자동 연결 ----------------
        static void LinkVisuals()
        {
            var v = LoadOrCreate<VisualSlots>(DataDir + "/VisualSlots.asset");
            var prefabs = Directory.Exists(PrefabDir)
                ? AssetDatabase.FindAssets("t:Prefab", new[] { PrefabDir }).Select(AssetDatabase.GUIDToAssetPath).Select(p => (p, go: AssetDatabase.LoadAssetAtPath<GameObject>(p))).Where(x => x.go != null).ToList()
                : new List<(string, GameObject)>();
            GameObject Find(params string[] keys) { foreach (var k in keys) foreach (var (p, go) in prefabs) if (Path.GetFileNameWithoutExtension(p).ToLower().Contains(k)) return go; return null; }
            void Set(ref GameObject slot, string label, params string[] keys) { var f = Find(keys); if (f != null) slot = f; Debug.Log($"[Skyfold] 비주얼 슬롯 {label}: {(slot != null ? AssetDatabase.GetAssetPath(slot) : "(비어 있음 → 프리미티브)")}"); }
            Set(ref v.allyJet, "allyJet", "fighter_jet", "jet"); Set(ref v.allyHover, "allyHover", "fighter_hover", "hover");
            Set(ref v.enemyDrone, "enemyDrone", "enemy_drone", "drone"); Set(ref v.enemyFighter, "enemyFighter", "enemy_gunship", "gunship", "enemy_fighter");
            Set(ref v.enemyTurret, "enemyTurret", "turret", "enemy_aa"); Set(ref v.enemyFrigate, "enemyFrigate", "frigate", "enemy_ship");
            Set(ref v.enemyJammer, "enemyJammer", "jammer"); Set(ref v.bossBattery, "bossBattery", "boss_battery"); Set(ref v.bossCore, "bossCore", "boss_fortress", "boss");
            Set(ref v.carrier, "carrier", "carrier"); Set(ref v.diorama, "diorama", "diorama"); Set(ref v.missile, "missile", "missile");
            EditorUtility.SetDirty(v);
        }
    }
}
