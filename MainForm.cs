using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace KaeliaEnglishTutor
{
    public class MainForm : Form
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private readonly UserProfile _profile;
        private readonly SpeechService _speech;
        private readonly GrammarCoach _enCoach;
        private readonly KansaiCoach _jpCoach;
        private readonly AiClient _ai;
        private readonly List<ChatHistoryItem> _history = new List<ChatHistoryItem>();

        private StudyLanguage _lang = StudyLanguage.English;
        private PracticeMode _mode = PracticeMode.Shadowing;
        private NavTab _activeTab = NavTab.Home;

        private int _scenarioIndex = 0;
        private int _scenarioTurnIndex = 0;
        private int _drillIndex = 0;
        private int _vocabIndex = 0;
        private string _lastSpokenText = "";
        private string _currentHint = "";
        private string _currentExample = "";
        private bool _isBusy = false;

        // Top-level layout
        private DialNavRail _navRail;
        private Panel _contentHost;
        private DialTopPill _pillLang;
        private DialTopPill _pillMode;
        private DialTopPill _pillVoice;
        private Label _lblTopStatus;

        // Home View (Exact Dial House 2-column speaking practice layout)
        private Panel _viewHome;
        private DialHeroCard _heroCard;
        private TextBox _txtInput;
        private DialRoundButton _btnSend;
        private DialActionPill _btnRephrase;
        private DialActionPill _btnSlower;
        private DialActionPill _btnExamples;
        private DialActionPill _btnTip;
        private DialTutorCard _tutorCard;
        private DialPronunciationCard _pronCard;

        // Lessons, Progress, Library Views
        private Panel _viewLessons;
        private FlowLayoutPanel _lessonsFlow;

        private Panel _viewProgress;
        private Label _lblProgScore;
        private Label _lblProgLevel;
        private Label _lblProgStreak;
        private Label _lblProgLines;
        private RichTextBox _transcriptBox;

        private Panel _viewLibrary;
        private FlowLayoutPanel _libraryFlow;

        public MainForm()
        {
            _profile = UserProfile.Load();
            _lang = _profile.GetStudyLanguage();
            _speech = new SpeechService();
            _enCoach = new GrammarCoach();
            _jpCoach = new KansaiCoach();
            _ai = new AiClient();

            WireSpeechEvents();
            InitializeLayout();
            ApplyProfileToUi();
            SwitchLanguage(_lang, false);
            StartMode(PracticeMode.Shadowing, true);
        }

        private void WireSpeechEvents()
        {
            _speech.SpeakingStateChanged += delegate(bool speaking)
            {
                RunOnUi(delegate()
                {
                    _heroCard.IsSpeaking = speaking;
                    _tutorCard.IsSpeaking = speaking;
                });
            };

            _speech.StatusChanged += delegate(string status)
            {
                RunOnUi(delegate()
                {
                    if (_lblTopStatus != null) _lblTopStatus.Text = status;
                });
            };

            _speech.ListeningStateChanged += delegate(bool listening)
            {
                RunOnUi(delegate()
                {
                    _heroCard.IsRecording = listening;
                    _tutorCard.IsRecording = listening;
                    if (!listening) _heroCard.MicLevel = 0f;
                });
            };

            _speech.TranscribingStateChanged += delegate(bool transcribing)
            {
                RunOnUi(delegate()
                {
                    _heroCard.IsTranscribing = transcribing;
                });
            };

            _speech.MicLevelChanged += delegate(float lvl)
            {
                RunOnUi(delegate()
                {
                    _heroCard.MicLevel = lvl;
                });
            };

            _speech.MicTextRecognized += delegate(string spoken)
            {
                RunOnUi(delegate()
                {
                    if (string.IsNullOrWhiteSpace(spoken)) return;
                    _txtInput.Text = spoken;
                    _txtInput.SelectionStart = _txtInput.Text.Length;
                    _txtInput.Focus();
                    _heroCard.FeedbackBanner = "Whisper heard: \"" + spoken + "\" — press Enter to check or send!";
                    _lblTopStatus.Text = "Transcribed — press Enter to send";
                });
            };

            _speech.MicError += delegate(string err)
            {
                RunOnUi(delegate()
                {
                    _heroCard.FeedbackBanner = err;
                    AppendTranscript("System", err, DialPalette.Coral);
                });
            };
        }

        private void InitializeLayout()
        {
            Text = _profile.TutorName + " — Dial House Language Speaking Practice";
            Size = new Size(1120, 720);
            MinimumSize = new Size(960, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = DialPalette.CanvasBg;
            ForeColor = DialPalette.Ink;
            Font = new Font("Segoe UI", 9.5f);

            // Left Vertical Navigation Rail
            _navRail = new DialNavRail();
            _navRail.Dock = DockStyle.Left;
            _navRail.TabSelected += delegate(NavTab tab) { SwitchNavTab(tab); };
            _navRail.SettingsClicked += delegate { OpenSettingsDialog(); };
            Controls.Add(_navRail);

            // Right Workspace Container
            Panel rightHost = new Panel();
            rightHost.Dock = DockStyle.Fill;
            rightHost.BackColor = DialPalette.CanvasBg;
            rightHost.Padding = new Padding(24, 16, 24, 20);
            Controls.Add(rightHost);
            rightHost.BringToFront();

            // Top Header Bar
            Panel topBar = new Panel();
            topBar.Dock = DockStyle.Top;
            topBar.Height = 52;
            topBar.BackColor = DialPalette.CanvasBg;
            rightHost.Controls.Add(topBar);

            _pillLang = new DialTopPill();
            _pillLang.Location = new Point(0, 6);
            _pillLang.Size = new Size(158, 36);
            _pillLang.Text = "English";
            _pillLang.Click += delegate { ShowLanguageMenu(); };
            topBar.Controls.Add(_pillLang);

            _pillMode = new DialTopPill();
            _pillMode.Location = new Point(168, 6);
            _pillMode.Size = new Size(216, 36);
            _pillMode.Text = "B1 · Intermediate";
            _pillMode.Click += delegate { ShowModeMenu(); };
            topBar.Controls.Add(_pillMode);

            _pillVoice = new DialTopPill();
            _pillVoice.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _pillVoice.Size = new Size(184, 36);
            _pillVoice.Location = new Point(topBar.Width - 184, 6);
            _pillVoice.ShowChevron = false;
            _pillVoice.AccentStyle = true;
            _pillVoice.Text = "Voice & AI Settings";
            _pillVoice.Click += delegate { OpenSettingsDialog(); };
            topBar.Controls.Add(_pillVoice);

            _lblTopStatus = new Label();
            _lblTopStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblTopStatus.AutoSize = false;
            _lblTopStatus.TextAlign = ContentAlignment.MiddleRight;
            _lblTopStatus.Size = new Size(240, 36);
            _lblTopStatus.Location = new Point(topBar.Width - 434, 6);
            _lblTopStatus.Font = new Font("Segoe UI", 8.5f);
            _lblTopStatus.ForeColor = DialPalette.TextMuted;
            _lblTopStatus.Text = "Ready to practice";
            topBar.Controls.Add(_lblTopStatus);

            // Multi-tab Content Host
            _contentHost = new Panel();
            _contentHost.Dock = DockStyle.Fill;
            _contentHost.BackColor = DialPalette.CanvasBg;
            _contentHost.Padding = new Padding(0, 8, 0, 0);
            rightHost.Controls.Add(_contentHost);
            _contentHost.BringToFront();

            BuildHomeView();
            BuildLessonsView();
            BuildProgressView();
            BuildLibraryView();

            SwitchNavTab(NavTab.Home);
        }

        private void BuildHomeView()
        {
            _viewHome = new Panel();
            _viewHome.Dock = DockStyle.Fill;
            _viewHome.BackColor = DialPalette.CanvasBg;
            _viewHome.Resize += delegate { LayoutHomeColumns(); };
            _contentHost.Controls.Add(_viewHome);

            // Hero Speaking Card (paints seamless full-capsule input bar directly onto blush gradient!)
            _heroCard = new DialHeroCard();
            _heroCard.RecordButtonClicked += delegate { TriggerMicToggle(); };
            _viewHome.Controls.Add(_heroCard);

            // Clean borderless TextBox + silky anti-aliased pill Send button hosted directly inside HeroCard's drawn capsule
            _txtInput = new TextBox();
            _txtInput.BorderStyle = BorderStyle.None;
            _txtInput.BackColor = Color.White;
            _txtInput.ForeColor = DialPalette.Ink;
            _txtInput.Font = new Font("Meiryo UI", 10f);
            _txtInput.HandleCreated += delegate
            {
                try { SendMessage(_txtInput.Handle, EM_SETCUEBANNER, (IntPtr)1, "Speak with the red button above, or type here and press Enter..."); } catch { }
            };
            _txtInput.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter && !e.Shift)
                {
                    e.SuppressKeyPress = true;
                    HandleUserSubmission();
                }
            };
            _heroCard.Controls.Add(_txtInput);

            _btnSend = new DialRoundButton();
            _btnSend.Text = "Send";
            _btnSend.Size = new Size(74, 34);
            _btnSend.FillColor = DialPalette.Coral;
            _btnSend.HoverColor = DialPalette.CoralHover;
            _btnSend.TextColor = Color.White;
            _btnSend.OuterBackColor = Color.White;
            _btnSend.Click += delegate { HandleUserSubmission(); };
            _heroCard.Controls.Add(_btnSend);

            // 4 Smooth Full-Capsule Action Pills
            _btnRephrase = new DialActionPill { Text = "Rephrase", IconKind = "rephrase" };
            _btnRephrase.Click += delegate { AdvancePrompt(); };
            _viewHome.Controls.Add(_btnRephrase);

            _btnSlower = new DialActionPill { Text = "Slower", IconKind = "slower" };
            _btnSlower.Click += delegate
            {
                if (!string.IsNullOrWhiteSpace(_lastSpokenText))
                {
                    int slowRate = Math.Max(-35, _profile.RatePercent - 22);
                    SpeakText(_lastSpokenText, slowRate);
                    _heroCard.FeedbackBanner = "Replaying slowly at 0.8x speed so you can hear every syllable clearly.";
                }
            };
            _viewHome.Controls.Add(_btnSlower);

            _btnExamples = new DialActionPill { Text = "Examples", IconKind = "examples" };
            _btnExamples.Click += delegate
            {
                if (!string.IsNullOrWhiteSpace(_currentExample))
                {
                    _heroCard.FeedbackBanner = _currentExample;
                }
                else
                {
                    SwitchNavTab(NavTab.Library);
                }
            };
            _viewHome.Controls.Add(_btnExamples);

            _btnTip = new DialActionPill { Text = "Tip", IconKind = "tip" };
            _btnTip.Click += delegate
            {
                _heroCard.FeedbackBanner = !string.IsNullOrWhiteSpace(_currentHint)
                    ? _currentHint
                    : "Tap the red button to speak naturally with Whisper AI, or type below and press Enter!";
            };
            _viewHome.Controls.Add(_btnTip);

            // Tall Edge-to-Edge Portrait Tutor Video-Call Card (click or drag-drop ANY anime/AI picture!)
            _tutorCard = new DialTutorCard();
            _tutorCard.ChangePictureClicked += delegate { PickCustomAvatarImage(); };
            _tutorCard.ImageFileDropped += delegate(string path) { ApplyCustomAvatarFile(path); };
            _tutorCard.MicClicked += delegate { TriggerMicToggle(); };
            _tutorCard.AudioReplayClicked += delegate
            {
                if (_speech.IsSpeaking) _speech.StopSpeaking();
                else if (!string.IsNullOrWhiteSpace(_lastSpokenText)) SpeakText(_lastSpokenText, _profile.RatePercent);
            };
            _tutorCard.SettingsClicked += delegate { OpenSettingsDialog(); };
            _viewHome.Controls.Add(_tutorCard);

            // Compact Smooth Pronunciation Progress Card
            _pronCard = new DialPronunciationCard();
            _pronCard.Click += delegate { SwitchNavTab(NavTab.Progress); };
            _viewHome.Controls.Add(_pronCard);

            LayoutHomeColumns();
        }

        private void LayoutHomeColumns()
        {
            if (_viewHome == null || _heroCard == null || _tutorCard == null || _pronCard == null) return;
            if (_viewHome.Width < 200 || _viewHome.Height < 200) return;

            int w = _viewHome.ClientSize.Width;
            int h = _viewHome.ClientSize.Height;
            int colGap = 20;
            int leftW = (int)(w * 0.635);
            int rightW = w - leftW - colGap;
            int rightX = leftW + colGap;

            int actionH = 48;
            int rowGap = 16;
            int heroH = Math.Max(320, h - actionH - rowGap);

            _heroCard.Bounds = new Rectangle(0, 0, leftW, heroH);

            // Place TextBox & anti-aliased Send pill seamlessly inside HeroCard's drawn capsule
            Rectangle cap = _heroCard.InputCapsuleRect;
            int sendW = 74;
            int sendH = 34;
            _btnSend.Bounds = new Rectangle(cap.Right - sendW - 6, cap.Y + (cap.Height - sendH) / 2, sendW, sendH);
            _txtInput.Bounds = new Rectangle(cap.X + 18, cap.Y + 12, cap.Width - sendW - 32, 22);

            // 4 evenly spaced full-capsule action pills underneath hero card
            int pillGap = 12;
            int pillW = (leftW - pillGap * 3) / 4;
            int pillY = heroH + rowGap;
            _btnRephrase.Bounds = new Rectangle(0, pillY, pillW, actionH);
            _btnSlower.Bounds = new Rectangle((pillW + pillGap) * 1, pillY, pillW, actionH);
            _btnExamples.Bounds = new Rectangle((pillW + pillGap) * 2, pillY, pillW, actionH);
            _btnTip.Bounds = new Rectangle((pillW + pillGap) * 3, pillY, leftW - (pillW + pillGap) * 3, actionH);

            // Right column: Tall Portrait Card + Compact Pronunciation Card
            int pronH = 78;
            int tutorH = Math.Max(260, h - pronH - rowGap);
            _tutorCard.Bounds = new Rectangle(rightX, 0, rightW, tutorH);
            _pronCard.Bounds = new Rectangle(rightX, tutorH + rowGap, rightW, pronH);
        }

        private void BuildLessonsView()
        {
            _viewLessons = new Panel();
            _viewLessons.Dock = DockStyle.Fill;
            _viewLessons.BackColor = DialPalette.CanvasBg;
            _viewLessons.Visible = false;
            _contentHost.Controls.Add(_viewLessons);

            Label header = new Label();
            header.Text = "Lessons & Roleplay Scenarios";
            header.Dock = DockStyle.Top;
            header.Height = 36;
            header.Font = new Font("Segoe UI Semibold", 15f);
            header.ForeColor = DialPalette.Ink;
            _viewLessons.Controls.Add(header);

            _lessonsFlow = new FlowLayoutPanel();
            _lessonsFlow.Dock = DockStyle.Fill;
            _lessonsFlow.AutoScroll = true;
            _lessonsFlow.BackColor = DialPalette.CanvasBg;
            _lessonsFlow.Padding = new Padding(0, 8, 0, 12);
            _viewLessons.Controls.Add(_lessonsFlow);
            _lessonsFlow.BringToFront();
        }

        private void PopulateLessonsView()
        {
            _lessonsFlow.Controls.Clear();
            bool isJp = (_lang == StudyLanguage.JapaneseKansai);

            AddLessonCard(
                isJp ? "関西弁フリートーク (Free Conversation)" : "Free Conversation & Grammar Coach",
                "Open Talk",
                isJp ? "Chat freely in Japanese, Romaji, or English — " + _profile.TutorName + " upgrades standard Japanese into natural Kansai-ben."
                     : "Talk freely about anything — " + _profile.TutorName + " polishes grammar gently and keeps the conversation flowing.",
                delegate { SwitchNavTab(NavTab.Home); StartMode(PracticeMode.FreeChat, true); });

            AddLessonCard(
                isJp ? "関西弁シャドーイング (Speaking Drills)" : "Speaking & Shadowing Practice",
                "12 Drills",
                isJp ? "Practice natural Osaka rhythm and pronunciation with Whisper accuracy scoring."
                     : "Repeat everyday natural English sentences aloud and track your pronunciation score.",
                delegate { SwitchNavTab(NavTab.Home); StartMode(PracticeMode.Shadowing, true); });

            List<RoleplayScenario> scenarios = isJp ? _jpCoach.Scenarios : _enCoach.Scenarios;
            for (int i = 0; i < scenarios.Count; i++)
            {
                int idx = i;
                RoleplayScenario sc = scenarios[i];
                AddLessonCard(sc.Title, "Roleplay · " + sc.Level, sc.Intro, delegate
                {
                    _scenarioIndex = idx;
                    SwitchNavTab(NavTab.Home);
                    StartMode(PracticeMode.Roleplay, true);
                });
            }
        }

        private void AddLessonCard(string title, string badge, string desc, Action onClick)
        {
            DialRoundPanel card = new DialRoundPanel();
            card.CornerRadius = 22;
            card.Size = new Size(294, 142);
            card.Margin = new Padding(0, 0, 14, 14);
            card.Cursor = Cursors.Hand;

            Label lblBadge = new Label();
            lblBadge.Text = badge.ToUpperInvariant();
            lblBadge.Location = new Point(18, 16);
            lblBadge.AutoSize = true;
            lblBadge.Font = new Font("Segoe UI Semibold", 7.8f);
            lblBadge.ForeColor = DialPalette.Coral;
            lblBadge.BackColor = DialPalette.CardWhite;

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Location = new Point(18, 36);
            lblTitle.Size = new Size(258, 26);
            lblTitle.Font = new Font("Meiryo UI", 10f, FontStyle.Bold);
            lblTitle.ForeColor = DialPalette.Ink;
            lblTitle.BackColor = DialPalette.CardWhite;

            Label lblDesc = new Label();
            lblDesc.Text = desc;
            lblDesc.Location = new Point(18, 64);
            lblDesc.Size = new Size(258, 62);
            lblDesc.Font = new Font("Segoe UI", 8.8f);
            lblDesc.ForeColor = DialPalette.TextMuted;
            lblDesc.BackColor = DialPalette.CardWhite;

            EventHandler clickHandler = delegate { onClick(); };
            card.Click += clickHandler;
            lblBadge.Click += clickHandler;
            lblTitle.Click += clickHandler;
            lblDesc.Click += clickHandler;

            card.Controls.Add(lblBadge);
            card.Controls.Add(lblTitle);
            card.Controls.Add(lblDesc);
            _lessonsFlow.Controls.Add(card);
        }

        private void BuildProgressView()
        {
            _viewProgress = new Panel();
            _viewProgress.Dock = DockStyle.Fill;
            _viewProgress.BackColor = DialPalette.CanvasBg;
            _viewProgress.Visible = false;
            _contentHost.Controls.Add(_viewProgress);

            Label header = new Label();
            header.Text = "Speaking Progress & Session Transcript";
            header.Dock = DockStyle.Top;
            header.Height = 38;
            header.Font = new Font("Segoe UI Semibold", 15f);
            header.ForeColor = DialPalette.Ink;
            _viewProgress.Controls.Add(header);

            FlowLayoutPanel statsRow = new FlowLayoutPanel();
            statsRow.Dock = DockStyle.Top;
            statsRow.Height = 96;
            statsRow.BackColor = DialPalette.CanvasBg;
            _viewProgress.Controls.Add(statsRow);

            _lblProgScore = AddMetricCard(statsRow, "PRONUNCIATION", "78%");
            _lblProgLevel = AddMetricCard(statsRow, "LEVEL & XP", "Lv.1 · 0 XP");
            _lblProgStreak = AddMetricCard(statsRow, "DAILY STREAK", "1 day");
            _lblProgLines = AddMetricCard(statsRow, "PRACTICED", "0 lines");

            DialRoundPanel logCard = new DialRoundPanel();
            logCard.CornerRadius = 22;
            logCard.Dock = DockStyle.Fill;
            logCard.Padding = new Padding(18);
            _viewProgress.Controls.Add(logCard);
            logCard.BringToFront();

            _transcriptBox = new RichTextBox();
            _transcriptBox.Dock = DockStyle.Fill;
            _transcriptBox.ReadOnly = true;
            _transcriptBox.BorderStyle = BorderStyle.None;
            _transcriptBox.BackColor = DialPalette.CardWhite;
            _transcriptBox.ForeColor = DialPalette.Ink;
            _transcriptBox.Font = new Font("Meiryo UI", 9.8f);
            _transcriptBox.ScrollBars = RichTextBoxScrollBars.Vertical;
            logCard.Controls.Add(_transcriptBox);
        }

        private Label AddMetricCard(FlowLayoutPanel host, string title, string initialVal)
        {
            DialRoundPanel p = new DialRoundPanel();
            p.CornerRadius = 20;
            p.Size = new Size(206, 82);
            p.Margin = new Padding(0, 4, 14, 8);

            Label l1 = new Label { Text = title, Location = new Point(16, 14), AutoSize = true, Font = new Font("Segoe UI Semibold", 7.8f), ForeColor = DialPalette.TextMuted, BackColor = DialPalette.CardWhite };
            Label l2 = new Label { Text = initialVal, Location = new Point(16, 38), AutoSize = true, Font = new Font("Segoe UI Semibold", 15f), ForeColor = DialPalette.Coral, BackColor = DialPalette.CardWhite };
            p.Controls.Add(l1);
            p.Controls.Add(l2);
            host.Controls.Add(p);
            return l2;
        }

        private void BuildLibraryView()
        {
            _viewLibrary = new Panel();
            _viewLibrary.Dock = DockStyle.Fill;
            _viewLibrary.BackColor = DialPalette.CanvasBg;
            _viewLibrary.Visible = false;
            _contentHost.Controls.Add(_viewLibrary);

            Label header = new Label();
            header.Text = "Phrase Library & Kansai Slang";
            header.Dock = DockStyle.Top;
            header.Height = 36;
            header.Font = new Font("Segoe UI Semibold", 15f);
            header.ForeColor = DialPalette.Ink;
            _viewLibrary.Controls.Add(header);

            _libraryFlow = new FlowLayoutPanel();
            _libraryFlow.Dock = DockStyle.Fill;
            _libraryFlow.AutoScroll = true;
            _libraryFlow.BackColor = DialPalette.CanvasBg;
            _libraryFlow.Padding = new Padding(0, 8, 0, 12);
            _viewLibrary.Controls.Add(_libraryFlow);
            _libraryFlow.BringToFront();
        }

        private void PopulateLibraryView()
        {
            _libraryFlow.Controls.Clear();
            bool isJp = (_lang == StudyLanguage.JapaneseKansai);
            List<VocabItem> items = isJp ? _jpCoach.VocabItems : _enCoach.VocabItems;

            for (int i = 0; i < items.Count; i++)
            {
                int idx = i;
                VocabItem v = items[i];
                DialRoundPanel card = new DialRoundPanel();
                card.CornerRadius = 22;
                card.Size = new Size(294, 152);
                card.Margin = new Padding(0, 0, 14, 14);

                Label lblPhrase = new Label();
                lblPhrase.Text = isJp ? string.Format("{0}  ({1})", v.Phrase, v.Romaji) : v.Phrase;
                lblPhrase.Location = new Point(16, 14);
                lblPhrase.Size = new Size(262, 24);
                lblPhrase.Font = new Font("Meiryo UI", 10.5f, FontStyle.Bold);
                lblPhrase.ForeColor = DialPalette.Coral;
                lblPhrase.BackColor = DialPalette.CardWhite;

                Label lblMean = new Label();
                lblMean.Text = v.Meaning + "\n\"" + v.Example + "\"";
                lblMean.Location = new Point(16, 40);
                lblMean.Size = new Size(262, 62);
                lblMean.Font = new Font("Meiryo UI", 8.5f);
                lblMean.ForeColor = DialPalette.TextMuted;
                lblMean.BackColor = DialPalette.CardWhite;

                DialRoundButton btnListen = new DialRoundButton();
                btnListen.Text = "Listen";
                btnListen.Location = new Point(16, 108);
                btnListen.Size = new Size(84, 30);
                btnListen.FillColor = DialPalette.PillBg;
                btnListen.HoverColor = Color.FromArgb(236, 232, 226);
                btnListen.TextColor = DialPalette.Ink;
                btnListen.BorderColor = DialPalette.BorderHairline;
                btnListen.OuterBackColor = DialPalette.CardWhite;
                btnListen.Click += delegate { SpeakText(v.Example, _profile.RatePercent); };

                DialRoundButton btnPrac = new DialRoundButton();
                btnPrac.Text = "Practice ->";
                btnPrac.Location = new Point(108, 108);
                btnPrac.Size = new Size(102, 30);
                btnPrac.FillColor = DialPalette.Coral;
                btnPrac.HoverColor = DialPalette.CoralHover;
                btnPrac.TextColor = Color.White;
                btnPrac.OuterBackColor = DialPalette.CardWhite;
                btnPrac.Click += delegate
                {
                    _vocabIndex = idx;
                    SwitchNavTab(NavTab.Home);
                    StartMode(PracticeMode.VocabBuilder, true);
                };

                card.Controls.Add(lblPhrase);
                card.Controls.Add(lblMean);
                card.Controls.Add(btnListen);
                card.Controls.Add(btnPrac);
                _libraryFlow.Controls.Add(card);
            }
        }

        private void SwitchNavTab(NavTab tab)
        {
            _activeTab = tab;
            _navRail.ActiveTab = tab;
            _viewHome.Visible = (tab == NavTab.Home);
            _viewLessons.Visible = (tab == NavTab.Lessons);
            _viewProgress.Visible = (tab == NavTab.Progress);
            _viewLibrary.Visible = (tab == NavTab.Library);

            if (tab == NavTab.Lessons) PopulateLessonsView();
            if (tab == NavTab.Library) PopulateLibraryView();
            if (tab == NavTab.Home) LayoutHomeColumns();
        }

        private void ShowLanguageMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            ToolStripMenuItem enItem = new ToolStripMenuItem("English");
            enItem.Checked = (_lang == StudyLanguage.English);
            enItem.Click += delegate { SwitchLanguage(StudyLanguage.English, true); };

            ToolStripMenuItem jpItem = new ToolStripMenuItem("日本語 (関西弁 · Kansai-ben)");
            jpItem.Checked = (_lang == StudyLanguage.JapaneseKansai);
            jpItem.Click += delegate { SwitchLanguage(StudyLanguage.JapaneseKansai, true); };

            menu.Items.Add(enItem);
            menu.Items.Add(jpItem);
            menu.Show(_pillLang, new Point(0, _pillLang.Height + 4));
        }

        private void ShowModeMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            bool isJp = (_lang == StudyLanguage.JapaneseKansai);

            ToolStripMenuItem mShadow = new ToolStripMenuItem(isJp ? "Speaking Practice (関西弁シャドーイング)" : "B1 · Speaking Practice (Shadowing)");
            mShadow.Checked = (_mode == PracticeMode.Shadowing);
            mShadow.Click += delegate { SwitchNavTab(NavTab.Home); StartMode(PracticeMode.Shadowing, true); };

            ToolStripMenuItem mChat = new ToolStripMenuItem(isJp ? "Free Conversation (関西弁フリー会話)" : "Free Conversation & Grammar Coach");
            mChat.Checked = (_mode == PracticeMode.FreeChat);
            mChat.Click += delegate { SwitchNavTab(NavTab.Home); StartMode(PracticeMode.FreeChat, true); };

            ToolStripMenuItem mRole = new ToolStripMenuItem(isJp ? "Roleplay Scenarios (大阪ロールプレイ)" : "Roleplay Scenarios");
            mRole.Checked = (_mode == PracticeMode.Roleplay);
            mRole.Click += delegate { SwitchNavTab(NavTab.Home); StartMode(PracticeMode.Roleplay, true); };

            ToolStripMenuItem mVocab = new ToolStripMenuItem(isJp ? "Daily Kansai Slang (今日の関西弁)" : "Daily Idioms & Expressions");
            mVocab.Checked = (_mode == PracticeMode.VocabBuilder);
            mVocab.Click += delegate { SwitchNavTab(NavTab.Home); StartMode(PracticeMode.VocabBuilder, true); };

            menu.Items.Add(mShadow);
            menu.Items.Add(mChat);
            menu.Items.Add(mRole);
            menu.Items.Add(mVocab);
            menu.Show(_pillMode, new Point(0, _pillMode.Height + 4));
        }

        private void ApplyProfileToUi()
        {
            _navRail.UserName = _profile.UserName;
            _tutorCard.TutorName = _profile.TutorName;
            _tutorCard.CropMode = _profile.AvatarCropMode;
            Text = _profile.TutorName + " — Dial House Language Speaking Practice";

            if (string.Equals(_profile.CustomAvatarPath, "PRESET:night", StringComparison.OrdinalIgnoreCase))
            {
                _tutorCard.LoadBuiltInPreset("night");
            }
            else if (string.IsNullOrWhiteSpace(_profile.CustomAvatarPath) || string.Equals(_profile.CustomAvatarPath, "PRESET:daylight", StringComparison.OrdinalIgnoreCase))
            {
                _tutorCard.LoadBuiltInPreset("daylight");
            }
            else if (!_tutorCard.LoadImageFromFile(_profile.CustomAvatarPath))
            {
                _tutorCard.LoadBuiltInPreset("daylight");
            }

            UpdateStatsUi();
        }

        private void UpdateStatsUi()
        {
            _pronCard.ScorePercent = _profile.PronunciationScore;
            _lblProgScore.Text = _profile.PronunciationScore + "%";
            _lblProgLevel.Text = string.Format("Lv.{0} · {1} XP", _profile.GetLevel(), _profile.Xp);
            _lblProgStreak.Text = _profile.StreakDays + (_profile.StreakDays == 1 ? " day" : " days");
            _lblProgLines.Text = _profile.MessagesPracticed + " lines";
        }

        private void SwitchLanguage(StudyLanguage newLang, bool restartMode)
        {
            _lang = newLang;
            _profile.ActiveLanguage = (newLang == StudyLanguage.JapaneseKansai) ? "JapaneseKansai" : "English";
            _profile.Save();

            _scenarioIndex = 0;
            _scenarioTurnIndex = 0;
            _drillIndex = 0;
            _vocabIndex = 0;
            _history.Clear();

            bool isJp = (_lang == StudyLanguage.JapaneseKansai);
            _pillLang.Text = isJp ? "日本語 · 関西弁" : "English";
            _tutorCard.RoleSubtitle = isJp ? "Kansai-ben Tutor" : "Language Tutor";

            UpdateVoiceChipLabel();

            if (_activeTab == NavTab.Lessons) PopulateLessonsView();
            if (_activeTab == NavTab.Library) PopulateLibraryView();
            if (restartMode) StartMode(_mode, true);
        }

        private void UpdateVoiceChipLabel()
        {
            string vid = _profile.GetCurrentVoiceId();
            string shortName = "Ava";
            if (vid.IndexOf("Nanami", StringComparison.OrdinalIgnoreCase) >= 0) shortName = "Nanami · 関西";
            else if (vid.IndexOf("Emma", StringComparison.OrdinalIgnoreCase) >= 0) shortName = "Emma";
            else if (vid.IndexOf("Luna", StringComparison.OrdinalIgnoreCase) >= 0) shortName = "Luna";
            else if (vid.IndexOf("Sonia", StringComparison.OrdinalIgnoreCase) >= 0) shortName = "Sonia";
            else if (vid.IndexOf("Natasha", StringComparison.OrdinalIgnoreCase) >= 0) shortName = "Natasha";
            else if (vid.IndexOf("SAPI", StringComparison.OrdinalIgnoreCase) >= 0) shortName = "Offline Voice";
            _pillVoice.Text = shortName + " · Settings";
        }

        private void StartMode(PracticeMode mode, bool speakIntro)
        {
            _mode = mode;
            _speech.StopSpeaking();
            bool isJp = (_lang == StudyLanguage.JapaneseKansai);
            _heroCard.FeedbackBanner = "";

            if (mode == PracticeMode.Shadowing)
            {
                List<ShadowingDrill> drills = isJp ? _jpCoach.Drills : _enCoach.Drills;
                ShadowingDrill d = drills[_drillIndex % drills.Count];

                _pillMode.Text = isJp ? "B1 · 関西弁シャドーイング" : "B1 · Intermediate";
                _heroCard.Eyebrow = isJp ? "KANSAI SPEAKING PRACTICE" : "SPEAKING PRACTICE";
                _heroCard.HelperLabel = "Say it out loud";
                _heroCard.SetPrompt(d.Sentence, d.Romaji, d.Translation);
                _currentHint = "Tip: " + d.FocusTip;
                _currentExample = isJp ? ("Romaji: " + d.Romaji) : ("Category: " + d.Category + " — Click Slower for 0.8x speed.");
                _lastSpokenText = d.Sentence;

                AppendTranscript(_profile.TutorName, d.Sentence + (string.IsNullOrEmpty(d.Translation) ? "" : " (" + d.Translation + ")"), DialPalette.Coral);
                if (speakIntro && _profile.AutoSpeak) SpeakText(d.Sentence, _profile.RatePercent);
            }
            else if (mode == PracticeMode.FreeChat)
            {
                _pillMode.Text = isJp ? "関西弁フリー会話" : "Free Conversation";
                _heroCard.Eyebrow = isJp ? "KANSAI CONVERSATION" : "FREE CONVERSATION";
                _heroCard.HelperLabel = "Talk naturally — " + _profile.TutorName + " listens & coaches";

                if (isJp)
                {
                    string jpName = GetJapaneseTutorName();
                    string jp = string.Format("やっほー、{0}！うちは{1}やで。今日もまったり関西弁で練習しよか？", _profile.UserName, jpName);
                    string ro = string.Format("Yahhoo, {0}! Uchi wa {1} ya de. Kyou mo mattari Kansai-ben de renshuu shiyoka?", _profile.UserName, _profile.TutorName);
                    string en = string.Format("Hey {0}! I'm {1}. Ready for a chill Kansai-ben practice session?", _profile.UserName, _profile.TutorName);
                    _heroCard.SetPrompt(jp, ro, en);
                    _currentHint = "Speak in Japanese with the red button, or type Japanese / Romaji below!";
                    _currentExample = "Try saying: \"今日はちょっとしんどい\" or \"kyou wa totemo tsukareta\"";
                    _lastSpokenText = jp;
                    AppendTranscript(_profile.TutorName, jp + " (" + en + ")", DialPalette.Coral);
                    if (speakIntro && _profile.AutoSpeak) SpeakText(jp, _profile.RatePercent);
                }
                else
                {
                    string intro = string.Format("Hey {0}! I'm {1}. Tell me about your day—casual English is totally welcome!", _profile.UserName, _profile.TutorName);
                    _heroCard.SetPrompt(intro, "", "");
                    _currentHint = "Tap the red button to speak casually (Whisper understands 'gonna', 'wanna', 'kinda'!), or type below.";
                    _currentExample = "Example: \"Hey " + _profile.TutorName + ", I'm kinda tired today but I wanna practice English!\"";
                    _lastSpokenText = intro;
                    AppendTranscript(_profile.TutorName, intro, DialPalette.Coral);
                    if (speakIntro && _profile.AutoSpeak) SpeakText(intro, _profile.RatePercent);
                }
            }
            else if (mode == PracticeMode.Roleplay)
            {
                List<RoleplayScenario> list = isJp ? _jpCoach.Scenarios : _enCoach.Scenarios;
                RoleplayScenario sc = list[_scenarioIndex % list.Count];
                _scenarioTurnIndex = 0;
                ScenarioTurn first = sc.Turns[0];

                _pillMode.Text = "Roleplay · " + sc.Level;
                _heroCard.Eyebrow = "ROLEPLAY · " + sc.Title.ToUpperInvariant();
                _heroCard.HelperLabel = sc.Intro;
                _heroCard.SetPrompt(first.Prompt, first.Romaji, first.Translation);
                _currentHint = first.Hint;
                _currentExample = first.Hint;
                _lastSpokenText = first.Prompt;

                AppendTranscript(_profile.TutorName + " [" + sc.Title + "]", first.Prompt, DialPalette.Coral);
                if (speakIntro && _profile.AutoSpeak) SpeakText(first.Prompt, _profile.RatePercent);
            }
            else if (mode == PracticeMode.VocabBuilder)
            {
                List<VocabItem> vocab = isJp ? _jpCoach.VocabItems : _enCoach.VocabItems;
                VocabItem v = vocab[_vocabIndex % vocab.Count];

                _pillMode.Text = isJp ? "今日の関西弁フレーズ" : "Daily Idioms & Vocab";
                _heroCard.Eyebrow = isJp ? "DAILY KANSAI SLANG" : "DAILY IDIOM PRACTICE";
                _heroCard.HelperLabel = "Make a sentence using: " + v.Phrase + (string.IsNullOrEmpty(v.Romaji) ? "" : " (" + v.Romaji + ")");

                if (isJp)
                {
                    _heroCard.SetPrompt(v.Example, v.ExampleRomaji, v.Phrase + " = " + v.Meaning + " · " + v.ExampleTranslation);
                    _lastSpokenText = v.Example;
                }
                else
                {
                    _heroCard.SetPrompt(v.Example, "", "\"" + v.Phrase + "\" — " + v.Meaning);
                    _lastSpokenText = v.Example;
                }
                _currentHint = "Meaning: " + v.Meaning + " — try saying your own sentence using \"" + v.Phrase + "\"!";
                _currentExample = "Example: " + v.Example;
                AppendTranscript(_profile.TutorName + " [Phrase]", v.Phrase + " — " + v.Example, DialPalette.Coral);
                if (speakIntro && _profile.AutoSpeak) SpeakText(_lastSpokenText, _profile.RatePercent);
            }
        }

        private void AdvancePrompt()
        {
            bool isJp = (_lang == StudyLanguage.JapaneseKansai);
            if (_mode == PracticeMode.Shadowing)
            {
                int count = isJp ? _jpCoach.Drills.Count : _enCoach.Drills.Count;
                _drillIndex = (_drillIndex + 1) % count;
                StartMode(PracticeMode.Shadowing, true);
            }
            else if (_mode == PracticeMode.VocabBuilder)
            {
                int count = isJp ? _jpCoach.VocabItems.Count : _enCoach.VocabItems.Count;
                _vocabIndex = (_vocabIndex + 1) % count;
                StartMode(PracticeMode.VocabBuilder, true);
            }
            else if (_mode == PracticeMode.Roleplay)
            {
                int count = isJp ? _jpCoach.Scenarios.Count : _enCoach.Scenarios.Count;
                _scenarioIndex = (_scenarioIndex + 1) % count;
                StartMode(PracticeMode.Roleplay, true);
            }
            else
            {
                if (isJp)
                {
                    string jp = "ほな新しい話題いこか！今週末やりたいこと、関西弁で教えてくれへん？";
                    _lastSpokenText = jp;
                    _heroCard.SetPrompt(jp, "Hona atarashii wadai ikoka! Konshuumatsu yaritai koto, Kansai-ben de oshiete kurehen?", "Let's try a fresh topic! Tell me in Kansai-ben what you want to do this weekend!");
                    if (_profile.AutoSpeak) SpeakText(jp, _profile.RatePercent);
                }
                else
                {
                    string en = "Let's switch topics! What is one fun thing you're looking forward to this week?";
                    _lastSpokenText = en;
                    _heroCard.SetPrompt(en, "", "");
                    if (_profile.AutoSpeak) SpeakText(en, _profile.RatePercent);
                }
            }
        }

        private void TriggerMicToggle()
        {
            string hint = "";
            if (_mode == PracticeMode.Shadowing)
            {
                ShadowingDrill d = (_lang == StudyLanguage.JapaneseKansai)
                    ? _jpCoach.Drills[_drillIndex % _jpCoach.Drills.Count]
                    : _enCoach.Drills[_drillIndex % _enCoach.Drills.Count];
                hint = d.Sentence;
            }
            else if (_mode == PracticeMode.VocabBuilder)
            {
                VocabItem v = (_lang == StudyLanguage.JapaneseKansai)
                    ? _jpCoach.VocabItems[_vocabIndex % _jpCoach.VocabItems.Count]
                    : _enCoach.VocabItems[_vocabIndex % _enCoach.VocabItems.Count];
                hint = v.Phrase;
            }
            _speech.ToggleMicrophone(_lang, hint);
        }

        private void HandleUserSubmission()
        {
            if (_isBusy) return;
            string text = _txtInput.Text.Trim();
            if (string.IsNullOrWhiteSpace(text)) return;

            _txtInput.Clear();
            AppendTranscript(_profile.UserName, text, DialPalette.Ink);

            if (_mode == PracticeMode.FreeChat && _ai.IsConfigured(_profile))
            {
                RunAiChatAsync(text);
                return;
            }

            bool isJp = (_lang == StudyLanguage.JapaneseKansai);
            TutorReply reply = null;

            if (_mode == PracticeMode.FreeChat)
            {
                reply = isJp
                    ? _jpCoach.BuildOfflineChatReply(text, _profile.UserName)
                    : _enCoach.BuildOfflineChatReply(text, _profile.UserName);
                UpdatePronunciationRolling(reply.Tips.Count == 0 ? 92 : 80);
            }
            else if (_mode == PracticeMode.Roleplay)
            {
                bool finished;
                if (isJp)
                {
                    RoleplayScenario sc = _jpCoach.Scenarios[_scenarioIndex % _jpCoach.Scenarios.Count];
                    reply = _jpCoach.EvaluateRoleplayTurn(sc, _scenarioTurnIndex, text, out finished);
                }
                else
                {
                    RoleplayScenario sc = _enCoach.Scenarios[_scenarioIndex % _enCoach.Scenarios.Count];
                    reply = _enCoach.EvaluateRoleplayTurn(sc, _scenarioTurnIndex, text, out finished);
                }
                _scenarioTurnIndex = finished ? 0 : (_scenarioTurnIndex + 1);
                UpdatePronunciationRolling(reply.Tips.Count == 0 ? 90 : 82);
            }
            else if (_mode == PracticeMode.Shadowing)
            {
                int acc;
                if (isJp)
                {
                    ShadowingDrill d = _jpCoach.Drills[_drillIndex % _jpCoach.Drills.Count];
                    reply = _jpCoach.EvaluateShadowing(d, text, out acc);
                }
                else
                {
                    ShadowingDrill d = _enCoach.Drills[_drillIndex % _enCoach.Drills.Count];
                    reply = _enCoach.EvaluateShadowing(d, text, out acc);
                }
                _profile.PronunciationScore = Math.Max(15, acc);
            }
            else if (_mode == PracticeMode.VocabBuilder)
            {
                if (isJp)
                {
                    VocabItem v = _jpCoach.VocabItems[_vocabIndex % _jpCoach.VocabItems.Count];
                    reply = _jpCoach.EvaluateVocabUsage(v, text);
                }
                else
                {
                    VocabItem v = _enCoach.VocabItems[_vocabIndex % _enCoach.VocabItems.Count];
                    reply = _enCoach.EvaluateVocabUsage(v, text);
                }
                UpdatePronunciationRolling(reply.EarnedXp >= 22 ? 92 : 76);
            }

            if (reply != null)
            {
                _currentHint = reply.HintText;
                _profile.RecordActivity(reply.EarnedXp, reply.Tips.Count);
                _profile.Save();
                UpdateStatsUi();

                if (reply.Tips.Count > 0 && !string.IsNullOrWhiteSpace(reply.CorrectedVersion))
                {
                    string prefix = isJp ? "Kansai upgrade: " : "Polish: ";
                    _heroCard.FeedbackBanner = prefix + "\"" + reply.CorrectedVersion + "\"";
                    AppendTranscript("Upgrade", reply.CorrectedVersion, Color.FromArgb(22, 138, 68));
                }
                else
                {
                    _heroCard.FeedbackBanner = isJp
                        ? string.Format("Score: {0}% · +{1} XP! Hit Rephrase for the next prompt.", _profile.PronunciationScore, reply.EarnedXp)
                        : string.Format("Nice! Pronunciation {0}% · +{1} XP", _profile.PronunciationScore, reply.EarnedXp);
                }

                if (_mode != PracticeMode.Shadowing)
                {
                    _heroCard.SetPrompt(reply.SpokenText, reply.RomajiText, reply.TranslationText);
                }

                AppendTranscript(_profile.TutorName, reply.SpokenText, DialPalette.Coral);
                if (_profile.AutoSpeak) SpeakText(reply.SpokenText, _profile.RatePercent);
            }
        }

        private void UpdatePronunciationRolling(int newSample)
        {
            _profile.PronunciationScore = (int)Math.Round(_profile.PronunciationScore * 0.65 + newSample * 0.35);
        }

        private void RunAiChatAsync(string userText)
        {
            _isBusy = true;
            _btnSend.Enabled = false;
            _lblTopStatus.Text = _profile.TutorName + " is thinking (" + _profile.AiProvider + ")...";

            bool isJp = (_lang == StudyLanguage.JapaneseKansai);
            string corrected;
            List<GrammarTip> localTips = isJp
                ? _jpCoach.AnalyzeKansaiStyle(userText, out corrected)
                : _enCoach.AnalyzeGrammar(userText, out corrected);

            Thread t = new Thread(delegate()
            {
                string err;
                string aiText = _ai.SendChat(_profile, _history, userText, out err);

                RunOnUi(delegate()
                {
                    _isBusy = false;
                    _btnSend.Enabled = true;

                    if (!string.IsNullOrWhiteSpace(aiText))
                    {
                        _history.Add(new ChatHistoryItem("user", userText));
                        _history.Add(new ChatHistoryItem("assistant", aiText));

                        _profile.RecordActivity(15, localTips.Count);
                        UpdatePronunciationRolling(localTips.Count == 0 ? 92 : 82);
                        _profile.Save();
                        UpdateStatsUi();

                        _heroCard.SetPrompt(aiText, "", "");
                        if (localTips.Count > 0)
                        {
                            _heroCard.FeedbackBanner = (isJp ? "Kansai upgrade: " : "Polish: ") + "\"" + corrected + "\"";
                        }
                        AppendTranscript(_profile.TutorName, aiText, DialPalette.Coral);
                        if (_profile.AutoSpeak) SpeakText(aiText, _profile.RatePercent);
                    }
                    else
                    {
                        _heroCard.FeedbackBanner = "AI unreachable (" + err + ") — using built-in coach.";
                        TutorReply fb = isJp
                            ? _jpCoach.BuildOfflineChatReply(userText, _profile.UserName)
                            : _enCoach.BuildOfflineChatReply(userText, _profile.UserName);
                        _heroCard.SetPrompt(fb.SpokenText, fb.RomajiText, fb.TranslationText);
                        AppendTranscript(_profile.TutorName, fb.SpokenText, DialPalette.Coral);
                        if (_profile.AutoSpeak) SpeakText(fb.SpokenText, _profile.RatePercent);
                    }
                });
            });
            t.IsBackground = true;
            t.Start();
        }

        private void SpeakText(string text, int ratePercent)
        {
            _lastSpokenText = text;
            _speech.SpeakAsync(text, _profile.GetCurrentVoiceId(), _profile.PitchHz, ratePercent);
        }

        private void AppendTranscript(string speaker, string text, Color speakerColor)
        {
            if (_transcriptBox == null) return;
            _transcriptBox.SelectionStart = _transcriptBox.TextLength;
            _transcriptBox.SelectionColor = speakerColor;
            _transcriptBox.SelectionFont = new Font("Meiryo UI", 9.2f, FontStyle.Bold);
            _transcriptBox.AppendText(string.Format("{0} [{1}]: ", speaker, DateTime.Now.ToString("HH:mm")));
            _transcriptBox.SelectionColor = DialPalette.Ink;
            _transcriptBox.SelectionFont = new Font("Meiryo UI", 9.5f, FontStyle.Regular);
            _transcriptBox.AppendText(text + "\n\n");
            _transcriptBox.SelectionStart = _transcriptBox.TextLength;
            _transcriptBox.ScrollToCaret();
        }

        private string GetJapaneseTutorName()
        {
            if (string.Equals(_profile.TutorName, "Hana", StringComparison.OrdinalIgnoreCase)) return "ハナ";
            return _profile.TutorName;
        }

        private void PickCustomAvatarImage()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Choose Your Own AI / Anime Character Picture";
                ofd.Filter = "All Images (*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif|All Files (*.*)|*.*";
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    ApplyCustomAvatarFile(ofd.FileName);
                }
            }
        }

        private bool ApplyCustomAvatarFile(string sourcePath)
        {
            if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath)) return false;

            string appDataDir = Path.GetDirectoryName(UserProfile.GetProfilePath());
            string savedPng = Path.Combine(appDataDir, "custom_avatar.png");
            string ext = Path.GetExtension(sourcePath).ToLowerInvariant();

            try
            {
                if (ext == ".webp")
                {
                    // Convert WebP seamlessly to PNG using installed Pillow so any web-saved anime image works!
                    if (!ConvertImageWithPillow(sourcePath, savedPng))
                    {
                        MessageBox.Show(this, "Could not convert this WebP file. Please try a PNG or JPG image.", "Image Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }
                }
                else
                {
                    // Load & copy safely to AppData PNG so moving/deleting the original file never breaks your picture
                    byte[] raw = File.ReadAllBytes(sourcePath);
                    using (MemoryStream ms = new MemoryStream(raw))
                    using (Image img = Image.FromStream(ms))
                    {
                        img.Save(savedPng, System.Drawing.Imaging.ImageFormat.Png);
                    }
                }

                if (_tutorCard.LoadImageFromFile(savedPng))
                {
                    _profile.CustomAvatarPath = savedPng;
                    _profile.Save();
                    _lblTopStatus.Text = "Updated to your picture!";
                    return true;
                }
            }
            catch
            {
                // Last-resort Pillow fallback for unusual image encodings
                if (ConvertImageWithPillow(sourcePath, savedPng) && _tutorCard.LoadImageFromFile(savedPng))
                {
                    _profile.CustomAvatarPath = savedPng;
                    _profile.Save();
                    _lblTopStatus.Text = "Updated to your picture!";
                    return true;
                }
            }

            MessageBox.Show(this, "Could not load that image. Please pick a PNG, JPG, or WebP picture.", "Image Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private bool ConvertImageWithPillow(string src, string dstPng)
        {
            try
            {
                string py = File.Exists(@"C:\Python315\python.exe") ? @"C:\Python315\python.exe" : "python";
                string code = "from PIL import Image; import sys; Image.open(sys.argv[1]).convert('RGB').save(sys.argv[2], 'PNG')";
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = py;
                psi.Arguments = string.Format("-c \"{0}\" \"{1}\" \"{2}\"", code, src, dstPng);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(8000);
                    return p.ExitCode == 0 && File.Exists(dstPng);
                }
            }
            catch
            {
                return false;
            }
        }

        private void OpenSettingsDialog()
        {
            Form dlg = new Form();
            dlg.Text = "Voice, Character Picture & AI Settings";
            dlg.Size = new Size(515, 655);
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
            dlg.StartPosition = FormStartPosition.CenterParent;
            dlg.MaximizeBox = false;
            dlg.MinimizeBox = false;
            dlg.BackColor = DialPalette.CanvasBg;
            dlg.ForeColor = DialPalette.Ink;
            dlg.Font = new Font("Segoe UI", 9.5f);

            int y = 18;

            Label lblName = new Label { Text = "Your Name:", Location = new Point(22, y), AutoSize = true };
            TextBox txtName = new TextBox { Text = _profile.UserName, Location = new Point(150, y - 3), Width = 322, BackColor = Color.White };
            dlg.Controls.Add(lblName); dlg.Controls.Add(txtName); y += 34;

            Label lblTutor = new Label { Text = "Companion Name:", Location = new Point(22, y), AutoSize = true };
            TextBox txtTutor = new TextBox { Text = _profile.TutorName, Location = new Point(150, y - 3), Width = 322, BackColor = Color.White };
            dlg.Controls.Add(lblTutor); dlg.Controls.Add(txtTutor); y += 36;

            // Companion Picture & Model section
            Label lblPic = new Label { Text = "AI Model Picture:", Location = new Point(22, y), AutoSize = true };
            DialRoundButton btnPick = MakePillBtn("Upload Your Picture...", 150, y - 5, 168, 32, DialPalette.Coral, DialPalette.CoralHover, Color.White, Color.Transparent, DialPalette.CanvasBg);
            btnPick.Click += delegate { PickCustomAvatarImage(); };

            DialRoundButton btnDay = MakePillBtn("Daylight", 324, y - 5, 72, 32, DialPalette.PillBg, Color.White, DialPalette.Ink, DialPalette.BorderHairline, DialPalette.CanvasBg);
            btnDay.Click += delegate
            {
                _profile.CustomAvatarPath = "PRESET:daylight";
                _profile.Save();
                _tutorCard.LoadBuiltInPreset("daylight");
            };

            DialRoundButton btnNight = MakePillBtn("Night", 400, y - 5, 72, 32, DialPalette.PillBg, Color.White, DialPalette.Ink, DialPalette.BorderHairline, DialPalette.CanvasBg);
            btnNight.Click += delegate
            {
                _profile.CustomAvatarPath = "PRESET:night";
                _profile.Save();
                _tutorCard.LoadBuiltInPreset("night");
            };
            dlg.Controls.Add(lblPic); dlg.Controls.Add(btnPick); dlg.Controls.Add(btnDay); dlg.Controls.Add(btnNight); y += 40;

            Label lblCrop = new Label { Text = "Picture Framing:", Location = new Point(22, y), AutoSize = true };
            ComboBox cmbCrop = new ComboBox { Location = new Point(150, y - 3), Width = 322, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbCrop.Items.AddRange(new object[] { "Top (Best for portraits)", "Center (Square crop)", "Fit (Show whole picture)" });
            cmbCrop.SelectedIndex = _profile.AvatarCropMode == "Center" ? 1 : (_profile.AvatarCropMode == "Fit" ? 2 : 0);
            cmbCrop.SelectedIndexChanged += delegate
            {
                string mode = cmbCrop.SelectedIndex == 1 ? "Center" : (cmbCrop.SelectedIndex == 2 ? "Fit" : "Top");
                _profile.AvatarCropMode = mode;
                _tutorCard.CropMode = mode;
            };
            dlg.Controls.Add(lblCrop); dlg.Controls.Add(cmbCrop); y += 32;

            Label lblTipDrop = new Label { Text = "Tip: Click or drag-and-drop any PNG/JPG/WebP right onto the photo card!", Location = new Point(150, y), Size = new Size(326, 28), Font = new Font("Segoe UI", 8f), ForeColor = DialPalette.TextMuted };
            dlg.Controls.Add(lblTipDrop); y += 34;

            // English Voice selector
            Label lblEnVoice = new Label { Text = "English Voice:", Location = new Point(22, y), AutoSize = true };
            ComboBox cmbEnVoice = new ComboBox { Location = new Point(150, y - 3), Width = 322, DropDownStyle = ComboBoxStyle.DropDownList };
            List<VoiceOption> enVoices = SpeechService.GetVoiceOptions(StudyLanguage.English);
            int selEn = 0;
            for (int i = 0; i < enVoices.Count; i++)
            {
                cmbEnVoice.Items.Add(enVoices[i]);
                if (string.Equals(enVoices[i].Id, _profile.VoiceId, StringComparison.OrdinalIgnoreCase)) selEn = i;
            }
            if (cmbEnVoice.Items.Count > 0) cmbEnVoice.SelectedIndex = selEn;
            dlg.Controls.Add(lblEnVoice); dlg.Controls.Add(cmbEnVoice); y += 34;

            // Japanese Kansai Voice selector
            Label lblJpVoice = new Label { Text = "Japanese Voice:", Location = new Point(22, y), AutoSize = true };
            ComboBox cmbJpVoice = new ComboBox { Location = new Point(150, y - 3), Width = 322, DropDownStyle = ComboBoxStyle.DropDownList };
            List<VoiceOption> jpVoices = SpeechService.GetVoiceOptions(StudyLanguage.JapaneseKansai);
            int selJp = 0;
            for (int i = 0; i < jpVoices.Count; i++)
            {
                cmbJpVoice.Items.Add(jpVoices[i]);
                if (string.Equals(jpVoices[i].Id, _profile.JapaneseVoiceId, StringComparison.OrdinalIgnoreCase)) selJp = i;
            }
            if (cmbJpVoice.Items.Count > 0) cmbJpVoice.SelectedIndex = selJp;
            dlg.Controls.Add(lblJpVoice); dlg.Controls.Add(cmbJpVoice); y += 36;

            Label lblPitch = new Label { Text = "Pitch (" + _profile.PitchHz + " Hz):", Location = new Point(22, y), AutoSize = true };
            TrackBar trkPitch = new TrackBar { Location = new Point(146, y - 6), Width = 326, Minimum = -15, Maximum = 15, Value = Math.Max(-15, Math.Min(15, _profile.PitchHz)), TickStyle = TickStyle.None, BackColor = DialPalette.CanvasBg };
            trkPitch.ValueChanged += delegate { lblPitch.Text = "Pitch (" + trkPitch.Value + " Hz):"; };
            dlg.Controls.Add(lblPitch); dlg.Controls.Add(trkPitch); y += 34;

            Label lblRate = new Label { Text = "Speed (" + _profile.RatePercent + "%):", Location = new Point(22, y), AutoSize = true };
            TrackBar trkRate = new TrackBar { Location = new Point(146, y - 6), Width = 326, Minimum = -30, Maximum = 20, Value = Math.Max(-30, Math.Min(20, _profile.RatePercent)), TickStyle = TickStyle.None, BackColor = DialPalette.CanvasBg };
            trkRate.ValueChanged += delegate { lblRate.Text = "Speed (" + trkRate.Value + "%):"; };
            dlg.Controls.Add(lblRate); dlg.Controls.Add(trkRate); y += 34;

            CheckBox chkAuto = new CheckBox { Text = "Auto-speak replies", Checked = _profile.AutoSpeak, Location = new Point(150, y + 4), AutoSize = true };
            DialRoundButton btnTestEn = MakePillBtn("Test EN", 296, y - 2, 84, 30, DialPalette.PillBg, Color.White, DialPalette.Ink, DialPalette.BorderHairline, DialPalette.CanvasBg);
            btnTestEn.Click += delegate
            {
                VoiceOption vo = cmbEnVoice.SelectedItem as VoiceOption;
                string vid = vo != null ? vo.Id : "en-US-AvaNeural";
                string sample = "Hey! I'm " + (string.IsNullOrWhiteSpace(txtTutor.Text) ? "Hana" : txtTutor.Text.Trim()) + ". Ready to practice speaking today?";
                _speech.SpeakAsync(sample, vid, trkPitch.Value, trkRate.Value);
            };
            DialRoundButton btnTestJp = MakePillBtn("Test JP", 386, y - 2, 86, 30, DialPalette.CoralSoft, Color.FromArgb(254, 224, 218), DialPalette.Coral, Color.FromArgb(244, 184, 178), DialPalette.CanvasBg);
            btnTestJp.Click += delegate
            {
                VoiceOption vo = cmbJpVoice.SelectedItem as VoiceOption;
                string vid = vo != null ? vo.Id : "ja-JP-NanamiNeural";
                string jpSample = "やっほー！うちは" + GetJapaneseTutorName() + "やで。今日もまったり関西弁で練習しよか！";
                _speech.SpeakAsync(jpSample, vid, trkPitch.Value, trkRate.Value);
            };
            dlg.Controls.Add(chkAuto); dlg.Controls.Add(btnTestEn); dlg.Controls.Add(btnTestJp); y += 42;

            // Optional AI Brain
            Label lblProv = new Label { Text = "AI Chat Brain:", Location = new Point(22, y), AutoSize = true };
            ComboBox cmbProv = new ComboBox { Location = new Point(150, y - 3), Width = 322, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbProv.Items.AddRange(new object[] { "Offline", "Ollama", "Gemini", "OpenAI" });
            cmbProv.SelectedItem = _profile.AiProvider;
            if (cmbProv.SelectedIndex < 0) cmbProv.SelectedIndex = 0;
            dlg.Controls.Add(lblProv); dlg.Controls.Add(cmbProv); y += 34;

            Label lblModel = new Label { Text = "AI Model:", Location = new Point(22, y), AutoSize = true };
            TextBox txtModel = new TextBox { Text = _profile.AiModel, Location = new Point(150, y - 3), Width = 322, BackColor = Color.White };
            dlg.Controls.Add(lblModel); dlg.Controls.Add(txtModel); y += 34;

            Label lblEp = new Label { Text = "API Endpoint:", Location = new Point(22, y), AutoSize = true };
            TextBox txtEp = new TextBox { Text = _profile.AiEndpoint, Location = new Point(150, y - 3), Width = 322, BackColor = Color.White };
            dlg.Controls.Add(lblEp); dlg.Controls.Add(txtEp); y += 34;

            Label lblKey = new Label { Text = "API Key:", Location = new Point(22, y), AutoSize = true };
            TextBox txtKey = new TextBox { Text = _profile.AiApiKey, Location = new Point(150, y - 3), Width = 322, PasswordChar = '*', BackColor = Color.White };
            dlg.Controls.Add(lblKey); dlg.Controls.Add(txtKey); y += 44;

            DialRoundButton btnSave = MakePillBtn("Save & Apply", 336, y, 136, 36, DialPalette.Coral, DialPalette.CoralHover, Color.White, Color.Transparent, DialPalette.CanvasBg);
            btnSave.Click += delegate
            {
                _profile.UserName = string.IsNullOrWhiteSpace(txtName.Text) ? "Friend" : txtName.Text.Trim();
                _profile.TutorName = string.IsNullOrWhiteSpace(txtTutor.Text) ? "Hana" : txtTutor.Text.Trim();

                VoiceOption enVo = cmbEnVoice.SelectedItem as VoiceOption;
                if (enVo != null) _profile.VoiceId = enVo.Id;

                VoiceOption jpVo = cmbJpVoice.SelectedItem as VoiceOption;
                if (jpVo != null) _profile.JapaneseVoiceId = jpVo.Id;

                _profile.PitchHz = trkPitch.Value;
                _profile.RatePercent = trkRate.Value;
                _profile.AutoSpeak = chkAuto.Checked;
                _profile.AiProvider = Convert.ToString(cmbProv.SelectedItem);
                _profile.AiModel = txtModel.Text.Trim();
                _profile.AiEndpoint = txtEp.Text.Trim();
                _profile.AiApiKey = txtKey.Text.Trim();
                _profile.Save();

                ApplyProfileToUi();
                UpdateVoiceChipLabel();

                // Immediately apply new voice/pitch/speed on current prompt so user hears it right away!
                if (_profile.AutoSpeak && !string.IsNullOrWhiteSpace(_lastSpokenText))
                {
                    SpeakText(_lastSpokenText, _profile.RatePercent);
                }

                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            };
            dlg.Controls.Add(btnSave);

            dlg.ShowDialog(this);
        }

        private DialRoundButton MakePillBtn(string text, int x, int y, int w, int h, Color fill, Color hover, Color fg, Color border, Color outerBg)
        {
            DialRoundButton b = new DialRoundButton();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.FillColor = fill;
            b.HoverColor = hover;
            b.TextColor = fg;
            b.BorderColor = border;
            b.OuterBackColor = outerBg;
            return b;
        }

        private void RunOnUi(Action action)
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(action); } catch { }
            }
            else
            {
                action();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _profile.Save();
            _speech.Dispose();
            base.OnFormClosing(e);
        }
    }
}
