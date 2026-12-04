# XfanHorror（Unity 版 · GitHub 云端构建）

## 构建方式
推送到 `main`/`master` 或手动触发 Actions，GameCI 在云端用 Unity 2022.3.20f1 导出 Android APK，产物在 Artifacts（`XfanHorror-Android`）。

## 首次配置（必做）
GameCI 需要 Unity 许可证，仓库 Settings → Secrets and variables → Actions 添加：

1. `UNITY_EMAIL` — Unity 账号邮箱
2. `UNITY_PASSWORD` — Unity 账号密码
3. `UNITY_LICENSE` — 许可证文件内容

获取 UNITY_LICENSE（两种方式任选其一）：

方式 A（GameCI v4 推荐，最简单）：在你自己的电脑装 Unity Hub，登录 Unity 账号，Preferences → Licenses → Add → Get a free personal license，激活后找到 `.ulf` 文件（Windows: `C:\ProgramData\Unity\Unity_lic.ulf` / Mac: `/Library/Application Support/Unity/Unity_lic.ulf` / Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`），把全文粘贴为 Secret `UNITY_LICENSE`。复制后退出 Unity Hub 登录以归还席位。

方式 B（网页版手动激活）：推送工程到 GitHub → Actions 页面手动运行「获取 Unity .alf 激活文件」(`.github/workflows/activation.yml`) → 从 Artifacts 下载 `UnityActivationFile` → 解压得到 `.alf` → 打开 https://license.unity3d.com/manual 上传，选 Personal → 下载 `.ulf` → 全文粘贴为 Secret `UNITY_LICENSE`。如果 Personal 选项不可见，用浏览器开发者工具删除该选项的 `display: none` 样式即可。

> `.alf` 文件绑定生成它的机器指纹，必须通过上述 GitHub Actions 生成；无法在 ARM 容器里伪造。若 activation action 因 GameCI v4 废弃而失败，直接用方式 A。

配置好 Secret 后，触发 `build.yml`（推送或手动），云端构建 APK，产物在 Artifacts。

> 也可直接用已有 Unity 许可证文件（Unity Hub → 许可证 → 复制 .alf 内容）。

## 工程说明
- 全部内容代码生成：建筑、五层楼、楼梯、门、教室家具、祭台、道具、怪物、小动物、UI、手电筒
- 地图布局按手绘草图（b/c/d/e/f/g/h + 祭台 i）
- 玩法：半屏触控（左摇杆移动/右滑视角）、手电筒电池、4 格物品栏、钥匙碎片、功能道具、怪物绕障追击、小动物、追逐战、祭台结局
- 关键脚本：`Assets/Scripts/GameBootstrap.cs`（主逻辑）、`WorldGenerator.cs`（世界）、`PlayerController.cs`、`MonsterAI.cs`、`GameConfig.cs`

## 本地开发
需要 Unity 2022.3.20f1（x86_64）。当前 ARM 容器无 Unity Editor，因此使用 GitHub Actions 云端构建。
