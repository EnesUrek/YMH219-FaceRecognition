using System;
using System.IO;
using System.Linq;
using OpenCvSharp;

namespace FaceRecognition;

/// <summary>
/// OpenCV Haar Cascade sınıflandırıcısı ile görüntüdeki yüz bölgelerini bulur.
/// </summary>
public class FaceDetector : IDisposable
{
    private CascadeClassifier _cascade;

    public bool IsLoaded => _cascade != null && !_cascade.Empty();

    /// <summary>Cascade (XML) model dosyasını yükler. Hata durumunda anlaşılır istisna fırlatır.</summary>
    public void Load(string cascadePath)
    {
        if (!File.Exists(cascadePath))
            throw new FileNotFoundException("Yüz algılama model dosyası bulunamadı:\n" + cascadePath);

        _cascade?.Dispose();
        _cascade = null;

        // OpenCV, Türkçe karakter içeren yolları (örn. "Masaüstü") okuyamayabilir.
        // Böyle bir durumda dosyayı ASCII bir klasöre (C:\Users\Public\Documents) kopyalayıp oradan yüklüyoruz.
        string loadPath = cascadePath;
        if (!cascadePath.All(c => c < 128))
        {
            string publicDocs = Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments);
            loadPath = Path.Combine(publicDocs, "YMH219_haarcascade_frontalface_default.xml");
            File.Copy(cascadePath, loadPath, true);
        }

        var cascade = new CascadeClassifier(loadPath);
        if (cascade.Empty())
        {
            cascade.Dispose();
            throw new InvalidOperationException("Yüz algılama model dosyası okunamadı veya geçersiz:\n" + cascadePath);
        }
        _cascade = cascade;
    }

    /// <summary>BGR görüntüde bulunan yüzlerin dikdörtgenlerini döndürür.</summary>
    public Rect[] Detect(Mat bgrImage)
    {
        if (!IsLoaded) return Array.Empty<Rect>();

        using var gray = new Mat();
        Cv2.CvtColor(bgrImage, gray, ColorConversionCodes.BGR2GRAY);
        Cv2.EqualizeHist(gray, gray);
        return _cascade.DetectMultiScale(gray, 1.1, 5, HaarDetectionTypes.ScaleImage, new Size(60, 60));
    }

    public void Dispose()
    {
        _cascade?.Dispose();
        _cascade = null;
    }
}
