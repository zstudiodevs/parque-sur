using System.Diagnostics;
using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.Text;

namespace ParqueSur.Shared.Tests;

public class TextRulesTests
{
    [Theory]
    [InlineData("Juana")]
    [InlineData("María José")]
    [InlineData("García-López")]
    [InlineData("O'Connor")]
    [InlineData("Ma. Laura")]
    [InlineData("Ñandú Müller")]
    public void IsPersonName_AcceptsRealNames(string value) => Assert.True(TextRules.IsPersonName(value));

    [Theory]
    [InlineData("")]
    [InlineData("<b>Juana</b>")]
    [InlineData("Juana&nbsp;")]
    [InlineData("Gana https://sitio.com")]
    [InlineData("sitio.com")]
    [InlineData("www. sitio/premio")]
    [InlineData("a@b.com")]
    [InlineData("Juana 2")]
    [InlineData("Juana\nPérez")]
    [InlineData("*Juana*")]
    public void IsPersonName_RejectsTheRest(string value) => Assert.False(TextRules.IsPersonName(value));

    [Theory]
    [InlineData("9 de Julio")]
    [InlineData("Av. San Martín")]
    [InlineData("Calle 12 e/ 3 y 4")]
    [InlineData("Calle 1 N° 23, Dpto 4 (fondo)")]
    [InlineData("1°B")]
    public void IsPlace_AcceptsRealAddresses(string value) => Assert.True(TextRules.IsPlace(value));

    [Theory]
    [InlineData("<a href=x>")]
    [InlineData("https://sitio. com")]
    [InlineData("sitio.com")]
    [InlineData("a@b")]
    [InlineData("Calle \"1\"")]
    public void IsPlace_RejectsTheRest(string value) => Assert.False(TextRules.IsPlace(value));

    [Theory]
    [InlineData("<a href=\"https://sitio.com\">", true)]
    [InlineData("</p>", true)]
    [InlineData("<!-- x", true)]
    [InlineData("<IMG src=x>", true)]
    [InlineData("menos de < 15 y > 10", false)]
    [InlineData("<3", false)]
    public void HasMarkup_FindsTags(string value, bool expected) => Assert.Equal(expected, TextRules.HasMarkup(value));

    [Theory]
    [InlineData("Torneo sitio.com", true)]
    [InlineData("Torneo SITIO.COM/premio", true)]
    [InlineData("http://1.2.3.4", true)]
    [InlineData("www.sitio", true)]
    [InlineData("a@mail.com", true)]
    [InlineData("C.A.S.I. vs Dep. Morón", false)]
    [InlineData("Sub 14. Primera", false)]
    [InlineData("Cuota 1.500", false)]
    public void HasLink_FindsWhatBecomesALink(string value, bool expected) => Assert.Equal(expected, TextRules.HasLink(value));

    [Fact]
    public void Label_CleansAndRejectsMarkupAndLinks()
    {
        Assert.Equal("Club Náutico", TextRules.Label("  Club\r\n Náutico "));
        Assert.Equal(string.Empty, TextRules.Label(null));
        Assert.Throws<MarkupNotAllowedException>(() => TextRules.Label("<b>Club</b>"));
        Assert.Throws<LinkNotAllowedException>(() => TextRules.Label("Club sitio.com"));
    }

    [Fact]
    public void Label_WithAnInvisibleCharacterInsideTheTag_StillRejectsIt() =>
        Assert.Throws<MarkupNotAllowedException>(() => TextRules.Label("<\u200Bb>Club"));

    [Fact]
    public void FreeText_KeepsLinesAndLinksAndRejectsMarkup()
    {
        Assert.Equal("Mapa: https://maps.test/x\n\nTraer agua", TextRules.FreeText(" Mapa:  https://maps.test/x \r\n\r\n\r\n Traer agua "));
        Assert.Equal(string.Empty, TextRules.FreeText("  "));
        Assert.Throws<MarkupNotAllowedException>(() => TextRules.FreeText("Hola <script>"));
    }

    [Fact]
    public void HasLink_WithAVeryLongText_IsFast()
    {
        // El largo se valida después: un texto enorme no puede colgar la API
        var watch = Stopwatch.StartNew();

        Assert.False(TextRules.HasLink(new string('a', 1_000_000)));

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2));
    }
}
