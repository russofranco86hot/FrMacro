using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Web.Script.Serialization;

namespace FrMacro
{
    public enum MacroState
    {
        Idle,
        Recording,
        Playing,
        Paused
    }

    public class MacroManager : IDisposable
    {
        private readonly InputHook _hook;
        private readonly Stopwatch _recordStopwatch;
        private MacroData _currentMacro;
        private Thread _playbackThread;
        private readonly ManualResetEventSlim _pauseEvent;
        private volatile bool _stopRequested;
        private MacroState _state;
        private double _speedMultiplier;
        private bool _loop;

        public event Action<MacroState> StateChanged;
        public event Action<int, long> EventRecorded; // count, elapsedMs
        public event Action<int, int, int> PlaybackProgress; // currentEvent, totalEvents, currentLoop
        public event Action PlaybackFinished;

        public MacroState State
        {
            get { return _state; }
            private set
            {
                if (_state != value)
                {
                    _state = value;
                    if (StateChanged != null)
                    {
                        StateChanged(_state);
                    }
                }
            }
        }

        public MacroData CurrentMacro
        {
            get { return _currentMacro; }
        }

        public double SpeedMultiplier
        {
            get { return _speedMultiplier; }
            set { _speedMultiplier = value; }
        }

        public bool Loop
        {
            get { return _loop; }
            set { _loop = value; }
        }

        public MacroManager()
        {
            _hook = new InputHook();
            _hook.OnEventCaptured += OnHookEventCaptured;
            _recordStopwatch = new Stopwatch();
            _pauseEvent = new ManualResetEventSlim(true);
            _currentMacro = new MacroData();
            _state = MacroState.Idle;
            _speedMultiplier = 1.0;
            _loop = false;
        }

        public void StartRecording()
        {
            if (State != MacroState.Idle) return;

            _currentMacro = new MacroData
            {
                Speed = SpeedMultiplier,
                Loop = Loop
            };

            _recordStopwatch.Restart();
            _hook.Start();
            State = MacroState.Recording;
        }

        public void StopRecording()
        {
            if (State != MacroState.Recording) return;

            _hook.Stop();
            _recordStopwatch.Stop();
            _currentMacro.TotalDurationMs = _recordStopwatch.ElapsedMilliseconds;

            CleanTrailingHotkeyEvents();

            State = MacroState.Idle;
        }

        private void CleanTrailingHotkeyEvents()
        {
            if (_currentMacro.Events.Count == 0) return;

            long cutoffTime = Math.Max(0, _currentMacro.TotalDurationMs - 450);
            for (int i = _currentMacro.Events.Count - 1; i >= 0; i--)
            {
                MacroEvent evt = _currentMacro.Events[i];
                if (evt.TimestampMs >= cutoffTime &&
                    (evt.Type == MacroEventType.KeyDown || evt.Type == MacroEventType.KeyUp))
                {
                    if (evt.KeyCode == 0x79 || evt.KeyCode == 0x11 || evt.KeyCode == 0xA2 || evt.KeyCode == 0xA3)
                    {
                        _currentMacro.Events.RemoveAt(i);
                    }
                }
            }
        }

        private void OnHookEventCaptured(MacroEvent evt)
        {
            if (State != MacroState.Recording) return;

            evt.TimestampMs = _recordStopwatch.ElapsedMilliseconds;

            // Ignorar eventos de soltar las teclas del hotkey de inicio (Ctrl / F10) en los primeros 300ms
            if (evt.TimestampMs < 300 && evt.Type == MacroEventType.KeyUp)
            {
                if (evt.KeyCode == 0x79 || evt.KeyCode == 0x11 || evt.KeyCode == 0xA2 || evt.KeyCode == 0xA3)
                {
                    return;
                }
            }

            _currentMacro.Events.Add(evt);
            if (EventRecorded != null)
            {
                EventRecorded(_currentMacro.Events.Count, evt.TimestampMs);
            }
        }

