using System;
using System.Collections.Generic;

namespace FlyingClawd
{
    static partial class Talk
    {
        internal static bool Has(string key) { return L.ContainsKey(key); }

        // All pets share a sequence per situation. Draw only when asked, never on a timer here.
        sealed class Sequence
        {
            readonly int[] order;
            int left;

            internal Sequence(int length)
            {
                order = new int[length];
                for (int i = 0; i < length; i++) order[i] = i;
                left = length;
            }

            internal int Draw()
            {
                // Draw without replacement. The last draw of a round always ends up at index 0.
                // On the next round's first draw, leave that one in the pool for a later turn.
                int first = 0;
                if (left == 0) { left = order.Length; if (left > 1) first = 1; }
                int slot = rnd.Next(first, left);
                int result = order[slot];
                order[slot] = order[--left];
                order[left] = result;
                return result;
            }
        }

        static readonly Dictionary<string, Sequence> sequences = new Dictionary<string, Sequence>();
        static Ui.Phrase NextLine(string key, Ui.Phrase[] a)
        {
            lock (sequences)
            {
                Sequence seq;
                if (!sequences.TryGetValue(key, out seq)) sequences[key] = seq = new Sequence(a.Length);
                return a[seq.Draw()];
            }
        }

        // Some tool events have no filename, description or query. Use a whole sentence
        // instead of leaving half of a sentence behind when the argument is absent.
        static string PlainKey(string key)
        {
            switch (key)
            {
                case "看": case "改": case "跑命令": case "找": case "上网搜":
                case "派帮手": case "看技能": case "用工具": case "传话":
                    return "plain:" + key;
                default: return key;
            }
        }

        static Ui.Phrase P(string zh, string en) { return new Ui.Phrase(zh, en); }

        static void AddLines(string key, params Ui.Phrase[] extra)
        {
            Ui.Phrase[] original;
            if (!L.TryGetValue(key, out original)) { L.Add(key, extra); return; }
            var merged = new Ui.Phrase[original.Length + extra.Length];
            original.CopyTo(merged, 0);
            extra.CopyTo(merged, original.Length);
            L[key] = merged;
        }

        static Talk()
        {
            WorkLines();
            WaitingLines();
            BreakLines();
            TouchLines();
            PlayLines();
            HelperLines();
        }

