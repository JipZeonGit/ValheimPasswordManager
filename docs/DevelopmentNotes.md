# 开发说明 / Development Notes

## 主要 Patch 点 / Main Patch Points

### `ZNet.RPC_ClientHandshake`

用途 / Purpose:

- 这是 Valheim 客户端收到服务端握手时、决定是否显示原版密码对话框的地方。
- This is where the Valheim client decides whether to show the vanilla password dialog during the server handshake.

为什么选这里 / Why this patch point:

- 可以确保我们是在原版密码窗口已经创建并显示之后再做 UI 注入。
- It lets the mod inject UI only after the vanilla password dialog already exists on screen.

### `ZNet.OnPasswordEntered`

用途 / Purpose:

- 这是原版密码对话框按下 Enter / 提交时真正执行的逻辑。
- This is the original submit path used when the player presses Enter or confirms the password dialog.

为什么选这里 / Why this patch point:

- 可以在不破坏 Enter 提交行为的前提下，拦截“新密码第一次提交”的瞬间。
- It preserves the original Enter-to-submit behavior while allowing the mod to intercept new passwords before the handshake continues.

## UI 注入方式 / UI Injection Strategy

- 不新建整套独立菜单。
- The mod does not replace the dialog with a separate menu.
- 直接获取原版 `ZNet.m_passwordDialog`。
- It works directly on the vanilla `ZNet.m_passwordDialog`.
- 从原版密码输入框里找到 `GuiInputField`。
- It finds the existing `GuiInputField` inside the vanilla dialog.
- 在原始输入框右侧附加一个下拉按钮。
- It adds a dropdown button to the right side of the original input field.
- 在输入框下方挂一个抽屉式滚动列表。
- It adds a drawer-style scrollable list below the input field.

## 本地化 / Localization

- 通过 `assembly_guiutils.dll` 里的 `Localization` 类型给当前语言动态注册 mod 文案。
- The mod registers its prompt text dynamically through the game's `Localization` type from `assembly_guiutils.dll`.
- 当前实现只新增很少的文案，主要是“是否保存该密码？”这一条确认提示。
- The current implementation adds only a very small amount of text, mainly the “Save this password?” confirmation prompt.
- 删除按钮改为纯 UI 图形绘制，避免垃圾桶 emoji 在某些字体下出现缺字形问题。
- The delete button is drawn with simple UI shapes instead of a trash-can emoji to avoid font glyph issues.

## 为什么没有直接依赖 Jotunn / Why Jotunn Is Not Required

这个 mod 的目标是：

- 增强原版密码窗口
- 管理和复用本地保存的密码
- 保持纯客户端、少依赖

This mod is intentionally focused on:

- enhancing the vanilla password dialog
- managing and reusing locally saved passwords
- remaining client-side with minimal dependencies

因此采用：

- `BepInEx`
- `Harmony`
- `Valheim` 原生 UI / 网络逻辑

就足够实现，不需要额外引入 `Jotunn.dll` 作为前置依赖。

Using:

- `BepInEx`
- `Harmony`
- Valheim's native UI and networking logic

is enough for this feature set, so `Jotunn.dll` is not required as an extra dependency.
