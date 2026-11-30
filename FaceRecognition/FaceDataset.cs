using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenCvSharp;

namespace FaceRecognition;

/// <summary>Bir etikete (kişiye) ait tek bir yüz örneği.</summary>
public class FaceSample : IDisposable
{
    public string Label { get; }
    public Mat Image { get; }

    public FaceSample(string label, Mat image)
    {
        Label = label;
        Image = image;
    }

    public void Dispose() => Image.Dispose();
}

/// <summary>
/// Yerel örnek kümeyi yönetir. Yapı: dataset/&lt;etiket&gt;/*.png
/// Her örnek 200x200 gri tonlamalı yüz görüntüsüdür.
/// </summary>
public class FaceDataset
{
    public string RootPath { get; }

    public FaceDataset(string rootPath)
    {
        RootPath = rootPath;
        Directory.CreateDirectory(RootPath);
    }

    /// <summary>Hazırlanmış yüz görüntüsünü ilgili etiketin klasörüne kaydeder.</summary>
    public string AddSample(string label, Mat preparedFace)
    {
        string folder = Path.Combine(RootPath, SanitizeLabel(label));
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, $"{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");

        // Cv2.ImWrite Türkçe karakterli yollarda sorun çıkarabildiği için
        // görüntüyü belleğe kodlayıp .NET ile yazıyoruz.
        Cv2.ImEncode(".png", preparedFace, out byte[] buffer);
        File.WriteAllBytes(file, buffer);
        return file;
    }

    /// <summary>Tüm örnekleri diskten yükler.</summary>
    public List<FaceSample> LoadSamples()
    {
        var samples = new List<FaceSample>();
        foreach (string folder in Directory.GetDirectories(RootPath))
        {
            string label = Path.GetFileName(folder);
            foreach (string file in Directory.GetFiles(folder).Where(IsImageFile))
            {
                Mat image = Cv2.ImDecode(File.ReadAllBytes(file), ImreadModes.Grayscale);
                if (image.Empty())
                {
                    image.Dispose();
                    continue;
                }
                if (image.Width != FacePreprocessor.FaceSize || image.Height != FacePreprocessor.FaceSize)
                {
                    var resized = new Mat();
                    Cv2.Resize(image, resized, new Size(FacePreprocessor.FaceSize, FacePreprocessor.FaceSize));
                    image.Dispose();
                    image = resized;
                }
                samples.Add(new FaceSample(label, image));
            }
        }
        return samples;
    }

    /// <summary>Her etiketteki örnek sayısı.</summary>
    public Dictionary<string, int> GetCounts()
    {
        return Directory.GetDirectories(RootPath)
                        .ToDictionary(d => Path.GetFileName(d), d => Directory.GetFiles(d).Count(IsImageFile));
    }

    private static bool IsImageFile(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        return ext is ".png" or ".jpg" or ".jpeg" or ".bmp";
    }

    private static string SanitizeLabel(string label)
    {
        string clean = new string(label.Trim().Where(c => !Path.GetInvalidFileNameChars().Contains(c)).ToArray());
        return string.IsNullOrWhiteSpace(clean) ? "etiketsiz" : clean;
    }
}
