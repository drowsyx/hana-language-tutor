using System;
using System.IO;
using System.Runtime.InteropServices;

namespace KaeliaEnglishTutor
{
    public class WaveRecorder : IDisposable
    {
        private const int WAVE_MAPPER = -1;
        private const int CALLBACK_FUNCTION = 0x00030000;
        private const int MM_WIM_DATA = 0x3C0;
        private const int SAMPLE_RATE = 16000;
        private const int BITS_PER_SAMPLE = 16;
        private const int CHANNELS = 1;
        private const int BUFFER_COUNT = 4;
        private const int BUFFER_BYTES = 3200; // 100ms at 16kHz 16-bit mono

        [StructLayout(LayoutKind.Sequential)]
        private struct WAVEFORMATEX
        {
            public ushort wFormatTag;
            public ushort nChannels;
            public uint nSamplesPerSec;
            public uint nAvgBytesPerSec;
            public ushort nBlockAlign;
            public ushort wBitsPerSample;
            public ushort cbSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WAVEHDR
        {
            public IntPtr lpData;
            public uint dwBufferLength;
            public uint dwBytesRecorded;
            public IntPtr dwUser;
            public uint dwFlags;
            public uint dwLoops;
            public IntPtr lpNext;
            public IntPtr reserved;
        }

        private delegate void WaveInProc(IntPtr hwi, int uMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2);

        [DllImport("winmm.dll")]
        private static extern int waveInGetNumDevs();

        [DllImport("winmm.dll")]
        private static extern int waveInOpen(out IntPtr phwi, int uDeviceID, ref WAVEFORMATEX pwfx, WaveInProc dwCallback, IntPtr dwInstance, int fdwOpen);

        [DllImport("winmm.dll")]
        private static extern int waveInPrepareHeader(IntPtr hwi, IntPtr pwh, int cbwh);

        [DllImport("winmm.dll")]
        private static extern int waveInUnprepareHeader(IntPtr hwi, IntPtr pwh, int cbwh);

        [DllImport("winmm.dll")]
        private static extern int waveInAddBuffer(IntPtr hwi, IntPtr pwh, int cbwh);

        [DllImport("winmm.dll")]
        private static extern int waveInStart(IntPtr hwi);

        [DllImport("winmm.dll")]
        private static extern int waveInStop(IntPtr hwi);

        [DllImport("winmm.dll")]
        private static extern int waveInReset(IntPtr hwi);

        [DllImport("winmm.dll")]
        private static extern int waveInClose(IntPtr hwi);

        private readonly object _lock = new object();
        private IntPtr _hWaveIn = IntPtr.Zero;
        private WaveInProc _callback; // Keep rooted for GC safety
        private GCHandle[] _bufferHandles;
        private IntPtr[] _headerPtrs;
        private byte[][] _buffers;
        private MemoryStream _pcmStream;
        private volatile bool _isRecording = false;
        private DateTime _startTime;

        public event Action<float> LevelChanged;

        public bool IsRecording { get { return _isRecording; } }

        public double RecordedSeconds
        {
            get
            {
                if (!_isRecording) return 0;
                return (DateTime.Now - _startTime).TotalSeconds;
            }
        }

        public bool Start(out string error)
        {
            error = null;
            lock (_lock)
            {
                if (_isRecording) return true;

                if (waveInGetNumDevs() <= 0)
                {
                    error = "No microphone device found on Windows.";
                    return false;
                }

                _pcmStream = new MemoryStream();
                _callback = new WaveInProc(OnWaveInCallback);

                WAVEFORMATEX fmt = new WAVEFORMATEX();
                fmt.wFormatTag = 1; // WAVE_FORMAT_PCM
                fmt.nChannels = CHANNELS;
                fmt.nSamplesPerSec = SAMPLE_RATE;
                fmt.wBitsPerSample = BITS_PER_SAMPLE;
                fmt.nBlockAlign = (ushort)(CHANNELS * (BITS_PER_SAMPLE / 8));
                fmt.nAvgBytesPerSec = (uint)(SAMPLE_RATE * fmt.nBlockAlign);
                fmt.cbSize = 0;

                int res = waveInOpen(out _hWaveIn, WAVE_MAPPER, ref fmt, _callback, IntPtr.Zero, CALLBACK_FUNCTION);
                if (res != 0 || _hWaveIn == IntPtr.Zero)
                {
                    error = "Could not open default microphone (winmm error " + res + ").";
                    CleanupHandles();
                    return false;
                }

                _buffers = new byte[BUFFER_COUNT][];
                _bufferHandles = new GCHandle[BUFFER_COUNT];
                _headerPtrs = new IntPtr[BUFFER_COUNT];

                int hdrSize = Marshal.SizeOf(typeof(WAVEHDR));
                for (int i = 0; i < BUFFER_COUNT; i++)
                {
                    _buffers[i] = new byte[BUFFER_BYTES];
                    _bufferHandles[i] = GCHandle.Alloc(_buffers[i], GCHandleType.Pinned);

                    WAVEHDR hdr = new WAVEHDR();
                    hdr.lpData = _bufferHandles[i].AddrOfPinnedObject();
                    hdr.dwBufferLength = BUFFER_BYTES;
                    hdr.dwUser = (IntPtr)i;

                    _headerPtrs[i] = Marshal.AllocHGlobal(hdrSize);
                    Marshal.StructureToPtr(hdr, _headerPtrs[i], false);

                    waveInPrepareHeader(_hWaveIn, _headerPtrs[i], hdrSize);
                    waveInAddBuffer(_hWaveIn, _headerPtrs[i], hdrSize);
                }

                _isRecording = true;
                _startTime = DateTime.Now;

                int startRes = waveInStart(_hWaveIn);
                if (startRes != 0)
                {
                    _isRecording = false;
                    error = "Could not start microphone recording (winmm error " + startRes + ").";
                    CleanupHandles();
                    return false;
                }

                return true;
            }
        }

