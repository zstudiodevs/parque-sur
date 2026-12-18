using ParqueSur.Shared.Exceptions;
using ParqueSur.Shared.Text;

namespace ParqueSur.Shared.Tests;

public class TextNormalizerTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("  Juan   Pérez ", "Juan Pérez")]
    [InlineData("Juan\tPérez\n", "Juan Pérez")]
    [InlineData("Juan\u0000Pérez", "Juan Pérez")]
    public void Clean_TrimsCollapsesAndDropsControlCharacters(string? value, string expected) =>
        Assert.Equal(expected, TextNormalizer.Clean(value));

    [Fact]
    public void Clean_ComposesAccents()
    {
        // "e" + acento combinado (dos caracteres) → "é" (uno)
        var result = TextNormalizer.Clean("José");

        Assert.Equal("José", result);
        Assert.Equal(4, result.Length);
    }

    [Theory]
    [InlineData("juan", "Juan")]
    [InlineData("JUAN PABLO", "Juan Pablo")]
    [InlineData("maría josé", "María José")]
    [InlineData("MARIA DEL CARMEN DE LA FUENTE", "Maria del Carmen de la Fuente")]
    [InlineData("de la fuente", "De la Fuente")]
    [InlineData("ortega y gasset", "Ortega y Gasset")]
    [InlineData("van der berg", "Van der Berg")]
    [InlineData("garcía-lópez", "García-López")]
    [InlineData("o'connor", "O'Connor")]
    [InlineData("ÑANDÚ", "Ñandú")]
    [InlineData("  lucía   pérez  ", "Lucía Pérez")]
    // Las tildes que faltan no se inventan
    [InlineData("maria", "Maria")]
    public void PersonName_CapitalizesEachWordAndKeepsParticlesLowercase(string value, string expected) =>
        Assert.Equal(expected, TextNormalizer.PersonName(value));

    [Fact]
    public void PersonName_DoesNotTreatNamesAsRomanNumerals() =>
        Assert.Equal("Juan Ii", TextNormalizer.PersonName("juan ii"));

    [Theory]
    [InlineData("9 DE JULIO", "9 de Julio")]
    [InlineData("av. san martin", "Av. San Martin")]
    [InlineData("camino al puerto", "Camino al Puerto")]
    [InlineData("SAN NICOLÁS DE LOS ARROYOS", "San Nicolás de los Arroyos")]
    [InlineData("pio xii", "Pio XII")]
    [InlineData("juan xxiii", "Juan XXIII")]
    [InlineData("villa del parque", "Villa del Parque")]
    [InlineData("ruta 2 km 40", "Ruta 2 Km 40")]
    public void PlaceName_CapitalizesWordsAndKeepsNumbers(string value, string expected) =>
        Assert.Equal(expected, TextNormalizer.PlaceName(value));

    [Theory]
    [InlineData("123", "123")]
    [InlineData(" 0123 ", "123")]
    [InlineData("0", "0")]
    [InlineData("s/n", "S/N")]
    [InlineData("S/N", "S/N")]
    [InlineData("sn", "S/N")]
    [InlineData("s / n", "S/N")]
    [InlineData("12a", "12A")]
    public void StreetNumber_DropsLeadingZerosAndNormalizesWithoutNumber(string value, string expected) =>
        Assert.Equal(expected, TextNormalizer.StreetNumber(value));

    [Theory]
    [InlineData("4b", "4B")]
    [InlineData("pb", "PB")]
    [InlineData("piso 2 dpto a", "Piso 2 Dpto A")]
    [InlineData("1°b", "1°B")]
    [InlineData("LOCAL 3", "Local 3")]
    [InlineData("  ", "")]
    public void Unit_UppercasesShortCodes(string value, string expected) =>
        Assert.Equal(expected, TextNormalizer.Unit(value));

    [Theory]
    [InlineData("Jua\u200Bna", "Juana")]
    [InlineData("\u202EanauJ", "anauJ")]
    [InlineData("\uFEFFJuana", "Juana")]
    public void Clean_DropsInvisibleCharacters(string value, string expected) =>
        Assert.Equal(expected, TextNormalizer.Clean(value));

    [Theory]
    [InlineData("ma.laura", "Ma. Laura")]
    [InlineData("d´angelo", "D'Angelo")]
    [InlineData("gana sitio.com", "Gana Sitio. Com")]
    [InlineData("sitio.\u200Bcom", "Sitio. Com")]
    public void PersonName_SeparatesDotsAndUnifiesApostrophes(string value, string expected) =>
        Assert.Equal(expected, TextNormalizer.PersonName(value));

    [Fact]
    public void PlaceName_SeparatesTheAbbreviation() =>
        Assert.Equal("Av. Mitre", TextNormalizer.PlaceName("av.mitre"));

    [Fact]
    public void Clean_UpToTheLimit_IsProcessedAndFastEvenWithCraftedText()
    {
        // Acentos combinados en el orden que más cuesta componer
        var crafted = "a" + string.Concat(Enumerable.Repeat("\u0301\u0323", TextNormalizer.MaxInputLength / 2 - 1));
        var watch = System.Diagnostics.Stopwatch.StartNew();

        Assert.NotEmpty(TextNormalizer.Clean(crafted));

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Clean_OverTheLimit_Throws()
    {
        var text = new string('a', TextNormalizer.MaxInputLength + 1);

        Assert.Throws<TextTooLongException>(() => TextNormalizer.Clean(text));
        Assert.Throws<TextTooLongException>(() => TextNormalizer.CleanMultiline(text));
        Assert.Throws<TextTooLongException>(() => TextNormalizer.PersonName(text));
    }
}
