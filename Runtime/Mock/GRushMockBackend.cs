using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace GRushSdk
{
    // net.openPeerProfile の引数。
    [Serializable]
    internal class GRushMockPeerProfileParamsWire
    {
        public string pseudoId;
    }

    public sealed class GRushMockBackend
        : IGRushBackend,
            IGRushShareBackend,
            IGRushLocaleBackend,
            IGRushPlayerStatePreviewBackend,
            IGRushLaunchBackend,
            IGRushAnalyticsBackend,
            IGRushShopBackend
    {
        private const string PseudoIdKey = "grush.mock.pseudoId";
        private const string ConsentKey = "grush.mock.profileConsent";

        private Action<GRushNetEvent> netHandler;
        private Action<string> localeHandler;
        private Action<string> playerStatePreviewHandler;
        private Action<string> shopPendingHandler;
        private int localIndex = -1;

        public bool IsAvailable
        {
            get { return true; }
        }

        // モックが実装している一番新しい機能（抽選の多連）の版数。
        public int ProtocolVersion
        {
            get { return GRush.ShopMultiProtocolVersion; }
        }

        public bool IsAnalyticsAvailable
        {
            get { return true; }
        }

        public bool LogAnalytics(GRushAnalyticsEvent analyticsEvent)
        {
            return GRushMockAnalytics.Record(analyticsEvent);
        }

        public void Call(string method, string paramsJson, Action<GRushRpcResponse> onDone)
        {
            var response = Handle(method, paramsJson);
            if (onDone != null)
            {
                GRushDispatcher.Post(() => onDone(response));
            }
        }

        public void Share(string paramsJson, byte[] image, Action<GRushRpcResponse> onDone)
        {
            Debug.Log(
                "[GRushMock] share " + paramsJson + " image=" + (image == null ? 0 : image.Length) + "B"
            );
            var response = GRushMock.ShareAvailable
                ? GRushRpcResponse.Success(
                    GRushMock.ShareStatus == GRushShareStatus.Opened
                        ? "{\"status\":\"opened\"}"
                        : "{\"status\":\"cancelled\"}"
                )
                : GRushRpcResponse.Failure(GRushErrorCode.Unavailable, "Sharing is unavailable here.");
            // GameRush は親へ送る前に起動パラメータを確かめるので、共有できない環境でも invalidParams が先に返る。
            if (!ShareLaunchParamsValid(paramsJson))
            {
                response = GRushRpcResponse.Failure(GRushErrorCode.InvalidParams, "Invalid launch params.");
            }
            if (onDone != null)
            {
                GRushDispatcher.Post(() => onDone(response));
            }
        }

        // 共有に添える起動パラメータを GameRush と同じ規則で確かめる。読む側と違い、1つでも合わなければ共有ごと拒む。
        private static bool ShareLaunchParamsValid(string paramsJson)
        {
            var members = GRushMockJson.Members(paramsJson);
            string raw;
            if (members == null || !members.TryGetValue("launchParams", out raw) || GRushMockJson.IsNull(raw))
            {
                return true;
            }
            var entries = GRushMockJson.Members(raw);
            if (entries == null || entries.Count > MaxShareLaunchParams)
            {
                return false;
            }
            foreach (var entry in entries)
            {
                string value;
                if (!IsShareLaunchKey(entry.Key) || !GRushMockJson.TryString(entry.Value, out value))
                {
                    return false;
                }
                if (value.Length > 128 || !IsShareLaunchText(value, "._~:,-"))
                {
                    return false;
                }
            }
            return true;
        }

        private const int MaxShareLaunchParams = 8;

        private static bool IsShareLaunchKey(string key)
        {
            return !string.IsNullOrEmpty(key)
                && key.Length <= 32
                && key != "__proto__"
                && IsShareLaunchText(key, "_-");
        }

        private static bool IsShareLaunchText(string text, string symbols)
        {
            foreach (var c in text)
            {
                var ok =
                    (c >= 'A' && c <= 'Z')
                    || (c >= 'a' && c <= 'z')
                    || (c >= '0' && c <= '9')
                    || symbols.IndexOf(c) >= 0;
                if (!ok)
                {
                    return false;
                }
            }
            return true;
        }

        public void Send(byte[] payload, int count, GRushChannel channel, int to)
        {
            if (localIndex < 0)
            {
                return;
            }
            GRushMockHub.Instance.RouteFromLocal(localIndex, payload, count, channel, to);
        }

        public void SetNetEventHandler(Action<GRushNetEvent> handler)
        {
            netHandler = handler;
        }

        public string LaunchCurrentJson()
        {
            return LaunchJson();
        }

        // Web の層と同じく entries の配列で渡す。招待の部屋は、GameRush と同じく形が合うときだけ載せる。
        private static string LaunchJson()
        {
            var builder = new System.Text.StringBuilder("{\"entries\":[");
            var first = true;
            if (GRushMock.LaunchParams != null)
            {
                foreach (var pair in GRushMock.LaunchParams)
                {
                    if (pair.Key == null || pair.Value == null)
                    {
                        continue;
                    }
                    if (!first)
                    {
                        builder.Append(',');
                    }
                    first = false;
                    builder.Append("{\"key\":").Append(GRushWire.Escape(pair.Key));
                    builder.Append(",\"value\":").Append(GRushWire.Escape(pair.Value)).Append('}');
                }
            }
            builder.Append("]");
            if (GRushMockNetParams.IsInviteRoom(GRushMock.LaunchInviteMode, GRushMock.LaunchInviteRoomCode))
            {
                builder.Append(",\"invite\":{\"mode\":").Append(GRushWire.Escape(GRushMock.LaunchInviteMode));
                builder.Append(",\"roomCode\":").Append(GRushWire.Escape(GRushMock.LaunchInviteRoomCode));
                builder.Append('}');
            }
            return builder.Append('}').ToString();
        }

        public string LocaleCurrentJson()
        {
            return GRushMockLocale.CurrentJson();
        }

        public void SetLocaleChangedHandler(Action<string> handler)
        {
            if (localeHandler != null)
            {
                GRushMockLocale.Changed -= OnLocaleChanged;
            }
            localeHandler = handler;
            if (handler != null)
            {
                GRushMockLocale.Changed += OnLocaleChanged;
            }
        }

        private void OnLocaleChanged(string json)
        {
            var handler = localeHandler;
            if (handler != null)
            {
                GRushDispatcher.Post(() => handler(json));
            }
        }

        public void SetPlayerStatePreviewHandler(Action<string> handler)
        {
            var previous = playerStatePreviewHandler;
            playerStatePreviewHandler = null;
            if (previous != null)
            {
                GRushMockPlayerStatePreview.SetHandler(null, previous);
            }
            if (handler == null)
            {
                return;
            }
            // GameRush と同じく、受け取ったときに同期で呼ばず、次の Update で渡す。
            Action<string> posted = json => GRushDispatcher.Post(() => handler(json));
            playerStatePreviewHandler = posted;
            GRushMockPlayerStatePreview.SetHandler(posted, null);
        }

        public void SetShopPendingHandler(Action<string> handler)
        {
            var previous = shopPendingHandler;
            shopPendingHandler = null;
            if (previous != null)
            {
                GRushMockShop.SetHandler(null, previous);
            }
            if (handler == null)
            {
                return;
            }
            // GameRush と同じく、受け取ったときに同期で呼ばず、次の Update で渡す。
            Action<string> posted = json => GRushDispatcher.Post(() => handler(json));
            shopPendingHandler = posted;
            GRushMockShop.SetHandler(posted, null);
        }

        private GRushRpcResponse Handle(string method, string paramsJson)
        {
            // WebGL のバックエンドが JavaScript へ渡すのと同じ形（対になっていないサロゲートを U+FFFD に替えた形）で
            // 読む。GameRush の WebGL の橋渡しは、どのメソッドでも params を先に JSON として読み、読めなければ
            // 何よりも先に InvalidParams で返す。payload や metadata は作者が組み立てた生の JSON をそのまま params に
            // 載せるので、それが壊れていると params ごと読めない。
            paramsJson = GRushTransportText.ReplaceLoneSurrogates(paramsJson);
            var paramsError = GRushMockPlayerStatePayload.ParamsError(paramsJson);
            if (paramsError != null)
            {
                return GRushRpcResponse.Failure(GRushErrorCode.InvalidParams, paramsError);
            }
            switch (method)
            {
                case "player.getSelf":
                    return GRushRpcResponse.Success(PlayerJson(Consented));
                case "player.requestProfile":
                    return RequestProfile();
                case "player.revokeProfile":
                    Consented = false;
                    return GRushRpcResponse.Success(PlayerJson(false));
                case "player.requestSignIn":
                    // モックはサインインのシートを出さない。ゲストには GameRush と同じく opened を返し、ゲストのままにする。
                    return GRushRpcResponse.Success(
                        GRushMock.SignedIn ? "{\"status\":\"alreadySignedIn\"}" : "{\"status\":\"opened\"}"
                    );
                case "app.getServerTime":
                    // モックのサーバはこの端末なので、端末の時計を返す。
                    return GRushRpcResponse.Success(
                        "{\"serverTimeMs\":" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}"
                    );
                case "notifications.schedule":
                    return NotificationSchedule(paramsJson, true);
                case "notifications.cancel":
                    return NotificationSchedule(paramsJson, false);
                case "achievements.unlock":
                    return GRushMockAchievements.Unlock(paramsJson);
                case "achievements.list":
                    return GRushMockAchievements.List();
                case "net.join":
                    return Join(paramsJson);
                case "net.invite":
                    return Invite();
                case "net.openPeerProfile":
                    return OpenPeerProfile(paramsJson);
                case "net.leave":
                    GRushMockHub.Instance.Leave(localIndex);
                    localIndex = -1;
                    return GRushRpcResponse.Success("null");
                case "leaderboard.list":
                    return GRushRpcResponse.Success(GRushMockLeaderboards.ListJson());
                case "leaderboard.submit":
                    return SubmitScore(paramsJson);
                case "leaderboard.top":
                    return PageForQuery(paramsJson, false);
                case "leaderboard.aroundMe":
                    return PageForQuery(paramsJson, true);
                case "leaderboard.friends":
                    return GRushRpcResponse.Failure(
                        GRushErrorCode.ConsentDeclined,
                        "Friend leaderboards require per-game friend consent."
                    );
                case "playerState.getMine":
                    return GRushRpcResponse.Success(
                        mockPlayerState == null ? "{\"state\":null}" : mockPlayerState
                    );
                case "playerState.setMine":
                    return SetPlayerState(paramsJson);
                case "playerState.get":
                    return GRushRpcResponse.Success(GRushMockPlayerStates.GetJson(paramsJson));
                case "playerState.report":
                    return GRushMockPlayerStates.HandleReport(paramsJson);
                case "playerState.sample":
                    return Sample(paramsJson);
                case "inbox.send":
                    return GRushMockInbox.HandleSend(paramsJson, PseudoId);
                case "inbox.list":
                    return GRushMockInbox.HandleList(paramsJson);
                case "inbox.markRead":
                    return GRushMockInbox.HandleMarkRead(paramsJson);
                case "inbox.remove":
                    return GRushMockInbox.HandleRemove(paramsJson);
                case "inbox.report":
                    return GRushMockInbox.HandleReport(paramsJson);
                case "trade.create":
                    return GRushMockTrades.HandleCreate(paramsJson, PseudoId);
                case "trade.list":
                    return GRushMockTrades.HandleList(paramsJson, PseudoId);
                case "trade.mine":
                    return GRushMockTrades.HandleMine(PseudoId);
                case "trade.accept":
                    return GRushMockTrades.HandleAccept(paramsJson, PseudoId);
                case "trade.cancel":
                    return GRushMockTrades.HandleCancel(paramsJson, PseudoId);
                case "trade.ack":
                    return GRushMockTrades.HandleAck(paramsJson, PseudoId);
                case "trade.report":
                    return GRushMockTrades.HandleReport(paramsJson, PseudoId);
                case "shop.products":
                    return GRushMockShop.HandleProducts();
                case "shop.purchase":
                    return GRushMockShop.HandlePurchase(paramsJson);
                case "shop.purchaseMulti":
                    return GRushMockShop.HandlePurchaseMulti(paramsJson);
                case "shop.pending":
                    return GRushMockShop.HandlePending();
                case "shop.ack":
                    return GRushMockShop.HandleAck(paramsJson);
                case "shop.owned":
                    return GRushMockShop.HandleOwned();
                case "locale.get":
                    return GRushRpcResponse.Success(GRushMockLocale.CurrentJson());
                case "launch.get":
                    return GRushRpcResponse.Success(LaunchJson());
                case "share.getAvailability":
                    return GRushRpcResponse.Success(
                        GRushMock.ShareAvailable ? "{\"available\":true}" : "{\"available\":false}"
                    );
                default:
                    return GRushRpcResponse.Failure(
                        GRushErrorCode.Unsupported,
                        "The mock backend does not implement " + method + "."
                    );
            }
        }

        private string mockPlayerState;
        private int mockPlayerStateRevision;
        private double? mockPlayerStateRating;

        private GRushRpcResponse SetPlayerState(string paramsJson)
        {
            var payload = GRushWire.ExtractPayloadJson(paramsJson);
            var error = GRushMockPlayerStatePayload.Validate(payload);
            if (error != null)
            {
                return GRushRpcResponse.Failure(GRushErrorCode.InvalidParams, error);
            }
            // rating の項目が無ければ今の値のまま、null なら消す。
            var rating = mockPlayerStateRating;
            var members = GRushMockJson.Members(paramsJson);
            string rawRating;
            if (members != null && members.TryGetValue("rating", out rawRating))
            {
                double value;
                if (GRushMockJson.IsNull(rawRating))
                {
                    rating = null;
                }
                else if (GRushMockJson.TryNumber(rawRating, out value) && GRushMockPlayerStates.IsRating(value))
                {
                    rating = value;
                }
                else
                {
                    return GRushRpcResponse.Failure(GRushErrorCode.InvalidParams, "Invalid rating.");
                }
            }
            mockPlayerStateRating = rating;
            mockPlayerStateRevision += 1;
            mockPlayerState =
                "{\"state\":{\"pseudoId\":"
                + GRushWire.Escape(PseudoId)
                + ",\"payload\":"
                + payload
                + ",\"revision\":"
                + mockPlayerStateRevision
                + ",\"rating\":"
                + (rating.HasValue ? GRushWire.Number(rating.Value) : "0")
                + ",\"hasRating\":"
                + (rating.HasValue ? "true" : "false")
                + ",\"updatedAt\":\"\"}}";
            return GRushRpcResponse.Success(mockPlayerState);
        }

        private static GRushRpcResponse Sample(string paramsJson)
        {
            string error;
            var json = GRushMockPlayerStates.SampleJson(paramsJson, PseudoId, out error);
            return error != null
                ? GRushRpcResponse.Failure(GRushErrorCode.InvalidParams, error)
                : GRushRpcResponse.Success(json);
        }

        private GRushRpcResponse SubmitScore(string paramsJson)
        {
            string metadataJson = null;
            string operationId = null;
            var members = GRushMockJson.Members(paramsJson);
            if (members != null)
            {
                string raw;
                if (members.TryGetValue("metadata", out raw) && !GRushMockJson.IsNull(raw))
                {
                    metadataJson = raw;
                }
                if (members.TryGetValue("operationId", out raw))
                {
                    GRushMockJson.TryString(raw, out operationId);
                }
            }
            var request = GRushWire.Parse<GRushSubmitParamsWire>(paramsJson);
            if (request == null || !GRushMockManifest.IsKey(request.key))
            {
                return GRushRpcResponse.Failure(
                    GRushErrorCode.InvalidParams,
                    "Invalid leaderboard key."
                );
            }
            return GRushMockLeaderboards.Submit(
                request.key,
                request.value,
                metadataJson,
                operationId,
                PseudoId
            );
        }

        private static GRushRpcResponse PageForQuery(string paramsJson, bool aroundMe)
        {
            var query = GRushWire.Parse<GRushLeaderboardQueryWire>(paramsJson);
            if (query == null || !GRushMockManifest.IsKey(query.key))
            {
                return GRushRpcResponse.Failure(
                    GRushErrorCode.InvalidParams,
                    "Invalid leaderboard key."
                );
            }
            return GRushMockLeaderboards.Page(
                query.key,
                aroundMe ? query.range : query.limit,
                query.offset,
                aroundMe
            );
        }

        private GRushRpcResponse RequestProfile()
        {
            if (!GRushMock.SignedIn)
            {
                return GRushRpcResponse.Failure(
                    GRushErrorCode.SignInRequired,
                    "The player is a guest and has no profile."
                );
            }
            if (!GRushMock.GrantProfileConsent)
            {
                return GRushRpcResponse.Failure(
                    GRushErrorCode.ConsentDeclined,
                    "The player declined to share their profile."
                );
            }
            Consented = true;
            return GRushRpcResponse.Success(PlayerJson(true));
        }

        // GameRush の招待のシートの代わり。偽のフレンドを GRushMock.InviteCount 人選んで送ったことにする。どこへも送らない。
        private GRushRpcResponse Invite()
        {
            if (localIndex < 0)
            {
                return GRushRpcResponse.Failure(GRushErrorCode.Unavailable, "Join a room before inviting.");
            }
            if (!GRushMock.SignedIn)
            {
                return GRushRpcResponse.Failure(GRushErrorCode.SignInRequired, "Sign-in is required to invite.");
            }
            var count = Math.Min(
                Math.Min(GRushMock.InviteCount, GRushMockHub.Instance.FreeSeats),
                GRushMockNetParams.InviteMaxRecipients
            );
            if (GRushMock.InviteStatus != GRushInviteStatus.Sent || count <= 0)
            {
                return GRushRpcResponse.Success("{\"status\":\"cancelled\",\"count\":0}");
            }
            Debug.Log("[GRushMock] invited " + count + " friend(s) to the room");
            return GRushRpcResponse.Success("{\"status\":\"sent\",\"count\":" + count + "}");
        }

        // GameRush の部屋の相手のプロフィールのシートの代わり。シートは出さず、GameRush と同じくいつも closed を返す。
        // GameRush と違い、空でない文字列ならどれも疑似 ID として読む。モックの相手の疑似 ID は mock-peer-… で、
        // GameRush の疑似 ID の形ではないため。開けるのは、ゲームと同じ部屋に居たことのある相手だけ。
        private static GRushRpcResponse OpenPeerProfile(string paramsJson)
        {
            var wire = GRushWire.Parse<GRushMockPeerProfileParamsWire>(paramsJson);
            var pseudoId = wire != null ? wire.pseudoId : null;
            if (string.IsNullOrEmpty(pseudoId))
            {
                return GRushRpcResponse.Failure(GRushErrorCode.InvalidParams, "pseudoId must be a peer's pseudoId.");
            }
            if (!GRushMock.SignedIn)
            {
                return GRushRpcResponse.Failure(
                    GRushErrorCode.SignInRequired,
                    "Sign-in is required to open a player profile."
                );
            }
            if (!GRushMockHub.Instance.KnowsPeer(pseudoId))
            {
                return GRushRpcResponse.Failure(
                    GRushErrorCode.Unavailable,
                    "Only players in the current room or recently in the same room can be opened."
                );
            }
            Debug.Log("[GRushMock] opened the profile of " + pseudoId);
            return GRushRpcResponse.Success("{\"status\":\"closed\"}");
        }

        // GameRush と同じ、Studio で定める通知の key の形。\z で終え、末尾の改行を通さない。
        private static readonly Regex NotificationKeyPattern = new Regex("^[a-z0-9][a-z0-9_-]{0,31}\\z");

        // GameRush と同じ順で断る。key の形はランタイムが、サインインと定義の有無は GameRush が確かめる。
        private static GRushRpcResponse NotificationSchedule(string paramsJson, bool scheduled)
        {
            var wire = GRushWire.Parse<GRushNotificationScheduleWire>(paramsJson);
            var key = wire != null ? wire.key : null;
            if (key == null || !NotificationKeyPattern.IsMatch(key))
            {
                return GRushRpcResponse.Failure(
                    GRushErrorCode.InvalidParams,
                    "key must be a notification key defined in the GameRush Studio."
                );
            }
            if (!GRushMock.SignedIn)
            {
                return GRushRpcResponse.Failure(GRushErrorCode.SignInRequired, "Sign-in is required for notifications.");
            }
            if (GRushMock.Notifications == null || !GRushMock.Notifications.Contains(key))
            {
                return GRushRpcResponse.Failure(
                    GRushErrorCode.NotificationNotFound,
                    "No notification is defined for key \"" + key + "\"."
                );
            }
            GRushMock.NotificationStates[key] = scheduled;
            return GRushRpcResponse.Success(
                "{\"key\":" + GRushWire.Escape(key) + ",\"scheduled\":" + (scheduled ? "true" : "false") + "}"
            );
        }

        // GameRush と同じく、今の部屋を先に抜け、失敗しても戻らない。形の誤りはゲームが直すので InvalidParams、
        // 埋まった部屋は待てば入れるので Unavailable で返す。
        private GRushRpcResponse Join(string paramsJson)
        {
            if (localIndex >= 0)
            {
                GRushMockHub.Instance.Leave(localIndex);
                localIndex = -1;
            }
            var request = GRushWire.Parse<GRushJoinParamsWire>(paramsJson);
            var mode = request == null ? null : request.mode;
            var roomCode = request == null ? null : request.roomCode;
            var targetRoomSize = request == null ? 0 : request.targetRoomSize;
            var maxPeers = request == null ? 0 : request.maxPeers;
            var topology = request == null ? null : request.topology;
            var error = GRushMockNetParams.Validate(mode, roomCode, targetRoomSize, maxPeers, topology);
            if (error != null)
            {
                return GRushRpcResponse.Failure(GRushErrorCode.InvalidParams, error);
            }
            bool mismatch;
            var wire = GRushMockHub.Instance.Join(
                GRushMockNetParams.NormalizeMode(mode),
                GRushMockNetParams.NormalizeRoomCode(roomCode),
                targetRoomSize,
                GRushMockNetParams.NormalizeMaxPeers(maxPeers),
                GRushMockNetParams.NormalizeTopology(topology),
                PseudoId,
                Consented ? GRushMock.DisplayName : null,
                Consented ? GRushMock.AvatarUrl : null,
                OnHubEvent,
                out mismatch
            );
            if (mismatch)
            {
                return GRushRpcResponse.Failure(
                    GRushErrorCode.InvalidParams,
                    GRushMockNetParams.RoomMismatchMessage
                );
            }
            if (wire == null)
            {
                return GRushRpcResponse.Failure(GRushErrorCode.Unavailable, "The mock room is full.");
            }
            localIndex = wire.localPeerIndex;
            return GRushRpcResponse.Success(JsonUtility.ToJson(wire));
        }

        private void OnHubEvent(GRushNetEvent netEvent)
        {
            var handler = netHandler;
            if (handler != null)
            {
                handler(netEvent);
            }
        }

        private string PlayerJson(bool consented)
        {
            var wire = new GRushPlayerWire
            {
                pseudoId = PseudoId,
                isGuest = !GRushMock.SignedIn,
                profileConsent = consented && GRushMock.SignedIn,
                isCreator = GRushMock.IsCreator && GRushMock.SignedIn,
                profile = new GRushProfileWire
                {
                    displayName = GRushMock.DisplayName,
                    avatarUrl = GRushMock.AvatarUrl,
                },
            };
            return JsonUtility.ToJson(wire);
        }

        private static bool Consented
        {
            get { return PlayerPrefs.GetInt(ConsentKey, 0) == 1; }
            set
            {
                PlayerPrefs.SetInt(ConsentKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        internal static string PseudoId
        {
            get
            {
                var stored = PlayerPrefs.GetString(PseudoIdKey, string.Empty);
                if (!string.IsNullOrEmpty(stored))
                {
                    return stored;
                }
                var created = Guid.NewGuid().ToString();
                PlayerPrefs.SetString(PseudoIdKey, created);
                PlayerPrefs.Save();
                return created;
            }
        }
    }
}
