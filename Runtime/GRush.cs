using System;
using System.Threading.Tasks;

namespace GRushSdk
{
    public static class GRush
    {
        public const int RequiredProtocolVersion = 1;
        public const int PlayerStateProtocolVersion = 2;
        public const int ShareProtocolVersion = 3;
        public const int LocaleProtocolVersion = 4;
        public const int AnalyticsProtocolVersion = 6;

        /// <summary>相手探し（<c>PlayerState.SampleAsync</c> と <c>SetMineAsync</c> の rating）に要る版数。</summary>
        public const int MatchmakingProtocolVersion = 7;

        /// <summary>受信箱（<see cref="Inbox"/>）に要る版数。</summary>
        public const int InboxProtocolVersion = 7;

        /// <summary>交換所（<see cref="Trade"/>）に要る版数。</summary>
        public const int TradeProtocolVersion = 7;

        /// <summary>起動パラメータ（<see cref="Launch"/>）に要る版数。</summary>
        public const int LaunchProtocolVersion = 8;

        /// <summary>
        /// 共有に起動パラメータを添える（<c>Share.ShareAsync</c> と <c>ShareScreenAsync</c> の launchParams）のに要る版数。
        /// </summary>
        public const int ShareLaunchProtocolVersion = 9;

        /// <summary>確認用の表示の写しを受け取る（<c>PlayerState.PreviewReceived</c>）のに要る版数。</summary>
        public const int PlayerStatePreviewProtocolVersion = 10;

        /// <summary>
        /// 部屋の定員と形を選び、ホストを端末の性能と遅延で選ばせる（<see cref="GRushJoinOptions"/> の
        /// MaxPeers・Topology・HostSelection）のと、<see cref="GRushRoom.MaxPeers"/> と
        /// <see cref="GRushRoom.Topology"/> を読むのに要る版数。
        /// </summary>
        public const int RoomConfigProtocolVersion = 11;

        /// <summary>作者アイテム販売（<see cref="Shop"/>）に要る版数。</summary>
        public const int ShopProtocolVersion = 12;

        /// <summary>
        /// 部屋への招待（<c>Net.InviteAsync</c>）と、招待から開いたときの部屋（<see cref="GRushLaunch.Invite"/>）に要る版数。
        /// </summary>
        public const int InviteProtocolVersion = 13;

        /// <summary>
        /// 作者アイテム販売の抽選（<see cref="GRushShopItemType.Lottery"/>）に要る版数。これより古い GameRush では
        /// <c>Shop.ProductsAsync</c> に抽選が出ず、<c>Shop.PurchaseAsync</c> の結果に <see cref="GRushShopPurchaseResult.Sku"/>
        /// などが載らず、<c>Shop.OwnedAsync</c> の <see cref="GRushShopGrant.Count"/> は 1。
        /// </summary>
        public const int ShopLotteryProtocolVersion = 15;

        /// <summary>サインインのシートを出す（<c>Player.RequestSignInAsync</c>）のに要る版数。</summary>
        public const int SignInProtocolVersion = 16;

        /// <summary>サーバの時刻（<see cref="Time"/>）に要る版数。</summary>
        public const int ServerTimeProtocolVersion = 16;

        /// <summary>Studio で定めた通知の予約（<see cref="Notifications"/>）に要る版数。</summary>
        public const int NotificationsProtocolVersion = 17;

        /// <summary>部屋の相手のプロフィールのシートを出す（<c>Net.OpenPeerProfileAsync</c>）のに要る版数。</summary>
        public const int PeerProfileProtocolVersion = 18;

        /// <summary>Studio で定めた実績の解除と一覧（<see cref="Achievements"/>）に要る版数。</summary>
        public const int AchievementsProtocolVersion = 19;

        /// <summary>
        /// 抽選の多連（<c>Shop.PurchaseMultiAsync</c>）に要る版数。これより古い GameRush では、多連の購入は Unsupported。
        /// </summary>
        public const int ShopMultiProtocolVersion = 20;

