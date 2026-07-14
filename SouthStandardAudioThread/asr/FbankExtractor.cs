using System;
using MathNet.Numerics;
using MathNet.Numerics.IntegralTransforms;

namespace SouthStandardAudioThread.asr
{
    /// <summary>
    /// Kaldi-compatible fbank feature extractor (80-dim mel filterbank log-energies).
    /// Matches the WavFrontend parameters used by CAM++ training pipeline.
    /// </summary>
    public class FbankExtractor
    {
        private const int SampleRate = 16000;
        private const int FrameLengthMs = 25;
        private const int FrameShiftMs = 10;
        private const int FrameLength = SampleRate * FrameLengthMs / 1000;  // 400
        private const int FrameShift = SampleRate * FrameShiftMs / 1000;    // 160
        private const int Nfft = 512;
        private const int NumMelBins = 80;
        private const double PreEmphasis = 0.97;
        private const double Dither = 1.0;
        private const double EnergyFloor = 0.0;

        private readonly double[] _hammingWindow;
        private readonly double[][] _melFilterbank; // [80][257]

        private readonly Random _rng = new();

        public FbankExtractor()
        {
            _hammingWindow = CreateHammingWindow(FrameLength);
            _melFilterbank = CreateMelFilterbank(NumMelBins, Nfft / 2 + 1, SampleRate);
        }

        /// <summary>
        /// Extract filterbank features from a 16kHz mono PCM audio segment.
        /// Returns [numFrames, 80] as float[][], or null if audio is too short.
        /// </summary>
        public float[,]? Extract(short[] pcm)
        {
            int numFrames = 1 + (pcm.Length - FrameLength) / FrameShift;
            if (numFrames <= 0) return null;

            var features = new float[numFrames, NumMelBins];

            for (int f = 0; f < numFrames; f++)
            {
                int offset = f * FrameShift;

                // Extract frame and apply pre-processing
                var frame = new double[Nfft];
                for (int i = 0; i < FrameLength; i++)
                {
                    double sample = pcm[offset + i] / 32768.0; // normalize from int16 to [-1, 1]

                    // Dither
                    if (Dither > 0)
                        sample += (_rng.NextDouble() * 2 - 1) * Dither / 32768.0;

                    frame[i] = sample * _hammingWindow[i];
                }

                // FFT (MathNet uses complex numbers, real part only)
                var complex = new System.Numerics.Complex[Nfft];
                for (int i = 0; i < Nfft; i++)
                    complex[i] = new System.Numerics.Complex(frame[i], 0);

                Fourier.Forward(complex, FourierOptions.NoScaling);

                // Power spectrum: |FFT|^2 / Nfft
                var powerSpec = new double[Nfft / 2 + 1];
                for (int i = 0; i <= Nfft / 2; i++)
                    powerSpec[i] = (complex[i].Real * complex[i].Real + complex[i].Imaginary * complex[i].Imaginary) / Nfft;

                // Apply mel filterbank and log
                for (int m = 0; m < NumMelBins; m++)
                {
                    double melEnergy = 0;
                    for (int k = 0; k < powerSpec.Length; k++)
                        melEnergy += powerSpec[k] * _melFilterbank[m][k];

                    melEnergy = Math.Max(melEnergy, EnergyFloor);
                    features[f, m] = (float)Math.Log10(Math.Max(melEnergy, 1e-10));
                }
            }

            return features;
        }

        public int GetFrameCount(int samples) => 1 + (samples - FrameLength) / FrameShift;

        // ──── Window / Filterbank ────

        private static double[] CreateHammingWindow(int length)
        {
            var w = new double[length];
            for (int i = 0; i < length; i++)
                w[i] = 0.54 - 0.46 * Math.Cos(2 * Math.PI * i / (length - 1));
            return w;
        }

        private static double[][] CreateMelFilterbank(int numMels, int numFreqBins, int sampleRate)
        {
            double melLow = HzToMel(0);
            double melHigh = HzToMel(sampleRate / 2.0);

            var melPoints = new double[numMels + 2];
            for (int i = 0; i < numMels + 2; i++)
                melPoints[i] = MelToHz(melLow + (melHigh - melLow) * i / (numMels + 1));

            var binFreqs = new double[numFreqBins];
            for (int i = 0; i < numFreqBins; i++)
                binFreqs[i] = (double)i * sampleRate / (2.0 * (numFreqBins - 1));

            var fb = new double[numMels][];
            for (int m = 0; m < numMels; m++)
            {
                fb[m] = new double[numFreqBins];
                for (int k = 0; k < numFreqBins; k++)
                {
                    double freq = binFreqs[k];
                    double lo = melPoints[m], center = melPoints[m + 1], hi = melPoints[m + 2];
                    if (freq >= lo && freq <= center)
                        fb[m][k] = (freq - lo) / (center - lo);
                    else if (freq > center && freq <= hi)
                        fb[m][k] = (hi - freq) / (hi - center);
                }
            }
            return fb;
        }

        private static double HzToMel(double hz) => 1127.0 * Math.Log(1 + hz / 700.0);
        private static double MelToHz(double mel) => 700.0 * (Math.Exp(mel / 1127.0) - 1);
    }
}
