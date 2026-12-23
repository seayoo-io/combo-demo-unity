# Unity Demo 静态入口与调用点快照

[实施方案](README.md) · [用例编号与执行方法](sdk-regression.md)

宿主基线 `6e298637a8fdd3a58be6f190ecaeae56b287659f`。本机另有独立 SDK 仓库 `Packages/combo-sdk-unity`，检查时为 `659a237bbf0b83fdef323da6f5fa65794ee23fd4`，package.json 版本 `2.31.0-dev`。实际测试包另记打入的 SDK 版本，宿主提交不能单独锁定 SDK。

## 1. 序列化事件

扫描两个构建场景和 44 个 Resources/Prefabs 预制体。共 67 条非空方法名，Login 11 条、Game 14 条、Prefab 42 条。55 条指向文件内对象、8 条目标为空、4 条指向脚本资源。下表按同名节点、目标类和方法合并展示，保留次数。Unity 的运行时监听、页签显隐及渠道条件须另测。行号指向本次快照的首个匹配位置。

| 资产 | 节点名 | 目标与方法 | 次数 | 回归编号 |
| --- | --- | --- | --- | --- |
| [Login](../../Assets/Scenes/Login.unity#L1943) | bigBtn | Login.`BigWindow` | 1 | L07 |
| [Login](../../Assets/Scenes/Login.unity#L3663) | contactSupportBtn | Login.`OnContactSupport` | 1 | L06 |
| [Login](../../Assets/Scenes/Login.unity#L371) | enterGameBtn | Login.`OnEnterGame` | 1 | R01–R05 |
| [Login](../../Assets/Scenes/Login.unity#L1316) | getAnnouncementsBtn | Login.`GetAnnouncementsMock` | 1 | W03 |
| [Login](../../Assets/Scenes/Login.unity#L3358) | loginBtn | Login.`OnLogin` | 1 | L04 |
| [Login](../../Assets/Scenes/Login.unity#L2531) | logoutBtn | Login.`OnLogout` | 1 | L05 |
| [Login](../../Assets/Scenes/Login.unity#L753) | middleBtn | Login.`MiddleWindow` | 1 | L07 |
| [Login](../../Assets/Scenes/Login.unity#L3999) | openAnnouncementsBtn | Login.`OpenAnnouncement` | 1 | W02 |
| [Login](../../Assets/Scenes/Login.unity#L1809) | openShortLinkBtn | Login.`OpenShortLink` | 1 | W08 |
| [Login](../../Assets/Scenes/Login.unity#L1203) | smallBtn | Login.`SmallWindow` | 1 | L07 |
| [Login](../../Assets/Scenes/Login.unity#L2397) | switchAccountBtn | Login.`OnSwitchAccount` | 1 | L05 |
| [Game](../../Assets/Scenes/Game.unity#L833) | PlayerInfoButton | Game.`OnPlayerInfo` | 1 | R06–R09 |
| [Game](../../Assets/Scenes/Game.unity#L4119) | SettingButton | Game.`OnSetting` | 1 | R10–R12/W06–W09/T01–T07 |
| [Game](../../Assets/Scenes/Game.unity#L4589) | announcement_btn | Game.`OpenAnnouncement` | 1 | W02 |
| [Game](../../Assets/Scenes/Game.unity#L11284) | complain_btn | Game.`OnComplain` | 1 | C03–C04 |
| [Game](../../Assets/Scenes/Game.unity#L1323) | get_announcement_btn | Game.`GetAnnouncementsMock` | 1 | W03 |
| [Game](../../Assets/Scenes/Game.unity#L4966) | gift_btn | Game.`OnRedeemGiftCode` | 1 | W05 |
| [Game](../../Assets/Scenes/Game.unity#L8927) | mail_btn | Game.`OpenMailView` | 1 | M02–M03 |
| [Game](../../Assets/Scenes/Game.unity#L10720) | meta_info | 空目标.`OnCopyDeviceId` | 1 | X01 |
| [Game](../../Assets/Scenes/Game.unity#L7589) | rank_btn | Game.`OnRank` | 1 | C01–C02 |
| [Game](../../Assets/Scenes/Game.unity#L967) | share_btn | Game.`OnShare` | 1 | S01–S07 |
| [Game](../../Assets/Scenes/Game.unity#L291) | shop_btn | Game.`OnShop` | 1 | P01–P06 |
| [Game](../../Assets/Scenes/Game.unity#L6511) | task_btn | Game.`OnTask` | 1 | A01–A03 |
| [Game](../../Assets/Scenes/Game.unity#L4333) | test_btn | Game.`OpenStatusView` | 1 | D01–D02 |
| [Game](../../Assets/Scenes/Game.unity#L2922) | track_btn | Game.`OnErrorTrack` | 1 | D03 |
| [APICellView](../../Assets/Resources/Prefabs/APICellView.prefab#L285) | APICellView | APICellView.`OnAPIClick` | 1 | D01–D02 |
| [CharacterView](../../Assets/Resources/Prefabs/CharacterView.prefab#L443) | Button | CharacterView.`OnOpenComplainView` | 1 | C02 |
| [MailCellView](../../Assets/Resources/Prefabs/MailCellView.prefab#L126) | Button | 空目标.`OnOpenComplainView` | 1 | X02 |
| [PlayerInfoView](../../Assets/Resources/Prefabs/PlayerInfoView.prefab#L1519) | AddBtn | PlayerInfoView.`OnAddLevel` | 1 | R08 |
| [PlayerInfoView](../../Assets/Resources/Prefabs/PlayerInfoView.prefab#L2221) | LevelInputField | PlayerInfoView.`SynchronizeLevel` | 1 | R08 |
| [PlayerInfoView](../../Assets/Resources/Prefabs/PlayerInfoView.prefab#L126) | SubBtn | PlayerInfoView.`OnSubLevel` | 1 | R08 |
| [ProductDescView](../../Assets/Resources/Prefabs/ProductDescView.prefab#L990) | ConfirmBtn | 空目标.`OnConfirmPurchaseEvent` | 1 | P03/X03 |
| [ProductDescView](../../Assets/Resources/Prefabs/ProductDescView.prefab#L1215) | InputField | 空目标.`SynchronizeProductQuantity` | 2 | P03/X03 |
| [ProductQuantityView](../../Assets/Resources/Prefabs/ProductQuantityView.prefab#L345) | AddBtn | ProductQuantityController.`ModifyProductQuantity` | 1 | P02 |
| [ProductQuantityView](../../Assets/Resources/Prefabs/ProductQuantityView.prefab#L2935) | AddBtn | ProductQuantityController.`OnAddProductQuantity` | 1 | P02 |
| [ProductQuantityView](../../Assets/Resources/Prefabs/ProductQuantityView.prefab#L2651) | ConfirmBtn | ProductQuantityView.`OnConfirmPurchaseEvent` | 1 | P02 |
| [ProductQuantityView](../../Assets/Resources/Prefabs/ProductQuantityView.prefab#L932) | InputField | ProductQuantityController.`SynchronizeProductQuantity` | 4 | P02 |
| [ProductQuantityView](../../Assets/Resources/Prefabs/ProductQuantityView.prefab#L345) | SubBtn | ProductQuantityController.`ModifyProductQuantity` | 1 | P02 |
| [ProductQuantityView](../../Assets/Resources/Prefabs/ProductQuantityView.prefab#L333) | SubBtn | ProductQuantityController.`OnSubProductQuantity` | 1 | P02 |
| [ProductView](../../Assets/Resources/Prefabs/ProductView.prefab#L407) | ProductView | ProductView.`OnPurchase` | 1 | P01–P05 |
| [RankView](../../Assets/Resources/Prefabs/RankView.prefab#L1624) | Character_Btn | RankManager.`OnCharacterBtn` | 1 | C01 |
| [RankView](../../Assets/Resources/Prefabs/RankView.prefab#L1313) | Wanjia_Btn | RankManager.`OnWanjiaBtn` | 1 | C01 |
| [RankView](../../Assets/Resources/Prefabs/RankView.prefab#L836) | Zongmen_Btn | RankManager.`OnZongmenBtn` | 1 | C01 |
| [ServerView](../../Assets/Resources/Prefabs/ServerView.prefab#L2112) | Quit_Btn | 脚本资源.`set_name` | 1 | X04 |
| [SettingView](../../Assets/Resources/Prefabs/SettingView.prefab#L972) | Button | SettingView.`OnActiveAvlue` | 1 | T03 |
| [SettingView](../../Assets/Resources/Prefabs/SettingView.prefab#L7835) | Button | SettingView.`OnBattleEndReport` | 1 | T05 |
| [SettingView](../../Assets/Resources/Prefabs/SettingView.prefab#L8129) | Button | SettingView.`OnCardDrawReport` | 1 | T06 |
| [SettingView](../../Assets/Resources/Prefabs/SettingView.prefab#L11185) | Button | SettingView.`OnDrawCardReport` | 1 | T07 |
| [SettingView](../../Assets/Resources/Prefabs/SettingView.prefab#L9714) | Button | SettingView.`OnLoginReport` | 1 | T02 |
| [SettingView](../../Assets/Resources/Prefabs/SettingView.prefab#L3884) | Button | SettingView.`OnPromoPseudoPurchase` | 1 | T01 |
| [SettingView](../../Assets/Resources/Prefabs/SettingView.prefab#L2169) | Button | SettingView.`OnRoundEndReport` | 1 | T04 |
| [SettingView](../../Assets/Resources/Prefabs/SettingView.prefab#L11319) | Language_Btn | SettingView.`OpenLanguageView` | 1 | W07 |
| [SettingView](../../Assets/Resources/Prefabs/SettingView.prefab#L6358) | OpenShortLink_Btn | SettingView.`OnOpenShortLink` | 1 | W09 |
| [SettingView](../../Assets/Resources/Prefabs/SettingView.prefab#L4931) | Quit_Btn | 脚本资源.`set_name` | 1 | X04 |
| [ShareContentOptionView](../../Assets/Resources/Prefabs/ShareContentOptionView.prefab#L559) | Quit_Btn | 脚本资源.`set_name` | 1 | X04 |
| [SharePlantformOptionView](../../Assets/Resources/Prefabs/SharePlantformOptionView.prefab#L926) | Quit_Btn | 脚本资源.`set_name` | 1 | X04 |
| [ShortLinkView](../../Assets/Resources/Prefabs/ShortLinkView.prefab#L1957) | Open_Btn | 空目标.`OnPreloadAd` | 1 | W08/X03 |
| [SlotView](../../Assets/Resources/Prefabs/SlotView.prefab#L780) | SlotView | 空目标.`OnPurchase` | 1 | R03/X03 |
| [TabButtonView](../../Assets/Resources/Prefabs/TabButtonView.prefab#L126) | TabButtonView | 空目标.`OnLogin` | 1 | R02/X03 |
| [TaskView](../../Assets/Resources/Prefabs/TaskView.prefab#L2968) | Preload_Ad_Btn | TaskView.`OnPreloadAd` | 1 | A01–A03 |
| [TaskView](../../Assets/Resources/Prefabs/TaskView.prefab#L2044) | Show_Ad_Btn | TaskView.`OnShowAd` | 1 | A01–A03 |
| [WanjiaView](../../Assets/Resources/Prefabs/WanjiaView.prefab#L187) | WanjiaPanel | WanjiaView.`OnOpenComplainView` | 1 | C02 |
| [ZongmenView](../../Assets/Resources/Prefabs/ZongmenView.prefab#L435) | ZongmenPanel | ZongmenView.`OnOpenComplainView` | 1 | C02 |

## 2. 源码调用点

以下按源文件列出宿主 `Assets/Scripts` 内的直接成员引用，包含属性访问、重复路径和条件编译分支。取 ComboSDK、HttpDns、GameClient、TDAnalytics、SentrySdk 前缀，排除整行注释，链接指向各成员在该文件的首条匹配行。方法存在不表示该分支在当前渠道可执行。完整业务条件见回归矩阵。

| 宿主文件 | 成员引用 |
| --- | --- |
| APIStatusController | [`ComboSDK.CheckAnnouncements`](../../Assets/Scripts/Components/Controllers/APIStatusController.cs#L183)、[`ComboSDK.GetAvailableShareTargets`](../../Assets/Scripts/Components/Controllers/APIStatusController.cs#L148)、[`ComboSDK.GetDeviceId`](../../Assets/Scripts/Components/Controllers/APIStatusController.cs#L239)、[`ComboSDK.GetDistro`](../../Assets/Scripts/Components/Controllers/APIStatusController.cs#L200)、[`ComboSDK.GetDownloadUrl`](../../Assets/Scripts/Components/Controllers/APIStatusController.cs#L163)、[`ComboSDK.GetGameId`](../../Assets/Scripts/Components/Controllers/APIStatusController.cs#L226)、[`ComboSDK.GetLoginInfo`](../../Assets/Scripts/Components/Controllers/APIStatusController.cs#L133)、[`ComboSDK.GetVariant`](../../Assets/Scripts/Components/Controllers/APIStatusController.cs#L213)、[`ComboSDK.GetVersion`](../../Assets/Scripts/Components/Controllers/APIStatusController.cs#L252)、[`ComboSDK.GetVersionNative`](../../Assets/Scripts/Components/Controllers/APIStatusController.cs#L265) |
| AdManager | [`ComboSDK.PreloadAd`](../../Assets/Scripts/Components/Controllers/AdManager.cs#L47)、[`ComboSDK.ShowAd`](../../Assets/Scripts/Components/Controllers/AdManager.cs#L78) |
| ErrorTrackViewController | [`SentrySdk.CaptureMessage`](../../Assets/Scripts/Components/Controllers/ErrorTrackViewController.cs#L24)、[`SentrySdk.ConfigureScope`](../../Assets/Scripts/Components/Controllers/ErrorTrackViewController.cs#L31)、[`SentrySdk.PushScope`](../../Assets/Scripts/Components/Controllers/ErrorTrackViewController.cs#L29) |
| GamerManager | [`ComboSDK.OpenShortLink`](../../Assets/Scripts/Components/Controllers/GamerManager.cs#L40) |
| PlayerInfoViewController | [`ComboSDK.ContactSupport`](../../Assets/Scripts/Components/Controllers/PlayerInfoViewController.cs#L92)、[`ComboSDK.GetLoginInfo`](../../Assets/Scripts/Components/Controllers/PlayerInfoViewController.cs#L63)、[`ComboSDK.IsFeatureAvailable`](../../Assets/Scripts/Components/Controllers/PlayerInfoViewController.cs#L114)、[`ComboSDK.SeayooAccount.ChangePassword`](../../Assets/Scripts/Components/Controllers/PlayerInfoViewController.cs#L82)、[`ComboSDK.SeayooAccount.DeleteAccount`](../../Assets/Scripts/Components/Controllers/PlayerInfoViewController.cs#L87)、[`ComboSDK.SeayooAccount.ManageAccount`](../../Assets/Scripts/Components/Controllers/PlayerInfoViewController.cs#L77)、[`ComboSDK.SeayooAccount.UserId`](../../Assets/Scripts/Components/Controllers/PlayerInfoViewController.cs#L55) |
| ProductManager | [`ComboSDK.GetLoginInfo`](../../Assets/Scripts/Components/Controllers/ProductManager.cs#L191)、[`ComboSDK.IsFeatureAvailable`](../../Assets/Scripts/Components/Controllers/ProductManager.cs#L98)、[`ComboSDK.Purchase`](../../Assets/Scripts/Components/Controllers/ProductManager.cs#L139)、[`ComboSDK.ReportDouyinCustomEvent`](../../Assets/Scripts/Components/Controllers/ProductManager.cs#L189)、[`GameClient.CreateOrder`](../../Assets/Scripts/Components/Controllers/ProductManager.cs#L133)、[`GameClient.GetLimitProduct`](../../Assets/Scripts/Components/Controllers/ProductManager.cs#L26)、[`GameClient.GetListProduct`](../../Assets/Scripts/Components/Controllers/ProductManager.cs#L27)、[`GameClient.GetProductImg`](../../Assets/Scripts/Components/Controllers/ProductManager.cs#L66) |
| RankManager | [`ComboSDK.Complain`](../../Assets/Scripts/Components/Controllers/RankManager.cs#L159) |
| ReportDataManager | [`ComboSDK.GetDistro`](../../Assets/Scripts/Components/Controllers/ReportDataManager.cs#L118)、[`ComboSDK.GetLoginInfo`](../../Assets/Scripts/Components/Controllers/ReportDataManager.cs#L65)、[`ComboSDK.GetVariant`](../../Assets/Scripts/Components/Controllers/ReportDataManager.cs#L119)、[`ComboSDK.PromoPseudoPurchase`](../../Assets/Scripts/Components/Controllers/ReportDataManager.cs#L244)、[`GameClient.ReportEvent`](../../Assets/Scripts/Components/Controllers/ReportDataManager.cs#L213) |
| SettingViewController | [`ComboSDK.GetLoginInfo`](../../Assets/Scripts/Components/Controllers/SettingViewController.cs#L98)、[`ComboSDK.Logout`](../../Assets/Scripts/Components/Controllers/SettingViewController.cs#L28)、[`ComboSDK.OpenAppSettings`](../../Assets/Scripts/Components/Controllers/SettingViewController.cs#L76)、[`ComboSDK.OpenGameUrl`](../../Assets/Scripts/Components/Controllers/SettingViewController.cs#L81)、[`ComboSDK.ResetGuest`](../../Assets/Scripts/Components/Controllers/SettingViewController.cs#L86)、[`GameClient.Logout`](../../Assets/Scripts/Components/Controllers/SettingViewController.cs#L40) |
| SharePlatformViewController | [`ComboSDK.GetAvailableShareTargets`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L223)、[`ComboSDK.Share`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L195) |
| ShortLinkViewController | [`ComboSDK.OpenShortLink`](../../Assets/Scripts/Components/Controllers/ShortLinkViewController.cs#L43) |
| UpdateGameViewController | [`ComboSDK.UpdateApp`](../../Assets/Scripts/Components/Controllers/UpdateGameViewController.cs#L29) |
| MetaInfo | [`ComboSDK.GetDeviceId`](../../Assets/Scripts/Components/MetaInfo.cs#L29)、[`ComboSDK.GetDistro`](../../Assets/Scripts/Components/MetaInfo.cs#L30)、[`ComboSDK.GetGameId`](../../Assets/Scripts/Components/MetaInfo.cs#L30)、[`ComboSDK.GetSubvariant`](../../Assets/Scripts/Components/MetaInfo.cs#L32)、[`ComboSDK.GetVariant`](../../Assets/Scripts/Components/MetaInfo.cs#L32)、[`ComboSDK.GetVersion`](../../Assets/Scripts/Components/MetaInfo.cs#L30)、[`ComboSDK.GetVersionNative`](../../Assets/Scripts/Components/MetaInfo.cs#L30) |
| QuitGameController | [`ComboSDK.IsFeatureAvailable`](../../Assets/Scripts/Components/QuitGameController.cs#L35)、[`ComboSDK.Quit`](../../Assets/Scripts/Components/QuitGameController.cs#L38) |
| ComplainParameterView | [`ComboSDK.Complain`](../../Assets/Scripts/Components/Views/ComplainParameterView.cs#L142)、[`GameClient.GetComplainTargets`](../../Assets/Scripts/Components/Views/ComplainParameterView.cs#L61) |
| ComplainView | [`ComboSDK.GetLoginInfo`](../../Assets/Scripts/Components/Views/ComplainView.cs#L177)、[`ComboSDK.IsFeatureAvailable`](../../Assets/Scripts/Components/Views/ComplainView.cs#L171)、[`ComboSDK.SeayooAccount.UserId`](../../Assets/Scripts/Components/Views/ComplainView.cs#L173) |
| LanguageView | [`ComboSDK.LanguageCode`](../../Assets/Scripts/Components/Views/LanguageView.cs#L17)、[`ComboSDK.LanguagePreference`](../../Assets/Scripts/Components/Views/LanguageView.cs#L18) |
| PlayerInfoView | [`GameClient.UpdateRoleLevel`](../../Assets/Scripts/Components/Views/PlayerInfoView.cs#L114) |
| RoleSelectView | [`GameClient.CreateRole`](../../Assets/Scripts/Components/Views/RoleSelectView.cs#L60) |
| SelectView | [`GameClient.DeleteRole`](../../Assets/Scripts/Components/Views/SelectView.cs#L66)、[`GameClient.GetRolesList`](../../Assets/Scripts/Components/Views/SelectView.cs#L127) |
| ServerView | [`GameClient.GetServerList`](../../Assets/Scripts/Components/Views/ServerView.cs#L26) |
| WebViewParameterView | [`ComboSDK.OpenAnnouncements`](../../Assets/Scripts/Components/Views/WebViewParameterView.cs#L86)、[`ComboSDK.RedeemGiftCode`](../../Assets/Scripts/Components/Views/WebViewParameterView.cs#L128) |
| WebSocketComponent | [`ComboSDK.GetGameId`](../../Assets/Scripts/Components/WebSocketComponent.cs#L22)、[`ComboSDK.GetLoginInfo`](../../Assets/Scripts/Components/WebSocketComponent.cs#L22)、[`GameClient.GetClientEndPoint`](../../Assets/Scripts/Components/WebSocketComponent.cs#L21) |
| HttpDnsWebRequest | [`HttpDns.ResolveSync`](../../Assets/Scripts/Foundations/Networking/HttpDnsWebRequest.cs#L204) |
| HttpDnsWebSocket | [`HttpDns.ResolveSync`](../../Assets/Scripts/Foundations/Networking/HttpDnsWebSocket.cs#L226) |
| Game | [`ComboSDK.CheckAnnouncements`](../../Assets/Scripts/Game.cs#L186)、[`ComboSDK.GetAnnouncements`](../../Assets/Scripts/Game.cs#L105)、[`ComboSDK.GetLoginInfo`](../../Assets/Scripts/Game.cs#L25) |
| GameClient | [`ComboSDK.GetGameId`](../../Assets/Scripts/GameClient.cs#L370)、[`GameClient.endpoint`](../../Assets/Scripts/GameClient.cs#L371)、[`GameClient.gameId`](../../Assets/Scripts/GameClient.cs#L370) |
| GameManager | [`ComboSDK.GetDistro`](../../Assets/Scripts/GameData/GameManager.cs#L86)、[`GameClient.GetDomains`](../../Assets/Scripts/GameData/GameManager.cs#L87)、[`GameClient.GetGameConfig`](../../Assets/Scripts/GameData/GameManager.cs#L64) |
| Player | [`ComboSDK.ReportCreateRole`](../../Assets/Scripts/GameData/Player.cs#L21)、[`ComboSDK.ReportEnterGame`](../../Assets/Scripts/GameData/Player.cs#L8) |
| HttpDnsEarlyTest | [`ComboSDK.IsFeatureAvailable`](../../Assets/Scripts/HttpDnsEarlyTest.cs#L38)、[`HttpDns.ResolveSync`](../../Assets/Scripts/HttpDnsEarlyTest.cs#L47) |
| HttpDnsTest | [`ComboSDK.IsFeatureAvailable`](../../Assets/Scripts/HttpDnsTest.cs#L45)、[`HttpDns.Resolve`](../../Assets/Scripts/HttpDnsTest.cs#L57)、[`HttpDns.ResolveSync`](../../Assets/Scripts/HttpDnsTest.cs#L70) |
| Login | [`ComboSDK.CheckAnnouncements`](../../Assets/Scripts/Login.cs#L410)、[`ComboSDK.ContactSupport`](../../Assets/Scripts/Login.cs#L186)、[`ComboSDK.GetAnnouncements`](../../Assets/Scripts/Login.cs#L205)、[`ComboSDK.IsFeatureAvailable`](../../Assets/Scripts/Login.cs#L85)、[`ComboSDK.Login`](../../Assets/Scripts/Login.cs#L297)、[`ComboSDK.Logout`](../../Assets/Scripts/Login.cs#L148)、[`ComboSDK.OnKickOut`](../../Assets/Scripts/Login.cs#L32)、[`ComboSDK.UpdateApp`](../../Assets/Scripts/Login.cs#L170)、[`GameClient.Login`](../../Assets/Scripts/Login.cs#L277)、[`GameClient.Logout`](../../Assets/Scripts/Login.cs#L152)、[`TDAnalytics.Track`](../../Assets/Scripts/Login.cs#L305) |
| PlayerPanel | [`GameClient.GetPlayerItems`](../../Assets/Scripts/Panels/PlayerPanel.cs#L32) |

## 3. 动态入口检查索引

按脚本列出监听注册、事件接收、引擎前置初始化与手动 GUI 入口的源码位置。每行链接回注册点，适合审核老 Prefab 的运行时行为。另查 [APIStatusController 反射表](../../Assets/Scripts/Components/Controllers/APIStatusController.cs)、[返回键处理](../../Assets/Scripts/Components/QuitGameController.cs)、[Reporter](../../Assets/Unity-Logs-Viewer/Reporter/Reporter.cs)、[事件调度](../../Assets/Scripts/Foundations/Types/Event.cs) 和 [UI 创建入口](../../Assets/Scripts/Components/Controllers/UIController.cs)。

| 脚本 | 入口及行号 |
| --- | --- |
| APIStatusController | [`BindEvent L98`](../../Assets/Scripts/Components/Controllers/APIStatusController.cs#L98) |
| AdManager | [`BindEvent L21`](../../Assets/Scripts/Components/Controllers/AdManager.cs#L21)、[`BindEvent L27`](../../Assets/Scripts/Components/Controllers/AdManager.cs#L27)、[`BindEvent L115`](../../Assets/Scripts/Components/Controllers/AdManager.cs#L115) |
| GamerManager | [`BindEvent L18`](../../Assets/Scripts/Components/Controllers/GamerManager.cs#L18) |
| ProductManager | [`BindEvent L74`](../../Assets/Scripts/Components/Controllers/ProductManager.cs#L74) |
| ProductQuantityController | [`BindEvent L29`](../../Assets/Scripts/Components/Controllers/ProductQuantityController.cs#L29) |
| RankManager | [`BindEvent L144`](../../Assets/Scripts/Components/Controllers/RankManager.cs#L144) |
| ReportDataManager | [`BindEvent L37`](../../Assets/Scripts/Components/Controllers/ReportDataManager.cs#L37)、[`BindEvent L56`](../../Assets/Scripts/Components/Controllers/ReportDataManager.cs#L56)、[`BindEvent L72`](../../Assets/Scripts/Components/Controllers/ReportDataManager.cs#L72)、[`BindEvent L102`](../../Assets/Scripts/Components/Controllers/ReportDataManager.cs#L102)、[`BindEvent L130`](../../Assets/Scripts/Components/Controllers/ReportDataManager.cs#L130)、[`BindEvent L160`](../../Assets/Scripts/Components/Controllers/ReportDataManager.cs#L160)、[`BindEvent L182`](../../Assets/Scripts/Components/Controllers/ReportDataManager.cs#L182)、[`BindEvent L205`](../../Assets/Scripts/Components/Controllers/ReportDataManager.cs#L205) |
| SharePlatformViewController | [`AddListener L40`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L40)、[`AddListener L41`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L41)、[`AddListener L42`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L42)、[`AddListener L43`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L43)、[`AddListener L44`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L44)、[`AddListener L45`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L45)、[`AddListener L46`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L46)、[`AddListener L47`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L47)、[`AddListener L48`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L48)、[`AddListener L49`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L49)、[`AddListener L50`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L50)、[`AddListener L51`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L51)、[`BindEvent L71`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L71)、[`BindEvent L83`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L83)、[`BindEvent L96`](../../Assets/Scripts/Components/Controllers/SharePlatformViewController.cs#L96) |
| ShortLinkViewController | [`BindEvent L18`](../../Assets/Scripts/Components/Controllers/ShortLinkViewController.cs#L18) |
| DeepLinkHandler | [`RuntimeInitializeOnLoadMethod L11`](../../Assets/Scripts/Components/DeepLinkHandler.cs#L11)、[`deepLinkActivated L31`](../../Assets/Scripts/Components/DeepLinkHandler.cs#L31) |
| HyperlinkText | [`AddListener L81`](../../Assets/Scripts/Components/HyperlinkText.cs#L81)、[`OnPointerClick L186`](../../Assets/Scripts/Components/HyperlinkText.cs#L186) |
| InputFieldWithHistory | [`AddListener L20`](../../Assets/Scripts/Components/InputFieldWithHistory.cs#L20)、[`AddListener L21`](../../Assets/Scripts/Components/InputFieldWithHistory.cs#L21) |
| TabButton | [`OnPointerClick L27`](../../Assets/Scripts/Components/TabButton.cs#L27) |
| APICellView | [`BindEvent L58`](../../Assets/Scripts/Components/Views/APICellView.cs#L58) |
| APIStatusView | [`AddListener L15`](../../Assets/Scripts/Components/Views/APIStatusView.cs#L15) |
| AlertView | [`AddListener L66`](../../Assets/Scripts/Components/Views/AlertView.cs#L66)、[`AddListener L67`](../../Assets/Scripts/Components/Views/AlertView.cs#L67)、[`AddListener L73`](../../Assets/Scripts/Components/Views/AlertView.cs#L73) |
| AnnouncementCellView | [`AddListener L24`](../../Assets/Scripts/Components/Views/AnnouncementCellView.cs#L24) |
| AnnouncementView | [`AddListener L46`](../../Assets/Scripts/Components/Views/AnnouncementView.cs#L46)、[`BindEvent L90`](../../Assets/Scripts/Components/Views/AnnouncementView.cs#L90) |
| CategoryItemView | [`AddListener L15`](../../Assets/Scripts/Components/Views/CategoryItemView.cs#L15) |
| CategoryView | [`AddListener L14`](../../Assets/Scripts/Components/Views/CategoryView.cs#L14) |
| ChangeTimeView | [`AddListener L20`](../../Assets/Scripts/Components/Views/ChangeTimeView.cs#L20)、[`AddListener L21`](../../Assets/Scripts/Components/Views/ChangeTimeView.cs#L21)、[`BindEvent L31`](../../Assets/Scripts/Components/Views/ChangeTimeView.cs#L31) |
| ComplainContextRow | [`AddListener L17`](../../Assets/Scripts/Components/Views/ComplainContextRow.cs#L17)、[`AddListener L18`](../../Assets/Scripts/Components/Views/ComplainContextRow.cs#L18) |
| ComplainParameterView | [`AddListener L33`](../../Assets/Scripts/Components/Views/ComplainParameterView.cs#L33)、[`AddListener L34`](../../Assets/Scripts/Components/Views/ComplainParameterView.cs#L34)、[`AddListener L35`](../../Assets/Scripts/Components/Views/ComplainParameterView.cs#L35)、[`AddListener L36`](../../Assets/Scripts/Components/Views/ComplainParameterView.cs#L36) |
| ComplainView | [`AddListener L31`](../../Assets/Scripts/Components/Views/ComplainView.cs#L31)、[`AddListener L32`](../../Assets/Scripts/Components/Views/ComplainView.cs#L32) |
| ErrorTrackView | [`AddListener L20`](../../Assets/Scripts/Components/Views/ErrorTrackView.cs#L20)、[`AddListener L21`](../../Assets/Scripts/Components/Views/ErrorTrackView.cs#L21)、[`AddListener L22`](../../Assets/Scripts/Components/Views/ErrorTrackView.cs#L22)、[`AddListener L23`](../../Assets/Scripts/Components/Views/ErrorTrackView.cs#L23) |
| LanguageView | [`AddListener L20`](../../Assets/Scripts/Components/Views/LanguageView.cs#L20)、[`AddListener L21`](../../Assets/Scripts/Components/Views/LanguageView.cs#L21)、[`AddListener L22`](../../Assets/Scripts/Components/Views/LanguageView.cs#L22) |
| MailCellView | [`AddListener L17`](../../Assets/Scripts/Components/Views/MailCellView.cs#L17) |
| MailView | [`AddListener L52`](../../Assets/Scripts/Components/Views/MailView.cs#L52)、[`AddListener L53`](../../Assets/Scripts/Components/Views/MailView.cs#L53)、[`AddListener L54`](../../Assets/Scripts/Components/Views/MailView.cs#L54)、[`BindEvent L122`](../../Assets/Scripts/Components/Views/MailView.cs#L122)、[`BindEvent L130`](../../Assets/Scripts/Components/Views/MailView.cs#L130) |
| PlayerInfoView | [`AddListener L43`](../../Assets/Scripts/Components/Views/PlayerInfoView.cs#L43)、[`AddListener L44`](../../Assets/Scripts/Components/Views/PlayerInfoView.cs#L44)、[`AddListener L45`](../../Assets/Scripts/Components/Views/PlayerInfoView.cs#L45)、[`AddListener L46`](../../Assets/Scripts/Components/Views/PlayerInfoView.cs#L46)、[`AddListener L47`](../../Assets/Scripts/Components/Views/PlayerInfoView.cs#L47)、[`AddListener L48`](../../Assets/Scripts/Components/Views/PlayerInfoView.cs#L48)、[`AddListener L49`](../../Assets/Scripts/Components/Views/PlayerInfoView.cs#L49)、[`AddListener L50`](../../Assets/Scripts/Components/Views/PlayerInfoView.cs#L50) |
| ProductDescView | [`AddListener L17`](../../Assets/Scripts/Components/Views/ProductDescView.cs#L17)、[`AddListener L18`](../../Assets/Scripts/Components/Views/ProductDescView.cs#L18) |
| ProductQuantityView | [`AddListener L25`](../../Assets/Scripts/Components/Views/ProductQuantityView.cs#L25)、[`AddListener L26`](../../Assets/Scripts/Components/Views/ProductQuantityView.cs#L26)、[`BindEvent L36`](../../Assets/Scripts/Components/Views/ProductQuantityView.cs#L36) |
| ProductView | [`BindEvent L47`](../../Assets/Scripts/Components/Views/ProductView.cs#L47) |
| RankView | [`AddListener L14`](../../Assets/Scripts/Components/Views/RankView.cs#L14) |
| RoleSelectView | [`AddListener L27`](../../Assets/Scripts/Components/Views/RoleSelectView.cs#L27)、[`AddListener L40`](../../Assets/Scripts/Components/Views/RoleSelectView.cs#L40)、[`AddListener L41`](../../Assets/Scripts/Components/Views/RoleSelectView.cs#L41)、[`AddListener L42`](../../Assets/Scripts/Components/Views/RoleSelectView.cs#L42)、[`BindEvent L82`](../../Assets/Scripts/Components/Views/RoleSelectView.cs#L82)、[`BindEvent L91`](../../Assets/Scripts/Components/Views/RoleSelectView.cs#L91) |
| RoleView | [`AddListener L14`](../../Assets/Scripts/Components/Views/RoleView.cs#L14) |
| SelectView | [`AddListener L35`](../../Assets/Scripts/Components/Views/SelectView.cs#L35)、[`AddListener L36`](../../Assets/Scripts/Components/Views/SelectView.cs#L36)、[`AddListener L37`](../../Assets/Scripts/Components/Views/SelectView.cs#L37)、[`BindEvent L93`](../../Assets/Scripts/Components/Views/SelectView.cs#L93)、[`BindEvent L103`](../../Assets/Scripts/Components/Views/SelectView.cs#L103)、[`BindEvent L112`](../../Assets/Scripts/Components/Views/SelectView.cs#L112) |
| ServerButtonView | [`AddListener L25`](../../Assets/Scripts/Components/Views/ServerButtonView.cs#L25) |
| ServerView | [`AddListener L23`](../../Assets/Scripts/Components/Views/ServerView.cs#L23)、[`AddListener L24`](../../Assets/Scripts/Components/Views/ServerView.cs#L24)、[`BindEvent L102`](../../Assets/Scripts/Components/Views/ServerView.cs#L102) |
| SettingView | [`AddListener L46`](../../Assets/Scripts/Components/Views/SettingView.cs#L46)、[`AddListener L47`](../../Assets/Scripts/Components/Views/SettingView.cs#L47)、[`AddListener L48`](../../Assets/Scripts/Components/Views/SettingView.cs#L48)、[`AddListener L49`](../../Assets/Scripts/Components/Views/SettingView.cs#L49)、[`AddListener L50`](../../Assets/Scripts/Components/Views/SettingView.cs#L50)、[`AddListener L51`](../../Assets/Scripts/Components/Views/SettingView.cs#L51)、[`AddListener L52`](../../Assets/Scripts/Components/Views/SettingView.cs#L52)、[`AddListener L53`](../../Assets/Scripts/Components/Views/SettingView.cs#L53)、[`AddListener L54`](../../Assets/Scripts/Components/Views/SettingView.cs#L54)、[`AddListener L55`](../../Assets/Scripts/Components/Views/SettingView.cs#L55) |
| ShareContentView | [`AddListener L54`](../../Assets/Scripts/Components/Views/ShareContentView.cs#L54)、[`AddListener L55`](../../Assets/Scripts/Components/Views/ShareContentView.cs#L55)、[`AddListener L63`](../../Assets/Scripts/Components/Views/ShareContentView.cs#L63)、[`AddListener L81`](../../Assets/Scripts/Components/Views/ShareContentView.cs#L81)、[`AddListener L94`](../../Assets/Scripts/Components/Views/ShareContentView.cs#L94) |
| SharePlatformView | [`AddListener L14`](../../Assets/Scripts/Components/Views/SharePlatformView.cs#L14) |
| ShopView | [`AddListener L16`](../../Assets/Scripts/Components/Views/ShopView.cs#L16) |
| ShortLinkView | [`AddListener L17`](../../Assets/Scripts/Components/Views/ShortLinkView.cs#L17)、[`AddListener L18`](../../Assets/Scripts/Components/Views/ShortLinkView.cs#L18) |
| SlotView | [`AddListener L36`](../../Assets/Scripts/Components/Views/SlotView.cs#L36) |
| StatusView | [`AddListener L17`](../../Assets/Scripts/Components/Views/StatusView.cs#L17)、[`AddListener L18`](../../Assets/Scripts/Components/Views/StatusView.cs#L18) |
| SystemShareView | [`AddListener L20`](../../Assets/Scripts/Components/Views/SystemShareView.cs#L20)、[`AddListener L21`](../../Assets/Scripts/Components/Views/SystemShareView.cs#L21)、[`AddListener L22`](../../Assets/Scripts/Components/Views/SystemShareView.cs#L22)、[`AddListener L23`](../../Assets/Scripts/Components/Views/SystemShareView.cs#L23) |
| TaskView | [`AddListener L21`](../../Assets/Scripts/Components/Views/TaskView.cs#L21) |
| UpdateGameView | [`AddListener L35`](../../Assets/Scripts/Components/Views/UpdateGameView.cs#L35)、[`AddListener L40`](../../Assets/Scripts/Components/Views/UpdateGameView.cs#L40)、[`AddListener L47`](../../Assets/Scripts/Components/Views/UpdateGameView.cs#L47) |
| WebViewParameterView | [`AddListener L31`](../../Assets/Scripts/Components/Views/WebViewParameterView.cs#L31)、[`AddListener L32`](../../Assets/Scripts/Components/Views/WebViewParameterView.cs#L32)、[`AddListener L33`](../../Assets/Scripts/Components/Views/WebViewParameterView.cs#L33) |
| HttpDnsWebRequest | [`RuntimeInitializeOnLoadMethod L81`](../../Assets/Scripts/Foundations/Networking/HttpDnsWebRequest.cs#L81) |
| Game | [`BindEvent L156`](../../Assets/Scripts/Game.cs#L156)、[`BindEvent L166`](../../Assets/Scripts/Game.cs#L166) |
| GameClient | [`RuntimeInitializeOnLoadMethod L365`](../../Assets/Scripts/GameClient.cs#L365) |
| GameManager | [`RuntimeInitializeOnLoadMethod L19`](../../Assets/Scripts/GameData/GameManager.cs#L19) |
| HttpDnsEarlyTest | [`RuntimeInitializeOnLoadMethod L34`](../../Assets/Scripts/HttpDnsEarlyTest.cs#L34) |
| HttpDnsTest | [`OnGUI L35`](../../Assets/Scripts/HttpDnsTest.cs#L35) |
| Login | [`RuntimeInitializeOnLoadMethod L29`](../../Assets/Scripts/Login.cs#L29)、[`BindEvent L96`](../../Assets/Scripts/Login.cs#L96)、[`BindEvent L240`](../../Assets/Scripts/Login.cs#L240)、[`BindEvent L390`](../../Assets/Scripts/Login.cs#L390) |
| PlayerPanel | [`BindEvent L25`](../../Assets/Scripts/Panels/PlayerPanel.cs#L25) |

## 4. 复核方式

从仓库根目录运行以下只读命令，先核查是否有漏扫资产，再核查同名方法背后的目标、对应脚本和动态监听。重命名、拆分和数量变化均须回到原用例复核。

```sh
git rev-parse HEAD
git ls-files 'Assets/Scenes/*.unity' 'Assets/Resources/Prefabs/*.prefab'
rg -n -B 2 'm_MethodName: .' Assets/Scenes Assets/Resources/Prefabs
rg -n 'AddListener|BindEvent|RuntimeInitializeOnLoadMethod|OnGUI|deepLinkActivated|OnPointer' Assets/Scripts
rg -n 'ComboSDK\.|HttpDns\.|GameClient\.|TDAnalytics\.|SentrySdk\.' Assets/Scripts -g '*.cs'
```

序列化目标查找方法：从事件块 m_Target 读取 fileID。0 记为空，带外部 GUID 的按 .meta 查资源，其余在同一资产查同编号组件，再按 m_Script 的 GUID 映射脚本。由事件所属组件的 m_GameObject 指向节点。原始搜索会命中注释与重复记录，不能直接换算成功能通过率。
