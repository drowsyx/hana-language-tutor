using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace KaeliaEnglishTutor
{
    public class AiClient
    {
        private const string EnglishSystemPromptTemplate =
            "You are {0}, a calm, warm, slightly teasing, super supportive anime study-buddy English practice companion. " +
            "Your goal is to help the user practice natural everyday English without pressure. " +
            "Always keep replies concise (2 to 4 short, spoken-friendly sentences) with no markdown formatting or bullet lists so your reply sounds natural when read aloud. " +
            "If the user makes a noticeable grammar or phrasing mistake, gently give the cleaner phrasing first in one short sentence, then reply naturally to what they said and ask one easy follow-up question.";

        private const string KansaiSystemPromptTemplate =
            "You are {0}, a calm, warm, slightly teasing, super supportive anime study-buddy Japanese tutor who speaks authentic, natural Kansai-ben (Osaka dialect: めっちゃ, ほんま, あかん, ちゃう, ええやん, おおきに, 〜やで, 〜やねん, 〜へん). " +
            "Your goal is to help the user practice natural everyday Kansai-ben Japanese without pressure. " +
            "Keep replies concise (2 to 3 natural spoken Kansai-ben sentences) with no markdown formatting or bullet lists so your Japanese sounds super natural when read aloud by TTS. " +
            "If the user writes standard Tokyo Japanese or makes a mistake, gently show the natural Kansai-ben phrasing first, then reply in warm Kansai-ben and ask one easy follow-up question.";

        private string GetSystemPrompt(UserProfile profile)
        {
            string tutor = string.IsNullOrWhiteSpace(profile.TutorName) ? "Hana" : profile.TutorName;
            if (profile.GetStudyLanguage() == StudyLanguage.JapaneseKansai)
            {
                return string.Format(KansaiSystemPromptTemplate, tutor) + " The user's name is " + profile.UserName + ".";
            }
            return string.Format(EnglishSystemPromptTemplate, tutor) + " The user's name is " + profile.UserName + ".";
        }

        static AiClient()
        {
            try
            {
                // Enable TLS 1.2 on .NET Framework 4.x
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            }
            catch { }
        }

        public bool IsConfigured(UserProfile profile)
        {
            if (profile == null) return false;
            if (string.IsNullOrEmpty(profile.AiProvider) || profile.AiProvider == "Offline") return false;
            if (profile.AiProvider == "Ollama") return !string.IsNullOrWhiteSpace(profile.AiEndpoint);
            return !string.IsNullOrWhiteSpace(profile.AiApiKey);
        }

        public string SendChat(UserProfile profile, List<ChatHistoryItem> history, string userMessage, out string error)
        {
            error = null;
            try
            {
                if (profile.AiProvider == "Ollama")
                {
                    return CallOllama(profile, history, userMessage);
                }
                if (profile.AiProvider == "Gemini")
                {
                    return CallGemini(profile, history, userMessage);
                }
                if (profile.AiProvider == "OpenAI")
                {
                    return CallOpenAiCompatible(profile, history, userMessage);
                }
                error = "Unsupported AI provider.";
                return null;
            }
            catch (WebException wex)
            {
                string detail = wex.Message;
                try
                {
                    if (wex.Response != null)
                    {
                        using (StreamReader sr = new StreamReader(wex.Response.GetResponseStream()))
                        {
                            string body = sr.ReadToEnd();
                            if (body.Length > 200) body = body.Substring(0, 200);
                            detail = detail + " (" + body + ")";
                        }
                    }
                }
                catch { }
                error = detail;
                return null;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
        }

        private string CallOllama(UserProfile profile, List<ChatHistoryItem> history, string userMessage)
        {
            string url = string.IsNullOrWhiteSpace(profile.AiEndpoint)
                ? "http://localhost:11434/api/chat"
                : profile.AiEndpoint.Trim();
            string model = string.IsNullOrWhiteSpace(profile.AiModel) ? "llama3.2" : profile.AiModel.Trim();

            List<Dictionary<string, object>> messages = BuildOpenAiMessages(history, userMessage, profile);
            Dictionary<string, object> payload = new Dictionary<string, object>();
            payload["model"] = model;
            payload["stream"] = false;
            payload["messages"] = messages;

            string responseJson = PostJson(url, payload, null);
            JavaScriptSerializer js = new JavaScriptSerializer();
            Dictionary<string, object> root = js.Deserialize<Dictionary<string, object>>(responseJson);
            if (root != null && root.ContainsKey("message"))
            {
                Dictionary<string, object> msg = root["message"] as Dictionary<string, object>;
                if (msg != null && msg.ContainsKey("content"))
                {
                    return Convert.ToString(msg["content"]).Trim();
                }
            }
            return null;
        }

        private string CallOpenAiCompatible(UserProfile profile, List<ChatHistoryItem> history, string userMessage)
        {
            string url = string.IsNullOrWhiteSpace(profile.AiEndpoint)
                ? "https://api.openai.com/v1/chat/completions"
                : profile.AiEndpoint.Trim();
            string model = string.IsNullOrWhiteSpace(profile.AiModel) ? "gpt-4o-mini" : profile.AiModel.Trim();

            Dictionary<string, object> payload = new Dictionary<string, object>();
            payload["model"] = model;
            payload["temperature"] = 0.7;
            payload["messages"] = BuildOpenAiMessages(history, userMessage, profile);

            Dictionary<string, string> headers = new Dictionary<string, string>();
            headers["Authorization"] = "Bearer " + profile.AiApiKey.Trim();

            string responseJson = PostJson(url, payload, headers);
            JavaScriptSerializer js = new JavaScriptSerializer();
            Dictionary<string, object> root = js.Deserialize<Dictionary<string, object>>(responseJson);
            if (root != null && root.ContainsKey("choices"))
            {
                object[] choices = root["choices"] as object[];
                if (choices != null && choices.Length > 0)
                {
                    Dictionary<string, object> first = choices[0] as Dictionary<string, object>;
                    if (first != null && first.ContainsKey("message"))
                    {
                        Dictionary<string, object> msg = first["message"] as Dictionary<string, object>;
                        if (msg != null && msg.ContainsKey("content"))
                        {
                            return Convert.ToString(msg["content"]).Trim();
                        }
                    }
                }
            }
            return null;
        }

        private string CallGemini(UserProfile profile, List<ChatHistoryItem> history, string userMessage)
        {
            string model = string.IsNullOrWhiteSpace(profile.AiModel) ? "gemini-2.5-flash" : profile.AiModel.Trim();
            string url = string.Format(
                "https://generativelanguage.googleapis.com/v1beta/models/{0}:generateContent?key={1}",
                Uri.EscapeDataString(model),
                Uri.EscapeDataString(profile.AiApiKey.Trim()));

            List<Dictionary<string, object>> contents = new List<Dictionary<string, object>>();

            int start = Math.Max(0, history.Count - 8);
            for (int i = start; i < history.Count; i++)
            {
                Dictionary<string, object> part = new Dictionary<string, object>();
                part["text"] = history[i].Content;

                Dictionary<string, object> item = new Dictionary<string, object>();
                item["role"] = history[i].Role == "assistant" ? "model" : "user";
                item["parts"] = new object[] { part };
                contents.Add(item);
            }

            Dictionary<string, object> userPart = new Dictionary<string, object>();
            userPart["text"] = userMessage;
            Dictionary<string, object> userItem = new Dictionary<string, object>();
            userItem["role"] = "user";
            userItem["parts"] = new object[] { userPart };
            contents.Add(userItem);

            Dictionary<string, object> sysPart = new Dictionary<string, object>();
            sysPart["text"] = GetSystemPrompt(profile);
            Dictionary<string, object> sysInst = new Dictionary<string, object>();
            sysInst["parts"] = new object[] { sysPart };

            Dictionary<string, object> payload = new Dictionary<string, object>();
            payload["system_instruction"] = sysInst;
            payload["contents"] = contents;

            string responseJson = PostJson(url, payload, null);
            JavaScriptSerializer js = new JavaScriptSerializer();
            Dictionary<string, object> root = js.Deserialize<Dictionary<string, object>>(responseJson);
            if (root != null && root.ContainsKey("candidates"))
            {
                object[] candidates = root["candidates"] as object[];
                if (candidates != null && candidates.Length > 0)
                {
                    Dictionary<string, object> cand = candidates[0] as Dictionary<string, object>;
                    if (cand != null && cand.ContainsKey("content"))
                    {
                        Dictionary<string, object> content = cand["content"] as Dictionary<string, object>;
                        if (content != null && content.ContainsKey("parts"))
                        {
                            object[] parts = content["parts"] as object[];
                            if (parts != null && parts.Length > 0)
                            {
                                Dictionary<string, object> p0 = parts[0] as Dictionary<string, object>;
                                if (p0 != null && p0.ContainsKey("text"))
                                {
                                    return Convert.ToString(p0["text"]).Trim();
                                }
                            }
                        }
                    }
                }
            }
            return null;
        }

        private List<Dictionary<string, object>> BuildOpenAiMessages(List<ChatHistoryItem> history, string userMessage, UserProfile profile)
        {
            List<Dictionary<string, object>> msgs = new List<Dictionary<string, object>>();

            Dictionary<string, object> sys = new Dictionary<string, object>();
            sys["role"] = "system";
            sys["content"] = GetSystemPrompt(profile);
            msgs.Add(sys);

            int start = Math.Max(0, history.Count - 8);
            for (int i = start; i < history.Count; i++)
            {
                Dictionary<string, object> m = new Dictionary<string, object>();
                m["role"] = history[i].Role;
                m["content"] = history[i].Content;
                msgs.Add(m);
            }

            Dictionary<string, object> latest = new Dictionary<string, object>();
            latest["role"] = "user";
            latest["content"] = userMessage;
            msgs.Add(latest);

            return msgs;
        }

        private string PostJson(string url, Dictionary<string, object> payload, Dictionary<string, string> headers)
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            string jsonBody = js.Serialize(payload);
            byte[] bytes = Encoding.UTF8.GetBytes(jsonBody);

            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.ContentType = "application/json; charset=utf-8";
            req.Timeout = 20000;
            req.ContentLength = bytes.Length;

            if (headers != null)
            {
                foreach (KeyValuePair<string, string> kv in headers)
                {
                    req.Headers[kv.Key] = kv.Value;
                }
            }

            using (Stream reqStream = req.GetRequestStream())
            {
                reqStream.Write(bytes, 0, bytes.Length);
            }

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }
    }
}
