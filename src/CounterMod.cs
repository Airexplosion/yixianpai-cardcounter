using System;
using System.Collections.Generic;
using System.Globalization;
using Proto;
using Yx.ModSdk;
using Yx.ModSdk.Game;
using Yx.Shared;

namespace YxCounter
{
    /// <summary>在手牌和牌桌上显示游戏官方的剩余份数。</summary>
    public sealed class CounterMod : YxMod
    {
        const string CounterNode = "DeckCardCountItem";

        readonly GameCards _game = new GameCards();
        ISubscription _autoEnable;
        ReplaceArea _activatedArea;
        long _activatedBeginTs;
        string _lastError;

        public override void OnLoad(ModContext ctx)
        {
            _autoEnable = ctx.Hooks.TryPostfix("DeckCardCountItem", "get_isFeatureOpen", 0, EnableInOwnBattle);
            if (_autoEnable == null)
                ctx.Log.Warn(ctx.T("记牌器自动启用失败，仍可在游戏设置中开启官方记牌器。", "Card Counter could not enable itself. You can still turn on the official counter in game settings."));

            ctx.Rpc.Register("cardcounter.remaining", delegate(List<object> args) { return RemainingRpc(); });
        }

        // 官方开关由游戏开放条件和玩家的显示偏好组成。仅在自己的对局中覆盖后者。
        static void EnableInOwnBattle(HookContext hook)
        {
            if (hook.Result is bool && !(bool)hook.Result &&
                DeckCardCountItem.isOpenConfigEnabled && OwnBattle() != null)
                hook.Result = true;
        }

        static GameStatus OwnBattle()
        {
            BattleManager battle = BattleManager.Instance;
            if (battle == null || battle.isSpectating || battle.isRealtimeSpectating) return null;

            GameStatus status = battle.currentGameStatus;
            if (status == null || status.beginTs == 0) return null;

            BattlePlayerPrivateData player = status.playerPrivateData;
            return player != null && !string.IsNullOrEmpty(player.uid) && player.uid == GameClientUtil.uid
                ? status : null;
        }

        static ReplaceArea FindReplaceArea()
        {
            CardPanel panel = GameCards.FindCardPanel();
            return panel == null ? null : panel.replaceArea;
        }

        static DeckCardCountItem ReadyCounter(ReplaceArea area)
        {
            if (area == null || !DeckCardCountItem.isFeatureOpen) return null;

            DeckCardCountItem counter = area.FindILRComponent<DeckCardCountItem>(CounterNode);
            return counter != null && counter.hasCountsData ? counter : null;
        }

        void EnsureCounter(ReplaceArea area, GameStatus battle)
        {
            if (area == null)
            {
                _activatedArea = null;
                return;
            }

            if (_autoEnable == null || SettingsManager.settings.showReplaceDeckCountChange ||
                !DeckCardCountItem.isOpenConfigEnabled ||
                (_activatedArea == area && _activatedBeginTs == battle.beginTs))
                return;

            area.RefreshDeckCardCountFeature();
            if (area.FindILRComponent<DeckCardCountItem>(CounterNode) == null) return;

            _activatedArea = area;
            _activatedBeginTs = battle.beginTs;

            // 组件在关闭期间不接收更新。热启用时先补上客户端收到的官方计数。
            Dictionary<int, int> counts = battle.playerPrivateData.deckCardCount;
            if (counts != null && counts.Count > 0)
                area.ApplyDeckCardCounts(counts);
        }

        object RemainingRpc()
        {
            var result = new Dictionary<string, object>();
            DeckCardCountItem counter = OwnBattle() == null ? null : ReadyCounter(FindReplaceArea());
            if (counter == null) return result;

            foreach (KeyValuePair<int, int> entry in counter.cardCountDict)
                if (entry.Value > 0)
                    result[entry.Key.ToString(CultureInfo.InvariantCulture)] = entry.Value;

            return result;
        }

        public override void OnUpdate()
        {
            List<CardRef> cards = null;
            try
            {
                GameStatus battle = OwnBattle();
                ReplaceArea area = battle == null ? null : FindReplaceArea();
                EnsureCounter(area, battle);
                DeckCardCountItem counter = ReadyCounter(area);
                cards = _game.HandBoardCards();
                for (int i = 0; i < cards.Count; i++)
                {
                    CardRef card = cards[i];
                    if (card == null || card.Rt == null) continue;

                    if (counter != null && counter.HasCardCount(card.BaseId))
                        CardUi.SetBadge(card.Rt, "cnt", Context.T("剩", "") + counter.GetCardCount(card.BaseId).ToString(CultureInfo.InvariantCulture));
                    else
                        CardUi.ClearBadge(card.Rt, "cnt");
                }

                _lastError = null;
            }
            catch (Exception error)
            {
                ClearBadges(cards ?? _game.HandBoardCards());
                if (_lastError != error.Message)
                {
                    _lastError = error.Message;
                    Context.Log.Warn(Context.T("官方记牌器读取失败：", "Official counter unavailable: ") + _lastError);
                }
            }
        }

        public override void OnDisable()
        {
            try
            {
                if (_autoEnable == null) return;

                _autoEnable.Cancel();
                _autoEnable = null;
                _activatedArea = null;
                ReplaceArea area = FindReplaceArea();
                if (area != null) area.RefreshDeckCardCountFeature();
            }
            finally
            {
                ClearBadges(_game.HandBoardCards());
            }
        }

        static void ClearBadges(List<CardRef> cards)
        {
            for (int i = 0; i < cards.Count; i++)
                if (cards[i] != null && cards[i].Rt != null)
                    CardUi.ClearBadge(cards[i].Rt, "cnt");
        }
    }
}