        static void WorkLines()
        {
            AddLines("看",
                P("翻开 {0} 看看", "Opening {0}"),
                P("在读 {0} 这页", "On the page marked {0}"),
                P("顺着 {0} 往下看", "Reading through {0}"),
                P("小钳子指着 {0}", "Claw on {0}"),
                P("逐行瞧瞧 {0}", "Scanning {0} line by line"));
            AddLines("plain:看",
                P("让我翻一翻文件", "Reading a file"),
                P("小钳子跟着行走", "Following the lines"),
                P("这页得仔细看", "Reading this page closely"));
            AddLines("改",
                P("在 {0} 里敲字", "Typing in {0}"),
                P("给 {0} 改几笔", "Revising {0}"),
                P("小钳子在改 {0}", "Claws at work on {0}"),
                P("正在写 {0}", "Writing {0}"),
                P("给 {0} 落笔啦", "Putting pen to {0}"));
            AddLines("plain:改",
                P("正在改文件", "Editing a file"),
                P("动笔写进文件里", "Writing to a file"),
                P("两只钳子轮流敲", "Typing with both claws"));
            AddLines("跑命令",
                P("终端开跑：{0}", "In the terminal: {0}"),
                P("陪你盯着：{0}", "Keeping an eye on {0}"),
                P("等输出：{0}", "Waiting for output: {0}"),
                P("看这一行：{0}", "Running this line: {0}"),
                P("光标在闪：{0}", "Cursor blinking: {0}"));
            AddLines("plain:跑命令",
                P("终端正跑着呢", "Command running"),
                P("我盯着终端输出", "Watching the terminal"),
                P("等终端回个话", "Waiting on the terminal"),
                P("嘀，命令执行中", "Beep! Running a command"));
            AddLines("找",
                P("顺着线索找 {0}", "On the trail of {0}"),
                P("找找哪儿有 {0}", "Searching for {0}"),
                P("看看能不能找到 {0}", "Let's look up {0}"),
                P("挨个角落找 {0}", "Checking corners for {0}"));
            AddLines("plain:找",
                P("正翻着文件找线索", "Searching the files"),
                P("放大镜拿稳了", "Magnifier ready!"),
                P("躲哪儿了呢？", "Where could it be?"));
            AddLines("上网搜",
                P("上网查查 {0}", "Looking up {0} online"),
                P("搜一搜：{0}", "Web search: {0}"),
                P("网上有 {0} 的线索吗？", "Any clues online for {0}?"),
                P("翻翻搜索结果：{0}", "Searching the web for {0}"));
            AddLines("plain:上网搜",
                P("我上网找找看", "Searching online"),
                P("去网上找点线索", "Looking for clues online"),
                P("看看网上怎么说", "Checking the web"));
            AddLines("看网页",
                P("网页翻到哪儿啦？", "Where was I on this page?"),
                P("抬头看一眼网页", "Peeking at a webpage"),
                P("这页字有点多呀", "Reading the fine print"),
                P("沿着网页往下看", "Reading down the page"));
            AddLines("派帮手",
                P("小帮手，看看 {0}", "A hand with {0}, please!"),
                P("请个搭档来做 {0}", "Calling a buddy for {0}"),
                P("这边需要帮手：{0}", "A helper for {0}"),
                P("分头忙：{0}", "Teaming up on {0}"));
            AddLines("plain:派帮手",
                P("再来一双小钳子！", "Another pair of claws!"),
                P("喊个小帮手来", "Calling a little helper"),
                P("这活儿分头做", "Splitting up the work"),
                P("小搭档，来帮忙！", "A little help, please!"));
            AddLines("看技能",
                P("读读 {0} 的用法", "Reading up on {0}"),
                P("查一下技能：{0}", "Checking skill: {0}"),
                P("翻开技能书：{0}", "Skill book open to {0}"));
            AddLines("plain:看技能",
                P("翻翻技能书", "Checking the skill book"),
                P("这招怎么用来着？", "How does this skill work?"),
                P("让我看看用法", "Reading the instructions"));
            AddLines("用工具",
                P("这回用 {0}", "Using {0} this time"),
                P("拿好工具：{0}", "Tool in hand: {0}"),
                P("工具箱里有 {0}", "From my toolbox: {0}"));
            AddLines("plain:用工具",
                P("工具拿好啦", "Got my tools ready"),
                P("我来试试这个工具", "Trying a tool"),
                P("工具箱开工！", "Toolbox time!"));
            AddLines("传话",
                P("小纸条：{0}", "A little note: {0}"),
                P("捎句话：{0}", "Carrying a message: {0}"),
                P("发个消息：{0}", "Sending a message: {0}"));
            AddLines("plain:传话",
                P("我来递张小纸条", "Passing a little note"),
                P("正忙着传话", "Relaying a message"),
                P("给隔壁捎个信", "Sending a note next door"));
            AddLines("有问题想问你",
                P("这一步想听你的", "Your call on this one"),
                P("借你一小会儿？", "Got a moment?"),
                P("有个选择留给你", "A choice for you"),
                P("你觉得怎么选？", "Which would you pick?"));
            AddLines("在想",
                P("先把思路理一理", "Sorting out my thoughts"),
                P("让我换个角度想", "Trying another angle"),
                P("横着想想看…", "Thinking sideways…"),
                P("这一步该怎么走呢", "Which way from here?"),
                P("脑袋里冒泡泡了", "Ideas bubbling up"),
                P("等等，我捋捋", "Hang on, thinking…"));
            AddLines("想好了，动手写",
                P("把想法敲下来", "Typing out an idea"),
                P("钳子跟上脑袋啦", "Claws catching up!"),
                P("先写下这一段", "Writing this part down"),
                P("开写，哒哒哒！", "Here come the words!"));
            AddLines("写回复",
                P("给你敲几行字", "Typing a few lines for you"),
                P("等我挑个好说法", "Looking for the right words"),
                P("小钳子写回信中", "A reply in the works"),
                P("这句怎么说更清楚？", "How can I put this clearly?"),
                P("让我把话说顺", "Shaping my reply"));
            AddLines("看结果，想下一步",
                P("先读一遍输出", "Reading the output"),
                P("我看看它怎么说", "Let's see what came back"),
                P("得对照一下结果", "Comparing the results"),
                P("从这里接着想…", "Thinking it through…"));
            AddLines("埋头写着呢",
                P("还在忙，钳子没闲着", "Both claws still at work"),
                P("哒哒哒，接着写", "Tap tap, still writing"),
                P("让我再琢磨几行", "Working on a few more lines"),
                P("这段得慢慢写", "Taking care with this part"));
            AddLines("还在埋头写，别急",
                P("我还在这儿写呢", "Still here, still writing"),
                P("换只钳子接着敲", "Switching typing claws"),
                P("字有点多，你伸个懒腰？", "Long one. Stretch break?"),
                P("我在忙，你先歇歇", "I'll work. You take five!"),
                P("还要忙一会儿哦", "Still working on it"));
        }

