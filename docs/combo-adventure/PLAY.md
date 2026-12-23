# Combo Adventure 游戏与 SDK 测试

## 登录与进入游戏

1. 启动 `outputs/Combo Adventure.app`，直接进入 SDK 登录流程。首次启动沿用原自动登录逻辑。若需要手动登录，点「登录」并完成账号验证。登录前的公告、短链接、客服和窗口测试保留在原页。
2. 选择服务器、角色，点击「进入游戏」。已设为经典首屏时，点顶部「返回冒险」。在「设置 → 登录后首屏」选择以后默认进冒险大厅或经典测试面板。无需选服的发行版本沿用原默认角色。
3. 从大厅右下角或按 **F1** 打开独立工具箱。可直接打开经典面板、API 状态检测，或从「功能与 API 索引」按功能名、`Purchase`、`ShowAd`、`Share` 等查找。原面板的手动输入、特殊测试及原本就有的本地公告测试均保留。「本次操作」可复制本次游戏内操作记录。
4. 「设置 → 账号与 SDK 设置 → 登出」成功后留在手动登录页。关闭原设置窗口会回到原经典面板，从顶部「返回冒险」回到游戏。

Mac 包可用 Tab 和回车选择主要按钮。选服页数字键 1～9 对应可见的大区。没有角色时 Tab 可定位到添加角色的空位。角色存档按服务地址、游戏、账号、区服和角色分开。旧本地试玩档与旧模拟分区保留在磁盘，新版不读取或合并其中的奖励和购买记录。

## 支付入口

| 入口 | 操作及预期结果 |
| --- | --- |
| 大厅 → 机体商店 | 查看迅翼、铁甲，可免费试驾 30 秒。试驾不计成绩，不触发广告或上报。已拥有的机体直接装备。 |
| 未拥有的机体 → 提前解锁 | 目录和背包同步成功且符合购买条件时显示价格。点击先进入商品确认页，取消不会下单。恢复购买只刷新服务器记录。 |
| 机体商店顶部 → 更多商品 | 打开补给商店，即使机体已全部解锁也能进入。查看全部商品、常规补给、限购专区、已购商品和「1 元以内」。翻页或刷新背包。点价格查看商品 ID、商品名、金额及当前角色。 |
| 补给商店 → 原商城 | 测试完整原始商品目录。也可用 F1 → 功能与 API 索引 → 商城与支付，测试数量、描述和兑换等参数。 |

**确认页的「去支付」会发起真实订单并调用 `ComboSDK.Purchase`，可能产生真实费用。** 每次购买数量为 1。按游戏服背包确认到账，支付回调本身不解锁机体。普通补给按商品 ID 计入账号测试背包，和冒险零件分开。状态待核实时请先刷新，避免重复付款。

补给商店展示服务端下发的当前平台适用、可内购、人民币计价且 ID 唯一的商品。机体权益沿用既有 Demo 桌面测试环境。迅翼对应 `limit_01`，铁甲对应 `limit_06`，两项配置价均为 6.00 元。仅在 Standalone、`https://combo-demo.dev.seayoo.com`、`demo`、`windows` 同时匹配、商品信息一致时开放该映射。机体也能依次通关前两关免费获得。购买机体不会跳过关卡。

## 其他游戏内入口

