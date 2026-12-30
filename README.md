# FlyingClawdPet

[中文](#中文) · [English](#english)  |  Windows 10 / 11  |  **永久免费 · Free forever**  |  [GPL-3.0](LICENSE)

## 中文

一只会坐在窗口边钓鱼的小螃蟹。Claude 开始写代码时，它也会掏出笔记本。需要你批准操作时，它会举起小手。双击它，就能回到对应的会话。

**[下载 Windows 安装包](https://github.com/PrincessCirno9/FlyingClawdPet/releases/latest)**　·　[问题反馈](https://github.com/PrincessCirno9/FlyingClawdPet/issues)　·　[☕ 请作者喝杯咖啡](#support)

在 Assets 里选择以 `-Setup.exe` 结尾的文件。安装包没有 Windows Authenticode 签名，可用同页的 `SHA256SUMS.txt` 核对下载文件。

### 项目是怎么来的

我是 [PrincessCirno9](https://github.com/PrincessCirno9)。一次更新 Claude Desktop 后，我在桌面客户端的 **FlyingClawd** 模块里看到了这只小螃蟹。我想让它飞出 Claude 的窗口，待在自己的 Windows 桌面上，于是做了 FlyingClawdPet。

我保留了一部分原始动画，其余大多数动作都是我用 Claude 重新绘制的。现在它有 **42 个动作和 14 顶帽子**。我还给它加了些小习惯，比如坐在窗口边晃腿、被甩出去时打开降落伞、等你回复等得太久就打个盹。

### 它能做什么

- **一个会话一只小螃蟹。** 同时跟踪 Claude Desktop 和 Claude Code 命令行会话，最多显示 8 只。
- **抬头就能看到进度。** 读文件、写代码、跑命令都有对应动作。气泡会提醒你是否需要回复、批准或查看结果。
- **随手互动。** 拖动、轻点或给它换顶帽子。右键可以设置番茄钟、提醒和安静模式。
- **随时找回来。** 左键单击系统托盘图标找回桌宠，右键可以隐藏全部桌宠或检查更新。
- **中文和英文。** 安装程序和桌宠跟随 Windows 显示语言。

### 一键更新

从 v1.0.2 起，安装版发现带签名的新版本后，点击 **立即更新并重启** 即可下载、验签、安装并重新打开桌宠。下载时可以取消。更新保留个人设置、开机启动和 Claude 提醒。v1.0.0 和 v1.0.1 用户需先手动安装一次新版。直接运行的便携版仍通过浏览器下载。

### 从源码构建

在 Windows 上[下载完整工程](https://github.com/PrincessCirno9/FlyingClawdPet/archive/refs/heads/main.zip)并解压。在项目根目录运行以下命令，先编译桌宠，再生成安装包。

```powershell
.\build.cmd
.\installer\build.cmd
```

已包含编译所需的动画和图标。只有重新生成美术资源或运行 JavaScript 测试时需要 Node.js。详见[开发文档](开发文档.md)和[动画绘制脚本](drawing/patch)。

### 隐私

桌宠在本机读取会话状态，气泡可能显示会话名和消息摘要，分享屏幕时请留意。默认每天向 GitHub 检查一次正式版本，可在“关于”菜单关闭。版本检查不会上传会话内容。

<a name="support"></a>

### ☕ 请作者喝杯咖啡

等代码跑完的工夫，小螃蟹已经喝上咖啡了。如果它也给你带来过好心情，欢迎给项目点一颗 ⭐ **Star**，或是请我也喝一杯。

<p align="center">
  <a href=".github/wechat-reward.png"><img src=".github/wechat-reward.png" width="208" alt="微信赞赏码 · 请作者喝杯咖啡"></a><br>
  <sub>微信扫一扫 · 点击图片可放大</sub>
</p>

你的支持能帮我继续画新动作、添新帽子、修复小问题。**赞赏完全自愿，所有功能和后续更新永久免费。** 谢谢你给这只小螃蟹留了个桌面上的位置。🦀

### 致谢与许可

会话提醒机制参考了 [ClawdPet](https://github.com/JasperYubo/ClawdPet)。本项目是非官方个人作品，与 Anthropic 无隶属关系。

原创代码 © 2026 PrincessCirno9，采用 [GNU GPL 第 3 版](LICENSE)（`GPL-3.0-only`）。Clawd 形象及官方动画归 Anthropic 所有，美术素材不在代码许可范围内。历史版本以对应标签中的许可证为准。

---

## English

A little pixel crab that fishes from the edge of a window. When Claude starts coding, your crab pulls out a laptop. When Claude needs approval, it raises a claw. Double-click the crab to return to its session.

**[Download for Windows](https://github.com/PrincessCirno9/FlyingClawdPet/releases/latest)** · [Report an issue](https://github.com/PrincessCirno9/FlyingClawdPet/issues) · [☕ Buy me a coffee](#support-en)

Under Assets, choose the file ending in `-Setup.exe`. The installer does not have a Windows Authenticode signature. Verify it against `SHA256SUMS.txt` on the same page.

### How it started

I'm [PrincessCirno9](https://github.com/PrincessCirno9). After a Claude Desktop update, I spotted this little crab in the desktop app's **FlyingClawd** module. I wanted it to fly out of Claude's window and live on my Windows desktop. That's how FlyingClawdPet began.

I kept some of the original animations and used Claude to redraw most of the other moves. The crab now has **42 actions and 14 hats**. It swings its legs on a window ledge, opens a parachute when tossed into the air, and nods off if it waits too long for your reply.

### What it does

- **One crab per session.** Follow Claude Desktop and Claude Code CLI sessions with up to eight crabs on screen.
- **Progress at a glance.** Watch the crab read files, write code, or run commands. Speech bubbles tell you when to reply, approve an action, or review a result.
- **Play and focus.** Drag, poke, or dress up your crab. Right-click for a focus timer, reminders, and quiet mode.
- **Find your crabs.** Click the system tray icon to bring them back. Right-click to hide them all or check for updates.
- **Chinese and English.** The installer and desktop pet follow your Windows display language.

### One-click updates

Starting with v1.0.2, choose **Update & restart** in an installed copy to download, verify and install the next signed release. You can cancel during download. The app reopens with your preferences, startup choice and Claude hooks intact. Users on v1.0.0 or v1.0.1 need to install the new version manually once. Portable copies still use the browser.

### Build from source

[Download the full project](https://github.com/PrincessCirno9/FlyingClawdPet/archive/refs/heads/main.zip) and extract it on Windows. Run these commands from the project root to build the pet and then the installer.

```powershell
.\build.cmd
.\installer\build.cmd
```

The animation data and icons are included. Node.js is only needed to regenerate the artwork or run the JavaScript tests. See the [drawing scripts](drawing/patch) and [development guide in Chinese](开发文档.md).

### Privacy

Session status is read locally. Speech bubbles can show session names and message excerpts, so keep that in mind when sharing your screen. The app checks GitHub for stable releases once a day by default. You can turn this off under About. Update checks do not upload session content.

<a name="support-en"></a>

### ☕ Buy me a coffee

While your code runs, the little crab takes a coffee break. If it’s made you smile, give the project a ⭐ **Star** or treat me to a cup, too.

<p align="center">
  <a href=".github/wechat-reward.png"><img src=".github/wechat-reward.png" width="208" alt="WeChat appreciation code to support the developer"></a><br>
  <sub>Scan with WeChat · Click the image to enlarge</sub>
</p>

Your support helps me draw new moves, make tiny hats and fix bugs. **Tips are entirely optional.** Every feature and future update stays free for everyone. Thanks for giving this little crab a home on your desktop. 🦀

### Credits and license

[ClawdPet](https://github.com/JasperYubo/ClawdPet) inspired the session notifications. This is an unofficial fan project with no affiliation with Anthropic.

Original code © 2026 PrincessCirno9, licensed under the [GNU GPL version 3](LICENSE) (`GPL-3.0-only`). Anthropic owns the Clawd character and the official animations. The code license excludes artwork. For earlier releases, see the license at the corresponding tag.
