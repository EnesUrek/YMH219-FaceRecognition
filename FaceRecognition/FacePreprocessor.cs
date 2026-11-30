using System.Text;
using OpenCvSharp;

namespace FaceRecognition;

/// <summary>Yüz bölgesini tanıma için standart hale getiren yardımcı metotlar.</summary>
public static class FacePreprocessor
{
    public const int FaceSize = 200;

    /// <summary>Yüz bölgesini keser, gri tona çevirir, 200x200 boyutuna getirir ve histogramı eşitler.</summary>
    public static Mat PrepareFace(Mat bgrImage, Rect faceRect)
    {
        Rect safeRect = faceRect.Intersect(new Rect(0, 0, bgrImage.Width, bgrImage.Height));
        using var roi = new Mat(bgrImage, safeRect);
        using var gray = new Mat();
        Cv2.CvtColor(roi, gray, ColorConversionCodes.BGR2GRAY);

        var prepared = new Mat();
        Cv2.Resize(gray, prepared, new Size(FaceSize, FaceSize));
        Cv2.EqualizeHist(prepared, prepared);
        return prepared;
    }

    /// <summary>
    /// OpenCV'nin PutText fonksiyonu Türkçe karakterleri çizemediği için
    /// görüntü üzerindeki yazılarda ASCII karşılıklarını kullanıyoruz.
    /// </summary>
    public static string ToAscii(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            sb.Append(c switch
            {
                'ç' => 'c', 'Ç' => 'C', 'ğ' => 'g', 'Ğ' => 'G', 'ı' => 'i', 'İ' => 'I',
                'ö' => 'o', 'Ö' => 'O', 'ş' => 's', 'Ş' => 'S', 'ü' => 'u', 'Ü' => 'U',
                _ => c < 128 ? c : '?'
            });
        }
        return sb.ToString();
    }
}
