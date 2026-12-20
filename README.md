# Hana — English & Kansai-ben Japanese Speaking Practice

![Status: Work in Progress](https://img.shields.io/badge/status-work%20in%20progress-orange)
![Environment: Local Only](https://img.shields.io/badge/run-localhost%20%2F%20local%20only-blue)
![Platform: Windows C# .NET](https://img.shields.io/badge/platform-Windows%20(C%23%20.NET)-lightgrey)

> **⚠️ Work in Progress & Local-Only Notice**
> This project is **still actively in development** and is designed **strictly for local / localhost use** on your own Windows machine (native desktop app + local Whisper transcription + optional local Ollama LLM at `http://localhost:11434`). It is **not** hosted or deployed publicly.

A lightweight, native Windows desktop app built in **C# (.NET)** for practicing casual **English** and **Kansai-ben Japanese (関西弁)** with **Hana (ハナ)** — featuring a warm editorial speaking UI, smooth rounded controls, customizable anime/AI companion pictures, neural female TTS voices, and local **Whisper AI** speech transcription.

---

## Local Setup & Run

1. **Install `edge-tts` (Python)** for natural English & Japanese female voices:
   ```powershell
   python -m pip install edge-tts pillow
   ```
2. **Download the local Whisper AI engine & multilingual model (~181 MB, ignored from Git):**
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\setup-whisper.ps1
   ```
3. **Run the app locally:**
   Double-click **`HanaLanguageTutor.exe`**, or rebuild from C# source anytime:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\build.ps1
   ```

---

## Current Features (WIP)

- **Bilingual Practice (`English` ↔ `日本語 · 関西弁`):** Switch languages instantly from the top pill bar.
- **4 Practice Modes (works offline/locally with zero API key required):**
  1. **Speaking & Shadowing Practice** — Repeat everyday English or Kansai-ben sentences with live accuracy scoring.
  2. **Free Conversation & Coach** — Gentle English grammar polishing and Standard Japanese → Kansai-ben upgrades (`ありがとう → おおきに`, `とても → めっちゃ`, `本当 → ほんま`, `だめ → あかん`, `〜ない → 〜へん`).
  3. **Roleplay Scenarios** — Multi-turn English & Osaka/Kansai scenarios (Coffee Shop, Co-op Gaming, Takoyaki Stand, Osaka Market, Late-Night Talk).
  4. **Phrase Library** — English idioms and 12 signature Kansai-ben expressions with audio playback.
- **Local Whisper AI Microphone Transcription:** Native 16 kHz Windows PCM recording + local `whisper.cpp` (`ggml-small-q5_1.bin`) that transcribes casual English and Kansai-ben Japanese accurately on your PC.
- **Windows Media Foundation Audio (`MediaPlayer`):** Smooth playback for `en-US-AvaNeural`, `ja-JP-NanamiNeural`, multilingual voices, plus pitch/speed tuning and `0.8x` slow replay.
- **Customizable Companion Picture & Name:** Click **`Change Pic`** or drag-and-drop any PNG/JPG/WebP onto the tutor card, adjust portrait framing (`Top / Center / Fit`), and rename your companion in Settings.
- **Optional Local/Cloud AI Brain:** Connect **Ollama** (`http://localhost:11434/api/chat`), **Google Gemini**, or an **OpenAI-compatible API** in Settings.

---

## Roadmap (Still in Work)

- [ ] More Kansai-ben pitch-accent & conversational drills
- [ ] Optional hands-free auto-send after Whisper transcription
- [ ] Exportable study history & custom phrase decks
- [ ] Packaging installer / self-contained setup wizard