        static void WaitingLines()
        {
            AddLines("done",
                P("有回复啦！", "A reply for you!"),
                P("这一轮写完了", "This reply is ready"),
                P("请看这边～", "Over here, please!"),
                P("回信请查收", "Your reply is waiting"),
                P("给你递上来啦", "Here you go!"));
            AddLines("nudge",
                P("有封回信等你拆", "A reply to open"),
                P("点我去看回复吧", "Click to see the reply"),
                P("我帮你守着回信", "Guarding your reply"),
                P("这边有新回复哦", "A new reply over here"),
                P("回信还在这儿呢", "Your reply is right here"),
                P("举个钳子提醒你", "One little claw waving!"));
            AddLines("wait1",
                P("慢慢想，我等你", "Take your time. I'll wait"),
                P("我举着钳子呢", "Claw up, waiting!"),
                P("想好了就叫我", "Give me a wave when ready"));
            AddLines("wait2",
                P("在这儿给你占个座", "Keeping your seat warm"),
                P("我就在窗边等", "Waiting by the window"),
                P("等你来拿主意", "Waiting for your call"));
            AddLines("wait3",
                P("打个哈欠，继续等", "Yawn… still here"),
                P("你来时轻轻敲我", "Give me a gentle tap"),
                P("我趴这儿歇会儿", "Resting here for a bit"));
            AddLines("wait:flower", P("花和我都在等你", "My flower misses you too"), P("浇点水，再等等", "Watering while I wait"));
            AddLines("wait:snack", P("一人半块，怎么样？", "Half a cookie each?"), P("等你一起吃", "Saving a bite for you"));
            AddLines("wait:phone", P("看看有没新消息", "Checking my messages"), P("等你，我刷一会儿", "Scrolling till you're back"));
            AddLines("wait:snooze", P("轻轻叫我就好", "Just whisper when ready"), P("留只眼睛等你…", "One eye open for you…"));
            AddLines("wait:coffee", P("你那杯还热着", "Yours is still warm"), P("喝一口，等一等", "Sip a little, wait a little"));
            AddLines("wait:guitar", P("这段前奏留给你", "An intro just for you"), P("等你来点歌", "Waiting for a request"));
            AddLines("wait:look", P("刚才是你的脚步声？", "Was that you?"), P("让我瞧瞧你回来没", "Back yet? Just checking"));
            AddLines("wait:fishing", P("鱼漂也在等", "The float's waiting too"), P("咬钩了就喊你", "I'll wave if I get a bite"));
            AddLines("wait:sit", P("留了个并排的空位", "There's room beside me"), P("我数着脚趾等你", "Counting toes while I wait"));
            AddLines("wait:stretch", P("先伸伸小短腿", "Stretching my little legs"), P("伸个懒腰再等", "A stretch while I wait"));
            AddLines("wait:race", P("我绕一圈再等你", "One lap while I wait"), P("给你留个副驾", "Passenger seat's yours"));
            AddLines("wait:sweep", P("等你时扫扫灰", "Dusting while I wait"), P("扫出一块空地等你", "Clearing a spot for you"));
            AddLines("atlast",
                P("啊，是你的脚步声！", "I knew those footsteps!"),
                P("刚好给你留了位子", "Saved you a spot"),
                P("你回来，我就精神啦", "Wide awake now you're back"),
                P("我把回信看好啦", "Kept your reply safe"));
            AddLines("seen",
                P("咦，你看到啦", "Oh, you found it!"),
                P("正想挥手叫你呢", "Just about to wave!"),
                P("你慢慢看，我在旁边", "Take a look. I'm right here"),
                P("我把位置让给你", "I'll scoot over"));
            AddLines("got",
                P("小纸条收到了", "Got the note"),
                P("耳朵竖着呢", "I'm all ears"),
                P("听见啦，多谢！", "Heard you, thanks!"));
            AddLines("lost",
                P("没跳过去，请在 Claude 里选会话", "Select the chat in Claude"),
                P("请到 Claude 里点开这段会话", "Open this chat in Claude"));
            AddLines("noterm",
                P("终端没找到，检查一下？", "Can't find the terminal"),
                P("没能打开终端", "Couldn't open the terminal"),
                P("这次没能切到终端", "Can't reach the terminal"));
            AddLines("resume",
                P("让我翻回上次那页", "Finding our place…"),
                P("去接上那段对话", "Picking up our chat…"),
                P("咱们回终端看看", "Back to the terminal"),
                P("接着上回的话题？", "Shall we pick up there?"));
            AddLines("stop",
                P("小钳子先收起来", "Claws down for now"),
                P("先停在这儿", "Stopping here"),
                P("暂停一下，听你的", "Pausing here"));
            AddLines("sand",
                P("嘘，我在装沙丘", "Shh, I'm a sand dune"),
                P("钳子还露在外面吗？", "Can you see my claws?"),
                P("沙子里有个小窝", "A little nest in the sand"),
                P("留两个眼睛看你", "Two eyes above the sand"));
        }

