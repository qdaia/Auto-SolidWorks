# Auto SolidWorks 1230

**本版改进了多实体零件的重复检查，减少可能引发 SolidWorks 通信错误的无关接口调用。**

感谢 [@thumptech](https://github.com/thumptech) 在 [PR #2](https://github.com/qdaia/Auto-SolidWorks/pull/2) 中报告问题并提交修复。原报告涉及 SolidWorks 2027 SP0 上的一份私人模型，本次未能独立复现该场景。

## 检查模型时有什么变化

- **按特征选择接口。** 插件先识别特征类型，再读取草图约束、装饰螺纹或圆角与倒角的驱动边。保留爆炸视图线的约束和特殊圆角的边引用。
- **复用方程数据。** 同一次只读遍历中，首个需要检查的尺寸触发方程读取，后续尺寸复用结果。编辑操作仍读取实时方程。
- **可选的重复检查。** 新增的回归测试在副本上重开零件两次，检查文件哈希、实体数、特征和完整尺寸记录，并要求有可读取的草图和驱动边。普通检查仍只执行一次。

## 安装与验证范围

下载并解压 `auto-solidworks-1230-windows-x64.zip`，在解压目录运行以下命令，然后打开新的 Codex 聊天。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

Windows x64 统一包包含 11 个执行器，覆盖 SolidWorks 2018–2026。原生验证使用 SolidWorks 2025 SP0，测试件包括双实体圆角零件及其带尺寸方程的副本。其他目标版本通过构建和离线安装检查。2027 不在本安装包的支持范围内。

[安装说明](installation.md) · [English](https://github.com/qdaia/Auto-SolidWorks/blob/v1230/docs/release-1230.en.md)
