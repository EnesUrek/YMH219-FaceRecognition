using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;
using OpenCvSharp.Extensions;
using Cv = OpenCvSharp;

namespace FaceRecognition;

/// <summary>
/// Ana pencere: kamera / görüntü dosyası kaynağı, örnek küme oluşturma,
/// model eğitimi ve tanıma sonuçlarının gösterimi.
/// </summary>
public class MainForm : Form
{
    private const string CascadeFileName = "haarcascade_frontalface_default.xml";
    private const string CascadeUrl =
        "https://raw.githubusercontent.com/opencv/opencv/4.x/data/haarcascades/haarcascade_frontalface_default.xml";
    private const int SamplesPerCapture = 10;

    private readonly FaceDetector _detector = new();
    private readonly FaceRecognizerService _recognizer = new();
    private readonly CameraService _camera = new();
    private readonly FaceAnalyzer _analyzer;
    private readonly FaceDataset _dataset;
    private readonly Cv.Mat _frame = new();
    private readonly System.Windows.Forms.Timer _cameraTimer = new() { Interval = 40 };

    private int _pendingCaptures;
    private int _tickCounter;

    private PictureBox picView;
    private Button btnCamStart, btnCamStop, btnOpenImage;
    private TextBox txtLabel;
    private Button btnCapture, btnImport, btnTrain, btnOpenFolder;
    private Label lblDataset, lblResult, lblStatus;

    public MainForm()
    {
        _analyzer = new FaceAnalyzer(_detector, _recognizer);
        string datasetPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "YMH219-FaceRecognition", "dataset");
        _dataset = new FaceDataset(datasetPath);