        static void BreakLines()
        {
            AddLines("caught",
                P("这就把钳子放回键盘", "Claws back on the keys"),
                P("咳，看这里，看工作", "Ahem. Back to the task"),
                P("是你呀，吓我一跳", "Oh! You startled me"),
                P("刚好歇够啦", "That's my break over"));
            AddLines("fish:ball",
                P("今天练练左钳", "Left claw practice"),
                P("接住！再拍一下", "Catch! One more bounce"),
                P("球别滚进终端里", "Stay out of my terminal!"));
            AddLines("fish:snack",
                P("键盘别接饼干屑啊", "No crumbs on the keys!"),
                P("咔嚓，小声点吃", "A very quiet crunch"),
                P("我给右钳也留一口", "A bite for each claw"));
            AddLines("fish:music",
                P("踩着拍子敲键盘", "Typing to the beat"),
                P("耳机比我壳还大", "Big headphones, tiny crab"),
                P("这段适合横着走", "Perfect for a sidestep"));
            AddLines("fish:bubbles",
                P("吹个圆圆的句号", "One round little period"),
                P("别戳，快飘起来啦", "Don't pop it yet!"),
                P("这颗泡泡送你", "A bubble for you"));
            AddLines("fish:dance",
                P("左两步，右两步", "Two steps each way"),
                P("八条腿怎么对拍呀", "Eight feet, one beat"),
                P("小钳子跟着摇", "Wave those claws!"));
            AddLines("fish:sneeze",
                P("阿、阿、阿嚏！", "Ah… ah… achoo!"),
                P("谁扬起的灰呀", "Who kicked up the dust?"),
                P("纸巾借一张？", "Spare a tissue?"));
            AddLines("fish:flower",
                P("给小苗匀口水", "A sip for my sprout"),
                P("你的桌面长花啦", "A desktop in bloom"),
                P("叶子又长高一点", "One leaf taller"));
            AddLines("fish:coffee",
                P("一小口提提神", "A tiny pick-me-up"),
                P("这杯不加糖", "No sugar in this one"),
                P("小心，杯子还烫", "Careful, hot mug!"));
            AddLines("fish:look",
                P("左右都看看", "Checking both ways"),
                P("你刚才路过了？", "Was that you passing by?"),
                P("伸个脑袋瞧瞧", "Just a quick peek"));
            AddLines("fish:stretch",
                P("伸直，放松，再来", "Stretch, relax, repeat"),
                P("跟我抻抻肩？", "Shoulder stretch with me?"),
                P("伸开我的小钳子", "Stretching both claws"));
            AddLines("fish:phone",
                P("屏幕里还有个屏幕", "A screen inside a screen"),
                P("我就划一下…", "Just one swipe…"),
                P("大钳子按不准小键", "Big claws, tiny keys"));
            AddLines("fish:guitar",
                P("我试试这个和弦", "Trying a chord"),
                P("这根弦有点痒", "That string tickles"),
                P("一只钳子拨一根", "One string per claw"));
            AddLines("fish:sweep",
                P("饼干屑往这边扫", "Crumbs, this way!"),
                P("角落里还有一粒", "One speck in the corner"),
                P("小扫把借过啦", "Little broom coming through"));
            AddLines("fish:race",
                P("绕着窗口兜个风", "One lap around the window"),
                P("车小，转弯也快", "Tiny car, tight turns"),
                P("慢点，我才刚上车", "Wait, I just got in!"));
            AddLines("fish:boba",
                P("吸管里卡住一颗！", "A pearl stuck in the straw!"),
                P("嚼嚼嚼，珍珠好弹", "Chewy little pearls"),
                P("半糖，少冰，多珍珠", "Less ice, more boba"),
                P("最后一颗躲哪儿了？", "Where's that last pearl?"));
            AddLines("fish:recharge",
                P("插好啦，歇一格电", "Plugged in for a breather"),
                P("电量慢慢爬", "Charging bit by bit"),
                P("小电池也要喘口气", "Tiny battery break"),
                P("给两只钳子充电", "Charging my claws"));
            AddLines("fish:giggle",
                P("哎，被你逮到啦！", "Oops, you caught me!"),
                P("别戳，笑得钳子抖", "My claws are giggling"),
                P("嘻嘻，你也歇歇？", "Hehe! A break for you too?"),
                P("我可藏不住笑", "Can't hide this grin"));
        }

