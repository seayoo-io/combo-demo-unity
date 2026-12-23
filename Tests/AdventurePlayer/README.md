# Unity Player 验收

在具有图形桌面的 Mac 上运行。工程副本需保留本地 SDK、桌面 Vuplex 依赖和相关工程配置。仅在临时副本中引入验收脚本。副本应位于工程目录外，且未在编辑器中打开。

```bash
set -euo pipefail
UNITY=/Applications/Unity/Hub/Editor/2021.3.45f1c1/Unity.app/Contents/MacOS/Unity
work=$(mktemp -d)
mkdir -p "$work/host" "$work/test" "$work/final" "$work/screens"
cp -Rc Assets Packages ProjectSettings "$work/host/"
cp Tests/AdventurePlayer/Acceptance.cs "$work/host/Assets/"
cp Tests/AdventurePlayer/VerifyBuild.cs "$work/host/Assets/Editor/"
ADVENTURE_CHECK_DIR="$work/test" ADVENTURE_OUTPUT="$work/final/Combo Adventure.app" \
  "$UNITY" -batchmode -nographics -quit -projectPath "$work/host" -buildTarget osxuniversal \
  -executeMethod VerifyBuild.Run -logFile "$work/build.log"
grep -Fx ADVENTURE_TEST_BUILD_OK "$work/build.log"
grep -Fx ADVENTURE_RELEASE_BUILD_OK "$work/build.log"
for target in Android iOS WebGL StandaloneWindows64; do
  grep -Fx "ADVENTURE_COMPILE $target True" "$work/build.log"
done
for dir in test final; do
  bash Tools/finish-adventure-mac.sh "$work/$dir/Combo Adventure.app"
  bash Tests/AdventurePlayer/check-mac-network.sh "$UNITY" "$work/$dir/Combo Adventure.app"
done
ADVENTURE_SMOKE_DIR="$work/screens" \
  "$work/test/Combo Adventure.app/Contents/MacOS/Combo Adventure" \
  -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "$work/player.log"
grep -Fx ADVENTURE_TRIAL_SMOKE_OK "$work/player.log"
grep -Fx ADVENTURE_BASE_SMOKE_OK "$work/player.log"
grep -Fx ADVENTURE_AD_SMOKE_OK "$work/player.log"
grep -Fx ADVENTURE_DAILY_SOCIAL_SMOKE_OK "$work/player.log"
grep -Fx ADVENTURE_PLAYER_SMOKE_OK "$work/player.log"
grep -Fx ADVENTURE_STORE_FIXTURE_OK "$work/player.log"
grep -Fx ADVENTURE_PANEL_SMOKE_OK "$work/player.log"
grep -Fx ADVENTURE_CLASSIC_SMOKE_OK "$work/player.log"
```

只有带 `ADVENTURE_SMOKE` 且设置了截图目录的验收包才会自动运行。交付包不定义此符号。两个包都定义 `COMBO_ADVENTURE_MAC`。

- 在临时工程中验证首场景是 Login，交付包没有跳过登录的入口。验收脚本仅在隔离环境阻止登录请求，加载 Game 测试场景，使用临时角色和独立存档。禁止把验收程序集复制进交付包。
- 使用实际按钮命中区域验证战斗、机库、试驾、补给分页入口、锁关、每日挑战、外观、存档、分享卡导出、邀请、跨日清理和角色隔离。验证缺少真实服务时不会凭空生成商品、来信、名次、复活、双倍和分享结果。测试后恢复剪贴板文本。
- 商品替身仅用于测试取消、确认、防重和到账逻辑。原经典面板检查战斗暂停和返回、API 搜索、原商城六个分类、公告及礼包码表单。验收包不下单。另用桌面对象测试 WebView 关闭和票据日志脱敏。
- 最后检查四个目标平台的 Unity 脚本编译记录。测试端的脚本编译不进行原生链接、签名、渠道装配或设备安装。
- 截图和日志可能包含设备信息。仅在本机查看，勿将原始日志和经典面板截图随包发布。

## Mac 成品包登录回归

1. 对交付包运行 `bash Tests/AdventurePlayer/check-mac-network.sh "$UNITY" "outputs/Combo Adventure.app"`。必须看到 `ADVENTURE_MAC_NETWORK_OK`。脚本核对实际载入的 System.dll 和 machine.config，创建 HTTP 和 HTTPS 请求，并检查配置中每个请求和认证处理类是否能实例化。只在本机创建对象，不发请求。
2. 启动交付包，确认直接进入 SDK 登录流程，使用有效测试账号登录。分别核对 SDK 登录、游戏客户端登录和游戏配置加载。进度条结束不能证明登录成功。
3. 点击「进入游戏」，或选择服务器和已有角色后进入。若需验证创建角色，先核实目标区服和空位，创建一次并检查服务器刷新的角色列表。确认加载 Game 场景、在线冒险大厅和经典 SDK 面板，检查玩家物品请求和 WebSocket 连接。
4. 从大厅的工具箱打开「API 状态检测」，进入检测列表并滚动查看全部 8 项，等异步调用结束。经经典面板返回大厅。开局移动并暂停，记下击毁数。打开工具箱，搜索 `GetLoginInfo`，检查过滤结果和操作记录。切换到经典面板，再返回冒险。确认仍然暂停、击毁数未变，主动继续后倒计时和战斗恢复。检查日志中是否有网络、反射或缺失方法异常。上述联机步骤必须使用真实登录态。
5. 从大厅或机库打开机体商店。核对两台机体的商品、价格和通关条件。进入购买确认页后取消，检查没有 create-order 请求。点恢复购买并核对目录与背包。从顶部「更多商品」进入补给商店，核对普通与限购分类、已购状态、分页和真实价格。点价格后取消，确认没有下单。支付成功、待到账、取消和重复回调用 `bash Tests/AdventureStore/test.sh` 隔离验证。
6. 从经典面板打开设置，点「登出」。确认登录页停留，无自动重登或本地试玩。Mac 包的设置弹窗中 Tab 定位关闭，Shift + Tab 定位登出，回车执行选中按钮。使用 `bash Tests/AdventureLogout/test.sh` 补测失败、切换账号和踢出。
