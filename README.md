# FlyingClawdPet · Claude 桌宠 / Claude Pet

[中文](#中文) · [English](#english)  |  Windows 10 / 11  |  **永久免费 · Free forever**  |  [GPL-3.0](LICENSE)

## 中文

![Claude Pet · FlyingClawdPet](docs/media/hero.gif)

我本来只想在桌面上看一眼 Claude 的上下文。后来多开了几个会话，回头一看，一只在跑测试，一只在刷手机，还有一只坐在我的编辑器上钓鱼。

**[▶ 看 52 秒横版](https://raw.githubusercontent.com/PrincessCirno9/FlyingClawdPet/main/docs/media/FlyingClawdPet.mp4)**　·　**[手机看 29 秒竖版](https://raw.githubusercontent.com/PrincessCirno9/FlyingClawdPet/main/docs/media/FlyingClawdPet-vertical.mp4)**

<sub>用项目里的桌宠动画和示例会话演示。支持 Windows 上的 Claude Desktop Code 会话和 Claude Code CLI。</sub>

**[下载 Windows 安装包](https://github.com/PrincessCirno9/FlyingClawdPet/releases/latest)**　·　[问题反馈](https://github.com/PrincessCirno9/FlyingClawdPet/issues)　·　[☕ 请作者喝杯咖啡](#support)

在 Assets 里选择以 `-Setup.exe` 结尾的文件。安装包没有 Windows Authenticode 签名，可用同页的 `SHA256SUMS.txt` 核对下载文件。

### 我开了八个会话，桌面开始闹蟹灾

每开一个新的 Claude Code 会话，就有一只小螃蟹撑着降落伞落到桌面。给它们戴上不同的帽子，哪只在改首页，哪只在跑测试，久了你就认得了。

![小螃蟹陆续撑伞降落，分散在编辑器和终端上](docs/media/airdrop.gif)

通常一个会话一只，**最多同时出现 8 只**。再开新会话会优先复用空闲最久的那只。全都忙着时，几个会话也能挤在同一只身上。

### 鼠标放上去，看一眼上下文

写到一半想知道还剩多少空间？把指针停在对应的螃蟹身上。它会从本机记录里估算上下文用量和缓存剩余时间。知道上下文上限时，会显示百分比，用到 **85% 和 95%** 各提醒一次；上限不明确时，有记录就显示 token 数。

有时它会把 Claude 刚说的一句话举给你看，有时告诉你计划做到了第几步。读文件、写代码、搜资料、跑命令、派帮手，各有各的动作。

| 螃蟹头上冒出 | 这时它在等什么 | 放一会儿 |
| --- | --- | --- |
| **!** | 需要你选方案或批准操作 | 约 90 秒后缩小 |
| **?** | Claude 留了个问题等你回答 | 约 60 秒后缩小 |
| **✓** | 任务完成，还有结果没看 | 约 40 秒后缩小 |

鼠标凑近，小标识就会展开。点气泡尝试回到对应的会话，批准和回复仍在 Claude 里完成。

### 终端关了，螃蟹还在

**双击它，试试接着聊。**

- **Claude Code CLI**　终端还在就切回那个窗口。已经关了，只要有可用的本地记录，最近一小时用过的会话还能通过 `claude --resume` 在原来的目录重新打开。依次尝试 Windows Terminal、PowerShell 和 CMD。
- **Claude Desktop**　双击会尝试跳回对应的 Code 会话。桌面端跳转链接会随版本变化；如果只打开了 Claude，手动选一下会话即可。一个终端窗口有多个标签时，也可能需要自己切换。

这一小时从最近一次会话活动算起，和提示词缓存的有效期分开计算。会话闲置约 **55 分钟**，它会刨个小坑，把自己埋进沙里。满一小时淡出。再有新会话，它又回来了。

### 会话在传消息，螃蟹也有悄悄话

当 Claude 的两个会话互相发消息，桌宠识别到传话事件后，离得近的那只会走过去，另一只凑过来听。离得远，有时它会直接跑过去，有时掏出手机，让一封小信飞到对方那里。

### 明明还在工作，怎么钓上鱼了？

Claude 还在写代码，它可能先把笔记本合上，拿块饼干、刷一会儿手机、吹几个泡泡，然后又一本正经地回来干活。你不用催它，任务一直在跑。

![有的趴在窗沿钓鱼，有的拍球、弹吉他、冒爱心、玩仙女棒](docs/media/actions.gif)

| 你可以试试 | 它可能会怎么做 |
| --- | --- |
| 趁它闲着点一下，再挪开鼠标 | 先盯着指针。偶尔追过来，够得着就跳起来抱住鼠标。点一下能让它松手，左右甩几下还有机会把它甩晕。 |
| 在它头上左右摸一摸 | 冒出几颗小爱心。换成连续戳它，表情会从开心变成生气，再戳几下就晕了。 |
| 把它拎起来往旁边一甩 | 顺着惯性飞出去。近处蹦一下，落差够大时开伞，往高处飞还有喷气背包。 |
| 等它自己飞上窗口，再拖动窗口 | 它会扒着窗沿晃。停稳就爬回去，太快可能只剩一只手挂着。突然关掉窗口，它会先在半空愣一下。 |
| 留它自己玩一会儿 | 坐在窗沿晃腿、钓鱼，跑到屏幕边偷偷探头，或者把小花和雪人留在窗台上。 |

<details>
<summary><b>抓鼠标有什么诀窍？</b></summary>

空闲时单击，让它进入观察状态。这条路径有约 35% 的机会开始追，指针离开它身上、在附近够得着时才会扑过来。忙起来它会自己松手。也可以什么都不做，等它闲逛时自己发现鼠标。

</details>

### 42 个动作，14 顶帽子

![14 种帽子搭配，包含毛线帽、皇冠、猫耳、草帽和蝴蝶结](docs/media/wardrobe.gif)

右键选 **服装**，给它固定一顶、随机换一顶，或者干脆不戴。**做个动作** 可以点播当前场景适合的动作。冬天会堆雪人、滑冰，12 月 31 日到 1 月 2 日还会玩仙女棒。

<details>
<summary><b>右键菜单、番茄钟和托盘</b></summary>

- **大小与安静模式**　支持 1–6 倍像素大小。想让它少跑两步就选“安静点”，工作提醒还在。
- **番茄钟和提醒**　在主宠或托盘设置 25 / 50 分钟专注，结束后休息 5 分钟。也能单独设 10 / 30 / 60 分钟后的提醒。
- **隐藏与找回**　全屏时自动避让。右键可以隐藏全部，后台继续跟踪会话；左键点托盘图标找回。也可以单独送走一只副宠。
- **启动与更新**　支持开机启动、检查更新和问题反馈。界面跟随 Windows 显示语言，支持中文和英文。

</details>

### 第一次用

没有 Claude 也能把它当普通桌宠玩。要跟踪工作，使用本机 Claude Desktop 的 Code 会话或 Claude Code CLI。安装到 `%USERPROFILE%\FlyingClawd`，勾选“接上 Claude Code”会写入 4 条提醒钩子，已有设置会先备份。钩子的参数需要 Claude Code 2.1.139 或更高版本。卸载时会移除本程序添加的钩子。

这是第一版，我会继续更新。你想让它学会什么新动作？[来告诉我](https://github.com/PrincessCirno9/FlyingClawdPet/issues)。

### 项目是怎么来的

我是 [PrincessCirno9](https://github.com/PrincessCirno9)。一次更新 Claude Desktop 后，我在桌面客户端的 **FlyingClawd** 模块里看到了这只小螃蟹。我想让它飞出 Claude 的窗口，待在自己的 Windows 桌面上，于是做了 FlyingClawdPet。

我保留了一部分原始动画，其余大多数动作都是我用 Claude 重新绘制的。我最喜欢的一个细节是它等你等得睡着了，鼠标一靠近，又装作自己没睡。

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

![Claude Pet · FlyingClawdPet](docs/media/hero-en.gif)

All I wanted was a quick peek at Claude's context usage. A few sessions later, one crab was running tests, another was scrolling on its phone, and a third was fishing off the edge of my editor.

**[▶ Watch the 52-second film](https://raw.githubusercontent.com/PrincessCirno9/FlyingClawdPet/main/docs/media/FlyingClawdPet.mp4)**　·　**[29-second vertical short](https://raw.githubusercontent.com/PrincessCirno9/FlyingClawdPet/main/docs/media/FlyingClawdPet-vertical.mp4)**

<sub>Animated demos with sample sessions and Chinese captions. Supports local Claude Desktop Code sessions and Claude Code CLI on Windows.</sub>

**[Download for Windows](https://github.com/PrincessCirno9/FlyingClawdPet/releases/latest)** · [Report an issue](https://github.com/PrincessCirno9/FlyingClawdPet/issues) · [☕ Buy me a coffee](#support-en)

Under Assets, choose the file ending in `-Setup.exe`. The installer does not have a Windows Authenticode signature. Verify it against `SHA256SUMS.txt` on the same page.

### Eight sessions later, my desktop was full of crabs

Start a new Claude Code session and a little crab parachutes in. I give them different hats so I can tell which one is fixing the homepage and which one is running tests.

![Crabs parachuting onto the editor and terminal](docs/media/airdrop.gif)

You normally get one crab per session, up to **eight on screen**. The app then reuses the longest-idle crab first. If they're all busy, sessions can share a crab.

### How much context is left?

Hover over a crab to see estimated context usage and cache time from local records. When it knows the limit, the crab shows a percentage and warns you at **85% and 95%**. When only token counts are available, it shows those instead.

Watch your crab read files, write code, look things up, delegate and run commands. Sometimes it holds up a line from Claude's reply or tells you which step of the plan it's on.

| Bubble | What it means | Shrinks after about |
| --- | --- | --- |
| **!** | A choice or approval is needed | 90 seconds |
| **?** | Claude left you a question | 60 seconds |
| **✓** | A result is waiting for review | 40 seconds |

Move closer to expand a badge. Click the bubble to try opening the matching session. You still reply and approve requests inside Claude.

### Closed the terminal? Your crab is still here.

- **Claude Code CLI**　Double-click to focus an open terminal. If you closed it, the app can try `claude --resume` in the original folder for a session used in the past hour, provided its local record is available. It tries Windows Terminal, PowerShell, then CMD.
- **Claude Desktop**　Double-click to try returning to the matching Code session. Desktop links can change. If only the app opens, select the session yourself. Multiple tabs in one terminal window may also need a manual click.

The hour starts at the last session activity and is separate from the prompt cache lifetime. After about **55 idle minutes** the crab digs a hole and buries itself in the sand. At an hour, it fades away. A new session brings it back.

### A message between crabs

When two Claude sessions exchange a message, nearby crabs can walk over and whisper. If they're far apart, one might run across your desktop or pull out a phone and send a little envelope flying.

### Is that a fishing rod?

Your tests are still running. Meanwhile, the crab has found a snack, checked its phone and blown a few bubbles. It gets right back to its laptop when it's done.

![Five crabs fishing, bouncing a ball, playing guitar, sending hearts and waving a sparkler](docs/media/actions.gif)

| Try this | Watch what happens |
| --- | --- |
| Click an idle crab and move the pointer away | It watches. Sometimes it chases, leaps and hangs on. Click to release it, or shake it loose and watch it get dizzy. |
| Rub its head back and forth | Hearts pop out. Repeated pokes make it grumpy, then dizzy. |
| Toss it across the desktop | It carries on with momentum, hops short distances, parachutes down a long drop, or fires up a jetpack to climb. |
| Move a window it's sitting on | It swings from the ledge, climbs back up or slips to one claw. Close the window and it hangs in midair for a beat. |
| Leave it alone | It might fish, swing its legs, peek from the edge of your screen or leave a flower on a windowsill. |

<details>
<summary><b>Can I make it catch my cursor?</b></summary>

Clicking an idle crab can put it in watch mode. There's a 35% chance it starts chasing on this path. Move your pointer off the crab and keep it within jumping distance. It lets go when work resumes. It can also notice the pointer while wandering.

</details>

### 42 actions, 14 hats

![Fourteen hats, from a blue beanie to cat ears](docs/media/wardrobe.gif)

Right-click **Hats** to pick one, shuffle or go bareheaded. The **Actions** menu offers moves that suit the current spot. Watch for snowmen and ice skating in winter, and sparklers from December 31 through January 2.

<details>
<summary><b>Tray controls, focus timer and reminders</b></summary>

- Choose 1–6× pixel size. Quiet mode cuts back on wandering while keeping work alerts.
- Set a 25- or 50-minute focus timer with a five-minute break, or a reminder in 10, 30 or 60 minutes.
- Crabs hide for fullscreen apps. Hide all pets without stopping session tracking, click the tray icon to bring them back, or dismiss an extra crab.
- Start with Windows, check for updates or report an issue. Setup and the pet follow your Windows display language in English or Chinese.

</details>

### First run

The pet works on its own without Claude. For session tracking, use local Claude Desktop Code sessions or Claude Code CLI. Setup installs to `%USERPROFILE%\FlyingClawd`. Connecting Claude Code adds four notification hooks after backing up existing settings. Hook arguments require Claude Code 2.1.139 or later. Uninstalling removes the hooks added by the app.

This is the first release series. I'll keep updating it. [What should the crab learn next?](https://github.com/PrincessCirno9/FlyingClawdPet/issues)

### How it started

I'm [PrincessCirno9](https://github.com/PrincessCirno9). After a Claude Desktop update, I spotted this little crab in the desktop app's **FlyingClawd** module. I wanted it to fly out of Claude's window and live on my Windows desktop. That's how FlyingClawdPet began.

I kept some of the original animations and used Claude to redraw most of the other moves. My favorite detail is the way it nods off while waiting, then tries to look wide awake when the pointer comes close.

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
