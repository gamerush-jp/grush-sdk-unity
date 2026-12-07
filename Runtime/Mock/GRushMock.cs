using System;
using System.Collections.Generic;

namespace GRushSdk
{
    public static class GRushMock
    {
        public static bool SignedIn = true;
        public static string DisplayName = "Editor Player";
        public static string AvatarUrl = null;
        public static bool GrantProfileConsent = true;

        /// <summary>
        /// <see cref="GRushPlayer.IsCreator"/> に返す値。エディタで動かしているのは作者なので既定は true。
        /// <see cref="SignedIn"/> が false なら、この設定によらず false。
        /// </summary>
        public static bool IsCreator = true;
        public static double UnreliableDropRate = 0.0;
        public static bool ShareAvailable = true;
        public static GRushShareStatus ShareStatus = GRushShareStatus.Opened;

        /// <summary>受信箱の通報の確認でプレイヤーが押す答え。</summary>
        public static bool ConfirmInboxReport = true;

        /// <summary>交換所の通報の確認でプレイヤーが押す答え。</summary>
        public static bool ConfirmTradeReport = true;

        /// <summary>プレイヤー状態の通報の確認でプレイヤーが押す答え。</summary>
        public static bool ConfirmPlayerStateReport = true;

        /// <summary>
        /// 作者アイテム販売で買える面か。false は Android のアプリと LINE と同じく、<c>Shop.ProductsAsync</c> が
        /// Enabled false の空を返し、<c>Shop.PurchaseAsync</c> が Unsupported になる。
        /// </summary>
        public static bool ShopEnabled = true;

        /// <summary>
        /// <c>Shop.PurchaseAsync</c> が返す結果。既定の Purchased では iOS のアプリと同じく、付与を Pending に積んで
        /// Purchased と渡した Sku を返す。Cancelled・AlreadyOwned・Pending・Unknown では付与を積まない。非推奨の
        /// Redirecting では、付与を積んで Redirecting を返し、<c>Shop.PendingReceived</c> を呼ぶ（GameRush はどちらも
        /// しない）。ゲストは SignInRequired、付与済み（Ack 済みを含む）の買い切りの sku はこの設定によらず AlreadyOwned。
        /// </summary>
        public static GRushShopPurchaseStatus ShopPurchaseStatus = GRushShopPurchaseStatus.Purchased;

        /// <summary>
        /// 抽選（<see cref="GRushMockShop.DefineLottery"/>）で必ず当てるアイテムの sku。その抽選の中身に無い sku と null では、
        /// 確率どおりに引く。かぶりの扱いを試すのに使う。
        /// </summary>
        public static string ShopLotteryDraw;

        /// <summary>
        /// 多連（<see cref="GRushMockShop.DefineLotteryMulti"/>）の 1 回目・2 回目…に必ず当てるアイテムの sku。単発の購入は
        /// 先頭を使う。null のときと、配列に無い回は <see cref="ShopLotteryDraw"/> に従い、その抽選の中身に無い sku の回は
        /// 確率どおりに引く。同じ多連の中のかぶりを試すのに使う。
        /// </summary>
        public static string[] ShopLotteryDraws;

        /// <summary>
        /// <see cref="GRush.Launch"/> が返す起動パラメータ（<c>gp.</c> を除いたキーと値）。
        /// GameRush の制限（キー・値の形と 8 個まで）では確かめずにそのまま返す。<see cref="Reset"/> で空になる。
        /// </summary>
        public static Dictionary<string, string> LaunchParams = new Dictionary<string, string>();

        /// <summary>
        /// <see cref="GRush.Launch"/> の <see cref="GRushLaunch.Invite"/> に入れる招待の部屋の mode。
        /// <see cref="LaunchInviteRoomCode"/> と両方を入れると、招待から開いたときを試せる。
        /// 形が join の規則に合わなければ招待なし（null）として返す。<see cref="Reset"/> で null になる。
        /// </summary>
        public static string LaunchInviteMode = null;

