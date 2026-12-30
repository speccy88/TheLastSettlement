using Triforge.Api;

namespace TheLastSettlement.Rendu;

public sealed partial class Toile
{
    public Toile(ModImage img)
    {
        W = img.Width;
        H = img.Height;
        Data = img.GetPixels();
    }
    public ModImage Image() => new(W, H, Data);
}
