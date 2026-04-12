# Controller Support Feasibility

[简体中文](#zh-cn) | [English](#en)

---

<a id="zh-cn"></a>
## 简体中文

### 概述

本文档用于评估为 Valheim Password Manager 增加手柄支持的技术可行性、预估工作量，以及当前阶段的开发优先级。

结论摘要如下：

- 从技术可行性看，增加手柄支持不存在明确的底层阻碍。
- 从投入产出比看，当前阶段不宜将完整手柄支持列为高优先级事项。
- 若后续进入实现阶段，更合理的路线是先落地“基础版手柄支持”，而不是直接追求与原版一致的完整手柄体验。

### 官方支持情况

Valheim 官方 FAQ 明确说明游戏支持手柄，并且写明为“full controller support”，同时提到游戏已经通过 Steam Deck 验证：

- [Valheim FAQ](https://www.valheim.com/faq/)

FAQ 中与本主题最相关的信息是：

- Valheim has full controller support.
- This also includes being verified for Steam Deck.

此外，官方支持页面中的部分帮助文章也直接展示了控制器按键组合，说明控制器输入并不是临时兼容，而是游戏正式支持的交互路径之一：

- [How to Enable Developer Mode](https://www.valheim.com/support/how-to-enable-developer-mode/)

因此，从官方公开信息来看，可以明确确认：

- Valheim 官方支持手柄
- 这不是第三方猜测，也不是只靠 Steam 输入兼容凑出来的体验

### 从游戏 DLL 可以直接看出什么

可以，完全可以从游戏 DLL 直接看出相当多和手柄相关的信息，而且这次已经做过本地反射检查。

在以下程序集里，可以直接看到与手柄输入、手柄类型、UI 导航和按键图标相关的类型：

- [assembly_valheim.dll](../references/Valheim/Managed/assembly_valheim.dll)
- [assembly_utils.dll](../references/Valheim/Managed/assembly_utils.dll)
- [Unity.InputSystem.dll](../references/Valheim/Managed/Unity.InputSystem.dll)

已经确认存在的关键类型包括：

- `UIGamePad`
- `TextInput`
- `Valheim.SettingsGui.GamepadSettings`
- `Valheim.SettingsGui.GamepadGlyphs`
- `ZInput`
- `GamepadInput`
- `PlatformGamepadDefinition`
- `GamepadType`

其中最有价值的一组信息是 `GamepadType` 和 `GamepadGlyphs`：

- `GamepadType` 中存在：
  - `XInput`
  - `DualShock`
  - `DualSense`
  - `SwitchPro`
  - `Generic`
  - `NewInputSystem`
- `GamepadGlyphs` 中存在：
  - `Xbox`
  - `Playstation`
  - `Auto`

再结合 Unity Input System 程序集里能看到的类型：

- `XInputControllerWindows`
- `DualShockGamepad`
- `DualSenseGamepadHID`
- `DualShock4GamepadHID`
- `SwitchProControllerHID`
- `Gamepad`
- `Joystick`

可以合理推断：

- 游戏内部至少考虑了 Xbox/XInput、PlayStation（DualShock / DualSense）、Switch Pro、Generic Gamepad 这些常见类型
- 游戏不只是“勉强支持手柄”，而是有自己的手柄类型识别、按键图标切换和输入布局机制

这里需要特别说明一下严谨边界：

- “Valheim 官方支持手柄”是官方明确表态
- “具体支持到哪些手柄类型”这一层，官方公开页面没有逐项列出
- 但从 DLL 和 Unity 输入系统的类型来看，上述推断是有较强依据的

### 当前模组为什么还不算支持手柄

当前模组新增的密码管理 UI 主要实现位于：

- [PasswordDialogController.cs](../src/ValheimPasswordManager/UI/PasswordDialogController.cs)

现阶段的实现特点是：

- 通过 `GuiInputField` 找到原版密码输入框
- 在输入框右侧动态添加一个下拉按钮
- 动态创建密码抽屉列表
- 通过 `ScrollRect` 实现列表滚动
- 通过普通 `Button.onClick` 实现密码填充和删除

这意味着它现在本质上仍然是一个更偏键鼠交互的实现。

虽然 Unity 的 `Button` 和 `ScrollRect` 本身并非完全不能做手柄导航，但当前代码并没有显式接入 Valheim 原本的手柄 UI 系统，例如：

- `UIGamePad`
- `UIInputHandler`
- `TabHandler` 或等效的焦点/导航管理
- 原版的控制器提示 glyph 切换逻辑

因此，当前模组还不能算“已经支持手柄”，因为缺的不是底层手柄输入本身，而是新增 UI 元素尚未被纳入原版的手柄焦点与导航体系。

### 如果要做手柄支持，需要补哪些东西

如果后续要做，至少需要解决这些问题：

- 让手柄可以聚焦到密码输入框右侧的下拉按钮
- 允许玩家通过手柄打开和关闭密码列表
- 让玩家使用方向键或摇杆上下移动列表焦点
- 允许玩家按确认键选择一个已保存密码
- 允许玩家按取消键关闭抽屉
- 处理列表滚动与焦点移动的联动

如果要做得更完整，还会继续遇到这些问题：

- 删除按钮是否也应该支持手柄焦点导航
- 删除按钮和密码条目之间如何切换焦点
- 是否需要复用原版 Xbox / PlayStation glyph
- 在不同输入源之间切换时，焦点状态是否会错乱
- 文本输入和虚拟键盘相关流程是否会受影响
- 弹窗中的 Yes / No 是否也需要与手柄导航衔接一致

### 工作量预估

这里按三个层次来估算。

#### 1. 基础版手柄支持

目标大致是：

- 能聚焦下拉按钮
- 能打开列表
- 能上下选择密码
- 能确认填充
- 能取消关闭

这部分的新增工作量，粗估大约相当于当前模组原始开发量的：

- `40%` 到 `70%`

这是相对保守但较为现实的区间。

#### 2. 比较完整、真正“好用”的手柄支持

除了基础版以外，再补上：

- 焦点高亮稳定
- 列表滚动自然
- 删除按钮可操作
- 状态切换不乱
- 与原版手柄交互风格尽量统一

这部分总投入很容易来到：

- `80%` 到 `120%`

换句话说，如果目标是把手柄支持做成一个完整且稳定的功能，其工作量很可能接近，甚至超过本模组第一版主体本身。

#### 3. 接近原版水准的完整手柄体验

如果目标是做到非常顺滑、像官方自带功能一样自然，那么很可能会进一步超过上述估算。

因为这类工作最花时间的并不是“代码量”，而是：

- 手柄焦点调试
- 输入源切换测试
- UI 状态反复验证
- 多轮实机体验修正

### 是否值得开发

从当前需求强度、测试条件与开发目标来看，手柄支持具备实现可能性，但不适合作为当前阶段的高优先级功能。

影响优先级判断的主要因素包括：

- 当前仅具备一只 Xbox 手柄的实机验证条件
- 缺少 PlayStation、Switch Pro、Generic 手柄的实际测试覆盖
- 现阶段的主要使用场景仍以键鼠流程为主
- 该模组的初始目标是提升日常便利性，而非围绕控制器交互建立完整功能扩展
- 当前反馈表现为单点需求，而非已形成明确规模的控制器用户需求

在上述前提下，若立即投入完整手柄支持，整体投入产出比偏低。

### 推荐路线

更稳妥的路线如下：

- 当前阶段不优先安排完整手柄支持
- 对外表述可采用“技术上可行，但当前尚未实现，也不在近期优先计划中”
- 若后续出现更明确的控制器需求，再评估基础版支持的开发价值

若后续进入实现阶段，范围更适合控制在最小可用版本：

- 聚焦下拉按钮
- 打开列表
- 上下选择
- 确认填充
- 取消关闭

不宜在首轮范围内直接纳入：

- 删除按钮手柄可操作
- 完整 glyph 适配
- 全状态导航完全统一
- 所有边角行为与原版逐项对齐

### 最终结论

最终结论可以总结成一句话：

Valheim Password Manager 增加手柄支持在技术上是可行的，但若要做到真正可用且稳定，新增工作量大概率会达到现有模组开发量的 `40%` 到 `70%` 以上；若追求较完整体验，则可能达到 `80%` 到 `120%`。结合当前需求强度与测试条件，这一方向暂时不属于高性价比开发事项。

---

<a id="en"></a>
## English

### Overview

This document evaluates the technical feasibility, estimated workload, and current development priority of adding controller support to Valheim Password Manager.

Summary conclusion:

- From a technical standpoint, there is no clear low-level blocker preventing controller support from being added.
- From a cost-benefit standpoint, full controller support should not currently be treated as a high-priority item.
- If implementation is ever scheduled, a minimal controller support pass would be more appropriate than immediately targeting native-level controller polish.

### Official support status

Valheim's official FAQ explicitly states that the game has full controller support, and also notes that it is verified for Steam Deck:

- [Valheim FAQ](https://www.valheim.com/faq/)

The most relevant statement is:

- Valheim has full controller support.
- This also includes being verified for Steam Deck.

In addition, official support articles show controller button combinations in actual usage, which strongly suggests that controller input is part of the intended user experience rather than a purely incidental compatibility layer:

- [How to Enable Developer Mode](https://www.valheim.com/support/how-to-enable-developer-mode/)

So from official public information, the following is clear:

- Valheim officially supports controllers.
- This is not merely a community assumption or something held together by Steam Input alone.

### What can be inferred directly from the game DLLs

Yes, this can absolutely be investigated through the game DLLs, and a local reflection pass has already been completed.

The following assemblies expose controller-related types:

- [assembly_valheim.dll](../references/Valheim/Managed/assembly_valheim.dll)
- [assembly_utils.dll](../references/Valheim/Managed/assembly_utils.dll)
- [Unity.InputSystem.dll](../references/Valheim/Managed/Unity.InputSystem.dll)

Confirmed relevant types include:

- `UIGamePad`
- `TextInput`
- `Valheim.SettingsGui.GamepadSettings`
- `Valheim.SettingsGui.GamepadGlyphs`
- `ZInput`
- `GamepadInput`
- `PlatformGamepadDefinition`
- `GamepadType`

The most useful findings are in `GamepadType` and `GamepadGlyphs`:

- `GamepadType` includes:
  - `XInput`
  - `DualShock`
  - `DualSense`
  - `SwitchPro`
  - `Generic`
  - `NewInputSystem`
- `GamepadGlyphs` includes:
  - `Xbox`
  - `Playstation`
  - `Auto`

In addition, Unity Input System contains classes such as:

- `XInputControllerWindows`
- `DualShockGamepad`
- `DualSenseGamepadHID`
- `DualShock4GamepadHID`
- `SwitchProControllerHID`
- `Gamepad`
- `Joystick`

This supports a strong inference that:

- The game internally accounts for common controller families such as Xbox/XInput, PlayStation (DualShock / DualSense), Switch Pro, and generic gamepads.
- Valheim is not merely tolerating controller input; it has its own controller-type recognition, glyph switching, and input layout infrastructure.

It is important to be precise about the boundary here:

- "Valheim officially supports controllers" is explicitly confirmed by official sources.
- "These specific controller families are supported" is an inference from the game assemblies and Unity input stack rather than a public line-by-line official hardware list.

### Why the current mod does not already support controllers

The current custom password management UI is primarily implemented in:

- [PasswordDialogController.cs](../src/ValheimPasswordManager/UI/PasswordDialogController.cs)

The current implementation:

- Locates the vanilla password input through `GuiInputField`
- Dynamically adds a dropdown button next to the input field
- Dynamically creates a password drawer
- Uses `ScrollRect` for scrolling
- Uses normal `Button.onClick` handlers for selection and deletion

That means the current implementation is still fundamentally oriented around mouse and keyboard interaction.

While Unity `Button` and `ScrollRect` are not inherently incompatible with controller navigation, the current code does not explicitly integrate with Valheim's native controller UI systems such as:

- `UIGamePad`
- `UIInputHandler`
- `TabHandler` or equivalent focus/navigation management
- Native glyph switching and controller UI hint behavior

So the missing piece is not low-level controller input support in the game itself. The missing piece is that the newly added UI has not yet been integrated into Valheim's existing controller focus and navigation flow.

### What would need to be added

At minimum, a controller-capable version would need to handle:

- Focusing the dropdown button next to the password input
- Opening and closing the saved-password drawer via controller input
- Moving up and down through saved password entries with directional input
- Confirming a selected password entry
- Closing the drawer with a cancel/back action
- Coordinating scrolling behavior with focus movement

If the feature were expanded into a more polished controller experience, additional work would likely include:

- Deciding whether delete buttons should also be controller-focusable
- Managing focus transitions between row selection and delete buttons
- Reusing native Xbox / PlayStation glyph presentation
- Handling focus stability when switching between keyboard/mouse and controller
- Verifying interactions with text input and virtual keyboard flows
- Ensuring popup confirmations also behave consistently with controller navigation

### Workload estimate

The effort can be viewed in three tiers.

#### 1. Minimal controller support

Roughly defined as:

- Focus the dropdown button
- Open the drawer
- Move up and down through the list
- Confirm a selection
- Cancel and close

Estimated additional effort:

- approximately `40%` to `70%` of the original development effort of this mod

This is the most realistic range for a practical minimal implementation.

#### 2. Properly usable controller support

This would go beyond the basics and also include:

- Stable focus highlighting
- Natural list scrolling
- Usable delete actions
- Reliable state transitions
- Better alignment with Valheim's native controller interaction style

At that point, the total additional effort could easily rise to:

- approximately `80%` to `120%`

In other words, if controller support is expected to become a complete and stable feature, its implementation effort may approach or even exceed the original first version of the mod itself.

#### 3. Near-native polish

If the goal is a controller experience that feels close to an official built-in Valheim feature, the effort could exceed the above estimates further.

That is because the most expensive part of this kind of work is usually not raw code volume, but:

- focus debugging
- input-source switching tests
- UI state validation
- repeated real-device iteration and correction

### Is it worth developing

Given the current demand level, testing coverage, and original project scope, controller support appears feasible but does not currently rank as a high-priority feature.

The main factors affecting that prioritization are:

- Only one Xbox controller is currently available for real-device validation
- There is no practical test coverage yet for PlayStation, Switch Pro, or generic controller variants
- The primary usage flow remains keyboard-and-mouse oriented
- The original purpose of the mod is day-to-day convenience rather than a controller-first interaction layer
- Current feedback represents isolated interest rather than a clearly established controller-focused user segment

Under those conditions, a full controller support effort would currently have limited return on investment.

### Recommended path

A lower-risk path would be:

- do not prioritize full controller support at the current stage
- use wording such as “technically feasible, but not currently implemented or prioritized” in public replies
- revisit the feature only if clearer controller demand emerges later

If the feature is eventually implemented, the more appropriate initial scope would be a minimal usable version:

- focus dropdown button
- open drawer
- move selection
- confirm fill
- cancel close

The following items are not well suited for the first implementation pass:

- controller-operable delete buttons
- full glyph integration
- perfect navigation parity with every vanilla state
- complete edge-case behavior matching the base game

### Final conclusion

The final conclusion can be summarized as follows:

Adding controller support to Valheim Password Manager is technically feasible, but making it genuinely usable and stable would likely require additional work equal to roughly `40%` to `70%` of the existing mod's original development effort at minimum, while more complete support could rise to around `80%` to `120%`. Given the current demand level and testing limitations, it is not a high-value development priority at this time.

