using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace SouthStandardAudioThread.asr
{
    /// <summary>
    /// CAM++ speaker embedding extractor using ONNX Runtime.
    /// Input: fbank features (1, frames, 80)
    /// Output: speaker embedding (1, 192)
    /// </summary>
    public class SpeakerEmbedding : IDisposable
    {
        private readonly InferenceSession _session;
        private readonly FbankExtractor _fbank;

        public const int EmbeddingDim = 192;

        public SpeakerEmbedding(string modelPath)
        {
            _session = new InferenceSession(modelPath);
            _fbank = new FbankExtractor();
        }

        /// <summary>
        /// Extract speaker embedding from 16kHz mono PCM (short[]).
        /// Returns 192-dim float[] or null if audio too short.
        /// </summary>
        public float[]? Extract(short[] pcm)
        {
            var fbank = _fbank.Extract(pcm);
            if (fbank == null) return null;

            int numFrames = fbank.GetLength(0);
            var input = new DenseTensor<float>(new[] { 1, numFrames, 80 });

            for (int t = 0; t < numFrames; t++)
                for (int m = 0; m < 80; m++)
                    input[0, t, m] = fbank[t, m];

            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("fbank", input)
            };

            using var results = _session.Run(inputs);
            var emb = results.First().AsTensor<float>();

            var vec = new float[EmbeddingDim];
            for (int i = 0; i < EmbeddingDim; i++)
                vec[i] = emb[0, i];

            return vec;
        }

        /// <summary>
        /// Cosine similarity between two embedding vectors.
        /// </summary>
        public static float CosineSimilarity(float[] a, float[] b)
        {
            float dot = 0, normA = 0, normB = 0;
            for (int i = 0; i < a.Length; i++)
            {
                dot += a[i] * b[i];
                normA += a[i] * a[i];
                normB += b[i] * b[i];
            }
            if (normA < 1e-10f || normB < 1e-10f) return 0;
            return dot / ((float)Math.Sqrt(normA) * (float)Math.Sqrt(normB));
        }

        public void Dispose() => _session.Dispose();
    }
}
