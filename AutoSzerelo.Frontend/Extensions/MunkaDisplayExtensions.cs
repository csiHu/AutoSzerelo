using AutoSzerelo.Contracts.Enums;

namespace AutoSzerelo.Frontend.Extensions;

public static class MunkaDisplayExtensions
{
    public static string ToDisplayName(this MunkaKategoria kategoria) => kategoria switch
    {
        MunkaKategoria.Karosszeria => "Karosszéria",
        MunkaKategoria.Motor => "Motor",
        MunkaKategoria.Futomu => "Futómű",
        MunkaKategoria.Fekberendezes => "Fékberendezés",
        _ => kategoria.ToString()
    };

    public static string ToDisplayName(this MunkaAllapot allapot) => allapot switch
    {
        MunkaAllapot.FelvettMunka => "Felvett munka",
        MunkaAllapot.ElvegzesAlatt => "Elvégzés alatt",
        MunkaAllapot.Befejezett => "Befejezett",
        _ => allapot.ToString()
    };
}