using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Media;
using System.Windows.Threading;

namespace KaeliaEnglishTutor
{
    public class SpeechService : IDisposable
    {
        private readonly object _ttsLock = new object();
        private volatile bool _cancelRequested = false;
        private volatile bool _isSpeaking = false;
        private int _playbackGeneration = 0;
        private Process _activeEdgeProcess;

        private readonly WaveRecorder _recorder = new WaveRecorder();
        private StudyLanguage _recordingLang = StudyLanguage.English;
        private string _recordingHintPrompt = "";
        private volatile bool _isTranscribing = false;

        public event Action<bool> SpeakingStateChanged;
        public event Action<string> StatusChanged;
        public event Action<string> MicTextRecognized;
        public event Action<bool> ListeningStateChanged;
        public event Action<bool> TranscribingStateChanged;
        public event Action<float> MicLevelChanged;
        public event Action<string> MicError;

        public bool IsSpeaking { get { return _isSpeaking; } }
        public bool IsListening { get { return _recorder.IsRecording; } }
        public bool IsTranscribing { get { return _isTranscribing; } }

        public SpeechService()
        {
            _recorder.LevelChanged += delegate(float lvl)
            {
                Action<float> handler = MicLevelChanged;
                if (handler != null) handler(lvl);
            };
        }

        public static List<VoiceOption> GetVoiceOptions(StudyLanguage lang)
        {
            List<VoiceOption> list = new List<VoiceOption>();
            if (lang == StudyLanguage.JapaneseKansai)
            {
                list.Add(new VoiceOption("ja-JP-NanamiNeural", "Nanami - Native Japanese (Default)", "Warm native Japanese female neural voice for Kansai-ben", false));
                list.Add(new VoiceOption("en-US-AvaMultilingualNeural", "Ava Multilingual (JP + EN)", "Warm female neural voice that speaks both Japanese and English", false));
                list.Add(new VoiceOption("en-US-EmmaMultilingualNeural", "Emma Multilingual (JP + EN)", "Clear female neural voice for mixed Japanese & English", false));
                return list;
            }

            list.Add(new VoiceOption("en-US-AvaNeural", "Ava - Warm & Calm (Default)", "Natural chill female voice, great with -4Hz pitch", false));
            list.Add(new VoiceOption("en-SG-LunaNeural", "Luna - Gentle SEA English", "Relaxed Southeast Asian English accent", false));
            list.Add(new VoiceOption("en-US-EmmaMultilingualNeural", "Emma - Clear & Friendly", "Crisp, clear pronunciation for learners", false));
            list.Add(new VoiceOption("en-GB-SoniaNeural", "Sonia - Calm British", "Smooth British English tutor voice", false));
            list.Add(new VoiceOption("en-AU-NatashaNeural", "Natasha - Relaxed Australian", "Easygoing Australian English voice", false));
            list.Add(new VoiceOption("SAPI_OFFLINE", "Windows Offline (SAPI Zira)", "Works 100% offline with zero internet", true));
            return list;
        }

        public static List<VoiceOption> GetVoiceOptions()
        {
            return GetVoiceOptions(StudyLanguage.English);
        }

        public bool IsWhisperAvailable()
        {
            return !string.IsNullOrEmpty(FindWhisperBinary()) && !string.IsNullOrEmpty(FindWhisperModel());
        }

