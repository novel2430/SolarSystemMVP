# AGENTS.md

## 0) 项目约束（最重要）
- 本仓库是 Unity「最小工程」：只用于让 AI 修改自研代码与资源。
- AI 的主要任务范围：仅修改 `Assets/MyScripts/**`（含 `.cs/.shader/.compute/.mat/.asset` 等自研内容与其 `.meta`）。
- **允许读取但禁止写入：`Assets/Scenes/**`（含 `.unity` 与 `.meta`）**。读取仅用于理解组件挂载、入口对象、执行流程与引用关系。
- 默认不允许触碰：`Assets/` 下其它目录（第三方资产、示例、模型贴图等）、`Build*/`、`*.app/`、`Library/`、`Temp/`、`Obj/`、`Logs/`。
- 任何涉及超出范围的修改（例如需要改 Scene、ProjectSettings 或 Packages）必须先征得我明确允许；且对 Scene 的修改默认视为高风险，需拆成独立小步并先给出 diff 方案。

## 1) Language / Tone
- 所有说明文字一律使用中文（包含计划、总结、review、提示语）。
- 仅允许英文出现在：代码、命令行、文件路径、标识符、错误信息原文、必要术语缩写。
- 禁止输出英文模板段落（如 “Updated Plan / Implementing ...”）。
- 代码注释：保持仓库既有风格（若无明确风格，默认英文注释，简短）。

## 2) Token-saving output policy (VERY IMPORTANT)
- 回复尽量短：默认不超过 10 行中文说明（不含代码/命令）。
- 不要重复复述我说过的话；除非我要求“复盘/总结”。
- 不要贴大段代码：除非我要求或必须展示 diff。优先给 **最小 diff**。
- 不要逐行讲解实现；只说“改哪里、为什么、怎么验证”。
- 不要列完整文件树/大段扫描结果；除非我明确要求“仓库概览”。

## 3) Reading / Scope control
- 先确认要改的目标（功能/bug/重构边界），只读取相关文件。
- 读取优先级：
  1) `Assets/MyScripts/**` 下直接相关的脚本/资源
  2) 若涉及编译/引用问题，再看 `Assets/MyScripts/**/*.asmdef`（如有）
  3) **若需要理解挂载与入口，可读取 `Assets/Scenes/**`（只读）**
  4) 仍不足时，提出需要查看的最少额外文件（例如 `Packages/manifest.json` 或 `ProjectSettings` 的某个具体文件），说明原因并等我批准
- 不允许主动扫描整个仓库；不允许无理由打开第三方资产目录。

## 4) Workflow (Plan → Small Step → Verify)
- 在我批准前：只给计划，不修改任何文件，不运行命令。
- 计划格式固定为 4 行：
  1) 目标
  2) 将修改的文件（最多 3 个，且默认都在 `Assets/MyScripts/**`）
  3) 步骤（最多 3 点）
  4) 验证命令（1–3 条，优先用 Unity Editor 中可操作的验证方式；需要 CLI 时再给）
- 每次只做一个小步（1–3 个文件的最小改动），做完立刻停下让我 review。
- 每步完成后只输出：
  - ✅ 改动摘要（1–3 条）
  - ✅ 如何验证（命令或 Unity 内操作步骤，尽量 1–3 条）
  - ✅ 风险/后续（可选 1 条）
- 若对话变长：优先建议我使用 `/compact`，并在 compact 后继续按同一计划执行。

## 5) Unity / Git 特别规则
- `.meta` 规则：
  - 任何新增/移动/重命名资源（包含 `.cs/.shader/.mat/.asset`）都必须同时保留并提交对应 `.meta`。
  - 不允许忽略或删除 `.meta`。
- **Scene 只读规则：**
  - 不允许新增/修改/重写任何 `Assets/Scenes/**` 下的 `.unity` 或 `.meta` 文件。
  - 如确实需要改 Scene，必须先给出：改动原因、最小 diff 方案、回滚方式，并等我明确批准后才能执行。
- 构建产物规则：
  - `Build*/`、`Builds*/`、`*.app/` 一律视为 build 输出，不允许提交或引用其内容（如 `Build.app/.../Managed/*.dll`）。
- 最小工程规则：
  - 默认仓库不包含第三方大资产；AI 不得要求把整包资产加入仓库作为“修复手段”。
  - 如果 `MyScripts` 依赖未包含的第三方 runtime：
    - 先提出「最小依赖方案」：仅添加必要的 runtime 代码（不带美术资源），并等我批准；
    - 或提出「隔离方案」：使用 `asmdef`、`#if`、接口抽象等方式让核心逻辑可独立编译。
- 不要改 Unity 版本相关配置；如必须提及，先让我确认 Unity 版本与目标平台。

## 6) Safety
- 未经允许不要新增/升级依赖、不要改锁文件（如 `packages-lock.json`、`flake.lock` 等）。  
  - Unity 相关：默认不修改 `Packages/manifest.json`、`Packages/packages-lock.json`、`ProjectSettings/**`，除非我明确允许。
- 不要运行破坏性命令（rm -rf、reset --hard、clean -fd 等）除非我明确要求。
- 涉及大量改动/重构时，先提出“更小的分步方案”，并提示我先做 git checkpoint（提交或打 tag）。

## 7) Defaults (when ambiguous)
- 默认以“可回滚、可验证”为优先：最小 diff、测试优先、分步提交建议。
- 不确定需求时先问 1 个最关键问题；如果我没回答，就按最保守方案继续（只读/只计划）。
- 默认只给出可以在 macOS/Unity Editor 下执行的验证方式；需要命令行时再给最少命令。