        private void OnWaveInCallback(IntPtr hwi, int uMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2)
        {
            if (uMsg != MM_WIM_DATA) return;

            try
            {
                WAVEHDR hdr = (WAVEHDR)Marshal.PtrToStructure(dwParam1, typeof(WAVEHDR));
                int bytes = (int)hdr.dwBytesRecorded;

                if (bytes > 0 && hdr.lpData != IntPtr.Zero)
                {
                    byte[] chunk = new byte[bytes];
                    Marshal.Copy(hdr.lpData, chunk, 0, bytes);

                    lock (_lock)
                    {
                        if (_pcmStream != null)
                        {
                            _pcmStream.Write(chunk, 0, bytes);
                        }
                    }

                    // Compute normalized RMS level for live UI feedback
                    double sumSq = 0;
                    int sampleCount = bytes / 2;
                    for (int i = 0; i + 1 < bytes; i += 2)
                    {
                        short sample = (short)(chunk[i] | (chunk[i + 1] << 8));
                        double norm = sample / 32768.0;
                        sumSq += norm * norm;
                    }
                    float rms = sampleCount > 0 ? (float)Math.Sqrt(sumSq / sampleCount) : 0f;
                    float level = Math.Min(1.0f, rms * 4.0f);

                    Action<float> handler = LevelChanged;
                    if (handler != null)
                    {
                        handler(level);
                    }
                }

                if (_isRecording && _hWaveIn != IntPtr.Zero)
                {
                    waveInAddBuffer(hwi, dwParam1, Marshal.SizeOf(typeof(WAVEHDR)));
                }
            }
            catch
            {
                // Keep audio callback exception-safe
            }
        }

        public bool StopAndSave(string wavPath, out string error)
        {
            error = null;
            byte[] pcmData = null;

            lock (_lock)
            {
                if (!_isRecording)
                {
                    error = "Not currently recording.";
                    return false;
                }

                _isRecording = false;

                try
                {
                    if (_hWaveIn != IntPtr.Zero)
                    {
                        waveInStop(_hWaveIn);
                        waveInReset(_hWaveIn);
                    }
                }
                catch { }
            }

            // Brief pause so final MM_WIM_DATA callback finishes
            System.Threading.Thread.Sleep(60);

            lock (_lock)
            {
                CleanupHandles();
                if (_pcmStream != null)
                {
                    pcmData = _pcmStream.ToArray();
                    _pcmStream.Dispose();
                    _pcmStream = null;
                }
            }

            if (pcmData == null || pcmData.Length < 4000)
            {
                error = "Recording was too short. Hold/talk a bit longer before clicking Stop!";
                return false;
            }

            try
            {
                WriteWavFile(wavPath, pcmData);
                return true;
            }
            catch (Exception ex)
            {
                error = "Failed to save recording: " + ex.Message;
                return false;
            }
        }

        private void WriteWavFile(string path, byte[] pcmData)
        {
            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                int byteRate = SAMPLE_RATE * CHANNELS * (BITS_PER_SAMPLE / 8);
                short blockAlign = (short)(CHANNELS * (BITS_PER_SAMPLE / 8));

                bw.Write(new char[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + pcmData.Length);
                bw.Write(new char[] { 'W', 'A', 'V', 'E' });
                bw.Write(new char[] { 'f', 'm', 't', ' ' });
                bw.Write(16); // PCM chunk size
                bw.Write((short)1); // PCM format
                bw.Write((short)CHANNELS);
                bw.Write(SAMPLE_RATE);
                bw.Write(byteRate);
                bw.Write(blockAlign);
                bw.Write((short)BITS_PER_SAMPLE);
                bw.Write(new char[] { 'd', 'a', 't', 'a' });
                bw.Write(pcmData.Length);
                bw.Write(pcmData);
            }
        }

        private void CleanupHandles()
        {
            int hdrSize = Marshal.SizeOf(typeof(WAVEHDR));
            if (_headerPtrs != null)
            {
                for (int i = 0; i < _headerPtrs.Length; i++)
                {
                    if (_headerPtrs[i] != IntPtr.Zero)
                    {
                        try
                        {
                            if (_hWaveIn != IntPtr.Zero)
                            {
                                waveInUnprepareHeader(_hWaveIn, _headerPtrs[i], hdrSize);
                            }
                        }
                        catch { }
                        Marshal.FreeHGlobal(_headerPtrs[i]);
                        _headerPtrs[i] = IntPtr.Zero;
                    }
                }
                _headerPtrs = null;
            }

            if (_bufferHandles != null)
            {
                for (int i = 0; i < _bufferHandles.Length; i++)
                {
                    if (_bufferHandles[i].IsAllocated)
                    {
                        _bufferHandles[i].Free();
                    }
                }
                _bufferHandles = null;
            }

            if (_hWaveIn != IntPtr.Zero)
            {
                try { waveInClose(_hWaveIn); } catch { }
                _hWaveIn = IntPtr.Zero;
            }
        }

        public void Dispose()
        {
            _isRecording = false;
            lock (_lock)
            {
                try
                {
                    if (_hWaveIn != IntPtr.Zero)
                    {
                        waveInStop(_hWaveIn);
                        waveInReset(_hWaveIn);
                    }
                }
                catch { }
                CleanupHandles();
                if (_pcmStream != null)
                {
                    _pcmStream.Dispose();
                    _pcmStream = null;
                }
            }
        }
    }
}
