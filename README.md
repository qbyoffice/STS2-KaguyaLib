# KaguyaLib 模组接入

在 Godot 工程中创建 `res://kaguya.data/kaguya-config.json`，随该模组的 PCK 一起导出。只有成功加载且声明有效的模组才会出现在 KaguyaLib 菜单。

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
中文"zh"

## 本地配置目录

Windows 上的根目录为 `%APPDATA%/SlayTheSpire2/kaguya.config/`。
