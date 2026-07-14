using System;
using System.Collections.Generic;

namespace SouthStandardAudioThread.asr
{
    /// <summary>
    /// Energy-based voice activity detector.
    /// Uses a fixed RMS threshold: energy above threshold = speech.
    /// 800ms trailing silence ends a speech segment.
    /// The "ignore first N seconds" drops segments that END within the ignore window.
    /// </summary>
    public class VadDetector : IDisposable
    {
        public event Action<SpeechSegment>? SegmentEnded;
        public event Action<SpeechSegment>? SpeechStarted;

        private readonly Action<string>? _log;

        private readonly List<short> _pcmBuffer = new();
        private long _totalSamplesFed;
        private long _lastProcessedSample = -1;

        // State
        private bool _inSpeech;
        private long _speechStartSample;
        private int _silenceFrames;
        private int _speechFramesCounter;

        // Detected segments
        private int _lastReportedSegmentIdx = -1;
        private readonly List<(long start, long end)> _detectedSegments = new();

        // Config
        private const int SampleRate = 16000;
        private const int FrameShift = 160;     // 10ms
        private const int FrameLength = 400;    // 25ms
        private const double MinEnergy = 1e-10;
        private const int MaxEndSilenceFrames = 40;  // 400ms (shorter to separate speakers)
        private const int MinSpeechFrames = 15;       // 150ms

        // Default threshold: RMS 0.003 ≈ -50dB. Works for typical headsets.
        // Adjustable via the Threshold property.
        private double _threshold = 0.003;
        public double Threshold
        {
            get => _threshold;
            set => _threshold = Math.Max(0.0001, value);
        }

        private float _ignoreSeconds = 8f;
        public float IgnoreSeconds
        {
            get => _ignoreSeconds;
            set => _ignoreSeconds = Math.Max(0, value);
        }

        public VadDetector(string? modelPath = null, Action<string>? log = null)
        {
            _log = log;
            _log?.Invoke($"Energy VAD ready: threshold={_threshold:F4} ignoreSec={_ignoreSeconds}s");
        }

        public void Feed(short[] pcm)
        {
            _pcmBuffer.AddRange(pcm);
            _totalSamplesFed += pcm.Length;

            int numFrames = 1 + (_pcmBuffer.Count - FrameLength) / FrameShift;
            if (numFrames <= 0) return;

            long baseSample = _totalSamplesFed - _pcmBuffer.Count;

            for (int f = 0; f < numFrames; f++)
            {
                int pos = f * FrameShift;
                double sumSq = 0;
                for (int i = 0; i < FrameLength; i++)
                {
                    double s = _pcmBuffer[pos + i] / 32768.0;
                    sumSq += s * s;
                }
                double rms = Math.Max(Math.Sqrt(sumSq / FrameLength), MinEnergy);
                bool isSpeech = rms > _threshold;

                long samplePos = baseSample + f * (long)FrameShift + FrameLength / 2;
                if (samplePos <= _lastProcessedSample) continue;
                _lastProcessedSample = samplePos;

                if (!_inSpeech)
                {
                    if (isSpeech)
                    {
                        _speechFramesCounter++;
                        if (_speechFramesCounter >= MinSpeechFrames)
                        {
                            _speechStartSample = samplePos - (MinSpeechFrames - 1) * FrameShift;
                            _silenceFrames = 0;
                            _inSpeech = true;
                            _speechFramesCounter = 0;
                            long startMs = _speechStartSample * 1000 / SampleRate;
                            _log?.Invoke($"Speech started at {startMs}ms");
                            SpeechStarted?.Invoke(new SpeechSegment { StartMs = (int)startMs, EndMs = 0 });
                        }
                    }
                    else
                    {
                        _speechFramesCounter = 0;
                    }
                }
                else
                {
                    if (!isSpeech)
                    {
                        _silenceFrames++;
                        if (_silenceFrames >= MaxEndSilenceFrames)
                        {
                            long speechEndSample = samplePos - _silenceFrames * FrameShift;
                            long startMs = _speechStartSample * 1000 / SampleRate;
                            long endMs = speechEndSample * 1000 / SampleRate;
                            int durMs = (int)(endMs - startMs);

                            // Only drop segments that END within the ignore window
                            if (endMs / 1000f >= IgnoreSeconds && durMs >= 150)
                            {
                                _detectedSegments.Add((startMs, endMs));
                                _log?.Invoke($"Segment: {startMs}-{endMs}ms (duration={durMs}ms)");
                            }
                            else
                            {
                                _log?.Invoke($"Segment IGNORED: {startMs}-{endMs}ms (end before {IgnoreSeconds}s or too short)");
                            }
                            _inSpeech = false;
                        }
                    }
                    else
                    {
                        _silenceFrames = 0;
                    }
                }
            }

            // Report new segments
            while (_lastReportedSegmentIdx + 1 < _detectedSegments.Count)
            {
                _lastReportedSegmentIdx++;
                var (s, e) = _detectedSegments[_lastReportedSegmentIdx];
                SegmentEnded?.Invoke(new SpeechSegment { StartMs = (int)s, EndMs = (int)e });
            }

            // Keep last 2 seconds
            int keepSamples = SampleRate * 2;
            if (_pcmBuffer.Count > keepSamples + FrameLength)
                _pcmBuffer.RemoveRange(0, _pcmBuffer.Count - keepSamples - FrameLength);
        }

        public void Flush()
        {
            if (_inSpeech)
            {
                long endMs = _totalSamplesFed * 1000 / SampleRate;
                long startMs = _speechStartSample * 1000 / SampleRate;
                int durMs = (int)(endMs - startMs);
                if (endMs / 1000f >= IgnoreSeconds && durMs >= 150)
                {
                    _detectedSegments.Add((startMs, endMs));
                    _log?.Invoke($"Flush segment: {startMs}-{endMs}ms (duration={durMs}ms)");
                }
                _inSpeech = false;
            }

            while (_lastReportedSegmentIdx + 1 < _detectedSegments.Count)
            {
                _lastReportedSegmentIdx++;
                var (s, e) = _detectedSegments[_lastReportedSegmentIdx];
                SegmentEnded?.Invoke(new SpeechSegment { StartMs = (int)s, EndMs = (int)e });
            }

            _log?.Invoke($"Flush: {_detectedSegments.Count} total segments, threshold={_threshold:F4}");
        }

        public void Dispose() { }
    }

    public class SpeechSegment
    {
        public int StartMs { get; set; }
        public int EndMs { get; set; }
    }
}
