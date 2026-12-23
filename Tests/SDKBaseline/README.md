# Unity Demo SDK 入口回归检查

在宿主仓库根目录执行 `python3 Tests/SDKBaseline/check.py`。只需 Python 3 标准库，可在没有 Git、Unity 或 SDK 包的源码副本上运行。脚本只读，查出缺项时打印 `MISSING` 并返回非零。允许新增，重复记录按出现次数比较。

[baseline.txt](baseline.txt) 来自改造前宿主提交 `6e298637a8fdd3a58be6f190ecaeae56b287659f`。743 条结构记录对应下列项目。

| 分类 | 内容 |
| --- | --- |
| BuildScene、Asset、Component | 两个启用场景，场景和 44 个预制体的 GUID，原宿主组件的层级、启用状态 |
| UnityEvent、EventHandler | 67 条非空持久化方法记录及 55 个本地无参数目标方法。保留 8 条原空目标和 4 条脚本资源目标以便发现变化 |
| AddListener、BindEvent、Hook、Initialize | 101 处监听、39 个事件接收方法、事件系统注册、深链与连接等回调、6 处启动钩子 |
| ViewPrefab、Reflection | 40 个预制体路径，API 检测表 10 项及条件编译、对应方法 |
| Member | 206 处直接成员引用，含 ComboSDK、GameClient、HttpDns、TDAnalytics、SentrySdk、能力、错误码、分享和广告枚举 |

两项有意的兼容处理已在脚本中显式记录。旧版 SDK 使用字符串解析兑换能力和比对错误码。手动广告改为调用共用 RewardedAd 时，同时检查手动入口引用与适配器调用。

这是针对本仓库序列化和 C# 写法的静态检查。脚本不执行代码或预处理器，不验证弹窗可点击性、参数、回调顺序、渠道行为，也无法证明未被调用的代码可达。实机按 [SDK 回归矩阵](../../docs/combo-adventure/sdk-regression.md) 执行。遇到有意改名、改绑、换行方式变化或 Unity 重排文件 ID，先检查差异，再决定是否更新基线。

可用下面的方式复核历史快照，勿用待验收工作区自动覆盖原基线。

```sh
original=$(mktemp -d)
git archive 6e298637a8fdd3a58be6f190ecaeae56b287659f Assets/Scripts Assets/Scenes Assets/Resources/Prefabs Assets/Unity-Logs-Viewer/Reporter ProjectSettings/EditorBuildSettings.asset | tar -xf - -C "$original"
python3 Tests/SDKBaseline/check.py --root "$original" --snapshot | diff -u Tests/SDKBaseline/baseline.txt -
```