        /// <summary><see cref="GRushLaunch.Invite"/> に入れる招待の部屋の部屋コード。<see cref="Reset"/> で null になる。</summary>
        public static string LaunchInviteRoomCode = null;

        /// <summary>
        /// <c>Net.InviteAsync</c> の答え。Cancelled にすると、送らずにシートを閉じたことにする。
        /// 部屋に居なければ Unavailable、<see cref="SignedIn"/> が false なら SignInRequired で、この設定によらない。
        /// </summary>
        public static GRushInviteStatus InviteStatus = GRushInviteStatus.Sent;

        /// <summary>
        /// <c>Net.InviteAsync</c> で偽のフレンドへ送ったことにする人数。部屋の空いた席の数と 30 の小さいほうまでに絞り、
        /// 0 になれば Cancelled を返す。
        /// </summary>
        public static int InviteCount = 1;

        private static readonly string[] rivals = { "mock-rival-1", "mock-rival-2", "mock-rival-3" };

        /// <summary>
        /// モックの相手の疑似 ID。それぞれ rating 付きの公開プレイヤー状態を持ち、届いたメッセージを
        /// 同じ kind と payload で送り返す。はじめと <see cref="Reset"/> の後は、最初の相手からの
        /// メッセージ1通と、受付中の出品を2件持つ。
        /// </summary>
        public static string[] Rivals
        {
            get { return (string[])rivals.Clone(); }
        }

        /// <summary>
        /// 同じプロセスの中の相手を部屋に入れる。部屋が埋まっていれば null を返す。定員は、ゲームが入る前は 8、
        /// 入った後はその部屋の定員。
        /// </summary>
        public static GRushMockPeer AddPeer(string displayName)
        {
            return AddPeer(displayName, null);
        }

        /// <summary>
        /// 同じプロセスの中の相手を、アバターの URL 付きで部屋に入れる。部屋が埋まっていれば null を返す。
        /// </summary>
        public static GRushMockPeer AddPeer(string displayName, string avatarUrl)
        {
            return GRushMockHub.Instance.AddPeer(displayName, avatarUrl);
        }

        public static void RemovePeer(GRushMockPeer peer)
        {
            GRushMockHub.Instance.RemovePeer(peer);
        }

        /// <summary>
        /// 自分がいる部屋に、部屋が1通を捨てたときの <see cref="GRushRoom.Error"/> を届ける。
        /// 本番と同じく次のフレーム以降に届き、部屋は閉じない。部屋にいなければ何もせず false を返す。
        /// </summary>
        public static bool RaiseRoomError(string code, string message)
        {
            return GRushMockHub.Instance.RaiseError(code, message);
        }

        public static void SetLocale(string locale)
        {
            GRushMockLocale.Set(locale, "user", null);
        }

        public static void SetLocale(string locale, string source, string[] languages)
        {
            GRushMockLocale.Set(locale, source, languages);
        }

        /// <summary>
        /// モックが受けた分析イベント。GameRush へ渡すのと同じ形の JSON で、直近の 200 件を古い順に返す。
        /// Reset で空になる。
        /// </summary>
        public static string[] AnalyticsEvents
        {
            get { return GRushMockAnalytics.Snapshot(); }
        }

        /// <summary>
        /// Studio で定めた通知の key に見立てる並び。<c>GRush.Notifications</c> はここにある key だけを受け、ほかは
        /// NotificationNotFound で断る。モックは予約の状態を <see cref="NotificationStates"/> に持ち、通知は送らない。
        /// <see cref="Reset"/> で空になる。
        /// </summary>
        public static List<string> Notifications = new List<string>();

        /// <summary>モックが受けた予約の状態（key → 予約していれば true）。<see cref="Reset"/> で空になる。</summary>
        public static Dictionary<string, bool> NotificationStates = new Dictionary<string, bool>();