        static void TouchLines()
        {
            AddLines("poke1",
                P("你找哪只蟹？", "Looking for a crab?"),
                P("小钳子到！", "Claws reporting in!"),
                P("碰个钳？", "Claw bump?"),
                P("这边这边！", "Over here!"),
                P("嗯，听见啦", "Yep, I hear you"),
                P("给你挥挥手", "A little wave for you"),
                P("刚刚是你吗？", "Was that you?"));
            AddLines("poke2",
                P("又是同一个地方！", "Same spot again!"),
                P("这儿怕痒！", "Ticklish there!"),
                P("换边，换边！", "Other side, please!"),
                P("你也弹一下嘛", "Your turn to bounce"),
                P("哎，轻一点儿", "Easy on the shell!"));
            AddLines("poke3",
                P("我要夹住你啦", "Here come the pincers!"),
                P("钳子叉腰！", "Claws on hips!"),
                P("我可要鼓起脸了", "Puffing up my cheeks"),
                P("哼，往旁边挪点", "Hmph. Scoot over"),
                P("让我喘口气嘛", "Let me catch my breath"));
            AddLines("poke6",
                P("怎么有两个鼠标…", "Two cursors…?"),
                P("等地板停下来…", "Waiting for the floor to stop"),
                P("左边是哪边来着", "Which way is left?"),
                P("星星转慢点…", "Slow down, stars…"),
                P("等我数清楚腿…", "Counting my legs again…"));
            AddLines("pokeBusy",
                P("还在忙，轻轻碰个钳", "Busy, but here's a claw bump"),
                P("先借我一会儿键盘", "Let me borrow the keys"),
                P("我听着呢，钳子正忙", "All ears, busy claws"),
                P("先让我盯着这边", "Keeping an eye on this"),
                P("等我腾出一只钳子", "Give me a claw-minute"));
            AddLines("pokeWake",
                P("谁给我按了起床键", "Who hit the wake-up key?"),
                P("再眯半只眼吧…", "Just half an eye more…"),
                P("我梦到海了", "I was dreaming of the sea"),
                P("刚梦到一块饼干…", "I almost had that cookie…"));
            AddLines("pokeTrip",
                P("前面的小鼠标让一让", "Make way, little cursor!"),
                P("转弯啦，扶稳！", "Turning! Hold tight"),
                P("借过，我还在滑", "Still sliding!"),
                P("横着走也要看路呀", "Eyes on the road!"));
            AddLines("pokePeek",
                P("怎么连这儿都找到了", "How'd you spot me?"),
                P("我只露了一小角呀", "Just a sliver showing!"),
                P("躲猫猫算你赢", "You win hide-and-seek"),
                P("是谁露馅了？是我", "Busted!"));
            AddLines("pokeOk",
                P("跟着我的小钳子", "Follow my claw"),
                P("走，回去看看", "Let's go take a look"),
                P("这边走～", "Right this way"),
                P("我来带路", "I'll lead the way"));
            AddLines("pat",
                P("挠对地方啦", "That's the spot!"),
                P("再往左一点点", "A bit to the left"),
                P("你手心好暖", "Such warm hands"),
                P("回赠一颗小心心", "A heart in return"),
                P("壳都被摸亮了", "My shell's all shiny!"),
                P("这样摸，正好", "Just like that"),
                P("再来一小下嘛", "One more little pat?"));
            AddLines("grab",
                P("哎哎，窗沿在跑！", "The ledge is moving!"),
                P("抓紧啦，小钳子！", "Hang on, claws!"),
                P("这趟车去哪儿呀？", "Where's this ride going?"),
                P("等我先扒稳", "Let me get a grip!"));
            AddLines("phew",
                P("呼，钳子还在", "Phew. Both claws here"),
                P("站稳啦！", "Steady at last!"),
                P("差点飞去隔壁", "Nearly flew next door"),
                P("地板真好", "Good old solid ground"));
            AddLines("fell",
                P("扑通！落地啦", "Plop! Touchdown"),
                P("这次没抓牢", "Couldn't hold on"),
                P("谁给地板垫个枕头？", "Can we pad the floor?"),
                P("让我拍拍沙子", "Dusting off my shell"));
            AddLines("gone",
                P("咦，窗户溜走了", "The window slipped away!"),
                P("刚刚明明有个台阶", "There was a step here!"),
                P("我的座位不见了", "My seat vanished!"),
                P("窗沿跑哪儿去啦？", "Where did that ledge go?"));
            AddLines("dizzy",
                P("把窗户扶正一下…", "Hold that window still…"),
                P("我怎么看见两个月亮", "Why are there two moons?"),
                P("停，先让我站稳", "Let me find my feet"),
                P("螃蟹也会晕车呀", "Crabs get carsick too!"));
            AddLines("drag",
                P("带我去哪儿呀？", "Where are we going?"),
                P("高一点，我看得见海吗", "Higher! Can I see the sea?"),
                P("那边有个好座位", "Nice spot over there"),
                P("轻放，我有点怕高", "Easy, it's high up here"),
                P("风把钳子吹歪啦", "Wind in my claws!"));
            AddLines("back",
                P("我在呢～", "I'm here!"),
                P("听见啦，我在这边", "I hear you! Over here"),
                P("冒个头，打个招呼", "Popping up to say hi"),
                P("你一叫，我就到", "You rang?"),
                P("又见面啦！", "Hello again!"),
                P("小螃蟹来报到", "Crab reporting in!"));
            AddLines("help",
                P("右键我，挑顶帽子吧", "Right-click to pick a hat"),
                P("想换个位置？拖我就好", "Drag me to a new spot"),
                P("在我壳上来回摸摸？", "Try rubbing my shell"),
                P("右键能挑个动作哦", "Right-click for actions"),
                P("要我少动点？右键选安静", "Quiet mode? Right-click me"));
        }

