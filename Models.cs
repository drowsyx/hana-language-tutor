using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace KaeliaEnglishTutor
{
    public enum StudyLanguage
    {
        English,
        JapaneseKansai
    }

    public enum PracticeMode
    {
        FreeChat,
        Roleplay,
        Shadowing,
        VocabBuilder
    }

    public enum AvatarMood
    {
        Idle,
        Speaking,
        Listening,
        Thinking,
        Encouraging
    }

    public class VoiceOption
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
        public bool IsOfflineSapi { get; set; }

        public VoiceOption(string id, string displayName, string description, bool isOfflineSapi)
        {
            Id = id;
            DisplayName = displayName;
            Description = description;
            IsOfflineSapi = isOfflineSapi;
        }

        public override string ToString()
        {
            return DisplayName;
        }
    }

    public class UserProfile
    {
        public string UserName { get; set; }
        public string TutorName { get; set; }
        public string CustomAvatarPath { get; set; }
        public string AvatarCropMode { get; set; } // "Top", "Center", "Fit"
        public string ActiveLanguage { get; set; } // "English" or "JapaneseKansai"
        public string VoiceId { get; set; }
        public string JapaneseVoiceId { get; set; }
        public int PitchHz { get; set; }
        public int RatePercent { get; set; }
        public bool AutoSpeak { get; set; }
        public int Xp { get; set; }
        public int MessagesPracticed { get; set; }
        public int CorrectionsLearned { get; set; }
        public int PronunciationScore { get; set; }
        public int StreakDays { get; set; }
        public string LastPracticeDate { get; set; }

        // Optional AI settings (works 100% offline/built-in without these)
        public string AiProvider { get; set; } // "Offline", "Ollama", "Gemini", "OpenAI"
        public string AiEndpoint { get; set; }
        public string AiModel { get; set; }
        public string AiApiKey { get; set; }

        public UserProfile()
        {
            UserName = "Friend";
            TutorName = "Hana";
            CustomAvatarPath = "";
            AvatarCropMode = "Top";
            ActiveLanguage = "English";
            VoiceId = "en-US-AvaNeural";
            JapaneseVoiceId = "ja-JP-NanamiNeural";
            PitchHz = -4;
            RatePercent = -4;
            AutoSpeak = true;
            Xp = 0;
            MessagesPracticed = 0;
            CorrectionsLearned = 0;
            PronunciationScore = 78;
            StreakDays = 1;
            LastPracticeDate = DateTime.Now.ToString("yyyy-MM-dd");
            AiProvider = "Offline";
            AiEndpoint = "http://localhost:11434/api/chat";
            AiModel = "llama3.2";
            AiApiKey = "";
        }

        public StudyLanguage GetStudyLanguage()
        {
            if (string.Equals(ActiveLanguage, "JapaneseKansai", StringComparison.OrdinalIgnoreCase))
            {
                return StudyLanguage.JapaneseKansai;
            }
            return StudyLanguage.English;
        }

        public string GetCurrentVoiceId()
        {
            if (GetStudyLanguage() == StudyLanguage.JapaneseKansai)
            {
                return string.IsNullOrEmpty(JapaneseVoiceId) ? "ja-JP-NanamiNeural" : JapaneseVoiceId;
            }
            return string.IsNullOrEmpty(VoiceId) ? "en-US-AvaNeural" : VoiceId;
        }

        public void SetCurrentVoiceId(string id)
        {
            if (GetStudyLanguage() == StudyLanguage.JapaneseKansai)
            {
                JapaneseVoiceId = id;
            }
            else
            {
                VoiceId = id;
            }
        }

        public int GetLevel()
        {
            return 1 + (Xp / 100);
        }

        public int GetLevelProgress()
        {
            return Xp % 100;
        }

        public void RecordActivity(int earnedXp, int correctionsCount)
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (LastPracticeDate != today)
            {
                DateTime last;
                if (DateTime.TryParse(LastPracticeDate, out last))
                {
                    if ((DateTime.Now.Date - last.Date).TotalDays == 1)
                    {
                        StreakDays++;
                    }
                    else if ((DateTime.Now.Date - last.Date).TotalDays > 1)
                    {
                        StreakDays = 1;
                    }
                }
                LastPracticeDate = today;
            }

            Xp += earnedXp;
            MessagesPracticed++;
            CorrectionsLearned += correctionsCount;
        }

        public static string GetProfilePath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "KaeliaEnglishTutor");
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            return Path.Combine(dir, "profile.json");
        }

        public static UserProfile Load()
        {
            try
            {
                string path = GetProfilePath();
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    JavaScriptSerializer serializer = new JavaScriptSerializer();
                    UserProfile loaded = serializer.Deserialize<UserProfile>(json);
                    if (loaded != null)
                    {
                        if (string.IsNullOrEmpty(loaded.VoiceId)) loaded.VoiceId = "en-US-AvaNeural";
                        if (string.IsNullOrEmpty(loaded.JapaneseVoiceId)) loaded.JapaneseVoiceId = "ja-JP-NanamiNeural";
                        if (string.IsNullOrEmpty(loaded.ActiveLanguage)) loaded.ActiveLanguage = "English";
                        if (string.IsNullOrEmpty(loaded.AiProvider)) loaded.AiProvider = "Offline";
                        if (string.IsNullOrEmpty(loaded.UserName)) loaded.UserName = "Friend";
                        if (string.IsNullOrEmpty(loaded.TutorName)) loaded.TutorName = "Hana";
                        if (loaded.CustomAvatarPath == null) loaded.CustomAvatarPath = "";
                        if (string.IsNullOrEmpty(loaded.AvatarCropMode)) loaded.AvatarCropMode = "Top";
                        if (loaded.PronunciationScore <= 0) loaded.PronunciationScore = 78;
                        return loaded;
                    }
                }
            }
            catch
            {
                // Fall back to fresh profile on corrupt file
            }
            return new UserProfile();
        }

        public void Save()
        {
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                string json = serializer.Serialize(this);
                File.WriteAllText(GetProfilePath(), json);
            }
            catch
            {
                // Non-fatal persistence error
            }
        }
    }

    public class GrammarTip
    {
        public string Issue { get; set; }
        public string Suggestion { get; set; }
        public string Explanation { get; set; }

        public GrammarTip(string issue, string suggestion, string explanation)
        {
            Issue = issue;
            Suggestion = suggestion;
            Explanation = explanation;
        }
    }

    public class TutorReply
    {
        public string SpokenText { get; set; }
        public string RomajiText { get; set; }
        public string TranslationText { get; set; }
        public string CorrectedVersion { get; set; }
        public List<GrammarTip> Tips { get; set; }
        public string HintText { get; set; }
        public int EarnedXp { get; set; }

        public TutorReply()
        {
            SpokenText = "";
            RomajiText = "";
            TranslationText = "";
            CorrectedVersion = "";
            Tips = new List<GrammarTip>();
            HintText = "";
            EarnedXp = 10;
        }
    }

    public class ScenarioTurn
    {
        public string Prompt { get; set; }
        public string Romaji { get; set; }
        public string Translation { get; set; }
        public string Hint { get; set; }
        public string[] Keywords { get; set; }
        public string GoodResponseNote { get; set; }

        public ScenarioTurn(string prompt, string hint, string[] keywords, string goodResponseNote)
            : this(prompt, "", "", hint, keywords, goodResponseNote)
        {
        }

        public ScenarioTurn(string prompt, string romaji, string translation, string hint, string[] keywords, string goodResponseNote)
        {
            Prompt = prompt;
            Romaji = romaji;
            Translation = translation;
            Hint = hint;
            Keywords = keywords;
            GoodResponseNote = goodResponseNote;
        }
    }

    public class RoleplayScenario
    {
        public string Title { get; set; }
        public string Level { get; set; }
        public string Intro { get; set; }
        public List<ScenarioTurn> Turns { get; set; }

        public RoleplayScenario(string title, string level, string intro, List<ScenarioTurn> turns)
        {
            Title = title;
            Level = level;
            Intro = intro;
            Turns = turns;
        }

        public override string ToString()
        {
            return string.Format("{0} ({1})", Title, Level);
        }
    }

    public class ShadowingDrill
    {
        public string Sentence { get; set; }
        public string Romaji { get; set; }
        public string Translation { get; set; }
        public string FocusTip { get; set; }
        public string Category { get; set; }

        public ShadowingDrill(string sentence, string focusTip, string category)
            : this(sentence, "", "", focusTip, category)
        {
        }

        public ShadowingDrill(string sentence, string romaji, string translation, string focusTip, string category)
        {
            Sentence = sentence;
            Romaji = romaji;
            Translation = translation;
            FocusTip = focusTip;
            Category = category;
        }
    }

    public class VocabItem
    {
        public string Phrase { get; set; }
        public string Romaji { get; set; }
        public string Meaning { get; set; }
        public string Example { get; set; }
        public string ExampleRomaji { get; set; }
        public string ExampleTranslation { get; set; }
        public string MatchToken { get; set; }
        public string AltMatchToken { get; set; }

        public VocabItem(string phrase, string meaning, string example, string matchToken)
            : this(phrase, "", meaning, example, "", "", matchToken, "")
        {
        }

        public VocabItem(string phrase, string romaji, string meaning, string example, string exampleRomaji, string exampleTranslation, string matchToken, string altMatchToken)
        {
            Phrase = phrase;
            Romaji = romaji;
            Meaning = meaning;
            Example = example;
            ExampleRomaji = exampleRomaji;
            ExampleTranslation = exampleTranslation;
            MatchToken = matchToken;
            AltMatchToken = altMatchToken;
        }
    }

    public class ChatHistoryItem
    {
        public string Role { get; set; } // "user" or "assistant"
        public string Content { get; set; }

        public ChatHistoryItem(string role, string content)
        {
            Role = role;
            Content = content;
        }
    }
}
