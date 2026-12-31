# FlyingClawdPet · Claude 桌宠 / Claude Pet

[中文](#中文) · [English](#english)　|　Windows 10 / 11　|　**永久免费 · Free forever**　|　[GPL-3.0-only](LICENSE)

## 中文

**领养一只 Clawd 小螃蟹，帮你盯着 Claude Desktop 的 Code 会话和 Claude Code CLI。**

一个会话在改首页，一个在跑测试，还有一个在等你点头。哪只螃蟹举着小钳子？点一下它头上的气泡，试试直接回到那个会话。

**[下载 Windows 版](https://github.com/PrincessCirno9/FlyingClawdPet/releases/latest)**　·　**[在线逗逗它](https://princesscirno9.github.io/FlyingClawdPet/)**　·　[看实际界面](#screens)　·　[B 站看《怎么来了一窝螃蟹？》](https://www.bilibili.com/video/BV15w2tzBEYq/)　·　[手机看竖版](https://princesscirno9.github.io/FlyingClawdPet/?film=vertical#film)

![FlyingClawdPet 在 Windows 桌面上跟着 Claude 会话工作和玩耍](docs/media/hero.gif)

<a href="#community"><img src=".github/qq-group.png" width="26" height="26" align="absmiddle" alt="小螃蟹交流群"></a>　[QQ 交流群](#community)　`1139689914`　·　[问题反馈](https://github.com/PrincessCirno9/FlyingClawdPet/issues)　·　[☕ 请作者喝杯咖啡](#support)

### 一个会话，空降一只

每开一个新会话，通常就有一只小螃蟹撑着伞落下来。给改首页的戴顶蓝毛线帽，给跑测试的戴顶棒球帽，一眼就能认出来。

![多只小螃蟹陆续撑伞降落在 Claude Desktop 和 Claude Code CLI 窗口旁](docs/media/airdrop.gif)

桌面上最多同时有 **8 只主蟹**。再开会话，会先复用空闲最久的那只。全都忙着时，几个会话可以共用一只。

### Claude 派了几个帮手？

Claude 每启动一个子 Agent，主蟹身边就多一只迷你蟹。它们不占那 8 个位置。你可以把小家伙拖到一边，**单击它，回到派它出来的主会话**。

![子 Agent 的迷你蟹出发、工作、等候，最后回到主蟹身边消失](docs/media/agents.gif)

子 Agent 收工后，迷你蟹会再等 **5 分钟**。这期间再叫同一位帮手回来，只要 ID 没变，原来那只就会接着干，下一次收工再重新计时。没人叫它，它就跑回大螃蟹身边，噗地变成一团烟。

已有安装版的用户，在「关于 FlyingClawdPet → 接入子 Agent 提醒」确认后重开已有的 Claude Code 会话，即可接收完整的开始、结束事件。

[看迷你蟹出发和归队](https://princesscirno9.github.io/FlyingClawdPet/#agents)　·　演示快进了 5 分钟的等待。

<a name="screens"></a>

### 哪个会话在等我？

![实际桌宠界面，从左到右是修改 Pet.cs、等待确认是否运行单元测试、提醒查看结果](.github/screens/sessions-zh.png)

<sub>Windows 桌宠截图使用示例会话。[新片](https://princesscirno9.github.io/FlyingClawdPet/#film)使用程序渲染的桌宠和模拟窗口，等待片段有快进。也可以看[第一支短片](https://www.bilibili.com/video/BV1FK21zfEJC/)。</sub>

左边这只在改 `Pet.cs`。鼠标停上去，能看到上下文已用 **68%**，还能估算缓存剩余时间。知道上下文上限时，用到 **85% 和 95%** 各提醒一次。上限不明时，有记录就显示 token 数。

| 头顶标记 | 它在告诉你什么 | 约多久缩成小标记 |
| --- | --- | --- |
| **!** | 该你选方案或批准操作了 | 90 秒 |
| **?** | Claude 问了个问题，等你回答 | 60 秒 |
| **✓** | 任务做完了，还有结果没看 | 40 秒 |

鼠标靠近，标记会重新展开。点气泡尝试切回会话，批准和回复都在 Claude 里完成。

**怎么突然盖上被子了？** Claude 正在压缩上下文。收到开始信号后，等了一会儿还没结束，它就拉起被子睡一觉。醒来时，如果本地记录里有前后的用量，它会告诉你这次省了多少 token。[试试盖被子，再叫醒它](https://princesscirno9.github.io/FlyingClawdPet/#actions)

### 终端关了，螃蟹还在

- **Claude Code CLI**　双击切回终端。如果窗口关了，最近一小时用过、仍有本地记录的会话可以尝试在原目录通过 `claude --resume` 接着聊。鼠标放上去，能看它还会等你多久。
- **Claude Desktop**　双击尝试跳回对应的 Code 会话。桌面端链接有时只能打开应用，需要再选一次会话。多个终端标签共用一个窗口时，也可能需要手动切换。

这一小时从**会话最后一次活动**算起，关窗口不会重新计时，提示词缓存也单独计算。闲置约 **55 分钟**，它会找机会钻进沙里。满 **60 分钟**，沙里的慢慢淡出，外面的背上喷气背包飞走。托盘图标会留下。

### 我在等 Claude 写完，它俩已经玩到一起了

两个会话互传消息时，离得近的螃蟹会凑过去说悄悄话。隔得远，就掏出手机，让一封信飞过去。

有时一只螃蟹走了，钢琴却留下来。旁边那只会走过去，接着弹。

![两只螃蟹轮流使用钢琴、鱼缸、电视和打碟机](docs/media/sharing.gif)

**钢琴、鱼缸、电视、打碟机**能在原地留约 80 秒。同一窗沿或桌面上，附近合适的螃蟹有机会接手。看鱼要有窗沿，打碟要戴棒球帽。交接时道具留在原位，闲置到期才冒烟消失。钢琴和打碟机都是无声动画。[看看它们怎么接手](https://princesscirno9.github.io/FlyingClawdPet/#sharing)

### 107 个动作，17 款头饰

右键选 **服装**，可以固定一款、随机换装或不戴。**做个动作** 只列出当前服装和位置适合的动作。其中 **28 个动作需要特定服装**。给它戴上草帽去钓鱼，戴上猫耳再摸摸头，或者换上厨师帽，看看蒸笼里有什么。

![财神爷捧元宝、圣诞驯鹿拆礼物、跨年礼花帽放烟花](docs/media/festivals.gif)

戴上财神爷头饰，除了捧元宝，还能给隔壁拜年。

![小财神展开新年好竖幅，抛出红包，旁边的螃蟹抬起钳子接住](docs/media/new-year.gif)

右键选 **做个动作 → 当前服装专属**。小财神会展开一幅红底金字的「新年好」。选「发红包」，同屏空闲的螃蟹就会抬钳接住，拆出一枚金币。只有一只大螃蟹时，迷你蟹也能接。没有合适的伙伴时，发红包会暂时变灰。红包是桌宠动画，不涉及支付。

[挂起竖幅](https://princesscirno9.github.io/FlyingClawdPet/?batch=4&move=springScroll#actions)　·　[看看谁接到红包](https://princesscirno9.github.io/FlyingClawdPet/?batch=4&move=redPacket#actions)

扮成圣诞驯鹿能拆礼物，换上跨年礼花帽能放烟花。原来的圣诞帽也还在，冬天戴它能堆雪人。

**[在线预览 65 个动作](https://princesscirno9.github.io/FlyingClawdPet/#actions)**　·　[窗沿喂鸟](https://princesscirno9.github.io/FlyingClawdPet/?batch=2#actions)　·　[放风筝](https://princesscirno9.github.io/FlyingClawdPet/?batch=3#actions)　·　[节日换装](https://princesscirno9.github.io/FlyingClawdPet/?batch=4#actions)

<details>
<summary><b>怎么逗它玩？</b></summary>

![几只小螃蟹在窗沿钓鱼、拍球、弹吉他、冒爱心和玩仙女棒](docs/media/actions.gif)

- 空闲时点一下，再挪开指针。它偶尔会追上来抱住鼠标，点一下就松手。摸摸头会冒爱心，连戳几下也会惹它生气。
- 拎起来往旁边甩，落差够大时它会开伞。拖动它坐着的窗口，它会扒住窗沿，速度太快还会滑到只剩一只手挂着。
- 等它自己飞上窗沿，看看它晃腿、喂小鸟。试试不同的[帽子搭配](docs/media/wardrobe.gif)，也可以看[工作动作](docs/media/companions.gif)、[闲暇玩法](docs/media/pastimes.gif)和[窗沿小剧场](docs/media/diversions.gif)。

</details>

### 第一次领养

在 [Releases](https://github.com/PrincessCirno9/FlyingClawdPet/releases/latest) 的 Assets 里选以 `-Setup.exe` 结尾的文件，安装到 `%USERPROFILE%\FlyingClawd`。安装包没有 Windows Authenticode 签名，可用同页的 `SHA256SUMS.txt` 核对文件。

没有 Claude 也能当普通桌宠玩。要接入完整会话提醒，安装时勾选 **接上 Claude Code**。程序会先备份已有设置，再添加 8 条提醒钩子，卸载时移除本程序添加的钩子。钩子参数需要 Claude Code 2.1.139 或更高版本。

<details>
<summary><b>从旧版升级，怎么接入子 Agent 和压缩提醒？</b></summary>

一键更新会保留原有配置。右键小螃蟹或托盘图标，打开 **关于 FlyingClawdPet**，按需分别确认以下两项，然后重新打开已有的 Claude Code 会话。

- **接入子 Agent 提醒**　补上 `SubagentStart` 和 `SubagentStop`。没接入时，只能从本地日志推断部分前台子任务。
- **接入压缩提醒**　补上 `PreCompact` 和 `PostCompact`。没有开始信号就不会盖被子，有前后用量仍可显示压缩结果。

</details>

<details>
<summary><b>看安装界面和右键菜单</b></summary>

![Windows 安装界面](.github/screens/setup-zh.png)

![右键菜单、服装、语言和子 Agent 设置](.github/screens/controls-zh.png)

- **语言 / Language**　跟随系统、简体中文或 English。切换后所有螃蟹立即生效，台词会在所选语言里轮换。会话原文和文件名保持原样。
- **番茄钟和提醒**　主蟹和托盘可以设置 25 或 50 分钟专注，结束后休息 5 分钟。也能设 10、30 或 60 分钟后的提醒。
- **大小与安静模式**　支持 1–6 倍像素。选「安静点」会少走动，工作提醒照常。全屏时自动避让。隐藏全部后继续跟踪会话，左键点托盘图标找回。
- **更新**　安装版选择「立即更新并重启」，会下载新版、验证签名并重新打开桌宠，保留个人设置、启动项和 Claude 提醒。便携版从浏览器下载。

</details>

### 隐私

桌宠在本机读取会话状态和记录。气泡可能显示会话名和消息摘要，分享屏幕前可以先隐藏。默认每天向 GitHub 检查一次正式版本，可在「关于」里关闭。版本检查不上传会话内容。

<a name="community"></a>

### 一起养螃蟹

<img src=".github/qq-group.png" width="64" height="64" align="left" alt="戴皇冠的小螃蟹">

**QQ 交流群　`1139689914`**　欢迎来晒桌面、提动作。遇到问题可以[提交反馈](https://github.com/PrincessCirno9/FlyingClawdPet/issues)，附上版本号和复现步骤。截图记得遮住会话内容。

<br clear="left">

### 这只螃蟹是怎么来的？

我是 [PrincessCirno9](https://github.com/PrincessCirno9)。一次更新 Claude Desktop 后，我在桌面客户端的 **FlyingClawd** 模块里看到了这只小螃蟹。我想让它飞出 Claude 的窗口，待在自己的 Windows 桌面上，于是做了 FlyingClawdPet。

我保留了一部分原始动画，其余大多数动作都是我用 Claude 重新绘制的。现在它会跟着手头的事换台词。比如弹琴时点一下它，听听它怎么接话。

<a name="support"></a>

### ☕ 请作者喝杯咖啡

如果这只小螃蟹让你笑过，欢迎给项目点一颗 **Star**，也可以在 [爱发电 · PrincessCirno9](https://afdian.com/a/PrincessCirno9) 请我喝杯咖啡，或用微信扫码赞赏。**支持完全自愿，所有功能和后续更新永久免费。**

<p align="center"><a href=".github/wechat-reward.png"><img src=".github/wechat-reward.png" width="180" alt="微信赞赏码，点击放大"></a></p>

<details>
<summary>什么时候会收到支持提醒？</summary>

每天使用满 30 分钟算一个活跃日。前 7 个活跃日后，它可能问你要不要点 Star。再过 7 个活跃日，它可能端起咖啡。之后每隔 21 个活跃日轮换一次，只在空闲时出现。右键气泡可收起，也能在「关于」中关闭「偶尔提醒支持作者」。

</details>

<details>
<summary><b>从源码构建</b></summary>

[下载完整工程](https://github.com/PrincessCirno9/FlyingClawdPet/archive/refs/heads/main.zip) 并解压，在 Windows 项目根目录运行以下命令，先编译桌宠，再生成安装包。

```powershell
.\build.cmd
.\installer\build.cmd
```

动画和图标已包含在内。重新生成资源或运行 JavaScript 测试需要 Node.js。参见[开发文档](开发文档.md)和[绘图脚本](drawing/patch)。

</details>

### 致谢与许可

会话提醒机制参考了 [ClawdPet](https://github.com/JasperYubo/ClawdPet)。本项目与 Anthropic 无隶属关系。

部分动作创意参考 [Clawd 400 by 风花叶](https://github.com/khiqwq/clawd-400)。原作美术采用 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)，详见[原项目 NOTICE](https://github.com/khiqwq/clawd-400/blob/main/NOTICE.md)。这些动作按本项目的方眼、配色和分层头饰重新绘制，调整了节奏、动作衔接和烟雾效果。

原创代码 © 2026 PrincessCirno9，采用 [GNU GPL 第 3 版](LICENSE)（`GPL-3.0-only`）。Clawd 形象及官方原始动画归 Anthropic 所有。图片、动画等美术素材不在代码许可范围内。历史版本以对应标签中的许可证为准。

---

## English

**Adopt a tiny Clawd crab to follow your Code sessions in Claude Desktop and Claude Code CLI on Windows.**

One session is editing your homepage, another is running tests, and a third needs a decision. Look for the raised claw. Click the bubble to try jumping back to that session.

**[Download for Windows](https://github.com/PrincessCirno9/FlyingClawdPet/releases/latest)** · **[Play with the demo](https://princesscirno9.github.io/FlyingClawdPet/?lang=en)** · [App screenshots](#screens-en) · [Watch on Bilibili](https://www.bilibili.com/video/BV15w2tzBEYq/) · [Vertical short](https://princesscirno9.github.io/FlyingClawdPet/?lang=en&film=vertical#film)

![FlyingClawdPet follows Claude sessions on a Windows desktop](docs/media/hero-en.gif)

<img src=".github/qq-group.png" width="26" height="26" align="absmiddle" alt="Crab community icon">　QQ group `1139689914` · [Report an issue](https://github.com/PrincessCirno9/FlyingClawdPet/issues) · [☕ Buy me a coffee](#support-en)

### A new session parachutes in

Usually, each session gets its own crab. Give the one working on your homepage a blue beanie and the one running tests a baseball cap. Now you can tell them apart at a glance.

![Crabs parachute onto Claude Desktop and Claude Code CLI windows](docs/media/airdrop.gif)

You can have **eight main crabs** on screen at once. After that, the longest-idle crab takes the next session. If all eight are busy, sessions can share a crab.

### How many helpers did Claude send out?

Each Claude subagent gets a little crab of its own, separate from those eight. Drag it anywhere. **Click once to return to its parent session.**

![A subagent crab at work, waiting and returning to its parent](docs/media/agents.gif)

When a subagent finishes, its crab waits **five minutes**. If work resumes under the same agent ID, the same crab picks up where it left off. The countdown starts over when it finishes again. Otherwise it scurries back to its parent and disappears in a puff of smoke.

If you upgraded an existing installation, choose **About FlyingClawdPet → Connect subagent hooks** and reopen existing Claude Code sessions to get both start and stop events.

[Watch the helpers come and go](https://princesscirno9.github.io/FlyingClawdPet/?lang=en#agents) · The demo fast-forwards the five-minute wait.

<a name="screens-en"></a>

### Which session needs me?

![An edit to Pet.cs, a request to run unit tests and a completed task](.github/screens/sessions-en.png)

<sub>Windows app screenshots use sample sessions. The [new film](https://princesscirno9.github.io/FlyingClawdPet/?lang=en#film) uses rendered pets and simulated windows with time skips. [Watch the first film](https://www.bilibili.com/video/BV1FK21zfEJC/).</sub>

The crab on the left is editing `Pet.cs`. Hover over it to see the estimated cache time and context usage, **68%** here. When the limit is known, you get a heads-up at **85% and 95%**. Otherwise the pet shows a token count if one is available.

| Badge | What it means | Shrinks after about |
| --- | --- | --- |
| **!** | Claude needs a choice or approval | 90 seconds |
| **?** | Claude left a question for you | 60 seconds |
| **✓** | A result is ready to review | 40 seconds |

Move closer to expand a badge. Click the bubble to try opening the matching session. You still reply and approve requests inside Claude.

**Why the blanket?** When Claude starts compacting the conversation and the wait lasts long enough, your crab tucks itself in. On waking, it can show how many tokens were saved if the local record includes both counts. [Tuck it in and wake it up](https://princesscirno9.github.io/FlyingClawdPet/?lang=en#actions)

### Closed the terminal? Your crab is still here.

- **Claude Code CLI** · Double-click to focus an open terminal. If you closed it, the pet can try `claude --resume` in the original folder for a session used in the past hour, provided the local record is available. Hover to see how much time is left.
- **Claude Desktop** · Double-click to try returning to the matching Code session. Sometimes the link opens only the app. You may still need to select the session or switch tabs in a shared terminal window.

The hour starts at the **last session activity**. Closing a window doesn’t reset it. The prompt cache has its own lifetime. After about **55 idle minutes**, the crab looks for a chance to burrow. At **60 minutes**, a buried crab fades out and one above ground flies away with a jetpack. The tray icon stays put.

### Who left a piano on my desktop?

When two sessions exchange a message, nearby crabs can lean in and whisper. Farther apart, one may pull out a phone and send an envelope flying across the screen.

They also share things. A crab can leave its piano behind for the next one to play.

![Crabs take turns at a piano, a fishbowl, a TV and a DJ deck](docs/media/sharing.gif)

A **piano, fishbowl, TV or DJ deck** can stay in place for about 80 seconds. A nearby crab on the same ledge or desktop may take over. Fishbowls need a ledge and DJ decks need a baseball cap. The prop stays put during handoffs, then vanishes in a puff of smoke when left alone. The piano and DJ deck are silent. [Watch a handoff](https://princesscirno9.github.io/FlyingClawdPet/?lang=en#sharing)

### 107 actions and 17 hats

Right-click **Hats** to pick one, shuffle or go bareheaded. **Actions** lists moves that suit the outfit and location. **28 moves depend on what your crab wears.** Try a straw hat for fishing, cat ears for purring or a chef’s hat to peek inside the steamer.

![A gold ingot, a Christmas reindeer opening a gift and New Year fireworks](docs/media/festivals.gif)

The God of Wealth can offer a gold ingot, unroll a Lunar New Year greeting or give a red envelope.

![The God of Wealth unrolls a festive scroll, then a nearby crab catches a red envelope](docs/media/new-year.gif)

Right-click **Actions → Outfit specials**. Pick **New Year scroll** to reveal the gold lettering, or **Give a red envelope** to watch a nearby idle crab catch it and unwrap a gold coin. Even a tiny helper can catch it. The option is disabled until a suitable friend is on the same screen. The envelope is purely visual and involves no money.

[Unroll the scroll](https://princesscirno9.github.io/FlyingClawdPet/?lang=en&batch=4&move=springScroll#actions) · [Catch a red envelope](https://princesscirno9.github.io/FlyingClawdPet/?lang=en&batch=4&move=redPacket#actions)

The Christmas reindeer unwraps a gift and the New Year hat sets off fireworks. The original Santa hat is still there for building snowmen in winter.

**[Preview 65 actions](https://princesscirno9.github.io/FlyingClawdPet/?lang=en#actions)** · [Feed a bird](https://princesscirno9.github.io/FlyingClawdPet/?lang=en&batch=2#actions) · [Fly a kite](https://princesscirno9.github.io/FlyingClawdPet/?lang=en&batch=3#actions) · [Holiday outfits](https://princesscirno9.github.io/FlyingClawdPet/?lang=en&batch=4#actions)

<details>
<summary><b>How do I play with it?</b></summary>

![Crabs fishing, bouncing a ball, playing guitar, sending hearts and waving a sparkler](docs/media/actions.gif)

- Click an idle crab and move your pointer away. It might chase and grab it. Click to release. Rub its head for hearts or keep poking to make it grumpy.
- Toss it across the screen and it may open a parachute. Move a window it’s sitting on and watch it cling to the ledge, sometimes by a single claw.
- Leave it alone to watch it fly up to a window, swing its legs or feed a bird. Browse [hat pairings](docs/media/wardrobe.gif), [work animations](docs/media/companions-en.gif), [pastimes](docs/media/pastimes-en.gif) and [window ledge tricks](docs/media/diversions-en.gif).

</details>

### First run

Choose the file ending in `-Setup.exe` under Assets in the [latest release](https://github.com/PrincessCirno9/FlyingClawdPet/releases/latest). Setup installs to `%USERPROFILE%\FlyingClawd`. The installer has no Windows Authenticode signature. Check it against `SHA256SUMS.txt` on the same page.

You can play with the pet without Claude. To enable the full set of notifications, select **Connect to Claude Code** in Setup. It backs up existing settings and adds eight hooks. Uninstalling removes the hooks it added. Hook arguments require Claude Code 2.1.139 or later.

<details>
<summary><b>Upgrading? Connect subagent and compaction hooks</b></summary>

One-click updates preserve your existing configuration. Right-click a crab or the tray icon, open **About FlyingClawdPet**, and confirm the options you want. Reopen existing Claude Code sessions afterward.

- **Connect subagent hooks** adds `SubagentStart` and `SubagentStop`. Without them, the pet can infer only some foreground tasks from local logs.
- **Connect compaction hooks** adds `PreCompact` and `PostCompact`. Without a start event, the crab skips the nap. It can still show the result when both token counts are available.

</details>

<details>
<summary><b>See Setup and the right-click menus</b></summary>

![Windows installer](.github/screens/setup-en.png)

![Hats, language and subagent settings](.github/screens/controls-en.png)

- **语言 / Language** · Choose System default, 简体中文 or English. Every crab switches immediately and cycles through lines in the chosen language. Session text and filenames stay as written.
- **Focus and reminders** · Use the main crab or tray to start a 25- or 50-minute focus session with a five-minute break. Set a reminder for 10, 30 or 60 minutes.
- **Size and quiet mode** · Choose 1–6× pixel size. Quiet mode cuts back on wandering while keeping work alerts. Crabs hide for fullscreen apps. Hide all pets without stopping session tracking and click the tray icon to bring them back.
- **Updates** · Choose **Update & restart** to download and verify a signed release. Preferences, startup choice and Claude hooks stay intact. Portable copies use the browser.

</details>

### Privacy

The pet reads session activity and transcripts locally. Bubbles can show session names and message excerpts. Hide them before sharing your screen. Daily GitHub update checks don’t upload session content. You can turn them off under About.

### Meet the community

Search QQ for group `1139689914` to share a screenshot or suggest a new move. To [report an issue](https://github.com/PrincessCirno9/FlyingClawdPet/issues), include your version and steps to reproduce it. Hide private session details in screenshots.

### How it started

I’m [PrincessCirno9](https://github.com/PrincessCirno9). After a Claude Desktop update, I spotted this little crab in the desktop app’s **FlyingClawd** module. I wanted it to fly out of Claude’s window and live on my Windows desktop. That’s how FlyingClawdPet began.

I kept some of the original animations and used Claude to redraw most of the other moves. The crab has different things to say depending on what it’s doing. Try clicking it during a piano solo.

<a name="support-en"></a>

### ☕ Buy me a coffee

If your crab has made you smile, give the project a **Star**, buy me a coffee on [Afdian · PrincessCirno9](https://afdian.com/a/PrincessCirno9) or scan the WeChat code below. **Tips are optional. All features and future updates stay free.**

<p align="center"><a href=".github/wechat-reward.png"><img src=".github/wechat-reward.png" width="180" alt="WeChat appreciation code. Click to enlarge."></a></p>

<details>
<summary>When will I see a support request?</summary>

Each day with at least 30 minutes of activity counts once. After seven active days, your crab may ask for a Star. Seven active days later, it may ask for coffee. After that, prompts alternate every 21 active days, only during idle moments. Right-click to dismiss or disable **Occasional support requests** under About.

</details>

<details>
<summary><b>Build from source</b></summary>

[Download the full project](https://github.com/PrincessCirno9/FlyingClawdPet/archive/refs/heads/main.zip), extract it on Windows and run these commands in the project root to build the pet and installer.

```powershell
.\build.cmd
.\installer\build.cmd
```

Animation data and icons are included. Node.js is needed to regenerate artwork or run JavaScript tests. See the [drawing scripts](drawing/patch) and [development guide in Chinese](开发文档.md).

</details>

### Credits and license

[ClawdPet](https://github.com/JasperYubo/ClawdPet) inspired the session notifications. This project has no affiliation with Anthropic.

Some action ideas come from [Clawd 400 by 风花叶](https://github.com/khiqwq/clawd-400). The original artwork is licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). See the [upstream NOTICE](https://github.com/khiqwq/clawd-400/blob/main/NOTICE.md). The moves were redrawn with this pet’s square eyes, palette and layered hats, with changes to timing, transitions and smoke effects.

Original code © 2026 PrincessCirno9 is licensed under [GNU GPL version 3](LICENSE) (`GPL-3.0-only`). Anthropic owns the Clawd character and original official animations. Images, animations and other artwork are outside the code license. For earlier releases, see the license at the corresponding tag.
