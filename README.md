# XfanHorror（Unity 版 · GitHub 云端构建）

## 构建方式
推送到 `main`/`master` 或手动触发 Actions，GameCI 在云端用 Unity 2022.3.20f1 导出 Android APK，产物在 Artifacts（`XfanHorror-Android`）。

## 首次配置（必做）
GameCI 需要 Unity 许可证，仓库 Settings → Secrets and variables → Actions 添加：

1. `UNITY_EMAIL` — Unity 账号邮箱
2. `UNITY_PASSWORD` — Unity 账号密码
3. `UNITY_LICENSE` — 许可证文件内容

获取 UNITY_LICENSE（唯一可行方式，绕过废弃的官方 action）：
1. 打开仓库 Actions → 手动运行「生成 Unity .alf 激活请求文件」(`.github/workflows/generate-alf.yml`)
2. 运行完成后从 Artifacts 下载 `UnityActivationFile`，解压得到 `Unity_v2022.3.xxxx.alf`
3. 用浏览器打开 https://license.unity3d.com/manual ，登录 Unity 账号，上传 `.alf`
4. 选 Personal（若选项被隐藏：右键页面→检查→删除 `<div class="option option-personal" style="display: none;">` 里的 `display: none;`）
5. 下载 `.ulf` 文件，用文本编辑器打开，复制全文
6. 仓库 Settings → Secrets and variables → Actions → 新建 3 个 Secret：
   - `UNITY_LICENSE` = `.ulf` 全文
   - `UNITY_EMAIL` = 你的 Unity 账号邮箱
   - `UNITY_PASSWORD` = 你的 Unity 账号密码
7. 手动触发「Build Android APK」构建

> 说明：`.alf` 绑定 CI 机器硬件指纹，只能由上述 workflow 生成；builder v4 要求 .ulf 内容（提取 serial），仅邮箱密码不够。

配置好 Secret 后，触发 `build.yml`（推送或手动），云端构建 APK，产物在 Artifacts。

> 也可直接用已有 Unity 许可证文件（Unity Hub → 许可证 → 复制 .alf 内容）。

## 工程说明
- 全部内容代码生成：建筑、五层楼、楼梯、门、教室家具、祭台、道具、怪物、小动物、UI、手电筒
- 地图布局按手绘草图（b/c/d/e/f/g/h + 祭台 i）
- 玩法：半屏触控（左摇杆移动/右滑视角）、手电筒电池、4 格物品栏、钥匙碎片、功能道具、怪物绕障追击、小动物、追逐战、祭台结局
- 关键脚本：`Assets/Scripts/GameBootstrap.cs`（主逻辑）、`WorldGenerator.cs`（世界）、`PlayerController.cs`、`MonsterAI.cs`、`GameConfig.cs`

## 本地开发
需要 Unity 2022.3.20f1（x86_64）。当前 ARM 容器无 Unity Editor，因此使用 GitHub Actions 云端构建。
