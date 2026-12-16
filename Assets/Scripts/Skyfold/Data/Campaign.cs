using System;
using System.Collections.Generic;
using UnityEngine;

namespace Skyfold
{
    /// <summary>진행 저장(PlayerPrefs JSON): 클리어·별·보유 카드·기체 강화·챌린지 최고점.</summary>
    public static class Campaign
    {
        [Serializable] class Save
        {
            public List<string> cleared = new(), cards = new(), starKeys = new(); public List<int> starVals = new();
            public int lockAll, lockHover, lockJet; public float pathLen, jetSpeed, hpMul; public int bestScore;
        }
        const string Key = "skyfold.campaign.v1";
        static Save s;
        static Save S { get { if (s == null) Load(); return s; } }

        public static void Load() { var j = PlayerPrefs.GetString(Key, ""); s = string.IsNullOrEmpty(j) ? new Save() : JsonUtility.FromJson<Save>(j) ?? new Save(); }
        public static void Persist() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(S)); PlayerPrefs.Save(); }
        public static void Reset() { s = new Save(); Persist(); }

        public static bool IsCleared(string id) => S.cleared.Contains(id);
        public static bool IsUnlocked(OperationData o) => string.IsNullOrEmpty(o.unlockAfter) || IsCleared(o.unlockAfter);
        public static bool Owns(CardData c) => S.cards.Contains(c.id);
        public static int Stars(string id) { int i = S.starKeys.IndexOf(id); return i < 0 ? 0 : S.starVals[i]; }
        public static int BestScore => S.bestScore;
        public static void SubmitScore(int v) { if (v > S.bestScore) { S.bestScore = v; Persist(); } }

        public static int LockAll => S.lockAll; public static int LockHover => S.lockHover; public static int LockJet => S.lockJet;
        public static float PathLen => S.pathLen;
        public static float JetSpeed => S.jetSpeed;
        public static float HpMul => S.hpMul;

        /// <summary>보유 카드 ∩ 작전 시작 카드(+ "중 N장" 제한).</summary>
        public static List<CardData> HandFor(OperationData op, bool debugAll = false)
        {
            var l = new List<CardData>();
            foreach (var c in op.startCards) if (c != null && (debugAll || Owns(c))) l.Add(c);
            if (op.startCardPick > 0 && l.Count > op.startCardPick) l.RemoveRange(op.startCardPick, l.Count - op.startCardPick);
            return l;
        }

        /// <summary>클리어 반영. 카드/기체강화는 최초 클리어에만 지급. 반환: 지급 내용 문구.</summary>
        public static string Complete(OperationData op, int stars)
        {
            string rep = "";
            bool first = !S.cleared.Contains(op.id);
            if (first) S.cleared.Add(op.id);
            int i = S.starKeys.IndexOf(op.id);
            if (i < 0) { S.starKeys.Add(op.id); S.starVals.Add(stars); } else S.starVals[i] = Mathf.Max(S.starVals[i], stars);
            if (first)
            {
                if (op.rewardCard != null && !S.cards.Contains(op.rewardCard.id)) { S.cards.Add(op.rewardCard.id); rep += $"카드 획득: {op.rewardCard.displayName}  "; GameEvents.Emit(SkyEvent.RewardCard); }
                switch (op.upgrade)
                {
                    case UpgradeKind.LockAll: S.lockAll++; break;
                    case UpgradeKind.LockHover: S.lockHover++; break;
                    case UpgradeKind.LockJet: S.lockJet++; break;
                    case UpgradeKind.PathLen: S.pathLen += op.upgradeValue; break;
                    case UpgradeKind.JetSpeed: S.jetSpeed += op.upgradeValue; break;
                    case UpgradeKind.HpMul: S.hpMul += op.upgradeValue; break;
                }
                if (op.upgrade != UpgradeKind.None) rep += $"기체 강화: {op.upgradeText}";
            }
            else rep = "(재도전: 보상은 최초 클리어 1회)";
            Persist(); return rep;
        }
    }
}