        static void PlayLines()
        {
            AddLines("free:phone", P("给你看个好玩的", "Look at this!"), P("小钳子滑不动啦", "Claws too big to swipe"), P("刚好看到你", "Oh, there you are!"));
            AddLines("free:guitar", P("拨根弦给你听", "A little twang for you"), P("你来打拍子？", "Can you keep the beat?"), P("小钳子也能弹", "Even claws can play"));
            AddLines("free:sweep", P("灰尘往哪儿跑", "Got you, dust!"), P("给你扫条小路", "Clearing you a path"), P("剩下这粒交给我", "That last speck is mine"));
            AddLines("free:fishing", P("鱼漂动了一下！", "The float just moved!"), P("小声点，有鱼", "Quiet, I see a fish"), P("别把鼠标当鱼饵啦", "No cursor bait, please"));
            AddLines("free:sit", P("并排坐一会儿？", "Sit with me?"), P("我给你让个座", "Room for you here"), P("脚够不着地啦", "My feet don't reach!"));
            AddLines("free:sparkler", P("快看这个小火花", "Look at that spark!"), P("我画颗小星星", "Drawing a little star"), P("亮晶晶送给你", "A sparkly gift for you"));
            AddLines("free:lurk", P("我藏得好吗？", "Good hiding spot?"), P("我就看一眼", "Just one peek"), P("藏好啦，你找找", "Ready or not…"));
            AddLines("free:snack", P("掰一半给你", "Half for you"), P("别告诉饼干盒", "Don't tell the cookie jar"), P("咔嚓！你听见没？", "Did you hear that crunch?"));
            AddLines("free:flower", P("闻闻这朵小花", "Smell this little flower"), P("留给你窗边那格", "For your windowsill"), P("芽尖冒头啦", "A tiny sprout!"));
            AddLines("free:music", P("跟我一起摇？", "Sway with me?"), P("这一拍踩准啦", "Right on the beat!"), P("我分你一只耳机", "Share my earbuds?"));
            AddLines("free:ball", P("接住啦！", "Catch!"), P("来回传几下？", "Want to play catch?"), P("这一拍弹得高", "That one bounced high!"));
            AddLines("free:bubbles", P("快接住这颗泡泡", "Catch this bubble"), P("泡泡要飞走啦", "Up goes a bubble!"), P("我吹个大点的", "A bigger one this time"));
            AddLines("free:race", P("前方小心弯道", "Watch the bend!"), P("坐好，要加速啦", "Buckle up!"), P("看我的小车轮", "Tiny wheels go zoom"));
            AddLines("free:read", P("先帮我夹住这页", "Hold my page?"), P("小声点，读到精彩处", "Shh, the good bit!"), P("这页讲的是海", "This page smells of sea"));
            AddLines("free:coffee", P("你要加奶吗？", "Milk in yours?"), P("今天的杯子刚刚好", "A claw-sized mug"), P("隔着壳都闻到啦", "Smell that coffee!"));
            AddLines("free:sneeze", P("揉揉小鼻子", "A little nose rub"), P("我把自己吓一跳", "Startled myself!"), P("差点喷跑啦", "Almost sneezed away!"));
            AddLines("free:dance", P("来个横着的舞步", "A sideways two-step"), P("你领舞，我跟上", "You lead, I'll follow"), P("看我的小脚丫", "Watch my feet!"));
            AddLines("free:stretch", P("一起伸个懒腰？", "Stretch with me?"), P("左边伸完换右边", "Left side, then right"), P("小短腿也得伸展", "Tiny legs need a stretch"));
            AddLines("free:snowman", P("给它配个胡萝卜？", "A carrot for its nose?"), P("它跟我一样高吗", "Is it as tall as me?"), P("谁来给它起名字？", "What should we call it?"));
            AddLines("free:skate", P("冰上横着走！", "Sideways on ice!"), P("别松手，有点滑", "Hold on, it's slippery"), P("给你滑个小圈", "A little spin for you"));
            AddLines("free:ingot",
                P("财神爷到，接元宝！", "Lucky gold coming through!"),
                P("这么大个元宝，接稳啦", "Big ingot! Hold it tight"),
                P("金灿灿，分你一半", "Half the gold for you"),
                P("双钳捧福，送给你", "Good luck in both claws"),
                P("元宝比我的壳还亮", "Shinier than my shell!"));
            AddLines("free:springScroll",
                P("新年好，给你拜年啦！", "Happy Lunar New Year!"),
                P("福气挂好啦", "Good luck, hung up high!"),
                P("新的一年，顺顺利利", "A smooth year ahead!"),
                P("帮我看看，挂正了吗？", "Is my scroll straight?"));
            AddLines("free:redPacket",
                P("来，接个红包！", "Catch a lucky envelope!"),
                P("这份福气送给你", "A little luck for you"),
                P("小钳子，接稳啦", "Claws up, here it comes!"),
                P("隔壁的，给你拜年啦", "Happy New Year, neighbor!"));
            AddLines("free:gift",
                P("鹿角差点勾住丝带", "Ribbon on my antlers!"),
                P("一起拆这份礼物？", "Open this gift with me?"),
                P("猜猜盒子里是什么", "Guess what's inside"),
                P("小驯鹿送货到啦", "Reindeer delivery!"),
                P("先解开这个蝴蝶结", "Let's untie the bow"));
            AddLines("free:fireworks",
                P("三、二、一，新年好！", "Three, two, one… Happy New Year!"),
                P("快抬头，烟花开啦！", "Look up! Fireworks!"),
                P("你许愿，我看烟花", "Make a wish. I'll watch!"),
                P("这朵像不像小螃蟹？", "Does that one look like me?"),
                P("把新年点亮啦", "Lighting up the new year"));
            AddLines("free:piano",
                P("左钳弹低音，右钳弹高音", "Low notes left, high notes right"),
                P("这颗黑键有点滑", "Slippery little black key"),
                P("给你弹几个音", "A few notes for you"),
                P("你坐我旁边翻谱吧", "Want to turn the pages?"),
                P("手小，得跳着弹", "Tiny claws. Big piano!"));
            AddLines("free:fishbowl",
                P("它又游回来啦！", "Here it comes again!"),
                P("你也在看我吗，小鱼？", "Watching me too, fishy?"),
                P("一圈，两圈，吐个泡", "Two laps and a bubble"),
                P("轻点，别敲玻璃哦", "Easy on the glass, please"),
                P("小鱼摆尾巴跟你打招呼", "A little fin wave for you"));
            AddLines("free:channels",
                P("遥控器给你，换哪台？", "Your remote. Which channel?"),
                P("有没有海底频道？", "Any underwater shows?"),
                P("等下，这台好看！", "Wait, I like this one!"),
                P("再换一台看看", "One more channel"),
                P("小沙发给你留个座", "Saved you a couch seat"));
            AddLines("free:dj",
                P("今晚我来打碟！", "I'm the DJ tonight!"),
                P("小钳子搓得动大唱片", "Tiny claws, big turntable"),
                P("你来喊拍子，我来转", "Count me in!"),
                P("左边的小钳子举起来", "Left claws up!"),
                P("你想听快的还是慢的？", "Fast beat or slow?"));
        }

