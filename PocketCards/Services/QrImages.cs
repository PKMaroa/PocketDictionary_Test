using QRCoder;

namespace PocketCards.Services;

/// <summary>문자열을 QR 코드 PNG 이미지(data: 주소)로 만듭니다.</summary>
public static class QrImages
{
    /// <summary>
    /// 게임이 보여 주는 덱 QR과 같은 버전 9, 오류 정정 레벨 H로 만듭니다(공개 자료 기준).
    /// 덱 코드는 최대 88자라 버전 9-H(최대 93바이트)에 항상 들어갑니다.
    /// </summary>
    public const int DeckVersion = 9;

    public static string DeckCodePng(string text, int pixelsPerModule = 8)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.H, requestedVersion: DeckVersion);
        var png = new PngByteQRCode(data).GetGraphic(pixelsPerModule);
        return $"data:image/png;base64,{Convert.ToBase64String(png)}";
    }
}
