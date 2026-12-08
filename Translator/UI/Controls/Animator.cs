namespace Translator.UI.Controls;

/// <summary>
/// Bir kontrol için kare zamanlayıcısı. Adım metodu false döndürünce durur;
/// böylece boşta işlemci harcanmaz.
/// </summary>
internal sealed class Animator : IDisposable
{
    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = 15 };

    public Animator(Control sahip, Func<bool> adim)
    {
        _zamanlayici.Tick += (_, _) =>
        {
            if (sahip.IsDisposed || !adim()) _zamanlayici.Stop();
            if (!sahip.IsDisposed) sahip.Invalidate();
        };
        sahip.Disposed += (_, _) => Dispose();
    }

    public void Baslat() => _zamanlayici.Start();

    public void Durdur() => _zamanlayici.Stop();

    /// <summary>Değeri hedefe yumuşakça yaklaştırır; hedefe varınca true döner.</summary>
    public static bool Yaklas(ref float deger, float hedef, float hiz = 0.22f)
    {
        deger += (hedef - deger) * hiz;
        if (Math.Abs(hedef - deger) >= 0.01f) return false;
        deger = hedef;
        return true;
    }

    public void Dispose() => _zamanlayici.Dispose();
}
