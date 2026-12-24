# KaguyaLib 模组接入

在子模组的 Godot 工程中创建 `res://<modId>/data/kaguya-config.json`，随该模组的 PCK 一起导出。配置使用 UTF-8，纯 PCK 模组也适用。无需在 Lib 增加模组名称，也无需为此添加 DLL 依赖。游戏启动后，只有成功加载且声明有效的模组才会出现在 KaguyaLib 菜单。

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

把 `modId` 改成游戏清单中的 `id`，大小写也要相同。只有前三个字段必填。在 Godot 导出预设的非资源文件包含过滤器中加入 `ExampleMod/data/*.json`，并将 ExampleMod 换成实际的模组 ID。封面由 Godot 作为纹理导入。Lib 只读取 PCK 中该 ID 目录下的声明和封面。游戏清单仍随 PCK 放在安装目录，圣诞帽的外置挂点文件沿用该模组的要求。

每个开关由一个稳定的键标识。英文 `label` 必填，中文 `labelZh` 可省略，`default` 省略时为开启。Lib 生成界面并按账号和模组独立保存选择，更新配置不会覆盖用户已保存的同名选项。修改声明后重新导出 PCK 并重启游戏。

## 菜单封面和简介

在配置文件旁放置 `res://<modId>/data/cover.png`。图片按原比例居中显示，建议使用方形封面。没有图片时，简介会占用整栏。

在配置根节点填写可选的 `displayNameZh`、`summaryZh` 和 `summary`。没有本地简介时使用游戏清单的 `description`。顶层 `workshopId` 是本模组的数字型工坊条目编号，和 `integrations` 中的联动目标编号分开填写。有工坊来源记录时优先使用游戏给出的条目编号。

每次进入菜单时默认不选择模组，中央显示 KaguyaLib 水印。点击左侧列表中的模组展示设置，再次点击相同模组取消选择。顶部目录按钮默认打开游戏 mods 目录，选中后打开对应模组目录。

## 第三方设置

菜单按 `integrations` 中的目标模组 ID 分组。与联动同名的 `switches` 只在第三方设置页显示。其他开关留在模组设置页。圣诞帽总开关与各皮肤偏好分别保存。

```json
{
  "schema": "kaguya-mod",
  "schemaVersion": 1,
  "modId": "ExampleSkin",
  "integrations": {
    "santaHats": { "modId": "SlayTheSantaHat", "workshopId": 3860231648 }
  },
  "switches": {
    "santaHats": { "label": "Allow Santa hats", "labelZh": "允许佩戴圣诞帽", "default": true }
  }
}
```

- `integrations` 的每个键都能独立声明外部模组。Lib 通过游戏清单的 `modId` 识别本地安装。提供数字型 `workshopId` 后，工坊加载记录还要匹配条目 ID。游戏没有识别到记录时，Lib 检查游戏所在 Steam 库的 `workshop/content/2868840/<workshopId>`。仅存在目录时会单独提示。
- 没有检测到目标时，同名开关置灰。已安装但未加载时可以预设偏好，Lib 不会替用户启动、启用或修改外部模组。
- `santaHats` 是内置联动。Lib 用模组程序集识别自定义角色类。使用游戏原生角色类的皮肤需提供顶层 `"skeletonHashes": ["实际的战斗骨架签名", "实际的商店骨架签名"]`，每项为 1 至 16 位十六进制字符串。两套模型共用签名时只填一次。相同角色的多个替换包可能共用签名，建议一次启用一个。
- `holidayIcons` 是内置头像开关，需同时声明 `portraits`。普通头像填 `icon`，可选节日头像填 `christmas` 和 `lunarNewYear`。路径采用 `res://images/ui/top_panel/character_icon_*.png`，资源随皮肤 PCK 提供。可参考渡鸦疫医的配置。
- 声明了 `portraits` 的模组各自显示一个“节日头像”开关。开启时按系统日期自动切换，关闭时恢复日常头像。旧版全局头像选项不再生效。圣诞帽继续使用第三方设置页的总开关及各模组偏好，在新战斗和商店生效。
- 包内旧版 `res://<modId>/data/kaguya-skin.json` 仅兼容头像登记。新文件优先，格式错误会记录警告并跳过该模组。联动和开关均由新文件声明。

## 在子模组中读取

自定义开关的具体效果由子模组实现。引用 KaguyaLib 的项目可以在所有模组加载完成后调用以下接口。模组自己的初始化函数运行时，注册可能还没完成。

```csharp
using KaguyaLib;

bool connected = KaguyaConfig.IsRegistered("ExampleMod");
bool showTips = KaguyaConfig.GetSwitch("ExampleMod", "showTips", fallback: true);
IntegrationStatus hats = KaguyaConfig.GetIntegrationStatus("ExampleSkin", "santaHats");
```

`GetSwitch` 返回单模组偏好。未注册或没有这个键时返回调用者提供的默认值。联动状态有 `Undeclared`、`Missing`、`WorkshopFolder`、`LocalInstalled`、`WorkshopInstalled`、`LocalLoaded`、`WorkshopLoaded`。

如果要让子模组在没有 Lib 时也能运行，可直接读取自己的 `ModStorage`，不必引用 Lib。文件只保存用户操作过的键，缺失时使用声明中的默认值。

```csharp
using MegaCrit.Sts2.Core.Modding;
using System.Text.Json;

static bool ShowTips()
{
    var json = ModStorage.For("ExampleMod").ReadText("kaguya-switches.json");
    if (json == null) return true;
    try
    {
        var values = JsonSerializer.Deserialize<Dictionary<string, bool>>(json);
        return values?.GetValueOrDefault("showTips", true) ?? true;
    }
    catch (JsonException) { return true; }
}
```

按需在打开界面或进入场景时读取即可。圣诞帽总开关单独保存在 KaguyaLib 的 `holidays.json` 中。
