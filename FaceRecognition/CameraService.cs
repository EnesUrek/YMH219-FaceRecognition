using System;
using OpenCvSharp;

namespace FaceRecognition;

/// <summary>Web kamerasından kare okuma işlemlerini yönetir.</summary>
public class CameraService : IDisposable
{
    private VideoCapture _capture;

    public bool IsRunning => _capture != null && _capture.IsOpened();

    public void Start(int cameraIndex = 0)
    {
        Stop();
        var capture = new VideoCapture(cameraIndex, VideoCaptureAPIs.DSHOW);
        if (!capture.IsOpened())
        {
            capture.Dispose();
            throw new InvalidOperationException(
                "Kamera açılamadı. Kameranın bağlı olduğunu ve başka bir uygulama tarafından kullanılmadığını kontrol edin.");
        }
        _capture = capture;
    }

    /// <summary>Bir kare okur. Başarısızsa false döner.</summary>
    public bool ReadFrame(Mat frame)
    {
        return IsRunning && _capture.Read(frame) && !frame.Empty();
    }

    public void Stop()
    {
        if (_capture == null) return;
        _capture.Release();
        _capture.Dispose();
        _capture = null;
    }

    public void Dispose() => Stop();
}
