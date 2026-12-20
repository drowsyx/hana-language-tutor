using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace KaeliaEnglishTutor
{
    public class KansaiCoach
    {
        private readonly Random _rng = new Random();

        private class KansaiUpgradeRule
        {
            public Regex Pattern;
            public string Replacement;
            public string Label;
            public string Explanation;

            public KansaiUpgradeRule(string pattern, string replacement, string label, string explanation)
            {
                Pattern = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled);
                Replacement = replacement;
                Label = label;
                Explanation = explanation;
            }
        }

        private class KansaiLine
        {
            public string Japanese;
            public string Romaji;
            public string English;

            public KansaiLine(string jp, string romaji, string en)
            {
                Japanese = jp;
                Romaji = romaji;
                English = en;
            }
        }

        private readonly List<KansaiUpgradeRule> _rules;
        private readonly List<RoleplayScenario> _scenarios;
        private readonly List<ShadowingDrill> _drills;
        private readonly List<VocabItem> _vocabItems;
        private readonly KansaiLine[] _followUps;

        public KansaiCoach()
        {
            _rules = BuildKansaiRules();
            _scenarios = BuildScenarios();
            _drills = BuildShadowingDrills();
            _vocabItems = BuildVocabItems();
            _followUps = new KansaiLine[]
            {
                new KansaiLine("今日いちばん楽しかったこと、なんやった？", "Kyou ichiban tanoshikatta koto, nan yatta?", "What was the most fun part of your day?"),
                new KansaiLine("休みの日やったら、何してのんびりしたい？", "Yasumi no hi yattara, nani shite nonbiri shitai?", "If you had a day off, what would you do to chill?"),
                new KansaiLine("最近ハマってるゲームとかアニメ、あるん？", "Saikin hamatteru geemu toka anime, arun?", "Are there any games or anime you've been into lately?"),
                new KansaiLine("好きな食べ物、教えてくれへん？たこ焼きは好き？", "Suki na tabemono, oshiete kurehen? Takoyaki wa suki?", "Tell me your favorite food! Do you like takoyaki?"),
                new KansaiLine("関西弁で言ってみたいフレーズ、ほかにある？", "Kansai-ben de itte mitai fureezu, hoka ni aru?", "Are there any other phrases you want to try saying in Kansai-ben?"),
                new KansaiLine("夜型なん？それとも朝早く起きるタイプ？", "Yorugata nan? Soretomo asa hayaku okiru taipu?", "Are you a night owl, or more of a morning person?")
            };
        }

        public List<RoleplayScenario> Scenarios { get { return _scenarios; } }
        public List<ShadowingDrill> Drills { get { return _drills; } }
        public List<VocabItem> VocabItems { get { return _vocabItems; } }

        private List<KansaiUpgradeRule> BuildKansaiRules()
        {
            List<KansaiUpgradeRule> r = new List<KansaiUpgradeRule>();

            // Standard Japanese (Kanji/Kana) -> Kansai-ben
            r.Add(new KansaiUpgradeRule("ありがとう(ございます)?", "おおきに", "ありがとう → おおきに (Ookini)", "In Kansai, 'ookini' is the warm classic way to say thank you, or 'honma arigatou na!' with friends."));
            r.Add(new KansaiUpgradeRule("とても|すごく|すごい", "めっちゃ", "とても/すごく → めっちゃ (Meccha)", "'Meccha' means 'super / really' and is used all the time in Kansai!"));
            r.Add(new KansaiUpgradeRule("本当|ほんとう|ほんと(?!ま)", "ほんま", "本当 → ほんま (Honma)", "In Kansai-ben, 'hontou' (really/true) becomes 'honma' or 'honma ni'!"));
            r.Add(new KansaiUpgradeRule("だめ|ダメ|駄目", "あかん", "だめ → あかん (Akan)", "'Akan' is Kansai for 'no good / don't do that' (e.g., muri shitara akan de!)."));
            r.Add(new KansaiUpgradeRule("違う|ちがう", "ちゃう", "違う → ちゃう (Chau)", "Standard 'chigau' turns into 'chau' or 'chau de!' in Kansai."));
            r.Add(new KansaiUpgradeRule("いいよ|いいね|すごいね", "ええやん", "いいね → ええやん (Ee yan)", "'Ee yan!' is a super warm Kansai way to say 'Nice! / Sounds good!'"));
            r.Add(new KansaiUpgradeRule("わからない|分からない", "わからへん", "わからない → わからへん (Wakarahen)", "Kansai negative verbs swap '-nai' for '-hen' (wakaranai → wakarahen)."));
            r.Add(new KansaiUpgradeRule("知らない|しらない", "知らへん", "知らない → 知らへん / 知らんけど", "In Kansai you say 'shirahen' or joke with 'shiran kedo' (I dunno though!)."));
            r.Add(new KansaiUpgradeRule("疲れた|つかれた", "しんどい", "疲れた → しんどい (Shindoi)", "'Shindoi' means tired/exhausted in Kansai-ben (e.g., meccha shindoi wa)."));
            r.Add(new KansaiUpgradeRule("面白い|おもしろい", "おもろい", "面白い → おもろい (Omoroi)", "In Kansai, 'omoshiroi' (funny/interesting) shortens to 'omoroi'!"));
            r.Add(new KansaiUpgradeRule("いくら", "なんぼ", "いくら → なんぼ (Nanbo)", "Ask 'kore nanbo?' instead of 'kore ikura?' when shopping in Osaka!"));
            r.Add(new KansaiUpgradeRule("どうして|なぜ", "なんで", "どうして/なぜ → なんで (Nande)", "Kansai speakers almost always use 'nande?' (and playfully 'nande yanen!')."));
            r.Add(new KansaiUpgradeRule("だよ", "やで", "〜だよ → 〜やで (~ya de)", "Standard 'da yo' becomes the friendly Kansai 'ya de' or 'ya nen'!"));

            // Romaji standard Japanese -> Kansai-ben tips
            r.Add(new KansaiUpgradeRule(@"\barigatou?\b", "ookini", "arigatou → ookini (おおきに)", "Try 'ookini!' or 'honma arigatou na!' for warm Kansai vibes."));
            r.Add(new KansaiUpgradeRule(@"\b(totemo|sugoku|sugoi)\b", "meccha", "totemo/sugoku → meccha (めっちゃ)", "Use 'meccha' for 'very / super' in Kansai-ben!"));
            r.Add(new KansaiUpgradeRule(@"\b(hontou|honto)\b", "honma", "hontou → honma (ほんま)", "Swap 'hontou' to 'honma' (or 'honma ni') to sound right out of Osaka!"));
            r.Add(new KansaiUpgradeRule(@"\bdame\b", "akan", "dame → akan (あかん)", "In Kansai-ben, 'dame' becomes 'akan'!"));
            r.Add(new KansaiUpgradeRule(@"\bchigau\b", "chau", "chigau → chau (ちゃう)", "In Kansai-ben, 'chigau' becomes 'chau' or 'chau de!'"));
            r.Add(new KansaiUpgradeRule(@"\bwakaranai\b", "wakarahen", "wakaranai → wakarahen (わからへん)", "Kansai negatives use '-hen' instead of '-nai' (wakarahen)."));
            r.Add(new KansaiUpgradeRule(@"\btsukareta\b", "shindoi", "tsukareta → shindoi (しんどい)", "Kansai speakers say 'shindoi' or 'meccha shindoi wa' when tired!"));
            r.Add(new KansaiUpgradeRule(@"\bomoshiroi\b", "omoroi", "omoshiroi → omoroi (おもろい)", "'Omoshiroi' becomes 'omoroi' in Kansai-ben!"));
            r.Add(new KansaiUpgradeRule(@"\bikura\b", "nanbo", "ikura → nanbo (なんぼ)", "Use 'nanbo?' for 'how much?' in Kansai!"));
            r.Add(new KansaiUpgradeRule(@"\bdoushite\b|\bnaze\b", "nande", "doushite/naze → nande (なんで)", "Kansai uses 'nande?' (and 'nande yanen!' for playful disbelief)."));

            return r;
        }

        public List<GrammarTip> AnalyzeKansaiStyle(string input, out string upgraded)
        {
            List<GrammarTip> tips = new List<GrammarTip>();
            upgraded = input.Trim();
            if (string.IsNullOrWhiteSpace(upgraded)) return tips;

            string working = upgraded;
            for (int i = 0; i < _rules.Count; i++)
            {
                KansaiUpgradeRule rule = _rules[i];
                if (rule.Pattern.IsMatch(working))
                {
                    string next = rule.Pattern.Replace(working, rule.Replacement);
                    if (!string.Equals(next, working, StringComparison.Ordinal))
                    {
                        working = next;
                        tips.Add(new GrammarTip(rule.Label, rule.Replacement, rule.Explanation));
                    }
                }
            }

            upgraded = working;
            return tips;
        }

        public TutorReply BuildOfflineChatReply(string userInput, string userName)
        {
            TutorReply reply = new TutorReply();
            string upgraded;
            List<GrammarTip> tips = AnalyzeKansaiStyle(userInput, out upgraded);
            reply.Tips = tips;
            if (tips.Count > 0)
            {
                reply.CorrectedVersion = upgraded;
            }

            KansaiLine core = GenerateKansaiResponse(userInput.ToLowerInvariant().Trim(), userName);

            if (tips.Count > 0)
            {
                reply.SpokenText = "おお、ええ感じやん！関西弁やったら「" + upgraded + "」って言うともっと自然やで。" + core.Japanese;
                reply.RomajiText = "Oo, ee kanji yan! Kansai-ben yattara \"" + upgraded + "\" tte iu to motto shizen ya de. " + core.Romaji;
                reply.TranslationText = "Ooh, nice! In Kansai-ben, saying \"" + upgraded + "\" sounds even more natural. " + core.English;
                reply.EarnedXp = 16;
            }
            else
            {
                reply.SpokenText = core.Japanese;
                reply.RomajiText = core.Romaji;
                reply.TranslationText = core.English;
                reply.EarnedXp = 12;
            }

            reply.HintText = "You can type Japanese, Romaji (like 'meccha tanoshii'), or English! Try using 'meccha', 'honma', or '~ya de'.";
            return reply;
        }

        private KansaiLine GenerateKansaiResponse(string lower, string userName)
        {
            if (ContainsAny(lower, "おはよう", "こんにちは", "こんばんは", "やっほー", "ohayou", "konnichiwa", "konbanwa", "hello", "hi ", "hey") || lower == "hi" || lower == "hey")
            {
                return new KansaiLine(
                    string.Format("やっほー、{0}！今日もまったり関西弁で練習しよか。焦らんでええから、思いついたこと何でもしゃべってみてな！", userName),
                    string.Format("Yahhoo, {0}! Kyou mo mattari Kansai-ben de renshuu shiyoka. Aserande ee kara, omoitsuita koto nandemo shabette mite na!", userName),
                    string.Format("Hey {0}! Let's do a chill Kansai-ben practice session today. No rush at all—just say whatever comes to mind!", userName));
            }

            if (ContainsAny(lower, "しんどい", "疲れ", "眠い", "ねむい", "tsukareta", "shindoi", "nemui", "tired", "sleepy", "sleep"))
            {
                return new KansaiLine(
                    "えっ、また夜更かししてたん？ふふ、無理したらあかんで！今日はゆる〜く練習して、終わったらちゃんと寝るんやで。今日なにしてたん？",
                    "E, mata yofukashi shitetan? Fufu, muri shitara akan de! Kyou wa yuruuku renshuu shite, owattara chanto nerun ya de. Kyou nani shitetan?",
                    "Wait, did you stay up late again? Hehe, don't push yourself too hard! Let's keep it super chill today, and make sure you get proper sleep after. What were you up to today?");
            }

            if (ContainsAny(lower, "ゲーム", "マイクラ", "game", "gaming", "minecraft", "valorant", "grind", "play"))
            {
                return new KansaiLine(
                    "おお、ゲームの話やったら大歓迎やで！めっちゃおもろいよな。最近どのゲームばっかりやってるん？",
                    "Oo, geemu no hanashi yattara daikangei ya de! Meccha omoroi yo na. Saikin dono geemu bakkari yatterun?",
                    "Ooh, gaming talk is always welcome! That's super fun. Which game have you been grinding the most lately?");
            }

            if (ContainsAny(lower, "たこ焼き", "ラーメン", "ご飯", "食べ", "お腹", "コーヒー", "food", "eat", "hungry", "coffee", "takoyaki", "ramen", "tabetai", "oishii"))
            {
                return new KansaiLine(
                    "うわ、そんなん聞いたらうちもお腹すいてきたわ！大阪やったら、やっぱりアツアツのたこ焼きとかお好み焼きがめっちゃ美味しいねん。今なに食べたい気分？",
                    "Uwa, sonnan kiitara uchi mo onaka suite kita wa! Oosaka yattara, yappari atsuatsu no takoyaki toka okonomiyaki ga meccha oishii nen. Ima nani tabetai kibun?",
                    "Whoa, hearing that is making me hungry too! In Osaka, piping-hot takoyaki and okonomiyaki are seriously the best. What are you craving right now?");
            }

            if (ContainsAny(lower, "コード", "プログラム", "開発", "code", "coding", "program", "c#", "python"))
            {
                return new KansaiLine(
                    "おっ、プログラミングやってるん？めっちゃかっこいいやん！鍛冶みたいにコツコツ作るの、ええよな。今どんなん作ってるん？",
                    "O, puroguramingu yatterun? Meccha kakkoii yan! Kaji mitai ni kotsukotsu tsukuru no, ee yo na. Ima donnan tsukutterun?",
                    "Oh, you're coding? That's awesome! Building something piece by piece like forging at a smithy is so cool. What are you making right now?");
            }

            if (ContainsAny(lower, "おおきに", "大きに", "ありがとう", "arigatou", "ookini", "thank", "thanks"))
            {
                return new KansaiLine(
                    "いえいえ、全然気にせんでええよ！こっちこそ一緒に練習できてめっちゃ楽しいわ。その調子でどんどんいこか！",
                    "Ieie, zenzen ki ni sende ee yo! Kocchi koso issho ni renshuu dekite meccha tanoshii wa. Sono choushi de dondon ikoka!",
                    "No worries at all! I'm having a great time practicing together too. Keep that momentum going!");
            }

            if (ContainsAny(lower, "難しい", "わから", "むずい", "muzukashii", "wakaranai", "wakarahen", "hard", "difficult", "nervous", "shy"))
            {
                return new KansaiLine(
                    "大丈夫やって、最初はみんなわからへんもんやで！間違えても全然あかんことないから、気楽にいこ。まずは「めっちゃええやん」って言ってみて！",
                    "Daijoubu yatte, saisho wa minna wakarahen mon ya de! Machigaetemo zenzen akan koto nai kara, kiraku ni iko. Mazu wa 'meccha ee yan' tte itte mite!",
                    "You're totally fine—nobody knows it all at first! Making mistakes is completely okay, so take it easy. Try saying 'meccha ee yan' first!");
            }

            if (ContainsAny(lower, "知らんけど", "shiran kedo", "なんでやねん", "nande yanen", "ええやん", "ee yan", "めっちゃ", "meccha", "ほんま", "honma"))
            {
                return new KansaiLine(
                    "はは、めっちゃ関西弁っぽいやん！そのノリ最高やで、ほんま才能あるんちゃう？知らんけど！",
                    "Haha, meccha Kansai-ben ppoi yan! Sono nori saikou ya de, honma sainou arun chau? Shiran kedo!",
                    "Haha, that sounded super Kansai! I love that vibe—you might actually have a natural talent for this... dunno though!");
            }

            if (ContainsAny(lower, "バイバイ", "またね", "おやすみ", "bye", "good night", "oyasumi", "matane"))
            {
                return new KansaiLine(
                    string.Format("今日もよう頑張ったな、{0}！お水飲んでゆっくり休みや。またいつでも話しかけてな、おおきに！", userName),
                    string.Format("Kyou mo you ganbatta na, {0}! Omizu nonde yukkuri yasumi ya. Mata itsudemo hanashikakete na, ookini!", userName),
                    string.Format("You worked hard today, {0}! Drink some water and get good rest. Come chat anytime—thanks!", userName));
            }

            KansaiLine q = _followUps[_rng.Next(_followUps.Length)];
            KansaiLine ack = PickRandom(new KansaiLine[]
            {
                new KansaiLine("なるほどな〜、めっちゃわかるわ！", "Naruhodo naa, meccha wakaru wa!", "I totally get that!"),
                new KansaiLine("おお、ええやん！よう話せてるで。", "Oo, ee yan! You hanaseteru de.", "Ooh, nice! You're expressing yourself really well."),
                new KansaiLine("ほんまに？それめっちゃおもろいやん！", "Honma ni? Sore meccha omoroi yan!", "For real? That sounds super interesting!"),
                new KansaiLine("ふふ、そうなんや〜！ええ感じやで。", "Fufu, sou nan ya~! Ee kanji ya de.", "Hehe, oh really? You're doing great!")
            });

            return new KansaiLine(
                ack.Japanese + " " + q.Japanese,
                ack.Romaji + " " + q.Romaji,
                ack.English + " " + q.English);
        }

        public TutorReply EvaluateRoleplayTurn(RoleplayScenario scenario, int turnIndex, string userInput, out bool scenarioFinished)
        {
            scenarioFinished = false;
            TutorReply reply = new TutorReply();

            string upgraded;
            reply.Tips = AnalyzeKansaiStyle(userInput, out upgraded);
            if (reply.Tips.Count > 0)
            {
                reply.CorrectedVersion = upgraded;
            }

            ScenarioTurn current = scenario.Turns[turnIndex];
            string lower = userInput.ToLowerInvariant();
            bool matched = false;
            if (current.Keywords != null)
            {
                for (int i = 0; i < current.Keywords.Length; i++)
                {
                    if (lower.Contains(current.Keywords[i]))
                    {
                        matched = true;
                        break;
                    }
                }
            }

            string leadJp = matched ? "めっちゃ自然やん！" : "ええ感じやで！";
            string leadRo = matched ? "Meccha shizen yan!" : "Ee kanji ya de!";
            string leadEn = matched ? current.GoodResponseNote : "Nice effort!";

            int nextIdx = turnIndex + 1;
            if (nextIdx < scenario.Turns.Count)
            {
                ScenarioTurn next = scenario.Turns[nextIdx];
                reply.SpokenText = leadJp + " " + next.Prompt;
                reply.RomajiText = leadRo + " " + next.Romaji;
                reply.TranslationText = leadEn + " " + next.Translation;
                reply.HintText = "Hint: " + next.Hint;
                reply.EarnedXp = 18;
            }
            else
            {
                scenarioFinished = true;
                reply.SpokenText = leadJp + " おつかれさん！「" + scenario.Title + "」クリアやで！ほんま上手になったやん。次のシナリオもやってみる？";
                reply.RomajiText = leadRo + " Otsukaresan! \"" + scenario.Title + "\" kuria ya de! Honma jouzu ni natta yan. Tsugi no shinario mo yatte miru?";
                reply.TranslationText = leadEn + " Great job—you cleared \"" + scenario.Title + "\"! Your Kansai-ben is really leveling up. Want to try the next scenario?";
                reply.HintText = "Scenario complete! (+30 XP bonus)";
                reply.EarnedXp = 30;
            }

            return reply;
        }

        public TutorReply EvaluateShadowing(ShadowingDrill drill, string userInput, out int accuracyPercent)
        {
            TutorReply reply = new TutorReply();
            string cleanInput = userInput.Trim();

            if (string.IsNullOrWhiteSpace(cleanInput))
            {
                accuracyPercent = 0;
                reply.SpokenText = "気楽にやってみてな！まず「" + drill.Sentence + "」って言うてみよか。";
                reply.RomajiText = "Kiraku ni yatte mite na! Mazu \"" + drill.Romaji + "\" tte yute miyoka.";
                reply.TranslationText = "Give it a relaxed try! Try repeating: \"" + drill.Translation + "\"";
                reply.HintText = "Tip: " + drill.FocusTip;
                reply.EarnedXp = 5;
                return reply;
            }

            // Score against BOTH Japanese characters AND Romaji words so either input style works!
            int jpScore = ComputeCharOverlap(drill.Sentence, cleanInput);
            int romajiScore = ComputeWordOverlap(drill.Romaji, cleanInput);
            accuracyPercent = Math.Max(jpScore, romajiScore);

            if (accuracyPercent >= 85)
            {
                reply.SpokenText = string.Format("うわ、{0}パーセント一致やで！めっちゃ上手やん！次のフレーズいってみよか？", accuracyPercent);
                reply.RomajiText = string.Format("Uwa, {0} paasento icchi ya de! Meccha jouzu yan! Tsugi no fureezu itte miyoka?", accuracyPercent);
                reply.TranslationText = string.Format("Whoa, {0}% match! That was super crisp and natural. Ready for the next drill?", accuracyPercent);
                reply.EarnedXp = 25;
            }
            else if (accuracyPercent >= 55)
            {
                reply.SpokenText = string.Format("おお、{0}パーセント！ええ線いってるで。もう一回ゆっくり聞いて真似してみる？", accuracyPercent);
                reply.RomajiText = string.Format("Oo, {0} paasento! Ee sen itteru de. Mou ikkai yukkuri kiite mane shite miru?", accuracyPercent);
                reply.TranslationText = string.Format("Nice, {0}%! You're getting really close. Want to listen on Slow Voice and try once more?", accuracyPercent);
                reply.EarnedXp = 15;
            }
            else
            {
                reply.SpokenText = string.Format("今は{0}パーセントやけど、全然気にせんでええよ！ゆっくり再生ボタンで聞いてから、また挑戦してみてな。", accuracyPercent);
                reply.RomajiText = string.Format("Ima wa {0} paasento yakedo, zenzen ki ni sende ee yo! Yukkuri saisei botan de kiite kara, mata chousen shite mite na.", accuracyPercent);
                reply.TranslationText = string.Format("{0}% this time—no stress at all! Hit Slow Voice to hear the rhythm, then try typing the Japanese or Romaji again.", accuracyPercent);
                reply.EarnedXp = 10;
            }

            reply.HintText = "Romaji: " + drill.Romaji + "  |  Tip: " + drill.FocusTip;
            return reply;
        }

        public TutorReply EvaluateVocabUsage(VocabItem item, string userInput)
        {
            TutorReply reply = new TutorReply();
            string upgraded;
            reply.Tips = AnalyzeKansaiStyle(userInput, out upgraded);
            if (reply.Tips.Count > 0)
            {
                reply.CorrectedVersion = upgraded;
            }

            string lower = userInput.ToLowerInvariant();
            bool used = (!string.IsNullOrEmpty(item.MatchToken) && lower.Contains(item.MatchToken.ToLowerInvariant()))
                     || (!string.IsNullOrEmpty(item.AltMatchToken) && lower.Contains(item.AltMatchToken.ToLowerInvariant()));

            if (used)
            {
                reply.SpokenText = "バッチリやん！「" + item.Phrase + "」めっちゃ自然に使えてるで！その調子やな、次いこか！";
                reply.RomajiText = "Bacchiri yan! \"" + item.Romaji + "\" meccha shizen ni tsukaeteru de! Sono choushi ya na, tsugi ikoka!";
                reply.TranslationText = "Nailed it! You used \"" + item.Phrase + "\" (" + item.Romaji + ") super naturally! Hit Next Prompt for another one.";
                reply.EarnedXp = 25;
            }
            else
            {
                reply.SpokenText = "ええ文やけど、「" + item.Phrase + "」も入れてみてな！たとえば「" + item.Example + "」みたいな感じやで。";
                reply.RomajiText = "Ee bun yakedo, \"" + item.Romaji + "\" mo irete mite na! Tatoeba \"" + item.ExampleRomaji + "\" mitai na kanji ya de.";
                reply.TranslationText = "Good sentence! Try including \"" + item.Phrase + "\" (" + item.Romaji + ") in it—like: \"" + item.ExampleTranslation + "\"";
                reply.EarnedXp = 10;
            }

            reply.HintText = string.Format("{0} ({1}) = {2}  |  Ex: {3}", item.Phrase, item.Romaji, item.Meaning, item.ExampleRomaji);
            return reply;
        }

        private int ComputeCharOverlap(string target, string actual)
        {
            string t = StripJapanesePunctuation(target);
            string a = StripJapanesePunctuation(actual);
            if (t.Length == 0 || a.Length == 0) return 0;

            List<char> pool = new List<char>(a.ToCharArray());
            int matched = 0;
            for (int i = 0; i < t.Length; i++)
            {
                int idx = pool.IndexOf(t[i]);
                if (idx >= 0)
                {
                    matched++;
                    pool.RemoveAt(idx);
                }
            }
            return (int)Math.Round((double)matched * 100.0 / (double)t.Length);
        }

        private int ComputeWordOverlap(string targetRomaji, string actual)
        {
            string[] targetWords = NormalizeRomajiWords(targetRomaji);
            string[] userWords = NormalizeRomajiWords(actual);
            if (targetWords.Length == 0 || userWords.Length == 0) return 0;

            HashSet<string> set = new HashSet<string>(userWords);
            int matched = 0;
            for (int i = 0; i < targetWords.Length; i++)
            {
                if (set.Contains(targetWords[i])) matched++;
            }
            return (int)Math.Round((double)matched * 100.0 / (double)targetWords.Length);
        }

        private string StripJapanesePunctuation(string s)
        {
            return Regex.Replace(s, @"[\s、。！？「」『』〜・,\.\!\?\-\(\)]", "");
        }

        private string[] NormalizeRomajiWords(string s)
        {
            string cleaned = Regex.Replace(s.ToLowerInvariant(), @"[^a-z0-9\s]", " ");
            return cleaned.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private bool ContainsAny(string text, params string[] terms)
        {
            for (int i = 0; i < terms.Length; i++)
            {
                if (text.Contains(terms[i])) return true;
            }
            return false;
        }

        private KansaiLine PickRandom(KansaiLine[] options)
        {
            return options[_rng.Next(options.Length)];
        }

        private List<RoleplayScenario> BuildScenarios()
        {
            List<RoleplayScenario> list = new List<RoleplayScenario>();

            list.Add(new RoleplayScenario(
                "道頓堀のたこ焼き屋 (Takoyaki Stand)",
                "Beginner",
                "You're at a lively takoyaki stall in Osaka's Dotonbori! Order in Kansai-ben (Japanese or Romaji).",
                new List<ScenarioTurn>
                {
                    new ScenarioTurn(
                        "いらっしゃい！焼きたてのたこ焼きやで〜。何個入りにする？",
                        "Irasshai! Yakitate no takoyaki ya dee~. Nanko-iri ni suru?",
                        "Welcome! Freshly grilled takoyaki right here—how many pieces would you like?",
                        "Try: '6個ください！' or 'rokko kudasai, kore nanbo?'",
                        new string[] { "6", "8", "六", "八", "ください", "お願い", "kudasai", "onegaishimasu", "nanbo", "takoyaki", "rokko", "hakko" },
                        "Awesome Osaka street-food order!"),
                    new ScenarioTurn(
                        "あいよっ！ソースとマヨネーズ、両方かけてもええ？ネギも乗せる？",
                        "Aiyo! Soosu to mayoneezu, ryouhou kaketemo ee? Negi mo noseru?",
                        "Gotcha! Is both sauce and mayo okay? Want green onions on top too?",
                        "Try: 'うん、全部お願い！' or 'ee yo, zenbu onegai!'",
                        new string[] { "はい", "うん", "ええ", "全部", "お願い", "マヨ", "ネギ", "ee", "hai", "un", "zenbu", "mayo", "negi", "yes" },
                        "Super natural response!"),
                    new ScenarioTurn(
                        "ほい、お待ちどうさん！めっちゃ熱いから火傷せんといてな。おおきに！",
                        "Hoi, omachidousan! Meccha atsui kara yakedo sentoite na. Ookini!",
                        "Here you go! It's super hot so don't burn your tongue. Thanks a bunch!",
                        "Try: 'おおきに！めっちゃ美味しそう！' or 'ookini! meccha oishisou!'",
                        new string[] { "おおきに", "ありがとう", "美味し", "うま", "ookini", "arigatou", "oishisou", "umasou", "meccha" },
                        "Spot-on 'ookini!' — true Osaka local energy!")
                }));

            list.Add(new RoleplayScenario(
                "深夜のゲーム雑談 (Late-Night Gaming)",
                "Beginner+",
                "Hanging out in voice chat with a chill Kansai gaming buddy!",
                new List<ScenarioTurn>
                {
                    new ScenarioTurn(
                        "おつかれ〜！今日もゲームやるん？何のジョブで行く予定なん？",
                        "Otsukaree~! Kyou mo geemu yarun? Nan no jobu de iku yotei nan?",
                        "Hey there! Gaming again today? What class or role are you planning to play?",
                        "Try: 'おつかれ！今日はタンクやるで' or 'otsukare! kyou wa tanku yaru de'",
                        new string[] { "おつかれ", "やる", "好き", "タンク", "ヒーラー", "今日", "otsukare", "yaru", "play", "tank", "dps", "healer", "geemu" },
                        "Natural gamer Kansai-ben!"),
                    new ScenarioTurn(
                        "おお、めっちゃええやん！ほなボス行く前に、ちょっと装備整えとこか？",
                        "Oo, meccha ee yan! Hona bosu iku mae ni, chotto soubi totonoetoko ka?",
                        "Ooh, nice! Well then, before fighting the boss, wanna prep our gear a bit?",
                        "Try: 'うん、そうしよか！' or 'un, sou shiyoka! / ee yan!'",
                        new string[] { "うん", "ええやん", "そうしよ", "行こ", "いいよ", "un", "ee", "shiyoka", "iko", "yes", "sure" },
                        "Smooth teamwork phrasing!"),
                    new ScenarioTurn(
                        "ナイスー！今めっちゃおもろかったな！明日もまた一緒にやろか？",
                        "Naisuu! Ima meccha omorokatta na! Ashita mo mata issho ni yaroka?",
                        "Nice!! That was super fun! Wanna team up again tomorrow too?",
                        "Try: 'ほんまおもろかった！また明日な！' or 'honma omorokatta! mata ashita na!'",
                        new string[] { "ほんま", "おもろ", "楽し", "明日", "また", "うん", "honma", "omorokatta", "tanoshikatta", "ashita", "mata", "yes" },
                        "You nailed the warm Kansai sign-off!")
                }));

            list.Add(new RoleplayScenario(
                "大阪の商店街 (Osaka Market Shopping)",
                "Intermediate",
                "Practice browsing and playful Kansai bargaining at a friendly Osaka shotengai shop!",
                new List<ScenarioTurn>
                {
                    new ScenarioTurn(
                        "いらっしゃい〜！なんか探してるもんあるん？何でも見てってな！",
                        "Irasshai~! Nanka sagashiteru mon arun? Nandemo mitette na!",
                        "Welcome in! Looking for anything in particular? Feel free to look around!",
                        "Try: 'このジャケット、なんぼ？' or 'kono jaketto, nanbo?'",
                        new string[] { "なんぼ", "いくら", "見", "探", "これ", "nanbo", "ikura", "kore", "jacket", "shirt", "bag" },
                        "Using 'nanbo' immediately gives Osaka charm!"),
                    new ScenarioTurn(
                        "これ？3000円やで！めっちゃ丈夫やし、色も似合いそうやん。",
                        "Kore? Sanzen-en ya de! Meccha joubu yashi, iro mo niaisou yan.",
                        "This one? It's 3,000 yen! Super sturdy, and the color would really suit you.",
                        "Try: 'もうちょい安ならへん？' or 'mou choi yasu narahen?'",
                        new string[] { "安", "まけ", "買", "ええ", "ならへん", "yasu", "makete", "kau", "ee", "discount", "narahen" },
                        "Classic friendly Osaka banter!"),
                    new ScenarioTurn(
                        "あはは、しゃあないな〜！今日だけ2500円にしたるわ！どない？",
                        "Ahaha, shaanai naa~! Kyou dake nisen-gohyaku-en ni shitaru wa! Donai?",
                        "Haha, alright you got me! Just for today I'll make it 2,500 yen! How's that?",
                        "Try: 'ほんま！？買うわ、おおきに！' or 'honma!? kau wa, ookini!'",
                        new string[] { "ほんま", "買", "おおきに", "ありがとう", "やった", "honma", "kau", "ookini", "arigatou", "yatta" },
                        "Flawless Osaka shopping dialogue!")
                }));

            list.Add(new RoleplayScenario(
                "夜のまったりトーク (Late-Night Chill Talk)",
                "All Levels",
                "Relaxed late-night Kansai-ben chat with Hana to practice natural feelings and daily talk.",
                new List<ScenarioTurn>
                {
                    new ScenarioTurn(
                        "今日もおつかれさん！仕事とか勉強、しんどくなかった？",
                        "Kyou mo otsukaresan! Shigoto toka benkyou, shindokunakatta?",
                        "Good work today! Was work or studying tiring?",
                        "Try: 'ちょっとしんどかったわ〜' or 'chotto shindokatta wa / daijoubu yatta de'",
                        new string[] { "しんど", "疲", "大丈夫", "忙", "楽", "shindoi", "shindokatta", "daijoubu", "tsukareta", "isogashii", "good", "tired" },
                        "Super natural everyday tone!"),
                    new ScenarioTurn(
                        "よう頑張ったやん！疲れたときって、何したら元気出るん？",
                        "You ganbatta yan! Tsukareta toki tte, nani shitara genki derun?",
                        "You really did great! When you're tired, what helps you recharge?",
                        "Try: '音楽聴いたり、美味しいもん食べたりかな' or 'ongaku kiitari, geemu shitari kana'",
                        new string[] { "音楽", "ゲーム", "寝", "食", "コーヒー", "アニメ", "ongaku", "geemu", "neru", "taberu", "music", "game", "sleep" },
                        "Warm and expressive!"),
                    new ScenarioTurn(
                        "めっちゃええ過ごし方やな〜。ほな今夜はゆっくり休みや。明日もええ日になるで！",
                        "Meccha ee sugoshikata ya naa~. Hona konya wa yukkuri yasumi ya. Ashita mo ee hi ni naru de!",
                        "That sounds like a really cozy way to unwind. Get good rest tonight—tomorrow's gonna be a good day too!",
                        "Try: 'おおきに！おやすみ〜' or 'ookini! oyasumi~ / honma arigatou na'",
                        new string[] { "おおきに", "おやすみ", "ありがとう", "また", "ookini", "oyasumi", "arigatou", "mata", "thanks", "night" },
                        "Warm, heartfelt Kansai-ben!")
                }));

            return list;
        }

        private List<ShadowingDrill> BuildShadowingDrills()
        {
            List<ShadowingDrill> list = new List<ShadowingDrill>();
            list.Add(new ShadowingDrill("めっちゃええやん、その調子やで！", "Meccha ee yan, sono choushi ya de!", "That's super nice, keep it up!", "Put upbeat warmth on 'meccha ee yan' and soften 'ya de'.", "Encouragement"));
            list.Add(new ShadowingDrill("無理したらあかんで、ちゃんと休みや。", "Muri shitara akan de, chanto yasumi ya.", "Don't push yourself too hard, make sure you rest.", "Kansai 'akan de' is gentle and caring here.", "Caring"));
            list.Add(new ShadowingDrill("ほんまおおきに、めっちゃ助かったわ！", "Honma ookini, meccha tasukatta wa!", "Thank you so much, you really saved me!", "Drop tone gently on 'ookini', warm rise on 'wa'.", "Gratitude"));
            list.Add(new ShadowingDrill("ちゃうちゃう、そういう意味ちゃうねん。", "Chau chau, sou iu imi chau nen.", "No no, that's not what I meant!", "Quick rhythm on 'chau chau' (classic Kansai denial).", "Casual Talk"));
            list.Add(new ShadowingDrill("これなんぼ？もうちょい安ならへん？", "Kore nanbo? Mou choi yasu narahen?", "How much is this? Can't you make it a tiny bit cheaper?", "Playful smile in your voice on 'narahen?'.", "Osaka Shopping"));
            list.Add(new ShadowingDrill("今日はちょっとしんどいから、早よ寝よかな。", "Kyou wa chotto shindoi kara, hayo neyo kana.", "I'm a bit tired today, so maybe I'll head to bed early.", "'Hayo' is Kansai for 'hayaku' (early/quickly).", "Daily Life"));
            list.Add(new ShadowingDrill("それめっちゃおもろいやん、もっと教えて！", "Sore meccha omoroi yan, motto oshiete!", "That's hilarious/super interesting, tell me more!", "Stress 'omoroi' smoothly without rushing.", "Friends"));
            list.Add(new ShadowingDrill("わからへんかったら、いつでも聞いてな。", "Wakarahen kattara, itsudemo kiite na.", "If you don't understand, ask me anytime, okay?", "Notice '-hen kattara' = Kansai 'if not'.", "Study Buddy"));
            list.Add(new ShadowingDrill("まあ大丈夫ちゃう？知らんけど！", "Maa daijoubu chau? Shiran kedo!", "It'll probably be fine, right? ...I dunno though!", "Iconic Kansai joke ending: drop 'shiran kedo' casually.", "Kansai Humor"));
            list.Add(new ShadowingDrill("なんでやねん、それ絶対うそやろ！", "Nande yanen, sore zettai uso yaro!", "What the heck, there's no way that's true!", "Light, playful delivery—never angry.", "Playful"));
            list.Add(new ShadowingDrill("焦らんでええから、ゆっくり話してみて。", "Aserande ee kara, yukkuri hanashite mite.", "No need to rush, try speaking slowly.", "'~nde ee' means 'you don't have to ~'.", "Calm Tutor"));
            list.Add(new ShadowingDrill("お腹すいたな〜、たこ焼き食べに行こか？", "Onaka suita naa~, takoyaki tabe ni ikoka?", "I'm getting hungry—wanna go grab some takoyaki?", "'Iko ka?' is the friendly Kansai 'shall we go?'.", "Food"));
            return list;
        }

        private List<VocabItem> BuildVocabItems()
        {
            List<VocabItem> list = new List<VocabItem>();
            list.Add(new VocabItem("めっちゃ", "meccha", "super / very / really (standard: totemo / sugoku)", "このたこ焼き、めっちゃ美味しいわ！", "Kono takoyaki, meccha oishii wa!", "This takoyaki is super delicious!", "めっちゃ", "meccha"));
            list.Add(new VocabItem("ほんまに", "honma ni", "really / truly (standard: hontou ni)", "ほんまにありがとう、めっちゃ嬉しいわ！", "Honma ni arigatou, meccha ureshii wa!", "Thank you so much, I'm really happy!", "ほんま", "honma"));
            list.Add(new VocabItem("あかん", "akan", "no good / must not / don't (standard: dame)", "夜更かしばっかりしたらあかんで！", "Yofukashi bakkari shitara akan de!", "You shouldn't stay up late all the time!", "あかん", "akan"));
            list.Add(new VocabItem("ええやん", "ee yan", "nice! / sounds great! (standard: ii ne!)", "そのアイデア、めっちゃええやん！", "Sono aidea, meccha ee yan!", "That idea is awesome!", "ええやん", "ee yan"));
            list.Add(new VocabItem("ちゃう", "chau", "nope / different / isn't it? (standard: chigau)", "ちゃうちゃう、そっちやなくてこっちやで。", "Chau chau, socchi ya nakute kocchi ya de.", "No no, not that one—this one!", "ちゃう", "chau"));
            list.Add(new VocabItem("おおきに", "ookini", "thank you so much (warm Kansai classic)", "いつも手伝ってくれて、ほんまおおきに！", "Itsumo tetsudatte kurete, honma ookini!", "Thanks so much for always helping out!", "おおきに", "ookini"));
            list.Add(new VocabItem("しんどい", "shindoi", "tired / exhausted / tough (standard: tsukareta)", "今日は残業でめっちゃしんどいわ。", "Kyou wa zangyou de meccha shindoi wa.", "I'm super wiped out from overtime today.", "しんど", "shindoi"));
            list.Add(new VocabItem("おもろい", "omoroi", "funny / interesting (standard: omoshiroi)", "そのゲーム、見れば見るほどおもろいな！", "Sono geemu, mireba miru hodo omoroi na!", "The more I watch that game, the cooler it looks!", "おもろ", "omoroi"));
            list.Add(new VocabItem("なんぼ", "nanbo", "how much? (standard: ikura)", "すみません、このコーヒーなんぼですか？", "Sumimasen, kono koohii nanbo desu ka?", "Excuse me, how much is this coffee?", "なんぼ", "nanbo"));
            list.Add(new VocabItem("〜へん", "~hen", "negative verb ending (standard: ~nai)", "まだ全然わからへんけど、楽しいで！", "Mada zenzen wakarahen kedo, tanoshii de!", "I still don't get it all, but it's fun!", "へん", "hen"));
            list.Add(new VocabItem("知らんけど", "shiran kedo", "'I dunno though!' (classic playful Kansai disclaimer)", "明日は晴れるんちゃう？知らんけど！", "Ashita wa harerun chau? Shiran kedo!", "It'll probably be sunny tomorrow... dunno though!", "知らんけど", "shiran kedo"));
            list.Add(new VocabItem("なんでやねん", "nande yanen", "'what the heck?! / why on earth?' (playful reaction)", "なんでやねん、まだ寝てへんかったん！？", "Nande yanen, mada nete henkattan!?", "What the heck, you still haven't gone to sleep?!", "なんでやねん", "nande yanen"));
            return list;
        }
    }
}