| 入口 | 行为与限制 |
| --- | --- |
| 头像、右上角设置 | 账号管理、驾驶员档案、帮助与客服。仅在 SDK 支持时打开在线客服。 |
| 左侧信封 | 基地来信、活动公告、原邮箱与附件。游戏服零件与原邮箱附件分别领取。 |
| 左侧礼盒 → 兑换补给 | 输入礼包码提交。实际奖励以服务端或邮件为准。原参数表单仍在工具箱。 |
| 普通战斗损毁、结算 | 支持激励广告且已配置专用广告位和验奖服务时，提供一次半血复活、一次基础零件翻倍。每日挑战不允许复活。手动广告测试仍走原任务及测试金币流程。 |
| 结算 → 上报本局 | 普通结算可手动提交真实 `round_end`。翻倍或重新提交排行的按钮优先。每局最多上报一次，调试局不开放。游戏服应答仅说明接口接收，不能证明下游已入库。原独立手动测试在「设置与上报」。 |
| F2 每日挑战 | 北京时间零点切换关卡及指定机体，固定波次、零强化、无调试。计当日最高分，不改变普通关卡和机体解锁。 |
| F3 个人纪录或排行榜 | 未开启服务时只显示当前角色真实个人成绩。开启后可查看本服榜、挑战其他玩家及按渠道能力进入举报流程。 |
| F4 战绩分享或结算 → 战绩卡 | 选择最佳、最近一局、当前局或邀请。可导出 PNG、复制文案、粘贴邀请及接受挑战。每日邀请仅当天有效。 |

### 分享渠道

战绩卡与原面板通过 `ComboSDK.GetAvailableShareTargets()` 确定入口。Android、iOS 装配对应模块后，可从「渠道分享」选择微信会话、朋友圈、收藏，或抖音编辑、发布、好友。选择目标后通过 `ComboSDK.Share(ImageShareOptions)` 发起图片分享。目标可见不保证第三方应用已经安装或发送成功。真机还需检查授权、取消、回调和实际落地。Mac Standalone 的目标列表为空，提供真实保存图片与复制文案。当前 Mac SDK 也没有激励广告展示实现。

挑战链接格式为 `combo-adventure://challenge/v1/关卡编号/目标分[/日期]`，关卡编号为 1 至 3。进入大厅后预览链接，确认后才开局。macOS、iOS 工程已注册 scheme，其他平台依赖渠道包配置，也可手动粘贴邀请。

## 完成一局

- 点击「开始冒险」或按空格、回车。用 WASD、方向键、鼠标拖动或触屏拖动来移动。武器自动瞄准，离开红色预警区域并拾取掉落物。升级时点卡片或按 1、2、3。
- 冒险菜单可以用 Tab、Shift + Tab 或方向键移动青色选框，回车确认，Esc 返回。搜索页保留方向键编辑文字。大厅、暂停页或设置页按 F1 可直接打开 SDK 工具箱。经典面板沿用原生 UI 和原来的操作方式。
- 开局倒计时 180 秒。前 120 秒生存，最后 60 秒内击败首领。生命耗尽可选择结束，配置了有效广告位时可复活一次。到时未击败首领判负。
- 暂停按钮、P 或 Esc 可暂停。切到后台时正在进行的战斗自动暂停。暂停页可进工具箱，返回后主动继续，倒数 3 秒恢复。切账号、切角色或离开场景会结束未结算对局。
- 晨光基地、风暴峡谷、星环核心依次开放。通关前两关分别解锁迅翼、铁甲。机体攻击和生命各可强化 5 次，每级提高 4%，切换机体保留强化。零件来自结算和大厅礼盒中的任务。任务奖励只领取一次。
- 结算页可再来一局、进入下一关、强化或生成战绩卡。没有渠道分享时，保存到 `Application.persistentDataPath/Adventure/Cards/` 并复制路径。也可以复制邀请文案。
- 「暂停 → 战斗调试」提供升级、召唤首领、死亡、胜利。使用任一调试后，该局不计进度、不发零件，也不自动上报。

### 冒险服务

[配套 Demo 服务端](../../../../demo/adventure/README.md) 的冒险接口默认关闭。启用后按对局 ID 去重，校验角色、日期、得分和复活授权。次日按排名发放零件，冠军 100、其余前三 60、其余前十 30、其他参与者 10。未启用时不发排名奖，也不生成虚构对手。现有登录、角色、商城及 SDK 测试接口使用各自的真实配置。

### 渠道配置

常规包继续使用现有 Builder 和 SDK 配置。分享目标来自 SDK。广告位及广告能力依赖发行版本和宿主配置。配置请求失败可从工具箱重试。未配置 Build Key 时需用正确的构建参数重新打包。

