namespace MyVocaList.Domain.ServicesInterfaces;

/// <summary>Platform image work, kept behind an interface so the store is testable off-device.</summary>
public interface IImageProcessor
{
    /// <summary>
    /// Crops the largest centred square and scales it to <c>min(maxSidePixels, shorter side)</c>,
    /// returned as JPEG. Throws when the input cannot be decoded.
    /// </summary>
    byte[] CropSquareJpeg(byte[] source, int maxSidePixels, float quality);

    /// <summary>
    /// Scales the whole picture to fit within a square of <c>maxSidePixels</c>, keeping the aspect ratio and
    /// never enlarging, returned as JPEG (REQ-IMGH-02). Throws when the input cannot be decoded.
    /// </summary>
    byte[] FitJpeg(byte[] source, int maxSidePixels, float quality);
}
