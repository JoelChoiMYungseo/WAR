using System.Collections.Generic;
using UnityEngine;

namespace Skyfold
{
    /// <summary>작전 + 카드 목록(임포터가 채움). 씬의 Game이 참조.</summary>
    public class OperationCatalog : ScriptableObject
    {
        public List<OperationData> operations = new();
        public List<CardData> cards = new();
        public OperationData Find(string id) => operations.Find(o => o != null && o.id == id);
        public CardData FindCard(string id) => cards.Find(c => c != null && c.id == id);
    }
}
