using System;
using System.Collections.Generic;
using System.Linq;
using OpenCvSharp;
using OpenCvSharp.Face;

namespace FaceRecognition;

/// <summary>Tanıma sonucunu tutan sınıf.</summary>
public class RecognitionResult
{
    public string Label { get; }
    public double Distance { get; }      // LBPH mesafesi: küçük değer = daha benzer
    public bool IsKnown { get; }

    /// <summary>Mesafeden türetilmiş yaklaşık güven yüzdesi (0-100).</summary>
    public double ConfidencePercent => Math.Clamp(100 - Distance, 0, 100);

    public RecognitionResult(string label, double distance, bool isKnown)
    {
        Label = label;
        Distance = distance;
        IsKnown = isKnown;
    }
}

/// <summary>
/// LBPH (Local Binary Patterns Histograms) algoritması ile yüz tanıma.
/// Örnek kümeyle eğitilir, yeni yüzün hangi etikete ait olduğunu tahmin eder.
/// </summary>
public class FaceRecognizerService : IDisposable
{
    private LBPHFaceRecognizer _recognizer;
    private List<string> _labelNames = new();

    public bool IsTrained { get; private set; }

    /// <summary>Bu mesafenin üzerindeki tahminler "Bilinmiyor" sayılır.</summary>
    public double UnknownThreshold { get; set; } = 80;

    public IReadOnlyList<string> Labels => _labelNames;

    /// <summary>Modeli verilen örneklerle eğitir. En az iki farklı etiket gerekir.</summary>
    public void Train(IReadOnlyCollection<FaceSample> samples)
    {
        var labels = samples.Select(s => s.Label)
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .OrderBy(l => l)
                            .ToList();

        if (labels.Count < 2)
        {
            throw new InvalidOperationException(
                "Eğitim için en az iki farklı etiket (kişi) gereklidir.\n" +
                $"Şu anki etiket sayısı: {labels.Count}");
        }

        var ids = samples.Select(s => labels.FindIndex(l => string.Equals(l, s.Label, StringComparison.OrdinalIgnoreCase)))
                         .ToList();

        _recognizer?.Dispose();
        _recognizer = LBPHFaceRecognizer.Create();
        _recognizer.Train(samples.Select(s => s.Image), ids);

        _labelNames = labels;
        IsTrained = true;
    }

    /// <summary>Hazırlanmış (200x200 gri) yüz için etiket tahmini yapar.</summary>
    public RecognitionResult Predict(Mat preparedFace)
    {
        if (!IsTrained) return null;

        _recognizer.Predict(preparedFace, out int labelId, out double distance);

        bool known = labelId >= 0 && labelId < _labelNames.Count && distance <= UnknownThreshold;
        string label = known ? _labelNames[labelId] : "Bilinmiyor";
        return new RecognitionResult(label, distance, known);
    }

    public void Dispose()
    {
        _recognizer?.Dispose();
        _recognizer = null;
        IsTrained = false;
    }
}
