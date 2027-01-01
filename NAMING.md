# 命名规范

本规范适用于本仓库后续新增与重命名的代码、内容、资源、测试和笔记。玩家显示名称与内部实现名称相互独立。

1. 属于特定思想家的模型统一使用“思想家 + 内容名”。
2. C# 类型和代码文件使用 `PascalCase`。
3. 内部 ID 和本地化键使用 `UPPER_SNAKE_CASE`。
4. 图片等资源使用 `lower_snake_case`。
5. 自定义文件名、文件夹名、内部 ID、资源名和自定义命令中禁止使用连字符 `-`。
6. 中文思想家与专有概念采用拼音；外国思想家采用通行的拉丁字母名称。
7. 玩家显示名称由本地化文件决定，不与内部名称绑定；不得为了统一内部名称而给玩家显示的遗物名称添加思想家前缀。
8. 辅助类型使用“所属模型 + 职责”，例如 `KongziQingYuPeiState`、`KongziQingYuPeiRewardPolicy`、`MengziXiongZhangConsoleCmd`。
9. 共享事件、补丁和系统使用清晰的英文语义名称。
10. `ModelId` 一旦进入公开版本即视为稳定接口；除非有明确迁移方案，否则禁止修改。
11. 受游戏引擎或上游 API 强制规定的名称可以例外，但必须在相关代码中说明原因。
12. 笔记使用 `00总览`、`01机制` 形式：保留两位数字序号，不加日期，不使用连字符。

本项目标准示例：

- C# 模型：`KongziMuduo`、`KongziQingYuPei`、`MengziXiongZhang`、`PhilosophersGaze`
- 内部 ID：`KONGZI_MUDUO`、`KONGZI_QING_YU_PEI`、`MENGZI_XIONG_ZHANG`、`PHILOSOPHERS_GAZE`
- 资源：`kongzi_muduo.png`、`kongzi_qing_yu_pei.png`
- 自定义命令：`kongzimuduo`、`kongziqingyupei`、`mengzixiongzhang`

## 人物与公共代码放在哪里

- 同一人物的事件、触发、状态和遗物放在 `src/Thinkers/East/<人名>/` 或 `src/Thinkers/West/<人名>/`。同一人物有多个入口时共用人物目录。目录移动不改变命名空间、类名、存档字段、ModelId 或资源路径。
- 开局、固定事件、问号、路线、存档和公共遗物机制分别在 `src/Core/` 的 `Opening`、`FixedEvents`、`QuestionEvents`、`Routing`、`Save`、`Relics`。公共游戏补丁与运行探针放在 `src/Integration/`。事件遗物按原顺序在 `src/Core/Relics/EventRelicRegistry.cs` 注册。
- 迁移期间，旧目录 `src/Events`、`src/Patches`、`src/Philosophy` 和 `src/Relics` 仍有在改的文件。先按文件名搜索整个 `src`，在原处继续未完成的编辑。每个源码文件名在 `src` 内唯一，勿保留两份。逻辑测试用 `LogicSource` 登记不依赖游戏的文件名，读取源码用 `SourcePaths.Find`。
- 文案仍以 `content/STS2Philosophers/localization/{zhs,eng}/{events,relics}.json` 为打包输入。运行 `python3 tools/ThinkerText.py export HanFei`，在 `bin/ThinkerText/HanFei/` 编辑两个语言文件后，运行 `python3 tools/ThinkerText.py import HanFei` 并核对正式文件差异。工具只处理已有的本人物前缀条目，共用开局文案及新键需单独核对。草稿不会随包发布，重新导出前请保全原草稿。
- 已有验收证据和三件套时，运行 `python3 tools/ArchiveReviewedRelease.py --evidence <证据文件> --package-dir <包目录>`，按 `bin/reviewed_releases/<版本>/<完整提交号>/` 保存三件套和 `manifest.json`。证据格式沿用 `deployment.json`，须包含仓库、分支、提交、空的未提交清单、构建路径、版本及三件套 SHA-256。归档只核对来源和文件，不代替验收，也不改动安装目录。
