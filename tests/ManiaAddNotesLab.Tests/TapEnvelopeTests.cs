using System.Security.Cryptography;
using System.Text;

namespace ManiaAddNotesLab.Tests;

public sealed class TapEnvelopeTests
{
    const string Source = "[General]\nMode:3\n[Difficulty]\nCircleSize:4\n[TimingPoints]\n0,500\n[HitObjects]\n64,192,10,1,0";
    static TapChartObservationReport Measure(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        return TapObservation.Measure(bytes, new(Convert.ToHexString(SHA256.HashData(bytes)), bytes.Length, 4, 1, 1), new());
    }

    [Theory]
    [InlineData("Size:4","Size:4.25")]
    [InlineData("Mode:3","Mode:3\nMode :0")]
    [InlineData("Mode:3","Mode:0")]
    [InlineData("0,500","0,500\nbroken")]
    [InlineData("0,500","0,500\n10,0")]
    [InlineData("0,500","0,500\n0,450")]
    [InlineData("0,500","0,500\n1,-50,4,2,0,100,1,0")]
    [InlineData("0,500","0,500\n1,200,4,2,0,100,0,0")]
    [InlineData("0,500","0,500\n[TimingPoints]\n0,500")]
    [InlineData("0,500","0,500\n[timingpoints]\n0,500")]
    [InlineData("64,192","512,192")]
    [InlineData(",10,1,",",10,2,")]
    [InlineData(",10,1,",",10.2,1,")]
    public void RejectAmbiguity(string original, string replacement) =>
        Assert.Throws<InvalidDataException>(() => Measure(Source.Replace(original, replacement)));

    [Fact]
    public void AcceptBomCommentsDecimalAndInherited()
    {
        var text = "\uFEFF" + Source.Replace("Size:4","Size:4.0").Replace("0,500",
            "// tempo\n-0.5,500.25,4,2,0,100,1,0\n-0.5,-50,4,2,0,100,0,0\n25,-100");
        Assert.True(Measure(text).IsValidObservationalRun);
    }
}