        public void StartPlayback()
        {
            if (State != MacroState.Idle && State != MacroState.Paused) return;

            if (State == MacroState.Paused)
            {
                ResumePlayback();
                return;
            }

            if (_currentMacro == null || _currentMacro.Events.Count == 0) return;

            _stopRequested = false;
            _pauseEvent.Set();
            State = MacroState.Playing;

            _playbackThread = new Thread(PlaybackWorker);
            _playbackThread.IsBackground = true;
            _playbackThread.Priority = ThreadPriority.AboveNormal;
            _playbackThread.Start();
        }

        public void PausePlayback()
        {
            if (State != MacroState.Playing) return;

            _pauseEvent.Reset();
            State = MacroState.Paused;
        }

        public void ResumePlayback()
        {
            if (State != MacroState.Paused) return;

            _pauseEvent.Set();
            State = MacroState.Playing;
        }

        public void StopPlayback()
        {
            if (State != MacroState.Playing && State != MacroState.Paused) return;

            _stopRequested = true;
            _pauseEvent.Set();

            if (_playbackThread != null && _playbackThread.IsAlive)
            {
                _playbackThread.Join(500);
            }

            State = MacroState.Idle;
            if (PlaybackFinished != null)
            {
                PlaybackFinished();
            }
        }

        private void PlaybackWorker()
        {
            try
            {
                int loopCount = 0;
                do
                {
                    loopCount++;
                    List<MacroEvent> events = _currentMacro.Events;
                    int count = events.Count;
                    if (count == 0) break;

                    long prevTimestamp = 0;

                    for (int i = 0; i < count; i++)
                    {
                        if (_stopRequested) break;

                        _pauseEvent.Wait();
                        if (_stopRequested) break;

                        MacroEvent evt = events[i];

                        long delta = evt.TimestampMs - prevTimestamp;
                        if (delta > 0 && i > 0)
                        {
                            long adjustedWaitMs = (long)Math.Round(delta / SpeedMultiplier);
                            if (adjustedWaitMs > 0)
                            {
                                HighResolutionWait(adjustedWaitMs);
                            }
                        }

                        if (_stopRequested) break;
                        _pauseEvent.Wait();
                        if (_stopRequested) break;

                        InputSimulator.SimulateEvent(evt);
                        prevTimestamp = evt.TimestampMs;

                        if (PlaybackProgress != null)
                        {
                            PlaybackProgress(i + 1, count, loopCount);
                        }
                    }

                    if (_stopRequested) break;

                    if (Loop)
                    {
                        Thread.Sleep(50);
                    }

                } while (Loop && !_stopRequested);
            }
            catch
            {
            }
            finally
            {
                State = MacroState.Idle;
                if (PlaybackFinished != null)
                {
                    PlaybackFinished();
                }
            }
        }

        private void HighResolutionWait(long milliseconds)
        {
            if (milliseconds <= 0) return;

            Stopwatch sw = Stopwatch.StartNew();
            if (milliseconds > 15)
            {
                Thread.Sleep((int)(milliseconds - 10));
            }
            while (sw.ElapsedMilliseconds < milliseconds)
            {
                if (_stopRequested) break;
                Thread.SpinWait(10);
            }
        }

        public void SaveToFile(string filePath)
        {
            _currentMacro.Speed = SpeedMultiplier;
            _currentMacro.Loop = Loop;

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;
            string json = serializer.Serialize(_currentMacro);
            File.WriteAllText(filePath, json, System.Text.Encoding.UTF8);
        }

        public void LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath)) return;

            string json = File.ReadAllText(filePath, System.Text.Encoding.UTF8);
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;
            MacroData data = serializer.Deserialize<MacroData>(json);

            if (data != null)
            {
                _currentMacro = data;
                if (data.Speed > 0)
                {
                    SpeedMultiplier = data.Speed;
                }
                Loop = data.Loop;
            }
        }

        public void Clear()
        {
            if (State != MacroState.Idle) return;
            _currentMacro = new MacroData();
        }

        public void Dispose()
        {
            StopRecording();
            StopPlayback();
            _hook.Dispose();
            _pauseEvent.Dispose();
        }
    }
}
