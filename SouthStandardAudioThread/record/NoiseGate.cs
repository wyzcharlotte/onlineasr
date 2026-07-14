using System;
using System.Diagnostics;

namespace SouthStandardAudioThread.record
{
    /// <summary>
    /// 噪声门 — 前 30 秒标定最大音量，之后低于「最大音量×阈值%」的信号被衰减。
    /// 纯 C# 实现，Win7 兼容。
    /// </summary>
    public class NoiseGate
    {
        private float _thresholdPercent = 0.5f;     // 阈值百分比 (0-1)，默认 50%
        private float _maxRms = 0.001f;             // 标定期记录的最大 RMS
        private float _gain = 1f;                   // 当前增益（初始全开）

        private long _startTimestamp;               // 首帧时间戳
        private bool _started;                      // 是否已开始

        private float _calibrationSec = 5f;         // 标定持续秒数
        private const float ATTACK = 0.5f;          // 开门速度（≈2帧）
        private const float RELEASE = 0.3f;         // 关门速度（≈3帧到位）

        /// <summary>阈值百分比 0.01~1，默认 0.5（低于最大音量的 50% 过滤）</summary>
        public float Threshold
        {
            get => _thresholdPercent;
            set => _thresholdPercent = Math.Max(0.01f, Math.Min(1f, value));
        }

        /// <summary>标定持续秒数 1~60，默认 5</summary>
        public float CalibrationSeconds
        {
            get => _calibrationSec;
            set => _calibrationSec = Math.Max(1f, Math.Min(60f, value));
        }

        public NoiseGate(float thresholdPercent = 0.5f)
        {
            _thresholdPercent = thresholdPercent;
        }

        /// <summary>每次新录音开始时调用，重置标定状态</summary>
        public void Reset()
        {
            _maxRms = 0.001f;
            _gain = 1f;
            _started = false;
        }

        /// <summary>处理 PCM 16bit 16kHz 音频块，原地修改</summary>
        public void Process(byte[] buffer, int length)
        {
            int sampleCount = length / 2;
            float rms = ComputeRms(buffer, sampleCount);

            // ── 首帧记录开始时间 ──
            if (!_started)
            {
                _startTimestamp = Stopwatch.GetTimestamp();
                _started = true;
            }

            float elapsed = (float)(Stopwatch.GetTimestamp() - _startTimestamp) / Stopwatch.Frequency;

            // ── 标定期：只记录最大音量，不过滤 ──
            if (elapsed < _calibrationSec)
            {
                if (rms > _maxRms)
                    _maxRms = rms;
                return;
            }

            // ── 标定完成，用固定阈值判决 ──
            float gateThreshold = _maxRms * _thresholdPercent;
            float targetGain = rms > gateThreshold ? 1f : 0f;

            // 平滑过渡，避免咔嗒声
            float rate = targetGain > _gain ? ATTACK : RELEASE;
            _gain += (targetGain - _gain) * rate;

            if (_gain > 0.999f) return;
            if (_gain < 0.001f)
            {
                Array.Clear(buffer, 0, length);
                return;
            }

            for (int i = 0; i < sampleCount; i++)
            {
                short sample = (short)(buffer[i * 2] | (buffer[i * 2 + 1] << 8));
                sample = (short)(sample * _gain);
                buffer[i * 2] = (byte)(sample & 0xFF);
                buffer[i * 2 + 1] = (byte)((sample >> 8) & 0xFF);
            }
        }

        private static float ComputeRms(byte[] buffer, int sampleCount)
        {
            long sum = 0;
            for (int i = 0; i < sampleCount; i++)
            {
                short s = (short)(buffer[i * 2] | (buffer[i * 2 + 1] << 8));
                sum += (long)s * s;
            }
            return (float)Math.Sqrt((double)sum / sampleCount) / 32768f;
        }
    }
}
