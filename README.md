# KaguyaLib 模组接入

在子模组的 Godot 工程中创建 `res://kaguya.data/kaguya-config.json`，随该模组的 PCK 一起导出。配置使用 UTF-8，纯 PCK 模组也适用。无需在 Lib 增加模组名称，也无需为此添加 DLL 依赖。游戏启动后，只有成功加载且声明有效的模组才会出现在 KaguyaLib 菜单。

## 在 Godot 里编辑菜单

用 Godot 4.5.1 Mono 打开本工程，双击 [kaguyalibray.tscn](STS2-KaguyaLib/ui/kaguyalibray.tscn) 进入 2D 编辑器。画布按 2560 × 1440 设计。主场景里的 `%` 标记节点供菜单代码查找，改名时也要同步修改引用。图标、总览卡片、下拉框和开关可分别打开同目录下的子场景调整。

选中 `Canvas/Body/Cover`，留空时会从同级 Godot 工程的 `kaguya.data/kaguya-config.json` 读取 `modId`，预览 `<项目目录>/<modId>/mod_image.png`，也支持项目根目录的同名图片。可用 `Preview Mod Id` 指定模组，或通过 `Preview Project` 选择其他工程根目录，点击「刷新项目封面」重新加载。封面仅用于绘制预览，发布前将本机路径留空。

按 F6 可以切换项目并预览 JSON 声明的选项。预览不修改游戏存档，右侧外部链接只在游戏内生效。编辑器 Debug 构建关闭游戏脚本生成器，游戏安装使用 ExportRelease DLL 和同一版本的 PCK。游戏内仅由已经加载的模组提供数据。

## 构建版本

Public 0.111.1 和 Beta 0.115.0 共用同一份 DLL、PCK 和清单。切换游戏分支时无需更换 KaguyaLib，两个分支读取同一份本地配置。第三方模组的最低游戏版本以各自清单为准。

使用 .NET 9 和 Godot 4.5.1 Mono，在项目根目录执行 `dotnet build STS2-KaguyaLib.csproj -c ExportRelease`。工程统一引用 0.111.1 的游戏接口。用 Windows Desktop 预设导出 `STS2-KaguyaLib.pck`，与 `.godot/mono/temp/bin/ExportRelease/STS2-KaguyaLib.dll` 和项目根目录的 `STS2-KaguyaLib.json` 一起安装。

## 最小示例

```json
{
  "schema": "kaguya-mod",
  "schemaVersion": 1,
  "modId": "ExampleMod",
  "displayNameZh": "示例模组",
  "switches": {
    "showTips": { "label": "Show tips", "labelZh": "显示提示", "default": true }
  }
}
```

把 `modId` 改成游戏清单中的 `id`，大小写也要相同。只有前三个字段必填。将本仓库 `tools/kaguya_export` 复制到子模组工程的 `addons/kaguya_export` 并在项目设置中启用 Kaguya Data Export。导出预设的排除过滤器加入 `kaguya.data/*,addons/kaguya_export/*`，避免重复打包。插件将配置写入 PCK 的 `res://<modId>/kaguya.data/`，避免多个模组的同名文件互相覆盖。

Lib 也能识别直接打入 PCK 的 `res://kaguya.data/kaguya-config.json` 和旧版 `kaguya-skin.json`。只有声明的 `modId` 与游戏清单一致才会注册。旧 PCK 内的 `res://<modId>/data/` 仍可读取。安装目录的 `data/` 留给外置文件，如圣诞帽挂点。Lib 不在该目录查找或写入模组索引。

每个开关由一个稳定的键标识。英文 `label` 必填，中文 `labelZh` 可省略，`default` 省略时为开启。Lib 生成界面并按模组保存选择，同一电脑用户下的游戏账号共用设置，更新配置不会覆盖用户已保存的同名选项。修改声明后重新导出 PCK 并重启游戏。

## 外观模式单选

在配置根节点加入 `"modes": ["Live mode", "Live mode cat", "Vanilla", "Vanilla cat"]`。“外观设置”下拉框按声明顺序显示，模式编号从 0 开始，每次选中一个。节日头像和第三方开关各自独立。

在子模组 DLL 的全局命名空间中定义 `public static class KaguyaOptions`，提供 `public static int ReadMode()` 和 `public static void WriteMode(int index)`。Lib 显示设置页时重新读取模式，点击时调用写入方法。子模组负责保存并通知选角界面，写入失败时抛出异常。渡鸦疫医沿用原有的 `kaguyaMode.json` 和 `HeadVisibilityBus`，无需引用 Lib。

## 菜单封面和简介

将图片放到工程内的 `res://<modId>/mod_image.png`，由 Godot 直接导出。游戏模组页和 Lib 共用这张图。Lib 自身使用 `res://STS2-KaguyaLib/mod_image.png`，同时用于主菜单、标题栏和水印。旧版 PCK 缺少官方图片时仍可读取 `data/cover.png`。图片按原比例居中显示，建议使用方形封面。没有图片时，简介会占用整栏。

在配置根节点填写可选的 `displayNameZh`、`summaryZh` 和 `summary`。没有本地简介时使用游戏清单的 `description`。顶层 `workshopId` 是本模组的数字型工坊条目编号，只用于本模组的工坊链接。有工坊来源记录时优先使用游戏给出的条目编号。

每次进入菜单时默认不选择模组，中央显示 KaguyaLib 水印。点击左侧列表中的模组展示设置，再次点击相同模组取消选择。顶部目录按钮默认打开游戏 mods 目录，选中后打开对应模组目录。

## 第三方设置

子模组在 `kaguya.data/kaguya-config.json` 的 `supports` 中填写 Lib 已注册的适配键。以下示例声明圣诞帽联动。