        /// <summary>
        /// Studio で定めた実績に見立てる並び。<c>GRush.Achievements.ListAsync</c> はこの順に返し、<c>UnlockAsync</c> は
        /// ここにある key だけを受けて、ほかは AchievementNotFound で断る。key の形が合わないものと、前のものと同じ key の
        /// ものは外す。モックは解除した時刻を <see cref="AchievementUnlocks"/> に持ち、トーストは出さない。プレイ中でない間の
        /// Unavailable は再現しない。<see cref="Reset"/> で空になる。
        /// </summary>
        public static List<GRushMockAchievement> Achievements = new List<GRushMockAchievement>();

        /// <summary>
        /// モックが受けた解除（key → 初めて解除した UNIX 時刻のミリ秒）。<see cref="Reset"/> で空になる。
        /// </summary>
        public static Dictionary<string, long> AchievementUnlocks = new Dictionary<string, long>();

        /// <summary>
        /// 表示言語・起動パラメータと招待の部屋・招待の答え・部屋・分析イベント・受信箱・交換所（通報によるブロックを含む）・
        /// 作者アイテム販売の付与・通知の予約・実績をはじめの状態へ戻す。<see cref="GRushMockShop.Define(string, string, GRushShopPrice, GRushShopItemType)"/> で置いた商品は残る。
        /// </summary>
        public static void Reset()
        {
            Notifications = new List<string>();
            NotificationStates = new Dictionary<string, bool>();
            Achievements = new List<GRushMockAchievement>();
            AchievementUnlocks = new Dictionary<string, long>();
            LaunchParams = new Dictionary<string, string>();
            LaunchInviteMode = null;
            LaunchInviteRoomCode = null;
            InviteStatus = GRushInviteStatus.Sent;
            InviteCount = 1;
            GRushMockAnalytics.Reset();
            GRushMockLocale.Reset();
            GRushMockHub.Reset();
            GRushMockInbox.Reset();
            GRushMockTrades.Reset();
            GRushMockShop.Reset();
        }
    }

    /// <summary>
    /// モックに置く実績（<see cref="GRushMock.Achievements"/>）。<see cref="Key"/> のほかは省ける。
    /// </summary>
    public sealed class GRushMockAchievement
    {
        /// <summary>実績の名前。英小文字か数字で始まり、英小文字・数字・<c>_</c>・<c>-</c> の 32 文字まで。</summary>
        public string Key;

        /// <summary>タイトル。省くと <see cref="Key"/>。</summary>
        public string Title;

        /// <summary>説明。省くと、説明の無い実績。</summary>
        public string Description;

        /// <summary>絵柄の名前。省くと <c>trophy</c>。</summary>
        public string Icon;

        /// <summary>解除するまで中身を伏せる実績か。</summary>
        public bool Hidden;
    }

    public sealed class GRushMockPeer
    {
        public int Index { get; internal set; }
        public string PseudoId { get; internal set; }
        public string DisplayName { get; internal set; }
        public string AvatarUrl { get; internal set; }

        public event Action<GRushMessage> Received;

        public GRushResult<bool> Send(byte[] payload)
        {
            return Send(payload, GRushChannel.Reliable, GRushRoom.Everyone);
        }

        /// <summary>
        /// 部屋へ送る。hub の部屋でこの相手がホストでなければ、送れるのはホスト宛てと全員宛て（ホストにだけ届く）だけで、
        /// ほかの宛先は送らずに InvalidParams を返す。
        /// </summary>
        public GRushResult<bool> Send(byte[] payload, GRushChannel channel, int to)
        {
            if (payload == null || payload.Length > GRush.MaxMessageBytes)
            {
                return GRushResult<bool>.Failure(GRushErrorCode.InvalidParams, "Payload is invalid.");
            }
            if (!GRushMockHub.Instance.RouteFromPeer(this, payload, channel, to))
            {
                return GRushResult<bool>.Failure(
                    GRushErrorCode.InvalidParams,
                    "targetNotAllowed: send to the host only."
                );
            }
            return GRushResult<bool>.Success(true);
        }

        internal void Deliver(GRushMessage message)
        {
            var handler = Received;
            if (handler != null)
            {
                handler(message);
            }
        }
    }
}