        public const int MaxMessageBytes = 8 * 1024;

        private static IGRushBackend backend;
        private static GRushPlayerApi player;
        private static GRushNetApi net;
        private static GRushLeaderboardsApi leaderboards;
        private static GRushPlayerStateApi playerState;
        private static GRushShareApi share;
        private static GRushLocaleApi locale;
        private static GRushAnalyticsApi analytics;
        private static GRushInboxApi inbox;
        private static GRushTradeApi trade;
        private static GRushLaunchApi launch;
        private static GRushShopApi shop;
        private static GRushTimeApi time;
        private static GRushNotificationsApi notifications;
        private static GRushAchievementsApi achievements;

        public static IGRushBackend Backend
        {
            get
            {
                if (backend == null)
                {
                    backend = GRushBackendFactory.Create();
                }
                return backend;
            }
        }

        public static int ProtocolVersion
        {
            get { return Backend.ProtocolVersion; }
        }

        /// <summary>公開プレイヤー状態を呼べるか。古いランタイムでは false。</summary>
        public static bool IsPlayerStateAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= PlayerStateProtocolVersion; }
        }

        public static bool IsShareAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= ShareProtocolVersion; }
        }

        public static bool IsLocaleAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= LocaleProtocolVersion; }
        }

        /// <summary>分析イベントに要る版数を GameRush が満たすか。GameRush の中で動いているかは Analytics.IsAvailable。</summary>
        public static bool IsAnalyticsAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= AnalyticsProtocolVersion; }
        }

        /// <summary>
        /// 相手探しを呼べるか。false のランタイムでは <c>SampleAsync</c> が Unsupported になり、
        /// <c>SetMineAsync</c> は rating を送らずに payload だけを書く。
        /// </summary>
        public static bool IsMatchmakingAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= MatchmakingProtocolVersion; }
        }

        /// <summary>受信箱を呼べるか。古いランタイムでは false。</summary>
        public static bool IsInboxAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= InboxProtocolVersion; }
        }

        /// <summary>交換所を呼べるか。古いランタイムでは false。</summary>
        public static bool IsTradeAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= TradeProtocolVersion; }
        }

        /// <summary>起動パラメータを読めるか。古いランタイムと GameRush の外では false。</summary>
        public static bool IsLaunchAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= LaunchProtocolVersion; }
        }

        /// <summary>
        /// 確認用の表示の写しを受け取れるか（<c>PlayerState.PreviewReceived</c>）。古いランタイムと GameRush の外では false。
        /// </summary>
        public static bool IsPlayerStatePreviewAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= PlayerStatePreviewProtocolVersion; }
        }

        /// <summary>
        /// 部屋の定員と形を選べるか（<see cref="RoomConfigProtocolVersion"/>）。古いランタイムと GameRush の外では false。
        /// </summary>
        public static bool IsRoomConfigAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= RoomConfigProtocolVersion; }
        }

        /// <summary>
        /// 作者アイテム販売を呼べるか（<see cref="ShopProtocolVersion"/>）。古いランタイムと GameRush の外では false。
        /// 購入できる面かどうかは <c>Shop.ProductsAsync</c> の Enabled で見る。
        /// </summary>
        public static bool IsShopAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= ShopProtocolVersion; }
        }

        /// <summary>
        /// 抽選の多連を買う呼び出しを使えるか（<see cref="ShopMultiProtocolVersion"/>）。古いランタイムと GameRush の外では false。
        /// その抽選に多連があるかは、商品の <see cref="GRushShopProduct.MultiCount"/> で見る。
        /// </summary>
        public static bool IsShopMultiAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= ShopMultiProtocolVersion; }
        }

        /// <summary>
        /// 部屋への招待を呼べるか（<see cref="InviteProtocolVersion"/>）。古いランタイムと GameRush の外では false。
        /// true でも、招待のシートを出せない面（埋め込みなど）では <c>Net.InviteAsync</c> が Unsupported になる。
        /// </summary>
        public static bool IsInviteAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= InviteProtocolVersion; }
        }

        /// <summary>
        /// 部屋の相手のプロフィールのシートを出せるか（<see cref="PeerProfileProtocolVersion"/>）。古いランタイムと
        /// GameRush の外では false。true でも、シートを出せない面（埋め込みなど）では <c>Net.OpenPeerProfileAsync</c> が
        /// Unsupported を返す。
        /// </summary>
        public static bool IsPeerProfileAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= PeerProfileProtocolVersion; }
        }

        /// <summary>
        /// サインインのシートを出せるか（<see cref="SignInProtocolVersion"/>）。古いランタイムと GameRush の外では false。
        /// true でも、シートを出せない面（埋め込みなど）では <c>Player.RequestSignInAsync</c> が Unsupported を返す。
        /// </summary>
        public static bool IsSignInAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= SignInProtocolVersion; }
        }

        /// <summary>サーバの時刻を読めるか（<see cref="ServerTimeProtocolVersion"/>）。古いランタイムと GameRush の外では false。</summary>
        public static bool IsServerTimeAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= ServerTimeProtocolVersion; }
        }

        /// <summary>
        /// Studio で定めた通知を予約できるか（<see cref="NotificationsProtocolVersion"/>）。古いランタイムと GameRush の外では false。
        /// </summary>
        public static bool IsNotificationsAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= NotificationsProtocolVersion; }
        }

        /// <summary>
        /// Studio で定めた実績を解除・一覧できるか（<see cref="AchievementsProtocolVersion"/>）。古いランタイムと GameRush の外では false。
        /// </summary>
        public static bool IsAchievementsAvailable
        {
            get { return IsAvailable && Backend.ProtocolVersion >= AchievementsProtocolVersion; }
        }

        public static bool IsAvailable
        {
            get { return Backend.IsAvailable && Backend.ProtocolVersion >= RequiredProtocolVersion; }
        }

        public static GRushPlayerApi Player
        {
            get
            {
                if (player == null)
                {
                    player = new GRushPlayerApi();
                }
                return player;
            }
        }

        public static GRushNetApi Net
        {
            get
            {
                if (net == null)
                {
                    net = new GRushNetApi();
                }
                return net;
            }
        }

        public static GRushLeaderboardsApi Leaderboards
        {
            get
            {
                if (leaderboards == null)
                {
                    leaderboards = new GRushLeaderboardsApi();
                }
                return leaderboards;
            }
        }

        public static GRushPlayerStateApi PlayerState
        {
            get
            {
                if (playerState == null)
                {
                    playerState = new GRushPlayerStateApi();
                }
                return playerState;
            }
        }

        public static GRushShareApi Share
        {
            get
            {
                if (share == null)
                {
                    share = new GRushShareApi();
                }
                return share;
            }
        }

        public static GRushLocaleApi Locale
        {
            get
            {
                if (locale == null)
                {
                    locale = new GRushLocaleApi();
                }
                return locale;
            }
        }

        /// <summary>作者のアナリティクスへ送るイベント。どれも同期で bool を返す。</summary>
        public static GRushAnalyticsApi Analytics
        {
            get
            {
                if (analytics == null)
                {
                    analytics = new GRushAnalyticsApi();
                }
                return analytics;
            }
        }

        /// <summary>受信箱。同じゲームのプレイヤーへ小さい構造化メッセージを送り、受け取る。</summary>
        public static GRushInboxApi Inbox
        {
            get
            {
                if (inbox == null)
                {
                    inbox = new GRushInboxApi();
                }
                return inbox;
            }
        }

        /// <summary>交換所。アイテムを出品し、同じゲームの別のプレイヤーが受ける。</summary>
        public static GRushTradeApi Trade
        {
            get
            {
                if (trade == null)
                {
                    trade = new GRushTradeApi();
                }
                return trade;
            }
        }

        /// <summary>
        /// 起動パラメータ。GameRush の URL に <c>gp.</c> を付けて載せたキーと値で、シェアしたリンクから
        /// 特定のアイテムやステージへ飛ばすのに使う。値は信用せず、ゲームの側で確かめてから使う。
        /// </summary>
        public static GRushLaunchApi Launch
        {
            get
            {
                if (launch == null)
                {
                    launch = new GRushLaunchApi();
                }
                return launch;
            }
        }

        /// <summary>
        /// 作者アイテム販売。作者が登録した商品を買い、届いた付与をセーブへ反映してから Ack する。
        /// </summary>
        public static GRushShopApi Shop
        {
            get
            {
                if (shop == null)
                {
                    shop = new GRushShopApi();
                }
                return shop;
            }
        }

        /// <summary>
        /// サーバの時刻。端末の時計を進めても変わらない時刻を、ログインボーナスや日替わりの判定に使う。
        /// </summary>
        public static GRushTimeApi Time
        {
            get
            {
                if (time == null)
                {
                    time = new GRushTimeApi();
                }
                return time;
            }
        }

        /// <summary>
        /// Studio で定めた通知（決まった文面と送る時機）の予約と取り消し。
        /// </summary>
        public static GRushNotificationsApi Notifications
        {
            get
            {
                if (notifications == null)
                {
                    notifications = new GRushNotificationsApi();
                }
                return notifications;
            }
        }

        /// <summary>
        /// Studio で定めた実績の解除と一覧。
        /// </summary>
        public static GRushAchievementsApi Achievements
        {
            get
            {
                if (achievements == null)
                {
                    achievements = new GRushAchievementsApi();
                }
                return achievements;
            }
        }

        /// <summary>
        /// バックエンドを差し替える。null なら実行環境に合うものを作り直す。
        /// 登録済みの <c>Locale.Changed</c>・<c>PlayerState.PreviewReceived</c>・<c>Shop.PendingReceived</c> は
        /// 新しいバックエンドの通知を受け続ける。
        /// </summary>
        public static void UseBackend(IGRushBackend replacement)
        {
            var previous = backend as IGRushLocaleBackend;
            if (previous != null)
            {
                previous.SetLocaleChangedHandler(null);
            }
            net = null;
            player = null;
            leaderboards = null;
            share = null;
            analytics = null;
            inbox = null;
            trade = null;
            launch = null;
            time = null;
            notifications = null;
            achievements = null;
            backend = replacement ?? GRushBackendFactory.Create();
            // Locale・PlayerState・Shop は作り直さない。作者が登録した Changed・PreviewReceived・PendingReceived を
            // 新しいバックエンドで受け続ける。前のバックエンドから外すのは RebindPreview と RebindPending が受け持つ。
            locale?.Rebind();
            playerState?.RebindPreview();
            shop?.RebindPending();
        }

        internal static Task<GRushResult<string>> CallAsync(string method, string paramsJson)
        {
            var completion = new TaskCompletionSource<GRushResult<string>>();
            if (!IsAvailable)
            {
                completion.SetResult(GRushResult<string>.Unsupported());
                return completion.Task;
            }
            Backend.Call(
                method,
                paramsJson,
                response =>
                    completion.TrySetResult(
                        response.Ok
                            ? GRushResult<string>.Success(response.ResultJson)
                            : GRushResult<string>.Failure(response.Code, response.Message)
                    )
            );
            return completion.Task;
        }
    }

    internal static class GRushBackendFactory
    {
        public static IGRushBackend Create()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (GRushWebGLBackend.IsPresent())
            {
                return new GRushWebGLBackend();
            }
            return new GRushUnsupportedBackend();
#else
            return new GRushMockBackend();
#endif
        }
    }

    public sealed class GRushPlayerApi
    {
        public Task<GRushResult<GRushPlayer>> GetSelfAsync()
        {
            return CallPlayerAsync("player.getSelf");
        }

        public Task<GRushResult<GRushPlayer>> RequestProfileAsync()
        {
            return CallPlayerAsync("player.requestProfile");
        }

        public Task<GRushResult<GRushPlayer>> RevokeProfileAsync()
        {
            return CallPlayerAsync("player.revokeProfile");
        }

        /// <summary>
        /// ゲストに GameRush のサインインのシートを出す。シートを出したら <see cref="GRushSignInStatus.Opened"/>、
        /// サインイン済みならシートを出さずに <see cref="GRushSignInStatus.AlreadySignedIn"/> で、どちらもすぐ返る。
        /// シートの答えは待たない。
        ///
        /// プレイヤーがサインインすると GameRush はページを読み込み直し、ゲームは最初から起動し直すので、サインインできたかは
        /// この結果では分からない。次の起動で <see cref="GetSelfAsync"/> の <see cref="GRushPlayer.IsGuest"/> を見る。
        /// 呼ぶ前にセーブしておく。
        ///
        /// プレイヤーの操作（「サインインして続ける」のボタンなど）に応えて呼ぶ。ゲームのスライドが前面にないとき・
        /// プレイヤーが別の画面（閲覧など）を見ているとき・ほかのシートが出ているときは Unavailable。プレイヤーがシートを
        /// サインインせずに閉じてから 3 分の間と、10 秒に 1 回より多く呼んだときは RateLimited。
        /// シートを出せない面（埋め込みなど）と、<see cref="GRush.IsSignInAvailable"/> が false の古いランタイムと
        /// GameRush の外では Unsupported。
        /// </summary>
        public async Task<GRushResult<GRushSignInResult>> RequestSignInAsync()
        {
            if (!GRush.IsSignInAvailable)
            {
                return GRushResult<GRushSignInResult>.Unsupported();
            }
            var response = await GRush.CallAsync("player.requestSignIn", null);
            if (!response.Ok)
            {
                return GRushResult<GRushSignInResult>.Failure(response.Code, response.Message);
            }
            GRushSignInResult result;
            if (!TryReadSignIn(GRushWire.Parse<GRushSignInResultWire>(response.Value), out result))
            {
                return GRushResult<GRushSignInResult>.Failure(
                    GRushErrorCode.Internal,
                    "GameRush returned an unreadable sign-in result."
                );
            }
            return GRushResult<GRushSignInResult>.Success(result);
        }

        // GameRush が返すのは opened と alreadySignedIn だけ。ほかの値は読めない答えにし、JavaScript と Godot の SDK と
        // 同じく Internal で返す。
        internal static bool TryReadSignIn(GRushSignInResultWire wire, out GRushSignInResult result)
        {
            result = default(GRushSignInResult);
            if (wire == null)
            {
                return false;
            }
            if (wire.status == "opened")
            {
                result.Status = GRushSignInStatus.Opened;
                return true;
            }
            if (wire.status == "alreadySignedIn")
            {
                result.Status = GRushSignInStatus.AlreadySignedIn;
                return true;
            }
            return false;
        }

        private static async Task<GRushResult<GRushPlayer>> CallPlayerAsync(string method)
        {
            var response = await GRush.CallAsync(method, null);
            if (!response.Ok)
            {
                return GRushResult<GRushPlayer>.Failure(response.Code, response.Message);
            }
            var wire = GRushWire.Parse<GRushPlayerWire>(response.Value);
            if (wire == null || string.IsNullOrEmpty(wire.pseudoId))
            {
                return GRushResult<GRushPlayer>.Failure(
                    GRushErrorCode.Internal,
                    "GameRush returned an unreadable player."
                );
            }
            return GRushResult<GRushPlayer>.Success(GRushWire.ToPlayer(wire));
        }
    }
}