如需启用游戏专用广告位或自动上报，使用 `Assets → Create → Combo → Adventure SDK Settings` 创建 `Assets/Resources/Adventure/AdventureSdkSettings.asset`。未随源码写入测试账号、专用广告位或上报环境。

| 字段 | 取值与限制 |
| --- | --- |
| gameId、distro | 必须分别与 SDK 当前游戏和发行版本完全匹配。 |
| revivePlacement、reviveScenario | 复活广告位和场景。Android、iOS 非 Editor 包有广告能力且广告位不为空时可用。 |
| doublePlacement、doubleScenario | 结算翻倍广告位和场景。只翻倍本局基础零件，不增加测试金币。 |
| sendRoundEnd、reportEndpoint、matchType | 确认服务端字段和环境后开启。地址要与 GameClient 的 Demo 服务地址一致，匹配类型沿用手动上报的 0 或 1。已提交不代表已入库。 |

真实激励广告还需启用上述冒险服务，匹配服务端的两项专用广告位。原生广告桥共用单个展示回调。适配器串行调用，收到关闭后额外等 5 秒，整体展示等待上限 120 秒。玩法收到奖励时发起验奖，关闭后等待验奖最多 30 秒。原生结果没有请求 ID，若旧请求在超时且下一次展示已开始后才返回，当前接口无法可靠区分归属。该跨请求时序未实测。启用专用广告前应在目标渠道验证延迟、取消、切后台、切账号、重复回调。

## 构建和验证

工程版本在 [ProjectVersion](../../ProjectSettings/ProjectVersion.txt)。需先按宿主工程准备本地 Combo SDK。Standalone 需项目 Jenkinsfile.windows 中指定的 Vuplex 依赖，Mac 还需其中的原生 bundle 和可执行的 Chromium helper。SDK、Vuplex 和包参数沿用原仓库依赖管理，不纳入本次游戏资源。

Mac 本机构建使用 Mono，单次构建关闭托管代码裁剪，结束后恢复工程原值。Mono 会按 `machine.config` 里的类型名加载所有请求协议。少一个协议的实现就可能导致 HTTPS 登录请求创建失败。打包后运行下方网络检查，再按[登录回归步骤](../../Tests/AdventurePlayer/README.md#mac-成品包登录回归)验证真实账号和角色。

在仓库根目录，使用单独的 Unity 工程副本可避免构建时的自动资源导入影响开发环境。以下命令使用本机安装版本。

```sh
UNITY=/Applications/Unity/Hub/Editor/2021.3.45f1c1/Unity.app/Contents/MacOS/Unity
mkdir -p outputs
ADVENTURE_OUTPUT="$PWD/outputs/Combo Adventure.app" "$UNITY" \
  -batchmode -nographics -quit -projectPath "$PWD" -buildTarget osxuniversal \
  -executeMethod AdventureBuild.BuildMac -logFile "$PWD/outputs/adventure-build.log"
bash Tools/finish-adventure-mac.sh "$PWD/outputs/Combo Adventure.app"
bash Tests/AdventurePlayer/check-mac-network.sh "$UNITY" "$PWD/outputs/Combo Adventure.app"

python3 Tests/SDKBaseline/check.py
bash Tests/test-complain-form.sh
bash Tests/AdventureSdk/test.sh
bash Tests/AdventureService/test.sh
bash Tests/AdventureSave/test.sh
bash Tests/AdventureLogout/test.sh
bash Tests/AdventureStore/test.sh
bash Tests/AdventureSim/test.sh --balance
```

[本次验证记录](verification.md) · [客户端验收脚本与复现](../../Tests/AdventurePlayer/README.md) · [743 条静态基线](../../Tests/SDKBaseline/README.md) · [人工回归矩阵](sdk-regression.md) · [美术来源](art-prompts.md)

静态检查覆盖场景、预制体、监听、API 和相关枚举。单元测试中的广告、分享、上报和存档原生接口使用替身。实际登录、支付、广告展示及奖励顺序、渠道分享、WebView、推送和上报入库依赖有效配置与设备，需按回归矩阵另验。