        BuildUi();
        _cameraTimer.Tick += CameraTimer_Tick;
        Shown += async (s, e) => await InitializeModelsAsync();
    }

    // =====================================================================
    // Arayüz
    // =====================================================================

    private void BuildUi()
    {
        Text = "OpenCV ile Yüz Algılama ve Tanıma - YMH219";
        ClientSize = new Size(1010, 560);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);

        picView = new PictureBox
        {
            Location = new Point(12, 12),
            Size = new Size(640, 480),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Black,
            BorderStyle = BorderStyle.FixedSingle
        };

        // Kaynak
        var grpSource = new GroupBox { Text = "Görüntü Kaynağı", Location = new Point(665, 8), Size = new Size(333, 112) };
        btnCamStart = MakeButton("Kamera Başlat", 12, 28, 150, BtnCamStart_Click);
        btnCamStop = MakeButton("Kamera Durdur", 171, 28, 150, (s, e) => StopCamera());
        btnOpenImage = MakeButton("Görüntü Seç (Dosya)", 12, 68, 309, BtnOpenImage_Click);
        grpSource.Controls.AddRange(new Control[] { btnCamStart, btnCamStop, btnOpenImage });

        // Örnek küme ve eğitim
        var grpTrain = new GroupBox { Text = "Örnek Küme ve Eğitim", Location = new Point(665, 126), Size = new Size(333, 250) };
        var lblLabel = new Label { Text = "Etiket (kişi adı):", Location = new Point(12, 30), AutoSize = true };
        txtLabel = new TextBox { Location = new Point(130, 27), Size = new Size(191, 25), MaxLength = 30 };
        btnCapture = MakeButton($"Kameradan {SamplesPerCapture} Örnek Kaydet", 12, 62, 309, BtnCapture_Click);
        btnImport = MakeButton("Fotoğraflardan Örnek Ekle", 12, 100, 309, BtnImport_Click);
        btnTrain = MakeButton("Modeli Eğit", 12, 138, 150, (s, e) => TrainModel(showMessage: true));
        btnOpenFolder = MakeButton("Klasörü Aç", 171, 138, 150, BtnOpenFolder_Click);
        lblDataset = new Label { Location = new Point(12, 178), Size = new Size(309, 64), ForeColor = Color.DimGray };
        grpTrain.Controls.AddRange(new Control[] { lblLabel, txtLabel, btnCapture, btnImport, btnTrain, btnOpenFolder, lblDataset });

        // Sonuç
        var grpResult = new GroupBox { Text = "Tanıma Sonucu", Location = new Point(665, 382), Size = new Size(333, 110) };
        lblResult = new Label
        {
            Location = new Point(12, 25), Size = new Size(309, 78),
            Font = new Font("Segoe UI", 11F, FontStyle.Bold), Text = "-"
        };
        grpResult.Controls.Add(lblResult);

        lblStatus = new Label
        {
            Location = new Point(12, 505), Size = new Size(986, 40),
            TextAlign = ContentAlignment.MiddleLeft, BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(8, 0, 0, 0)
        };

        Controls.AddRange(new Control[] { picView, grpSource, grpTrain, grpResult, lblStatus });
        UpdateButtons();
    }

    private static Button MakeButton(string text, int x, int y, int width, EventHandler onClick)
    {
        var button = new Button { Text = text, Location = new Point(x, y), Size = new Size(width, 32) };
        button.Click += onClick;
        return button;
    }

    // =====================================================================
    // Başlangıç: model dosyası ve örnek küme
    // =====================================================================

    private async Task InitializeModelsAsync()
    {
        string cascadePath = Path.Combine(AppContext.BaseDirectory, CascadeFileName);

        if (!File.Exists(cascadePath))
        {
            var answer = MessageBox.Show(
                $"Yüz algılama model dosyası bulunamadı:\n{cascadePath}\n\n" +
                "OpenCV'nin GitHub deposundan şimdi indirilsin mi?",
                "Model Dosyası Eksik", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (answer == DialogResult.Yes)
            {
                SetStatus("Model dosyası indiriliyor...", Color.DarkOrange);
                try
                {
                    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
                    byte[] data = await http.GetByteArrayAsync(CascadeUrl);
                    await File.WriteAllBytesAsync(cascadePath, data);
                }
                catch (Exception ex)
                {
                    ShowError("Model dosyası indirilemedi:\n" + ex.Message);
                }
            }
        }

        try
        {
            _detector.Load(cascadePath);
            SetStatus("Yüz algılama modeli yüklendi. Kamerayı başlatın veya bir görüntü seçin.", Color.DarkGreen);
        }
        catch (Exception ex)
        {
            SetStatus("Yüz algılama modeli yüklenemedi!", Color.Firebrick);
            ShowError(ex.Message + "\n\nREADME'deki adımlarla dosyayı proje klasörüne ekleyin.");
        }

        RefreshDatasetInfo();
        if (_dataset.GetCounts().Count(kv => kv.Value > 0) >= 2)
        {
            TrainModel(showMessage: false);
        }
        UpdateButtons();
    }

    // =====================================================================
    // Kamera
    // =====================================================================

    private void BtnCamStart_Click(object sender, EventArgs e)
    {
        if (!_detector.IsLoaded)
        {
            ShowError("Önce yüz algılama model dosyası yüklenmelidir.");
            return;
        }
        try
        {
            _camera.Start(0);
            _cameraTimer.Start();
            SetStatus("Kamera çalışıyor.", Color.DarkGreen);
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
            SetStatus("Kamera başlatılamadı.", Color.Firebrick);
        }
        UpdateButtons();
    }

    private void StopCamera()
    {
        _cameraTimer.Stop();
        _camera.Stop();
        _pendingCaptures = 0;
        SetStatus("Kamera durduruldu.", Color.DimGray);
        UpdateButtons();
    }

    private void CameraTimer_Tick(object sender, EventArgs e)
    {
        if (!_camera.ReadFrame(_frame))
        {
            StopCamera();
            ShowError("Kameradan görüntü alınamadı. Kamera bağlantısı kesilmiş olabilir.");
            return;
        }

        using FrameAnalysis analysis = _analyzer.Analyze(_frame);

        // Seri örnek kaydetme: her 3 karede bir örnek
        if (_pendingCaptures > 0 && analysis.LargestFace != null && ++_tickCounter % 3 == 0)
        {
            _dataset.AddSample(txtLabel.Text, analysis.LargestFace);
            _pendingCaptures--;
            SetStatus($"Örnek kaydediliyor... Kalan: {_pendingCaptures}", Color.DarkOrange);
            if (_pendingCaptures == 0)
            {
                RefreshDatasetInfo();
                SetStatus($"'{txtLabel.Text}' için {SamplesPerCapture} örnek kaydedildi. Bitince 'Modeli Eğit'e basın.", Color.DarkGreen);
                UpdateButtons();
            }
        }

        ShowFrame(_frame);
        ShowResult(analysis);
    }

    // =====================================================================
    // Görüntü dosyası
    // =====================================================================

    private void BtnOpenImage_Click(object sender, EventArgs e)
    {
        if (!_detector.IsLoaded)
        {
            ShowError("Önce yüz algılama model dosyası yüklenmelidir.");
            return;
        }

        using var dialog = new OpenFileDialog { Filter = "Görüntüler|*.jpg;*.jpeg;*.png;*.bmp" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        if (_camera.IsRunning) StopCamera();

        using Cv.Mat image = LoadImage(dialog.FileName);
        if (image == null)
        {
            ShowError("Görüntü dosyası okunamadı:\n" + dialog.FileName);
            return;
        }

        using FrameAnalysis analysis = _analyzer.Analyze(image);
        ShowFrame(image);
        ShowResult(analysis);
        SetStatus("Görüntü: " + Path.GetFileName(dialog.FileName), Color.DarkGreen);
    }

    /// <summary>Türkçe karakterli yollarda da çalışması için dosyayı byte olarak okuyup çözer. Büyük resimleri küçültür.</summary>
    private static Cv.Mat LoadImage(string path)
    {
        try
        {
            Cv.Mat image = Cv.Cv2.ImDecode(File.ReadAllBytes(path), Cv.ImreadModes.Color);
            if (image.Empty())
            {
                image.Dispose();
                return null;
            }
            if (image.Width > 1280)
            {
                double scale = 1280.0 / image.Width;
                var resized = new Cv.Mat();
                Cv.Cv2.Resize(image, resized, new Cv.Size(0, 0), scale, scale);
                image.Dispose();
                return resized;
            }
            return image;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Cv.OpenCvSharpException)
        {
            return null;
        }
    }

    // =====================================================================
    // Örnek küme ve eğitim
    // =====================================================================

    private bool ValidateLabel()
    {
        if (string.IsNullOrWhiteSpace(txtLabel.Text))
        {
            MessageBox.Show("Lütfen önce bir etiket (kişi adı) yazın.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            txtLabel.Focus();
            return false;
        }
        return true;
    }

    private void BtnCapture_Click(object sender, EventArgs e)
    {
        if (!ValidateLabel()) return;
        if (!_camera.IsRunning)
        {
            ShowError("Kameradan örnek kaydetmek için önce kamerayı başlatın.");
            return;
        }
        _pendingCaptures = SamplesPerCapture;
        _tickCounter = 0;
        SetStatus("Kameraya bakın, başınızı hafifçe farklı yönlere çevirin...", Color.DarkOrange);
        UpdateButtons();
    }

    private void BtnImport_Click(object sender, EventArgs e)
    {
        if (!ValidateLabel()) return;
        if (!_detector.IsLoaded)
        {
            ShowError("Önce yüz algılama model dosyası yüklenmelidir.");
            return;
        }

        using var dialog = new OpenFileDialog { Filter = "Görüntüler|*.jpg;*.jpeg;*.png;*.bmp", Multiselect = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        int added = 0, skipped = 0;
        Cursor = Cursors.WaitCursor;
        try
        {
            foreach (string file in dialog.FileNames)
            {
                using Cv.Mat image = LoadImage(file);
                if (image == null) { skipped++; continue; }

                Cv.Rect[] faces = _detector.Detect(image);
                if (faces.Length == 0) { skipped++; continue; }

                Cv.Rect largest = faces.OrderByDescending(r => r.Width * r.Height).First();
                using Cv.Mat face = FacePreprocessor.PrepareFace(image, largest);
                _dataset.AddSample(txtLabel.Text, face);
                added++;
            }
        }
        finally
        {
            Cursor = Cursors.Default;
        }

        RefreshDatasetInfo();
        UpdateButtons();
        MessageBox.Show($"Eklenen örnek: {added}\nYüz bulunamayan / okunamayan: {skipped}", "Örnek Ekleme",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void TrainModel(bool showMessage)
    {
        var samples = _dataset.LoadSamples();
        try
        {
            _recognizer.Train(samples);
            string labels = string.Join(", ", _recognizer.Labels);
            SetStatus($"Model eğitildi. Örnek: {samples.Count}, Etiketler: {labels}", Color.DarkGreen);
            if (showMessage)
            {
                MessageBox.Show($"Model {samples.Count} örnek ile eğitildi.\nEtiketler: {labels}", "Eğitim Tamamlandı",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (InvalidOperationException ex)
        {
            if (showMessage) ShowError(ex.Message);
            SetStatus("Model eğitilmedi: en az iki etiket gerekli.", Color.DarkOrange);
        }
        catch (Exception ex)
        {
            ShowError("Model eğitimi sırasında hata oluştu:\n" + ex.Message);
        }
        finally
        {
            foreach (var sample in samples) sample.Dispose();
        }
    }

    private void BtnOpenFolder_Click(object sender, EventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = _dataset.RootPath, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowError("Klasör açılamadı: " + ex.Message);
        }
    }

    private void RefreshDatasetInfo()
    {
        var counts = _dataset.GetCounts();
        lblDataset.Text = counts.Count == 0
            ? "Henüz örnek yok. En az 2 kişi için 10'ar örnek ekleyin."
            : "Örnekler: " + string.Join(", ", counts.Select(kv => $"{kv.Key} ({kv.Value})"));
    }

    // =====================================================================
    // Gösterim
    // =====================================================================

    private void ShowFrame(Cv.Mat frame)
    {
        Bitmap bitmap = BitmapConverter.ToBitmap(frame);
        Image old = picView.Image;
        picView.Image = bitmap;
        old?.Dispose();
    }

    private void ShowResult(FrameAnalysis analysis)
    {
        if (analysis.Faces.Count == 0)
        {
            lblResult.Text = "Yüz algılanmadı.";
            lblResult.ForeColor = Color.DimGray;
            return;
        }

        FaceResult main = analysis.Faces.OrderByDescending(f => f.Region.Width * f.Region.Height).First();
        string header = $"Algılanan yüz sayısı: {analysis.Faces.Count}\n";

        if (main.Recognition == null)
        {
            lblResult.Text = header + "Model eğitilmedi (yalnızca algılama).";
            lblResult.ForeColor = Color.DarkGoldenrod;
        }
        else
        {
            lblResult.Text = header +
                             $"Etiket: {main.Recognition.Label}\n" +
                             $"Güven: %{main.Recognition.ConfidencePercent:0}  (LBPH mesafe: {main.Recognition.Distance:0.0})";
            lblResult.ForeColor = main.Recognition.IsKnown ? Color.DarkGreen : Color.Firebrick;
        }
    }

    private void UpdateButtons()
    {
        bool running = _camera.IsRunning;
        btnCamStart.Enabled = !running;
        btnCamStop.Enabled = running;
        btnCapture.Enabled = running && _pendingCaptures == 0;
    }

    private void SetStatus(string text, Color color)
    {
        lblStatus.Text = text;
        lblStatus.ForeColor = color;
    }

    private void ShowError(string message)
    {
        MessageBox.Show(this, message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _cameraTimer.Stop();
        _camera.Dispose();
        _recognizer.Dispose();
        _detector.Dispose();
        _frame.Dispose();
        picView.Image?.Dispose();
        base.OnFormClosing(e);
    }
}
