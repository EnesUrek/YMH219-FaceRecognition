using System;
using System.Collections.Generic;
using OpenCvSharp;

namespace FaceRecognition;

/// <summary>Bir karede bulunan tek bir yüzün bilgisi.</summary>
public class FaceResult
{
    public Rect Region { get; init; }
    public RecognitionResult Recognition { get; init; }   // Model eğitilmediyse null
}

/// <summary>Bir karenin analiz sonucu.</summary>
public class FrameAnalysis : IDisposable
{
    public List<FaceResult> Faces { get; } = new();

    /// <summary>Karedeki en büyük yüzün hazırlanmış hali (örnek kaydetmek için).</summary>
    public Mat LargestFace { get; set; }

    public void Dispose() => LargestFace?.Dispose();
}

/// <summary>
/// Yüz algılama ve tanımayı birleştirir; sonuçları görüntü üzerine çizer.
/// </summary>
public class FaceAnalyzer
{
    private static readonly Scalar KnownColor = new(0, 200, 0);      // Yeşil (BGR)
    private static readonly Scalar UnknownColor = new(0, 0, 230);    // Kırmızı
    private static readonly Scalar NoModelColor = new(0, 220, 255);  // Sarı

    private readonly FaceDetector _detector;
    private readonly FaceRecognizerService _recognizer;

    public FaceAnalyzer(FaceDetector detector, FaceRecognizerService recognizer)
    {
        _detector = detector;
        _recognizer = recognizer;
    }

    /// <summary>Kareyi analiz eder ve yüzleri dikdörtgen + etiketle işaretler.</summary>
    public FrameAnalysis Analyze(Mat frame)
    {
        var analysis = new FrameAnalysis();
        int largestArea = 0;

        foreach (Rect rect in _detector.Detect(frame))
        {
            Mat face = FacePreprocessor.PrepareFace(frame, rect);
            RecognitionResult recognition = _recognizer.IsTrained ? _recognizer.Predict(face) : null;
            analysis.Faces.Add(new FaceResult { Region = rect, Recognition = recognition });

            int area = rect.Width * rect.Height;
            if (area > largestArea)
            {
                largestArea = area;
                analysis.LargestFace?.Dispose();
                analysis.LargestFace = face;
            }
            else
            {
                face.Dispose();
            }

            Draw(frame, rect, recognition);
        }

        return analysis;
    }

    private static void Draw(Mat frame, Rect rect, RecognitionResult recognition)
    {
        Scalar color;
        string text;
        if (recognition == null)
        {
            color = NoModelColor;
            text = "Yuz (model egitilmedi)";
        }
        else
        {
            color = recognition.IsKnown ? KnownColor : UnknownColor;
            text = $"{FacePreprocessor.ToAscii(recognition.Label)} %{recognition.ConfidencePercent:0}";
        }

        Cv2.Rectangle(frame, rect, color, 3);
        var textOrigin = new Point(rect.X, Math.Max(20, rect.Y - 10));
        Cv2.PutText(frame, text, textOrigin, HersheyFonts.HersheySimplex, 0.7, color, 2);
    }
}