        static void HelperLines()
        {
            // The parent session label, open action and remaining time are drawn separately.
            AddLines("mini:work",
                P("小帮手出动！", "Little helper on duty!"),
                P("这一小块我来忙", "Working on my bit"),
                P("我在搭把钳", "Lending a claw"),
                P("小钳子也在赶工", "Tiny claws at work"),
                P("和大螃蟹分头忙", "Sharing the workload"),
                P("我来帮一小把", "Helping out here"),
                P("忙着呢，挥个小手", "Busy, but hi!"),
                P("小小一只，一样认真", "Small crab, big focus"));
            AddLines("mini:rest",
                P("我在这儿歇歇", "Resting right here"),
                P("小帮手喘口气", "A little breather"),
                P("等会儿再回去", "Sticking around a bit"),
                P("让我伸伸小短腿", "Stretching my little legs"),
                P("先在旁边坐坐", "Sitting nearby"),
                P("陪你待一小会儿", "Keeping you company"),
                P("我在这里晒晒壳", "Warming my shell"),
                P("小钳子放个假", "Claws on break"));
        }
    }

    partial class Pet
    {
        // Share the current line across paints. The real prompt, approval,
        // completion, context and CLI resume messages always take priority.
        string remarkKey,remark;
        double remarkUntil;
        string Remark(string key)
        {
            string tag=Ui.Mode+"|"+key;
            if(tag!=remarkKey || Now>=remarkUntil)
            {
                remarkKey=tag; remark=Talk.Say(key,""); remarkUntil=Now+14;
            }
            return remark;
        }

        string WaitingLine(Session s)
        {
            if(!s.GenericWait)return s.PendText.Text;
            string key=cur==null?"":"wait:"+cur.Name;
            double elapsed=Now-s.PendAt;
            return Remark(Talk.Has(key)?key:elapsed<180?"wait1":elapsed<600?"wait2":"wait3");
        }
    }
}