```json
{
  "schema": "kaguya-mod",
  "schemaVersion": 1,
  "modId": "ExampleSkin",
  "supports": ["santaHats"]
}
```

Lib 只显示已加载子模组声明且已注册的联动。每个第三方模组有独立的状态、总开关和各子模组偏好。普通设置页只展示子模组自身的选项。界面不提供添加、绑定或移除适配的操作。

- Lib 用目标模组的清单 ID 判断本地安装。工坊记录还需匹配适配器提供的工坊 ID。没有记录时，Lib 检查游戏所在 Steam 库的 `workshop/content/2868840/<workshopId>`，单独提示仅检测到目录的情况。
- 没有检测到目标时，开关置灰。已安装但未加载时可以预设偏好。Lib 不会替用户启用或修改外部模组。
- `santaHats` 是内置联动。Lib 用模组程序集识别自定义角色类。使用游戏原生角色类的皮肤需提供顶层 `"skeletonHashes": ["实际的战斗骨架签名", "实际的商店骨架签名"]`，每项为 1 至 16 位十六进制字符串。两套模型共用签名时只填一次。相同角色的多个替换包可能共用签名，建议一次启用一个。
- `holidayIcons` 是内置头像开关，需同时声明 `portraits`。普通头像填 `icon`，可选节日头像填 `christmas` 和 `lunarNewYear`。路径采用 `res://images/ui/top_panel/character_icon_*.png`，资源随皮肤 PCK 提供。可参考渡鸦疫医的配置。
- 声明了 `portraits` 的模组各自显示一个“节日头像”开关。开启时按系统日期自动切换，关闭时恢复日常头像。旧版全局头像选项不再生效。圣诞帽继续使用第三方设置页的总开关及各模组偏好，在新战斗和商店生效。
- 可选的旧版 `res://kaguya.data/kaguya-skin.json` 仅兼容头像登记。新文件优先，格式错误会记录警告并跳过该模组。联动由新文件中的 `supports` 声明。

## 在 Lib 中新增第三方支持

1. 在 `src/ThirdParty/<第三方模组ID>/` 新建适配器和补丁。参考 [圣诞帽适配器](src/ThirdParty/SlayTheSantaHat/SantaHatIntegration.cs) 和 [对应补丁](src/ThirdParty/SlayTheSantaHat/SantaHatPatches.cs)。
2. 继承 [ModIntegration](src/ThirdParty/ModIntegration.cs)，指定唯一的 `Key`、`Target`（清单 ID 和可选工坊 ID）、`Master` 和 `PerMod`。需要在总开关下方显示说明时，可重写 `Note(bool zh)`。省略说明不会影响构建或开关功能。`Install` 只安装该适配自己的补丁。
3. 在 [IntegrationRegistry.All](src/ThirdParty/IntegrationRegistry.cs) 里加入适配器实例。重新编译 Lib，让参与的子模组在 `supports` 数组里增加对应键并重新导出 PCK。无需修改菜单代码。
4. 补丁通过 `Participants` 确定参与者，检查 `Target.Status()` 的加载状态、`Enabled` 总开关和 `Value(mod)` 的单模组偏好。没有声明支持的模组应保持原行为。

每个适配器按目标模组 ID 独立保存设置。圣诞帽适配初次读取旧 `holidays.json` 的 `SantaHats` 和各子模组 `kaguya-switches.json` 的 `santaHats`。Lib 已保存的选择优先。旧版配置中的 `integrations` 仅在未提供 `supports` 时用于识别联动键，旧版目标编号、文案和默认值均由适配器接管。

## 在子模组中读取

自定义开关的具体效果由子模组实现。引用 KaguyaLib 的项目可以在所有模组加载完成后调用以下接口。模组自己的初始化函数运行时，注册可能还没完成。

```csharp
using KaguyaLib;
using KaguyaLib.ThirdParty;

bool connected = KaguyaConfig.IsRegistered("ExampleMod");
bool showTips = KaguyaConfig.GetSwitch("ExampleMod", "showTips", fallback: true);
IntegrationStatus hats = KaguyaConfig.GetIntegrationStatus("ExampleSkin", "santaHats");
```

`GetSwitch` 返回单模组偏好。未注册或没有这个键时返回调用者提供的默认值。联动状态有 `Undeclared`、`Missing`、`WorkshopFolder`、`LocalInstalled`、`WorkshopInstalled`、`LocalLoaded`、`WorkshopLoaded`。

## 本地配置目录

Windows 上的根目录为 `%APPDATA%/SlayTheSpire2/kaguya.config/`，在 Godot 中为 `user://kaguya.config/`。

- `kaguya.lib/<modId>/kaguya-switches.json` 保存该模组的开关，例如节日头像。
- `kaguya.lib/KaguyaSilentRavenSkin/` 同时保存渡鸦疫医的 `kaguyaMode.json`、`layout.json`、`startupReminder.json`。皮肤可以单独使用，首次运行会依次从 `kaguya.config/Kaguya.skin` 和 `Kugaya.skin` 中该皮肤的目录补齐缺失文件。旧目录只读，不会重新创建。
- `kaguya.lib/<目标模组ID>/<Key>.json` 保存第三方联动的总开关和各子模组偏好，例如 `kaguya.lib/SlayTheSantaHat/santaHats.json`。

同一电脑用户下的游戏账号共用设置。共享文件缺失时，Lib 优先读取当前账号的旧目录 `Kaguya.lib/<平台>/<账号>/mod-<modId>/`，其次读取游戏的 `mod_data`。旧版联动配置来自 Lib 的 `third-party/` 子目录。迁移保留原件，切换账号不会覆盖已迁移的共享文件。
