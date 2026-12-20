using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace KaeliaEnglishTutor
{
    public class GrammarCoach
    {
        private readonly Random _rng = new Random();

        private class GrammarRule
        {
            public Regex Pattern;
            public string Replacement;
            public string IssueLabel;
            public string Explanation;

            public GrammarRule(string pattern, string replacement, string issueLabel, string explanation)
            {
                Pattern = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled);
                Replacement = replacement;
                IssueLabel = issueLabel;
                Explanation = explanation;
            }
        }

        private readonly List<GrammarRule> _rules;
        private readonly List<RoleplayScenario> _scenarios;
        private readonly List<ShadowingDrill> _drills;
        private readonly List<VocabItem> _vocabItems;

        private readonly string[] _followUpQuestions = new string[]
        {
            "What has been the best part of your day so far?",
            "If you had a whole free weekend with zero chores, what would you do?",
            "What kind of games, shows, or hobbies help you relax at night?",
            "Tell me about something you want to get better at this year.",
            "Are you more of a morning person or a late-night grinder?",
            "What is a food or drink you could never get tired of?",
            "If you could travel anywhere tomorrow, where would you go first?",
            "What made you want to practice speaking English more often?",
            "Do you prefer working alone in peace or hanging out with a group?",
            "Tell me one small goal you want to finish before going to sleep."
        };

        public GrammarCoach()
        {
            _rules = BuildGrammarRules();
            _scenarios = BuildScenarios();
            _drills = BuildShadowingDrills();
            _vocabItems = BuildVocabItems();
        }

        public List<RoleplayScenario> Scenarios { get { return _scenarios; } }
        public List<ShadowingDrill> Drills { get { return _drills; } }
        public List<VocabItem> VocabItems { get { return _vocabItems; } }

        private List<GrammarRule> BuildGrammarRules()
        {
            List<GrammarRule> r = new List<GrammarRule>();

            r.Add(new GrammarRule(@"\bi\b", "I", "Capitalize 'I'", "In English, the pronoun 'I' is always capitalized."));
            r.Add(new GrammarRule(@"\bi am agree\b|\bi'm agree\b", "I agree", "'I agree' (not 'I am agree')", "'Agree' is already a verb, so you don't need 'am' before it."));
            r.Add(new GrammarRule(@"\bi am (like|love|want|need|think|know|prefer|hate)\b", "I $1", "No 'am' before stative verbs", "Use simple present like 'I like' or 'I want' instead of 'I am like'."));
            r.Add(new GrammarRule(@"\bi am go\b", "I am going", "'I am going' or 'I go'", "After 'am', use the -ing form ('I am going'), or drop 'am' for habits ('I go')."));
            r.Add(new GrammarRule(@"\b(he|she|it) don't\b", "$1 doesn't", "Use 'doesn't' with he/she/it", "Third-person singular (he, she, it) takes 'doesn't' instead of 'don't'."));
            r.Add(new GrammarRule(@"\b(he|she|it) have\b", "$1 has", "Use 'has' with he/she/it", "With he, she, or it, use 'has' instead of 'have'."));
            r.Add(new GrammarRule(@"\bdidn't went\b", "didn't go", "'didn't go' (base verb)", "After 'didn't', always use the base verb: 'didn't go'."));
            r.Add(new GrammarRule(@"\bdidn't ate\b", "didn't eat", "'didn't eat' (base verb)", "After 'didn't', use the base form: 'didn't eat'."));
            r.Add(new GrammarRule(@"\bdidn't saw\b", "didn't see", "'didn't see' (base verb)", "After 'didn't', use the base form: 'didn't see'."));
            r.Add(new GrammarRule(@"\bdidn't had\b", "didn't have", "'didn't have' (base verb)", "After 'didn't', use the base form: 'didn't have'."));
            r.Add(new GrammarRule(@"\bdidn't knew\b", "didn't know", "'didn't know' (base verb)", "After 'didn't', use the base form: 'didn't know'."));
            r.Add(new GrammarRule(@"\bmore better\b", "better", "Use 'better' (not 'more better')", "'Better' is already comparative, so you don't need 'more'."));
            r.Add(new GrammarRule(@"\bmore (easier|faster|bigger|harder|cheaper|nicer)\b", "$1", "Avoid double comparative", "Words ending in -er already mean 'more', so drop 'more'."));
            r.Add(new GrammarRule(@"\bvery like\b", "really like", "Use 'really like'", "In natural English, we say 'really like' instead of 'very like'."));
            r.Add(new GrammarRule(@"\bvery love\b", "really love", "Use 'really love'", "Say 'really love' or 'love ... a lot' instead of 'very love'."));
            r.Add(new GrammarRule(@"\bdiscuss about\b", "discuss", "'discuss' (no 'about')", "'Discuss' already means 'talk about', so skip 'about'."));
            r.Add(new GrammarRule(@"\blisten music\b", "listen to music", "'listen to music'", "'Listen' is followed by 'to' when you mention what you're listening to."));
            r.Add(new GrammarRule(@"\bdepend of\b", "depend on", "'depend on'", "The natural preposition with 'depend' is 'on', not 'of'."));
            r.Add(new GrammarRule(@"\bgood in english\b", "good at English", "'good at English'", "Use 'good at' for skills and subjects."));
            r.Add(new GrammarRule(@"\bexplain me\b", "explain to me", "'explain to me'", "Say 'explain to me' or 'explain it to me'."));
            r.Add(new GrammarRule(@"\bin (monday|tuesday|wednesday|thursday|friday|saturday|sunday)\b", "on $1", "Use 'on' for days", "For days of the week, English uses 'on' (e.g., 'on Monday')."));
            r.Add(new GrammarRule(@"\bpeoples\b", "people", "'people' is already plural", "'People' doesn't need an 's' at the end."));
            r.Add(new GrammarRule(@"\binformations\b", "information", "'information' is uncountable", "Use 'information' (or 'some information'), without an 's'."));
            r.Add(new GrammarRule(@"\badvices\b", "advice", "'advice' is uncountable", "Use 'advice' or 'a piece of advice', not 'advices'."));
            r.Add(new GrammarRule(@"\bchilds\b", "children", "Irregular plural 'children'", "The plural of 'child' is 'children'."));
            r.Add(new GrammarRule(@"\bno have\b", "don't have", "'don't have'", "Use 'don't have' (or 'doesn't have') instead of 'no have'."));
            r.Add(new GrammarRule(@"\b(can|must|should|will) to ([a-z]+)\b", "$1 $2", "No 'to' after modal verbs", "Modal verbs like can, should, must, and will go directly before the base verb."));
            r.Add(new GrammarRule(@"\ba (apple|orange|umbrella|idea|english|hour|interesting|amazing|awesome)\b", "an $1", "Use 'an' before vowel sounds", "Use 'an' instead of 'a' before a vowel sound."));
            r.Add(new GrammarRule(@"\bmake (my |a )?homework\b", "do $1homework", "'do homework'", "In English we 'do homework' rather than 'make homework'."));
            r.Add(new GrammarRule(@"\byesterday i go\b", "yesterday I went", "Past tense 'went'", "With 'yesterday', switch 'go' to past tense 'went'."));
            r.Add(new GrammarRule(@"\byesterday i eat\b", "yesterday I ate", "Past tense 'ate'", "With 'yesterday', switch 'eat' to past tense 'ate'."));
            r.Add(new GrammarRule(@"\byesterday i play\b", "yesterday I played", "Past tense 'played'", "With 'yesterday', switch 'play' to past tense 'played'."));
            r.Add(new GrammarRule(@"\benglish\b", "English", "Capitalize 'English'", "Language names like 'English' are always capitalized."));

            return r;
        }

        public List<GrammarTip> AnalyzeGrammar(string input, out string corrected)
        {
            List<GrammarTip> tips = new List<GrammarTip>();
            corrected = input.Trim();

            if (string.IsNullOrWhiteSpace(corrected))
            {
                return tips;
            }

            string working = corrected;

            for (int i = 0; i < _rules.Count; i++)
            {
                GrammarRule rule = _rules[i];
                Match m = rule.Pattern.Match(working);
                if (m.Success)
                {
                    // Skip "English" rule if already capitalized
                    if (rule.IssueLabel == "Capitalize 'English'" && m.Value == "English")
                    {
                        continue;
                    }
                    // Skip 'I' rule if already uppercase
                    if (rule.IssueLabel == "Capitalize 'I'" && m.Value == "I")
                    {
                        continue;
                    }

                    string replaced = rule.Pattern.Replace(working, rule.Replacement);
                    if (!string.Equals(replaced, working, StringComparison.Ordinal))
                    {
                        working = replaced;
                        tips.Add(new GrammarTip(rule.IssueLabel, rule.Replacement, rule.Explanation));
                    }
                }
            }

            // Capitalize first letter of sentence if lowercase letter
            if (working.Length > 0 && char.IsLetter(working[0]) && char.IsLower(working[0]))
            {
                working = char.ToUpper(working[0]) + working.Substring(1);
                if (tips.Count == 0 && working.Length > 12)
                {
                    tips.Add(new GrammarTip("Capitalize sentence start", working, "Starting a sentence with a capital letter makes your writing look super clean."));
                }
            }

            // Ensure punctuation if longer sentence
            if (working.Length > 14)
            {
                char last = working[working.Length - 1];
                if (last != '.' && last != '?' && last != '!')
                {
                    working = working + ".";
                }
            }

            corrected = working;
            return tips;
        }

        public TutorReply BuildOfflineChatReply(string userInput, string userName)
        {
            TutorReply reply = new TutorReply();
            string corrected;
            List<GrammarTip> tips = AnalyzeGrammar(userInput, out corrected);
            reply.Tips = tips;

            if (tips.Count > 0)
            {
                reply.CorrectedVersion = corrected;
            }

            string lower = userInput.ToLowerInvariant().Trim();
            string coreResponse = GeneratePersonaResponse(lower, userName);

            if (tips.Count > 0)
            {
                string gentleLead = PickRandom(new string[]
                {
                    "Nice try! Quick little polish first: try saying, \"" + corrected + "\". ",
                    "Ooh, I totally got what you meant! A smoother way to say it is, \"" + corrected + "\". ",
                    "Good effort! Tiny upgrade for you: \"" + corrected + "\". "
                });
                reply.SpokenText = gentleLead + coreResponse;
                reply.EarnedXp = 15;
            }
            else
            {
                string praise = "";
                if (userInput.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length >= 6)
                {
                    praise = PickRandom(new string[]
                    {
                        "Clean English right there! ",
                        "Whoa, that sounded really natural. ",
                        "Nice, no grammar fixes needed on that one! ",
                        ""
                    });
                }
                reply.SpokenText = praise + coreResponse;
                reply.EarnedXp = 12;
            }

            reply.HintText = "Try answering in 1 or 2 full sentences to earn extra XP!";
            return reply;
        }

        private string GeneratePersonaResponse(string lower, string userName)
        {
            if (ContainsAny(lower, "hello", "hi ", "hey", "good morning", "good evening", "good afternoon", "yo ") || lower == "hi" || lower == "hey" || lower == "yo")
            {
                return string.Format("Hey {0}! Ready for a chill English grind? No pressure at all—just talk to me about your day, or pick a mode on the left. How are you feeling right now?", userName);
            }

            if (ContainsAny(lower, "sleep", "tired", "sleepy", "exhausted", "late night", "stay up"))
            {
                return "Wait, are you staying up late again? Hehe, silent laugh. We can keep this session super chill, and please get some rest after we practice, okay? What kept you busy today?";
            }

            if (ContainsAny(lower, "game", "gaming", "minecraft", "valorant", "steam", "play", "grind", "level"))
            {
                return "Oh nice, a fellow grinder! Gaming is honestly one of the best ways to pick up natural English. What game have you been playing lately, and what do you like most about it?";
            }

            if (ContainsAny(lower, "code", "coding", "program", "developer", "c#", "python", "rust", "software", "app", "bug"))
            {
                return "Ooh, coding talk! I respect the craft—like forging something solid from scratch. What are you building or learning right now? Try explaining it to me in simple English!";
            }

            if (ContainsAny(lower, "food", "eat", "hungry", "coffee", "tea", "dinner", "lunch", "breakfast", "noodle", "rice", "pizza"))
            {
                return "Now you're making me hungry too. Talking about food is great English practice because you can use fun adjectives like crispy, savory, or comforting. What did you eat, or what are you craving?";
            }

            if (ContainsAny(lower, "nervous", "shy", "bad at english", "hard", "difficult", "scared", "mistake", "embarrassed"))
            {
                return "Hey, take a breath—you don't need to be perfect here. Making mistakes is literally how your brain upgrades. I'm right here with you, step by step. Tell me one simple thing you like doing!";
            }

            if (ContainsAny(lower, "thank", "thanks", "appreciate", "helpful", "you're nice", "good job"))
            {
                return "Aw, no big deal at all! I'm really glad it helps. Keep showing up like this and your English is going to feel effortless before you know it. Want to keep chatting or try a speaking drill?";
            }

            if (ContainsAny(lower, "how are you", "how's it going", "what are you doing", "who are you"))
            {
                return "I'm doing great—just chilling at my desk with some warm tea, ready to help you practice English! I'm Hana, your calm study buddy. How has your week been treating you?";
            }

            if (ContainsAny(lower, "music", "song", "anime", "movie", "watch", "youtube", "stream", "vtuber"))
            {
                return "Ooh, good taste! Watching streams, movies, or listening to English songs trains your ear really fast. What have you been watching or listening to lately?";
            }

            if (ContainsAny(lower, "work", "job", "office", "boss", "school", "class", "exam", "homework", "study"))
            {
                return "Sounds like you've been putting in real effort. Respect! Practicing English even ten minutes a day adds up fast. Was today hectic, or pretty manageable?";
            }

            if (ContainsAny(lower, "bye", "goodbye", "see you", "gotta go", "good night"))
            {
                return string.Format("Good grind today, {0}! Don't forget to drink water and get some proper rest. Come back anytime when you want to practice again!", userName);
            }

            // Thoughtful general conversational response + fresh question
            string ack = PickRandom(new string[]
            {
                "I hear you! That actually sounds really interesting.",
                "Gotcha—thanks for sharing that with me.",
                "Ooh, I like how you put that.",
                "Nice! Keep talking like that, you're building great momentum.",
                "Haha, fair enough! I can totally see that."
            });

            string question = _followUpQuestions[_rng.Next(_followUpQuestions.Length)];
            return ack + " " + question;
        }

        public TutorReply EvaluateRoleplayTurn(RoleplayScenario scenario, int turnIndex, string userInput, out bool scenarioFinished)
        {
            scenarioFinished = false;
            TutorReply reply = new TutorReply();
            string corrected;
            reply.Tips = AnalyzeGrammar(userInput, out corrected);
            if (reply.Tips.Count > 0)
            {
                reply.CorrectedVersion = corrected;
            }

            ScenarioTurn current = scenario.Turns[turnIndex];
            string lower = userInput.ToLowerInvariant();
            bool matchedKeyword = false;
            if (current.Keywords != null)
            {
                for (int i = 0; i < current.Keywords.Length; i++)
                {
                    if (lower.Contains(current.Keywords[i]))
                    {
                        matchedKeyword = true;
                        break;
                    }
                }
            }

            string feedback = "";
            if (reply.Tips.Count > 0)
            {
                feedback = "Nice response! A cleaner way to phrase it is: \"" + corrected + "\". ";
            }
            else if (matchedKeyword)
            {
                feedback = current.GoodResponseNote + " ";
            }
            else
            {
                feedback = "Good effort! ";
            }

            int nextIdx = turnIndex + 1;
            if (nextIdx < scenario.Turns.Count)
            {
                ScenarioTurn nextTurn = scenario.Turns[nextIdx];
                reply.SpokenText = feedback + nextTurn.Prompt;
                reply.HintText = "Hint: " + nextTurn.Hint;
                reply.EarnedXp = 18;
            }
            else
            {
                scenarioFinished = true;
                reply.SpokenText = feedback + "Awesome work—you just finished the \"" + scenario.Title + "\" roleplay! You handled that super smoothly. Pick another scenario or hit Next to keep going.";
                reply.HintText = "Scenario complete! (+30 XP bonus)";
                reply.EarnedXp = 30;
            }

            return reply;
        }

        public TutorReply EvaluateShadowing(ShadowingDrill drill, string userInput, out int accuracyPercent)
        {
            TutorReply reply = new TutorReply();
            string[] targetWords = NormalizeWords(drill.Sentence);
            string[] spokenWords = NormalizeWords(userInput);

            if (targetWords.Length == 0 || spokenWords.Length == 0)
            {
                accuracyPercent = 0;
                reply.SpokenText = "Give it a shot! Try typing or saying the sentence out loud: \"" + drill.Sentence + "\"";
                reply.HintText = "Focus tip: " + drill.FocusTip;
                reply.EarnedXp = 5;
                return reply;
            }

            HashSet<string> userSet = new HashSet<string>(spokenWords);
            List<string> missed = new List<string>();
            int matched = 0;

            for (int i = 0; i < targetWords.Length; i++)
            {
                if (userSet.Contains(targetWords[i]))
                {
                    matched++;
                }
                else
                {
                    missed.Add(targetWords[i]);
                }
            }

            accuracyPercent = (int)Math.Round((double)matched * 100.0 / (double)targetWords.Length);

            if (accuracyPercent >= 90)
            {
                reply.SpokenText = string.Format("Whoa, {0} percent match! That was super crisp and clear. Ready for the next drill?", accuracyPercent);
                reply.EarnedXp = 25;
            }
            else if (accuracyPercent >= 65)
            {
                string missedText = missed.Count > 0 ? string.Join(", ", missed.ToArray()) : "";
                reply.SpokenText = string.Format("Nice, {0} percent match! Watch out for these words next try: {1}. Want to try it once more or move to the next one?", accuracyPercent, missedText);
                reply.EarnedXp = 15;
            }
            else
            {
                reply.SpokenText = string.Format("You got {0} percent—no worries at all! Hit Slow Voice to hear every word clearly, then try again.", accuracyPercent);
                reply.EarnedXp = 10;
            }

            reply.HintText = "Focus tip: " + drill.FocusTip;
            return reply;
        }

        public TutorReply EvaluateVocabUsage(VocabItem item, string userInput)
        {
            TutorReply reply = new TutorReply();
            string corrected;
            reply.Tips = AnalyzeGrammar(userInput, out corrected);
            if (reply.Tips.Count > 0)
            {
                reply.CorrectedVersion = corrected;
            }

            bool usedPhrase = userInput.ToLowerInvariant().Contains(item.MatchToken.ToLowerInvariant());
            if (usedPhrase)
            {
                if (reply.Tips.Count > 0)
                {
                    reply.SpokenText = "Yes! You used \"" + item.Phrase + "\" nicely! Small polish: \"" + corrected + "\". Ready for the next phrase?";
                    reply.EarnedXp = 22;
                }
                else
                {
                    reply.SpokenText = "Nailed it! That's a super natural way to use \"" + item.Phrase + "\". Your vocabulary is definitely leveling up—hit Next Prompt for another one!";
                    reply.EarnedXp = 25;
                }
            }
            else
            {
                reply.SpokenText = "Good sentence, though try including \"" + item.Phrase + "\" in it! For example: \"" + item.Example + "\"";
                reply.EarnedXp = 10;
            }

            reply.HintText = string.Format("Meaning: {0} | Example: {1}", item.Meaning, item.Example);
            return reply;
        }

        private string[] NormalizeWords(string text)
        {
            string cleaned = Regex.Replace(text.ToLowerInvariant(), @"[^a-z0-9'\s]", " ");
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

        private string PickRandom(string[] options)
        {
            return options[_rng.Next(options.Length)];
        }

        private List<RoleplayScenario> BuildScenarios()
        {
            List<RoleplayScenario> list = new List<RoleplayScenario>();

            list.Add(new RoleplayScenario(
                "Coffee Shop Order",
                "Beginner",
                "Welcome to the cozy corner cafe! I'll be the barista—try ordering a drink and a snack naturally.",
                new List<ScenarioTurn>
                {
                    new ScenarioTurn(
                        "Hi there! Welcome in. What can I get started for you today?",
                        "Try: 'Hi, could I get an iced latte, please?'",
                        new string[] { "coffee", "latte", "tea", "matcha", "iced", "please", "like", "get", "order" },
                        "Polite and natural order!"),
                    new ScenarioTurn(
                        "Sure thing! What size would you like—small, medium, or large? And would you like anything to eat with that?",
                        "Try: 'Medium please, and maybe a croissant.'",
                        new string[] { "small", "medium", "large", "no", "just", "cake", "bread", "croissant", "cookie", "sandwich" },
                        "Clear answer!"),
                    new ScenarioTurn(
                        "Got it! Will that be for here or to go? And can I grab a name for the cup?",
                        "Try: 'To go, please. My name is ...'",
                        new string[] { "here", "go", "take", "name", "for", "please" },
                        "Super smooth café English!")
                }));

            list.Add(new RoleplayScenario(
                "Co-op Gaming & Making Friends",
                "Beginner+",
                "We just matched in a chill co-op lobby! Practice casual, friendly English with a teammate.",
                new List<ScenarioTurn>
                {
                    new ScenarioTurn(
                        "Hey! Nice to meet you—do you play this game often, or are you trying out a new build today?",
                        "Try: 'Hey! I play pretty often, mostly at night to relax.'",
                        new string[] { "play", "new", "often", "sometimes", "relax", "fun", "like", "build" },
                        "Really natural gamer small talk!"),
                    new ScenarioTurn(
                        "Nice! Do you want to rush the boss first, or should we gather materials and gear up slowly?",
                        "Try: 'Let's gather materials first so we don't wipe.'",
                        new string[] { "boss", "gather", "slow", "first", "gear", "materials", "let's", "prefer" },
                        "Great teamwork phrasing!"),
                    new ScenarioTurn(
                        "Good call! That run was actually super fun—do you want to add each other and play again tomorrow?",
                        "Try: 'Definitely! Add me, I'll be online around nine.'",
                        new string[] { "sure", "yes", "yeah", "add", "tomorrow", "fun", "definitely", "sounds" },
                        "Friendly and confident!")
                }));

            list.Add(new RoleplayScenario(
                "Job Interview Warm-up",
                "Intermediate",
                "Let's practice calm, confident professional English for an interview. No stress—I'm rooting for you!",
                new List<ScenarioTurn>
                {
                    new ScenarioTurn(
                        "Thanks for coming in today! To start off, could you tell me a little bit about yourself and what you enjoy working on?",
                        "Try: 'Thanks for having me. I enjoy solving problems and building useful tools...'",
                        new string[] { "work", "enjoy", "experience", "study", "build", "learn", "thank", "my" },
                        "Strong, clear self-introduction!"),
                    new ScenarioTurn(
                        "That sounds great. Can you tell me about a challenge you faced recently and how you handled it?",
                        "Try: 'Recently I had a tight deadline, so I broke the task into smaller steps.'",
                        new string[] { "challenge", "problem", "fixed", "solved", "learned", "team", "time", "hard" },
                        "Nice structured answer!"),
                    new ScenarioTurn(
                        "I really like that approach. Before we wrap up, do you have any questions for me about the role or the team?",
                        "Try: 'Yes, what does a typical week look like for someone in this role?'",
                        new string[] { "question", "team", "role", "week", "culture", "learn", "what", "how" },
                        "Thoughtful closing question!")
                }));

            list.Add(new RoleplayScenario(
                "Airport & Travel Check-in",
                "Intermediate",
                "You're traveling abroad! I'll be the check-in desk staff. Practice handling travel questions smoothly.",
                new List<ScenarioTurn>
                {
                    new ScenarioTurn(
                        "Good afternoon! May I see your passport, and where are you flying to today?",
                        "Try: 'Here is my passport. I'm flying to Tokyo today.'",
                        new string[] { "passport", "flying", "going", "here", "flight", "to" },
                        "Clear and polite!"),
                    new ScenarioTurn(
                        "Thank you! Are you checking any luggage today, or just bringing a carry-on bag?",
                        "Try: 'I have one suitcase to check and one backpack as a carry-on.'",
                        new string[] { "bag", "suitcase", "luggage", "carry", "one", "just", "no" },
                        "Spot-on travel vocabulary!"),
                    new ScenarioTurn(
                        "Awesome. Would you prefer a window seat or an aisle seat for the flight?",
                        "Try: 'A window seat, please, if one is available.'",
                        new string[] { "window", "aisle", "seat", "please", "either", "prefer" },
                        "Super natural request!")
                }));

            list.Add(new RoleplayScenario(
                "Late-Night Chill Talk",
                "All Levels",
                "Just a cozy, relaxed late-night chat to build fluency without overthinking.",
                new List<ScenarioTurn>
                {
                    new ScenarioTurn(
                        "Hey, glad you stopped by. Tell me honestly—what's been on your mind today?",
                        "Try: 'Today was kind of busy, so I just wanted to unwind and practice English.'",
                        new string[] { "today", "busy", "chill", "tired", "good", "practice", "happy", "work", "study" },
                        "Very honest and natural!"),
                    new ScenarioTurn(
                        "I totally get that. What is one small thing that usually puts you in a better mood?",
                        "Try: 'Listening to music or grabbing a warm drink always helps me relax.'",
                        new string[] { "music", "game", "food", "sleep", "friend", "watch", "drink", "relax", "walk" },
                        "Great everyday expression!"),
                    new ScenarioTurn(
                        "That sounds super cozy. What's one thing you're looking forward to this week?",
                        "Try: 'I'm looking forward to resting this weekend and trying something new.'",
                        new string[] { "weekend", "looking", "forward", "rest", "finish", "hope", "excited", "plan" },
                        "Awesome fluency—you nailed 'looking forward to'!")
                }));

            return list;
        }

        private List<ShadowingDrill> BuildShadowingDrills()
        {
            List<ShadowingDrill> list = new List<ShadowingDrill>();
            list.Add(new ShadowingDrill("Take your time, there is no rush at all.", "Link 'there is' smoothly and stress 'no rush'.", "Daily Calm"));
            list.Add(new ShadowingDrill("I have been practicing my English every single day.", "Keep 'have been' light and stress 'every single day'.", "Habits"));
            list.Add(new ShadowingDrill("Could you please repeat that a little more slowly?", "Polite rising tone at the end of 'slowly?'.", "Polite Requests"));
            list.Add(new ShadowingDrill("Honestly, I did not expect it to work on the first try.", "Stress 'Honestly' and 'first try'.", "Casual Talk"));
            list.Add(new ShadowingDrill("Let us grab some coffee and figure it out together.", "Smooth flow on 'figure it out'.", "Friendly"));
            list.Add(new ShadowingDrill("I am still getting the hang of speaking out loud.", "Emphasize the idiom 'getting the hang of'.", "Idioms"));
            list.Add(new ShadowingDrill("Do not worry about small mistakes, just keep going.", "Steady rhythm; slight pause after 'mistakes'.", "Encouragement"));
            list.Add(new ShadowingDrill("What kind of music do you usually listen to while working?", "Clear pronunciation of 'usually' (yoo-zhoo-uh-lee).", "Small Talk"));
            list.Add(new ShadowingDrill("That makes a lot of sense, thank you for explaining it.", "Link 'a lot of' naturally.", "Conversation"));
            list.Add(new ShadowingDrill("I stayed up way too late grinding last night.", "Stress 'way too late' for natural emotion.", "Casual Talk"));
            list.Add(new ShadowingDrill("Would you mind helping me check this sentence?", "Soften 'Would you' slightly when speaking naturally.", "Polite Requests"));
            list.Add(new ShadowingDrill("Even ten minutes of practice a day makes a huge difference.", "Stress 'ten minutes' and 'huge difference'.", "Study Grind"));
            return list;
        }

        private List<VocabItem> BuildVocabItems()
        {
            List<VocabItem> list = new List<VocabItem>();
            list.Add(new VocabItem("get the hang of", "start to understand how to do something well", "After a few days, I finally got the hang of speaking English out loud.", "hang of"));
            list.Add(new VocabItem("no big deal", "not a problem; nothing to worry about", "Forgot a word? No big deal, just describe it another way.", "no big deal"));
            list.Add(new VocabItem("burn the midnight oil", "stay up late working or studying", "I was burning the midnight oil to finish my coding project.", "midnight oil"));
            list.Add(new VocabItem("take it easy", "relax and not stress too much", "You worked hard all week, so take it easy tonight.", "take it easy"));
            list.Add(new VocabItem("hang in there", "don't give up during a tough moment", "English grammar feels tricky at first, but hang in there!", "hang in there"));
            list.Add(new VocabItem("piece of cake", "something very easy to do", "Once you practice a bit, ordering coffee in English is a piece of cake.", "piece of cake"));
            list.Add(new VocabItem("figure it out", "find the answer or solve a problem", "Don't panic—we will figure it out step by step.", "figure"));
            list.Add(new VocabItem("call it a day", "stop working or studying for now", "We practiced for an hour, let's call it a day and rest.", "call it a day"));
            list.Add(new VocabItem("on the same page", "agreeing or understanding the same thing", "Let's double-check the plan so we're on the same page.", "same page"));
            list.Add(new VocabItem("give it a shot", "try doing something", "Even if the word looks hard, just give it a shot!", "give it a shot"));
            list.Add(new VocabItem("long story short", "to summarize something briefly", "Long story short, I accidentally stayed up until three in the morning.", "long story short"));
            list.Add(new VocabItem("look forward to", "feel excited about something coming up", "I look forward to chatting with you again tomorrow.", "look forward"));
            return list;
        }
    }
}
