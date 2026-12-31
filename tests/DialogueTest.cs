using System;
using System.Collections.Generic;

namespace FlyingClawd
{
    static partial class Talk
    {
        internal static Dictionary<string, Ui.Phrase[]> DialogueGroupsForTest()
        {
            // Other desktop tests may already have drawn a few lines.
            sequences.Clear();
            return L;
        }
    }

    partial class Pet
    {
        static void TestDialogue()
        {
            var groups = Talk.DialogueGroupsForTest();
            string preference = Ui.Preference;
            string[] tools = { "看", "改", "跑命令", "找", "上网搜", "派帮手", "看技能", "用工具", "传话" };
            string[] required = { "mini:work", "mini:rest", "free:ingot", "free:gift", "free:fireworks",
                "free:springScroll", "free:redPacket", "free:piano", "free:fishbowl", "free:channels", "free:dj" };
            foreach (string key in required)
                if (!groups.ContainsKey(key)) throw new Exception("Missing dialogue group: " + key);
            int total = 0;
            foreach (var pair in groups) total += pair.Value.Length;

            try
            {
                foreach (string language in new[] { Ui.Zh, Ui.En })
                {
                    Ui.Select(language);
                    Talk.DialogueGroupsForTest();
                    const string input = "Team A/任务 {1}.md";
                    foreach (var pair in groups)
                    {
                        string key = pair.Key;
                        var phrases = pair.Value;
                        bool hasDetail = Array.IndexOf(tools, key) >= 0;
                        var texts = new HashSet<string>();
                        if (phrases.Length < 2) throw new Exception("Only one choice for " + key);
                        foreach (Ui.Phrase phrase in phrases)
                        {
                            string text = phrase.Text;
                            if (string.IsNullOrWhiteSpace(text) || text.Contains("\n") || !texts.Add(text))
                                throw new Exception("Empty, multiline or duplicate phrase in " + key + " · " + text);
                            if (text.Contains("{0}") != hasDetail || text.IndexOf("{0}", StringComparison.Ordinal) != text.LastIndexOf("{0}", StringComparison.Ordinal))
                                throw new Exception("Unexpected argument in " + key + " · " + text);
                            if (key.StartsWith("mini:") && (text.Length > (Ui.Chinese ? 12 : 26) || text.Contains("分钟") || text.Contains("Click")))
                                throw new Exception("Helper text overlaps fixed labels: " + text);
                        }
                        string previous = null;
                        for (int round = 0; round < 8; round++)
                        {
                            var seen = new HashSet<string>();
                            for (int i = 0; i < phrases.Length; i++)
                            {
                                string line = hasDetail ? Talk.Doing(key + " " + input) :
                                    key.StartsWith("plain:") ? Talk.Doing(key.Substring(6)) : Talk.Say(key, "");
                                if (line == previous || !seen.Add(line))
                                    throw new Exception("Repeated line in " + key + " · " + line);
                                if (hasDetail && !line.Contains(input)) throw new Exception("Missing tool info: " + line);
                                if (!texts.Contains(hasDetail ? line.Replace(input, "{0}") : line))
                                    throw new Exception("Wrong dialogue group or raw key for " + key + " · " + line);
                                previous = line;
                            }
                        }
                    }
                    VerifyActivity(true, language + " dialogue: " + total + " lines, " + groups.Count + " groups, 8 rounds with no repeats");
                }
                Talk.DialogueGroupsForTest();
                // Two pets alternating requests should share a single rotation, even across a language change.
                var mini = groups["mini:work"];
                var picks = new HashSet<int>();
                for (int i = 0; i < mini.Length; i++)
                {
                    Ui.Select((i & 1) == 0 ? Ui.Zh : Ui.En);
                    string line = Talk.Say("mini:work", "");
                    int index = Array.FindIndex(mini, p => p.Text == line);
                    if (index < 0 || !picks.Add(index)) throw new Exception("Dialogue repeated across languages");
                }
                VerifyActivity(true, "switching languages preserves the shared rotation");
            }
            finally
            {
                Ui.Load(new[] { "language=" + preference });
                Talk.DialogueGroupsForTest();
            }
        }
    }
}