        private string FindWhisperBinary()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates = new string[]
            {
                Path.Combine(baseDir, "whisper", "Release", "whisper-cli.exe"),
                Path.Combine(baseDir, "whisper", "whisper-cli.exe"),
                Path.Combine(baseDir, "whisper-cli.exe")
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i])) return candidates[i];
            }
            return null;
        }

        private string FindWhisperModel()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string whisperDir = Path.Combine(baseDir, "whisper");
            string preferred = Path.Combine(whisperDir, "ggml-small-q5_1.bin");
            if (File.Exists(preferred)) return preferred;

            if (Directory.Exists(whisperDir))
            {
                string[] bins = Directory.GetFiles(whisperDir, "ggml-*.bin");
                if (bins.Length > 0) return bins[0];
            }
            return null;
        }

        public void StopSpeaking()
        {
            lock (_ttsLock)
            {
                _cancelRequested = true;
                _playbackGeneration++;

                try
                {
                    if (_activeEdgeProcess != null && !_activeEdgeProcess.HasExited)
                    {
                        _activeEdgeProcess.Kill();
                    }
                }
                catch { }
            }
        }

        public void SpeakAsync(string text, string voiceId, int pitchHz, int ratePercent)
        {
            if (string.IsNullOrWhiteSpace(text)) return;

            StopSpeaking();

            int myGen;
            lock (_ttsLock)
            {
                _cancelRequested = false;
                myGen = ++_playbackGeneration;
            }

            string cleanText = CleanForSpeech(text);
            Thread worker = new Thread(delegate()
            {
                RunSpeechWorker(cleanText, voiceId, pitchHz, ratePercent, myGen);
            });
            // Dedicated STA thread with a real WPF Dispatcher for Media Foundation playback
            worker.SetApartmentState(ApartmentState.STA);
            worker.IsBackground = true;
            worker.Start();
        }

        private string CleanForSpeech(string text)
        {
            string s = text.Replace("\r\n", " ").Replace("\n", " ");
            s = s.Replace("*", "").Replace("`", "").Replace("#", "");
            while (s.Contains("  "))
            {
                s = s.Replace("  ", " ");
            }
            return s.Trim();
        }

        private bool ContainsJapanese(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] >= 0x3000) return true;
            }
            return false;
        }

        private void RunSpeechWorker(string text, string voiceId, int pitchHz, int ratePercent, int gen)
        {
            bool isJapaneseText = ContainsJapanese(text) || (voiceId != null && voiceId.StartsWith("ja-", StringComparison.OrdinalIgnoreCase));
            bool useOfflineOnly = string.Equals(voiceId, "SAPI_OFFLINE", StringComparison.OrdinalIgnoreCase) && !isJapaneseText;

            if (!useOfflineOnly)
            {
                string targetVoice = string.Equals(voiceId, "SAPI_OFFLINE", StringComparison.OrdinalIgnoreCase)
                    ? "ja-JP-NanamiNeural"
                    : voiceId;

                RaiseStatus(isJapaneseText ? "Generating Japanese voice..." : "Generating natural voice...");

                string errDetail = "";
                string mp3Path = GenerateEdgeTtsMp3(text, targetVoice, pitchHz, ratePercent, gen, out errDetail);

                // Automatic 1x retry on transient network/socket hiccups
                if (string.IsNullOrEmpty(mp3Path) && gen == _playbackGeneration && !_cancelRequested)
                {
                    Thread.Sleep(300);
                    mp3Path = GenerateEdgeTtsMp3(text, targetVoice, pitchHz, ratePercent, gen, out errDetail);
                }

                if (!string.IsNullOrEmpty(mp3Path) && File.Exists(mp3Path))
                {
                    bool played = false;
                    if (gen == _playbackGeneration && !_cancelRequested)
                    {
                        played = PlayMp3WithMediaPlayer(mp3Path, gen);
                    }
                    TryDeleteFile(mp3Path);
                    if (played || gen != _playbackGeneration || _cancelRequested)
                    {
                        return;
                    }
                }

                if (gen != _playbackGeneration || _cancelRequested)
                {
                    return;
                }

                LogDiagnostic("edge_tts failed for voice=" + targetVoice + ": " + errDetail);

                if (isJapaneseText)
                {
                    // English Windows SAPI Zira cannot pronounce Japanese (plays silent 0s), so show clear status!
                    RaiseStatus("Japanese voice needs internet (" + (string.IsNullOrWhiteSpace(errDetail) ? "TTS connection failed" : ShortError(errDetail)) + ")");
                    return;
                }

                RaiseStatus("Neural voice offline - using Windows voice");
            }

            if (gen == _playbackGeneration && !_cancelRequested)
            {
                SpeakWithComSapiBlocking(text, ratePercent, gen);
            }
        }

        private string GenerateEdgeTtsMp3(string text, string voiceId, int pitchHz, int ratePercent, int gen, out string errDetail)
        {
            errDetail = "";
            string tempDir = Path.GetTempPath();
            string stamp = Guid.NewGuid().ToString("N");
            string txtPath = Path.Combine(tempDir, "hana_txt_" + stamp + ".txt");
            string mp3Path = Path.Combine(tempDir, "hana_tts_" + stamp + ".mp3");

            try
            {
                File.WriteAllText(txtPath, text, new UTF8Encoding(false));

                string rateArg = (ratePercent >= 0 ? "+" : "") + ratePercent.ToString() + "%";
                string pitchArg = (pitchHz >= 0 ? "+" : "") + pitchHz.ToString() + "Hz";

                string args = string.Format(
                    "-m edge_tts -v {0} --rate={1} --pitch={2} -f \"{3}\" --write-media \"{4}\" --no-progress",
                    voiceId, rateArg, pitchArg, txtPath, mp3Path);

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = FindPythonExecutable();
                psi.Arguments = args;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardError = true;
                psi.RedirectStandardOutput = true;
                psi.EnvironmentVariables["PYTHONUTF8"] = "1";
                psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";

                StringBuilder errBuf = new StringBuilder();
                using (Process proc = new Process())
                {
                    proc.StartInfo = psi;
                    proc.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { /* drain stdout */ };
                    proc.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                    {
                        if (!string.IsNullOrEmpty(e.Data))
                        {
                            errBuf.AppendLine(e.Data);
                        }
                    };

                    lock (_ttsLock)
                    {
                        if (gen != _playbackGeneration || _cancelRequested) return null;
                        _activeEdgeProcess = proc;
                    }

                    proc.Start();
                    proc.BeginOutputReadLine();
                    proc.BeginErrorReadLine();

                    bool finished = proc.WaitForExit(15000);
                    if (!finished)
                    {
                        try { proc.Kill(); } catch { }
                        errDetail = "Timed out after 15s";
                        return null;
                    }
                    // Ensure async output handlers flush
                    proc.WaitForExit();

                    lock (_ttsLock)
                    {
                        if (_activeEdgeProcess == proc) _activeEdgeProcess = null;
                    }

                    if (proc.ExitCode == 0 && File.Exists(mp3Path))
                    {
                        FileInfo fi = new FileInfo(mp3Path);
                        if (fi.Length > 256)
                        {
                            return mp3Path;
                        }
                    }
                    errDetail = errBuf.ToString().Trim();
                    if (string.IsNullOrEmpty(errDetail)) errDetail = "Exit code " + proc.ExitCode;
                }
            }
            catch (Exception ex)
            {
                errDetail = ex.Message;
            }
            finally
            {
                TryDeleteFile(txtPath);
            }

            TryDeleteFile(mp3Path);
            return null;
        }

        private string FindPythonExecutable()
        {
            string[] candidates = new string[]
            {
                @"C:\Python315\python.exe",
                @"C:\Python314\python.exe",
                @"C:\Python313\python.exe",
                @"C:\Python312\python.exe",
                @"C:\Python311\python.exe",
                "python"
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                if (candidates[i] == "python" || File.Exists(candidates[i]))
                {
                    return candidates[i];
                }
            }
            return "python";
        }

        private bool PlayMp3WithMediaPlayer(string mp3Path, int gen)
        {
            bool succeeded = false;
            MediaPlayer mp = null;
            DispatcherTimer pollTimer = null;

            try
            {
                DispatcherFrame frame = new DispatcherFrame();
                bool ended = false;
                bool failed = false;
                bool opened = false;
                DateTime startedAt = DateTime.Now;
                double maxWaitSeconds = 35.0;

                mp = new MediaPlayer();
                mp.Volume = 1.0;

                mp.MediaOpened += delegate(object s, EventArgs e)
                {
                    opened = true;
                    try
                    {
                        if (mp.NaturalDuration.HasTimeSpan)
                        {
                            maxWaitSeconds = Math.Max(4.0, mp.NaturalDuration.TimeSpan.TotalSeconds + 4.0);
                        }
                    }
                    catch { }
                };

                mp.MediaEnded += delegate(object s, EventArgs e)
                {
                    ended = true;
                    succeeded = true;
                    frame.Continue = false;
                };

                mp.MediaFailed += delegate(object s, ExceptionEventArgs e)
                {
                    failed = true;
                    if (e != null && e.ErrorException != null)
                    {
                        LogDiagnostic("MediaPlayer failed: " + e.ErrorException.Message);
                    }
                    frame.Continue = false;
                };

                pollTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(50), DispatcherPriority.Normal, delegate(object s, EventArgs e)
                {
                    if (_cancelRequested || gen != _playbackGeneration)
                    {
                        succeeded = true; // Intentional cancel, do not fallback
                        frame.Continue = false;
                        return;
                    }

                    double elapsed = (DateTime.Now - startedAt).TotalSeconds;
                    if (!opened && elapsed > 6.0)
                    {
                        failed = true;
                        LogDiagnostic("MediaPlayer open timed out for " + mp3Path);
                        frame.Continue = false;
                        return;
                    }
                    if (elapsed > maxWaitSeconds)
                    {
                        ended = true;
                        succeeded = true;
                        frame.Continue = false;
                    }
                }, Dispatcher.CurrentDispatcher);

                SetSpeaking(true);
                RaiseStatus("Speaking...");

                mp.Open(new Uri(mp3Path));
                mp.Play();
                pollTimer.Start();

                // Pump real Windows Media Foundation messages on this STA thread!
                Dispatcher.PushFrame(frame);

                if (ended && !failed)
                {
                    succeeded = true;
                }
            }
            catch (Exception ex)
            {
                LogDiagnostic("PlayMp3WithMediaPlayer exception: " + ex.Message);
                succeeded = false;
            }
            finally
            {
                if (pollTimer != null)
                {
                    try { pollTimer.Stop(); } catch { }
                }
                if (mp != null)
                {
                    try { mp.Stop(); mp.Close(); } catch { }
                }
                if (gen == _playbackGeneration)
                {
                    SetSpeaking(false);
                    RaiseStatus("Ready to practice");
                }
            }

            return succeeded;
        }

        private void SpeakWithComSapiBlocking(string text, int ratePercent, int gen)
        {
            object spVoice = null;
            try
            {
                Type spType = Type.GetTypeFromProgID("SAPI.SpVoice");
                if (spType == null)
                {
                    RaiseStatus("Windows SAPI voice unavailable");
                    return;
                }

                spVoice = Activator.CreateInstance(spType);

                try
                {
                    object voices = spType.InvokeMember("GetVoices", BindingFlags.InvokeMethod, null, spVoice, null);
                    int count = Convert.ToInt32(voices.GetType().InvokeMember("Count", BindingFlags.GetProperty, null, voices, null));
                    for (int i = 0; i < count; i++)
                    {
                        object token = voices.GetType().InvokeMember("Item", BindingFlags.InvokeMethod, null, voices, new object[] { i });
                        string desc = Convert.ToString(token.GetType().InvokeMember("GetDescription", BindingFlags.InvokeMethod, null, token, null));
                        if (desc.IndexOf("Zira", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            spType.InvokeMember("Voice", BindingFlags.SetProperty, null, spVoice, new object[] { token });
                            break;
                        }
                    }
                }
                catch { }

                int sapiRate = Math.Max(-5, Math.Min(4, ratePercent / 8));
                spType.InvokeMember("Rate", BindingFlags.SetProperty, null, spVoice, new object[] { sapiRate });
                spType.InvokeMember("Volume", BindingFlags.SetProperty, null, spVoice, new object[] { 100 });

                SetSpeaking(true);
                RaiseStatus("Speaking (offline voice)...");

                spType.InvokeMember("Speak", BindingFlags.InvokeMethod, null, spVoice, new object[] { text, 1 });

                while (gen == _playbackGeneration && !_cancelRequested)
                {
                    object status = spType.InvokeMember("Status", BindingFlags.GetProperty, null, spVoice, null);
                    int runningState = Convert.ToInt32(status.GetType().InvokeMember("RunningState", BindingFlags.GetProperty, null, status, null));
                    if (runningState == 1)
                    {
                        break;
                    }
                    Thread.Sleep(50);
                }

                if (_cancelRequested || gen != _playbackGeneration)
                {
                    spType.InvokeMember("Speak", BindingFlags.InvokeMethod, null, spVoice, new object[] { "", 2 });
                }
            }
            catch
            {
                RaiseStatus("Audio output unavailable");
            }
            finally
            {
                if (spVoice != null)
                {
                    try { Marshal.ReleaseComObject(spVoice); } catch { }
                }
                if (gen == _playbackGeneration)
                {
                    SetSpeaking(false);
                    RaiseStatus("Ready to practice");
                }
            }
        }

        public bool ToggleMicrophone(StudyLanguage lang, string hintPrompt)
        {
            if (_isTranscribing) return false;

            if (_recorder.IsRecording)
            {
                StopAndTranscribe();
                return false;
            }
            else
            {
                return StartRecording(lang, hintPrompt);
            }
        }

        private bool StartRecording(StudyLanguage lang, string hintPrompt)
        {
            if (!IsWhisperAvailable())
            {
                RaiseMicError("Whisper model not found in the 'whisper' folder next to the exe. Please keep the 'whisper' folder together with the app!");
                return false;
            }

            StopSpeaking();
            _recordingLang = lang;
            _recordingHintPrompt = hintPrompt ?? "";

            string err;
            if (!_recorder.Start(out err))
            {
                RaiseMicError(err);
                RaiseStatus("Mic unavailable");
                return false;
            }

            RaiseListening(true);
            RaiseStatus(lang == StudyLanguage.JapaneseKansai
                ? "Recording Kansai Japanese... speak naturally, then click Stop!"
                : "Recording casual English... speak naturally, then click Stop!");
            return true;
        }

        private void StopAndTranscribe()
        {
            string tempDir = Path.GetTempPath();
            string stamp = Guid.NewGuid().ToString("N");
            string wavPath = Path.Combine(tempDir, "hana_rec_" + stamp + ".wav");
            string outPrefix = Path.Combine(tempDir, "hana_out_" + stamp);

            string err;
            bool saved = _recorder.StopAndSave(wavPath, out err);
            RaiseListening(false);

            if (!saved)
            {
                RaiseStatus(err ?? "Recording too short");
                TryDeleteFile(wavPath);
                return;
            }

            _isTranscribing = true;
            RaiseTranscribing(true);
            RaiseStatus(_recordingLang == StudyLanguage.JapaneseKansai
                ? "Transcribing Kansai-ben with Whisper..."
                : "Transcribing English with Whisper...");

            StudyLanguage lang = _recordingLang;
            string hint = _recordingHintPrompt;

            Thread worker = new Thread(delegate()
            {
                try
                {
                    string transcript = RunWhisperOnWav(wavPath, outPrefix, lang, hint);
                    if (!string.IsNullOrWhiteSpace(transcript))
                    {
                        Action<string> handler = MicTextRecognized;
                        if (handler != null) handler(transcript);
                    }
                    else
                    {
                        RaiseStatus("Didn't catch clear speech — try speaking a little closer to your mic!");
                    }
                }
                catch (Exception ex)
                {
                    RaiseMicError("Transcription error: " + ex.Message);
                    RaiseStatus("Ready to practice");
                }
                finally
                {
                    TryDeleteFile(wavPath);
                    TryDeleteFile(outPrefix + ".txt");
                    _isTranscribing = false;
                    RaiseTranscribing(false);
                }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        public string TranscribeWavFile(string wavPath, StudyLanguage lang, string extraHint)
        {
            string outPrefix = Path.Combine(Path.GetTempPath(), "hana_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                return RunWhisperOnWav(wavPath, outPrefix, lang, extraHint ?? "");
            }
            finally
            {
                TryDeleteFile(outPrefix + ".txt");
            }
        }

        private string RunWhisperOnWav(string wavPath, string outPrefix, StudyLanguage lang, string extraHint)
        {
            string exePath = FindWhisperBinary();
            string modelPath = FindWhisperModel();
            if (string.IsNullOrEmpty(exePath) || string.IsNullOrEmpty(modelPath))
            {
                throw new InvalidOperationException("Whisper binary or model missing.");
            }

            string langCode = (lang == StudyLanguage.JapaneseKansai) ? "ja" : "en";
            string basePrompt = (lang == StudyLanguage.JapaneseKansai)
                ? "関西弁、大阪弁の自然な会話。めっちゃええやん、ほんまにおおきに、あかんで、ちゃうちゃう、しんどい、おもろい、なんぼ、知らんけど、なんでやねん、〜やで、〜やねん、〜へん。"
                : "Natural casual everyday English conversation with contractions like gonna, wanna, kinda, I'm, don't, yeah, cool.";

            if (!string.IsNullOrWhiteSpace(extraHint))
            {
                basePrompt = basePrompt + " " + extraHint.Replace("\"", "'").Replace("\r", " ").Replace("\n", " ");
            }

            int threads = Math.Max(4, Math.Min(8, Environment.ProcessorCount - 2));

            string args = string.Format(
                "-m \"{0}\" -f \"{1}\" -l {2} -t {3} -bo 2 -bs 2 -nt -np -otxt -of \"{4}\" --prompt \"{5}\"",
                modelPath, wavPath, langCode, threads, outPrefix, basePrompt);

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = exePath;
            psi.Arguments = args;
            psi.WorkingDirectory = Path.GetDirectoryName(exePath);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            using (Process proc = new Process())
            {
                proc.StartInfo = psi;
                proc.Start();
                string stderr = proc.StandardError.ReadToEnd();
                bool done = proc.WaitForExit(30000);
                if (!done)
                {
                    try { proc.Kill(); } catch { }
                    throw new TimeoutException("Whisper transcription timed out.");
                }

                string txtPath = outPrefix + ".txt";
                if (File.Exists(txtPath))
                {
                    string raw = File.ReadAllText(txtPath, Encoding.UTF8);
                    return CleanWhisperOutput(raw);
                }

                if (proc.ExitCode != 0 && !string.IsNullOrWhiteSpace(stderr))
                {
                    throw new Exception(stderr.Trim());
                }
            }
            return "";
        }

        private string CleanWhisperOutput(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";

            string s = Regex.Replace(raw, @"\[[^\]]*\]", " ");
            s = Regex.Replace(s, @"\((?:music|applause|laughter|silence|sigh|cough|blank_audio|音楽|拍手|笑)\)", " ", RegexOptions.IgnoreCase);
            s = s.Replace("\r", " ").Replace("\n", " ");
            while (s.Contains("  "))
            {
                s = s.Replace("  ", " ");
            }
            return s.Trim();
        }

        public void StopListening()
        {
            if (_recorder.IsRecording)
            {
                string dummyErr;
                string tmp = Path.Combine(Path.GetTempPath(), "hana_discard_" + Guid.NewGuid().ToString("N") + ".wav");
                _recorder.StopAndSave(tmp, out dummyErr);
                TryDeleteFile(tmp);
                RaiseListening(false);
                RaiseStatus("Ready to practice");
            }
        }

        private string ShortError(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "error";
            string oneLine = s.Replace("\r", " ").Replace("\n", " ").Trim();
            return oneLine.Length > 48 ? oneLine.Substring(0, 48) + "..." : oneLine;
        }

        private void LogDiagnostic(string msg)
        {
            try
            {
                string dir = Path.GetDirectoryName(UserProfile.GetProfilePath());
                string logPath = Path.Combine(dir, "tts_debug.log");
                File.AppendAllText(logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + msg + Environment.NewLine);
            }
            catch { }
        }

        private void SetSpeaking(bool speaking)
        {
            _isSpeaking = speaking;
            Action<bool> handler = SpeakingStateChanged;
            if (handler != null) handler(speaking);
        }

        private void RaiseStatus(string msg)
        {
            Action<string> handler = StatusChanged;
            if (handler != null) handler(msg);
        }

        private void RaiseListening(bool listening)
        {
            Action<bool> handler = ListeningStateChanged;
            if (handler != null) handler(listening);
        }

        private void RaiseTranscribing(bool transcribing)
        {
            Action<bool> handler = TranscribingStateChanged;
            if (handler != null) handler(transcribing);
        }

        private void RaiseMicError(string msg)
        {
            Action<string> handler = MicError;
            if (handler != null) handler(msg);
        }

        private void TryDeleteFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch { }
        }

        public void Dispose()
        {
            StopSpeaking();
            _recorder.Dispose();
        }
    }
}
