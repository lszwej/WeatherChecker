using System.Collections.Frozen;

namespace WeatherChecker.Models;

public sealed record WeatherCondition(int? Code, string Description)
{
    private const string UnknownDescription = "Nieznane";

    private static readonly FrozenDictionary<int, string> DescriptionsByWmoCode = new Dictionary<int, string>
    {
        [0] = "Bezchmurnie",
        [1] = "Przeważnie bezchmurnie",
        [2] = "Częściowe zachmurzenie",
        [3] = "Zachmurzenie całkowite",
        [45] = "Mgła",
        [48] = "Mgła osadzająca szadź",
        [51] = "Słaba mżawka",
        [53] = "Umiarkowana mżawka",
        [55] = "Gęsta mżawka",
        [56] = "Słaba marznąca mżawka",
        [57] = "Gęsta marznąca mżawka",
        [61] = "Słaby deszcz",
        [63] = "Umiarkowany deszcz",
        [65] = "Silny deszcz",
        [66] = "Słaby marznący deszcz",
        [67] = "Silny marznący deszcz",
        [71] = "Słabe opady śniegu",
        [73] = "Umiarkowane opady śniegu",
        [75] = "Intensywne opady śniegu",
        [77] = "Śnieg ziarnisty",
        [80] = "Słabe przelotne opady deszczu",
        [81] = "Umiarkowane przelotne opady deszczu",
        [82] = "Gwałtowne przelotne opady deszczu",
        [85] = "Słabe przelotne opady śniegu",
        [86] = "Intensywne przelotne opady śniegu",
        [95] = "Burza",
        [96] = "Burza ze słabym gradem",
        [99] = "Burza z silnym gradem",
    }.ToFrozenDictionary();

    public static WeatherCondition FromWmoCode(int? code) =>
        new(code, code is { } knownCode
            ? DescriptionsByWmoCode.GetValueOrDefault(knownCode, UnknownDescription)
            : UnknownDescription);
}
