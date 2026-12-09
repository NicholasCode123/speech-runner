

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.InferenceEngine;

using NWaves.Signals;
using NWaves.Transforms;
using NWaves.Windows;

public class SpeechClassifier : MonoBehaviour
{
    [Header("Model")]
    public ModelAsset modelAsset;

    // Sesuaikan dengan urutan class_names dari Python
    public string[] labels =
    {
        "down",
        "left",
        "right",
        "stop",
        "unknown",
        "up"
    };

    [Header("Voice Detection")]
    public float rmsThreshold = 0.02f;
    public float silenceToStop = 0.4f;
    public float minSpeech = 0.15f;

    public string prediction;

    public event Action<string, float> OnClassified;

    // Audio configuration
    private const int Rate = 16000;
    private const int Chunk = 512;
    private const int AudioLength = 16000;

    // Spectrogram configuration
    private const int FrameLen = 255;
    private const int Step = 128;
    private const int Fft = 256;
    private const int Frames = 124;
    private const int Bins = 129;

    private readonly float[] chunk = new float[Chunk];
    private readonly Queue<float[]> preRoll = new Queue<float[]>();
    private readonly List<float> speech = new List<float>();

    private Worker worker;
    private AudioClip clip;

    private bool ready;
    private bool speaking;

    private int readPos;

    private float silence;
    private float voiced;

    // NWaves STFT
    private Stft stft;

    IEnumerator Start()
    {
        // Load ONNX model
        worker = new Worker(
            ModelLoader.Load(modelAsset),
            BackendType.CPU
        );

        // Initialize NWaves STFT
        stft = new Stft(
            FrameLen,
            Step,
            WindowType.Hann,
            Fft
        );

        // Request microphone permission
        yield return Application.RequestUserAuthorization(
            UserAuthorization.Microphone
        );

        if (Microphone.devices.Length == 0)
        {
            Debug.LogError("Microphone not detected!");
            yield break;
        }

        // Start microphone recording
        clip = Microphone.Start(
            null,
            true,
            10,
            Rate
        );

        if (clip == null)
        {
            Debug.LogError("Failed to initialize microphone!");
            yield break;
        }

        readPos = 0;
        ready = true;

        Debug.Log("Speech Classifier Ready!");
    }

    void Update()
    {
        if (!ready || clip == null)
            return;

        int writePos = Microphone.GetPosition(null);

        if (writePos < 0)
            return;

        while (
            (writePos - readPos + clip.samples)
            % clip.samples >= Chunk
        )
        {
            if (!clip.GetData(chunk, readPos))
                break;

            readPos = (readPos + Chunk) % clip.samples;

            ProcessChunk();
        }
    }

    // ==========================================
    // 1. AUDIO INPUT + VOICE ACTIVITY DETECTION
    // ==========================================

    void ProcessChunk()
    {
        float sum = 0f;

        foreach (float sample in chunk)
            sum += sample * sample;

        float rms = Mathf.Sqrt(sum / Chunk);

        bool loud = rms > rmsThreshold;

        float duration = (float)Chunk / Rate;

        if (!speaking)
        {
            preRoll.Enqueue((float[])chunk.Clone());

            if (preRoll.Count > 8)
                preRoll.Dequeue();

            if (!loud)
                return;

            speaking = true;
            silence = 0f;
            voiced = duration;

            speech.Clear();

            foreach (var c in preRoll)
                speech.AddRange(c);

            preRoll.Clear();

            return;
        }

        speech.AddRange(chunk);

        if (loud)
        {
            silence = 0f;
            voiced += duration;
        }
        else
        {
            silence += duration;
        }

        // End speech detection
        if (
            silence >= silenceToStop ||
            speech.Count >= 2 * Rate
        )
        {
            speaking = false;

            if (voiced >= minSpeech)
            {
                float[] audio = Center(speech);

                Classify(audio);
            }
        }
    }

    // ==========================================
    // 2. AUDIO CENTERING
    // ==========================================

    float[] Center(List<float> audio)
    {
        double total = 0;
        double weighted = 0;

        for (int i = 0; i < audio.Count; i++)
        {
            double energy = audio[i] * audio[i];

            total += energy;
            weighted += energy * i;
        }

        int start = (int)(
            weighted / (total + 1e-9)
        ) - AudioLength / 2;

        float[] result = new float[AudioLength];

        for (int i = 0; i < AudioLength; i++)
        {
            int sourceIndex = start + i;

            if (
                sourceIndex >= 0 &&
                sourceIndex < audio.Count
            )
            {
                result[i] = audio[sourceIndex];
            }
        }

        return result;
    }




    float[] Spectrogram(float[] audio)
    {
        DiscreteSignal signal = new DiscreteSignal(
            Rate,
            audio
        );

        var result = stft.MagnitudePhaseSpectrogram(signal);
        if (result.Magnitudes.Count < Frames)
        {
            Debug.LogError(
                $"Insufficient frames: {result.Magnitudes.Count}"
            );

            return null;
        }

        float[] output = new float[Frames * Bins];

        for (int t = 0; t < Frames; t++)
        {
            float[] magnitude = result.Magnitudes[t];

            if (magnitude.Length != Bins)
            {
                Debug.LogError(
                    $"Unexpected bins: {magnitude.Length}"
                );

                return null;
            }

            Array.Copy(
                magnitude,
                0,
                output,
                t * Bins,
                Bins
            );
        }

        Debug.Log(
            $"NWaves frames: {result.Magnitudes.Count} | " +
            $"Frames used: {Frames} | " +
            $"Output size: {output.Length}"
        );

        return output;
    }

    void Classify(float[] audio)
    {
        float[] spectrogram = Spectrogram(audio);

        if (spectrogram == null)
            return;

        using var input = new Tensor<float>(
            new TensorShape(1, Frames, Bins, 1),
            spectrogram
        );

        worker.Schedule(input);

        using var result = (
            worker.PeekOutput() as Tensor<float>
        ).ReadbackAndClone();

        float[] scores = result.DownloadToArray();

        if (scores.Length != labels.Length)
        {
            Debug.LogError(
                $"Model output: {scores.Length}, " +
                $"Labels: {labels.Length}"
            );

            return;
        }

        int best = 0;

        for (int i = 1; i < scores.Length; i++)
        {
            if (scores[i] > scores[best])
                best = i;
        }

        prediction = labels[best];
        float confidence = scores[best];

        Debug.Log(
            $"Prediction: {prediction} | " +
            $"Confidence: {confidence:P2}"
        );

        OnClassified?.Invoke(
            prediction,
            confidence
        );
    }

    void OnDestroy()
    {
        if (Microphone.IsRecording(null))
            Microphone.End(null);

        worker?.Dispose();
    }
}
